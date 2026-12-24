using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace TokenMeter.Internal;

internal static class ModelInfoLoader
{
    // Source-generated metadata (CatalogJsonContext), so the catalog loads in an application that disables reflection-based
    // serialization (Native AOT, trimming, file-based apps).
    private static readonly JsonSerializerOptions s_options = new()
    {
        PropertyNameCaseInsensitive = true,
        // A key written twice in a model entry is an editing slip, and the serializer would otherwise keep the
        // last value silently — a GPT-5.6 Sol cache-write rate was billed at a stale value that way.
        AllowDuplicateProperties = false,
        TypeInfoResolver = CatalogJsonContext.Default,
    };

    internal static IReadOnlyList<ProviderData> LoadAll()
    {
        var assembly = typeof(ModelInfoLoader).Assembly;
        var resourceNames = assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith("TokenMeter.Pricing.", StringComparison.Ordinal)
                     && n.EndsWith(".json", StringComparison.Ordinal));

        var results = new List<ProviderData>();
        foreach (var resourceName in resourceNames)
        {
            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream is null) continue;

            var provider = JsonSerializer.Deserialize(stream, (JsonTypeInfo<ProviderDataJson>)s_options.GetTypeInfo(typeof(ProviderDataJson)))
                ?? throw new InvalidOperationException(
                    $"Failed to deserialize model data from embedded resource '{resourceName}'. " +
                    "The JSON may be malformed or empty.");

            results.Add(ToProviderData(provider));
        }
        return results;
    }

    private static ProviderData ToProviderData(ProviderDataJson json)
    {
        var models = new Dictionary<string, ModelInfo>(StringComparer.OrdinalIgnoreCase);
        var aliasRules = new List<AliasRule>();
        var lines = ToLines(json.Lines);

        // A missing or malformed date leaves the provider undated rather than throwing:
        // the loader only fails on unreadable JSON, and an undated provider is reported as
        // stale by the catalog. Completeness is enforced by the test suite.
        DateOnly? lastUpdated =
            DateOnly.TryParse(json.LastUpdated, System.Globalization.CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : null;

        foreach (var m in json.Models)
        {
            var info = ToModelInfo(m, json.Provider) with { PricesVerifiedOn = lastUpdated };
            if (info.Line is { } line && lines.TryGetValue(line, out var tier))
                info = info with { Tier = tier };
            models[m.ModelId] = info;

            foreach (var alias in m.Aliases ?? [])
            {
                var matchType = alias.Type.ToLowerInvariant() switch
                {
                    "prefix" => AliasMatchType.Prefix,
                    "contains" => AliasMatchType.Contains,
                    _ => AliasMatchType.Exact
                };
                aliasRules.Add(new AliasRule
                {
                    MatchType = matchType,
                    Pattern = alias.Pattern.ToLowerInvariant(),
                    Target = info
                });
            }
        }

        return new ProviderData(json.Provider, models, aliasRules, lastUpdated, lines);
    }

    // A line whose rung does not parse is left out (unplaced, as an unparseable lifetime is dropped); the test suite holds
    // every entry to parsing.
    private static Dictionary<string, CapabilityTier> ToLines(Dictionary<string, string>? lines)
    {
        var result = new Dictionary<string, CapabilityTier>(StringComparer.OrdinalIgnoreCase);
        foreach (var (line, rung) in lines ?? [])
        {
            if (CapabilityTierExtensions.TryParse(rung, out var tier))
                result[line] = tier;
        }
        return result;
    }

    // "5.5" -> 5.5; a bare "6" -> 6.0. Anything else is left unset, and the test suite holds every line to a version.
    private static Version? ParseVersion(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        if (!text.Contains('.')) text += ".0";
        return Version.TryParse(text, out var version) ? version : null;
    }

    private static ModelInfo ToModelInfo(ModelInfoJson j, string provider) => new()
    {
        ModelId = j.ModelId,
        Provider = provider,
        DisplayName = j.DisplayName,
        Line = j.Line?.ToLowerInvariant(),
        Version = ParseVersion(j.Version),
        Availability = ParseEnum<ModelAvailability>(j.Availability ?? "", ModelAvailability.General),
        ModelType = ParseEnum<ModelType>(j.ModelType, ModelType.Chat),
        IsInstructTuned = j.IsInstructTuned,
        ContextWindow = j.ContextWindow,
        MaxOutputTokens = j.MaxOutputTokens,
        InputPricePerMillion = j.InputPricePerMillion,
        OutputPricePerMillion = j.OutputPricePerMillion,
        CacheReadPricePerMillion = j.CacheReadPricePerMillion,
        CacheWritePricePerMillion = j.CacheWritePricePerMillion,
        CacheStoragePricePerMillionPerHour = j.CacheStoragePricePerMillionPerHour,
        // A use or modality name that does not parse is left out, as an unparseable tier is; the test suite holds every
        // entry to parsing.
        ModalityPrices = j.ModalityPrices?
            .Where(use => Enum.TryParse<TokenUse>(use.Key, ignoreCase: true, out _))
            .SelectMany(use => use.Value
                .Where(m => Enum.TryParse<TokenModality>(m.Key, ignoreCase: true, out _))
                .Select(m => new ModalityPrice
                {
                    Use = Enum.Parse<TokenUse>(use.Key, ignoreCase: true),
                    Modality = Enum.Parse<TokenModality>(m.Key, ignoreCase: true),
                    PricePerMillion = m.Value,
                }))
            .ToList(),
        PricingTiers = j.PricingTiers?.Select(ToPricingTier).ToList(),
        // An entry whose lifetime or date does not parse is left out rather than thrown on, as a malformed
        // lastUpdated is: the loader fails only on unreadable JSON. The test suite holds every entry to parsing.
        CacheWritePrices = ToCacheWritePrices(j.CacheWritePrices),
        // A tier name that does not parse is left out, as an unparseable lifetime is; the test suite holds every entry to
        // parsing.
        ServiceTierMultipliers = j.ServiceTierMultipliers?
            .Where(kv => Enum.TryParse<ServiceTier>(kv.Key, ignoreCase: true, out _))
            .Select(kv => new ServiceTierMultiplier { Tier = Enum.Parse<ServiceTier>(kv.Key, ignoreCase: true), Multiplier = kv.Value })
            .ToList(),
        RegionalMultipliers = j.RegionalMultipliers?
            .Select(kv => new RegionalMultiplier { Region = kv.Key, Multiplier = kv.Value })
            .ToList(),
        // A unit that does not parse leaves the fee out (the cost of a call to that tool is then unknown, not mispriced),
        // as an unparseable lifetime is; the test suite holds every entry to parsing.
        ToolCallPrices = j.ToolCallPricesPerThousand?
            .Where(kv => ParseToolFeeUnit(kv.Value.Unit) is not null)
            .Select(kv => new ToolCallPrice
            {
                Tool = kv.Key,
                PricePerThousand = kv.Value.Price,
                Unit = ParseToolFeeUnit(kv.Value.Unit)!.Value,
            })
            .ToList(),
        ScheduledPrices = j.ScheduledPrices?
            .Where(p => ParseDate(p.EffectiveFrom) is not null)
            .Select(p => new ScheduledPrice
            {
                EffectiveFrom = ParseDate(p.EffectiveFrom)!.Value,
                InputPricePerMillion = p.InputPricePerMillion,
                OutputPricePerMillion = p.OutputPricePerMillion,
                CacheReadPricePerMillion = p.CacheReadPricePerMillion,
                CacheWritePricePerMillion = p.CacheWritePricePerMillion,
                CacheStoragePricePerMillionPerHour = p.CacheStoragePricePerMillionPerHour,
            })
            .OrderBy(p => p.EffectiveFrom)
            .ToList(),
        PricesSince = ParseDate(j.PricesSince),
        DeprecationDate = ParseDate(j.DeprecationDate),
        RetirementDate = ParseDate(j.RetirementDate),
        ReplacementModelId = j.ReplacementModelId,
        PriceSource = ParseEnum<PriceSource>(j.PriceSource, PriceSource.Official),
        SupportsImageInput = j.SupportsImageInput,
        SupportsAudioInput = j.SupportsAudioInput,
        SupportsVideoInput = j.SupportsVideoInput,
        SupportsDocumentInput = j.SupportsDocumentInput,
        SupportsToolCalling = j.SupportsToolCalling,
        SupportsParallelToolCalling = j.SupportsParallelToolCalling,
        SupportsStructuredOutput = j.SupportsStructuredOutput,
        SupportsJsonMode = j.SupportsJsonMode,
        SupportsStreaming = j.SupportsStreaming,
        PromptCachingMode = ParseEnum<PromptCachingMode>(j.PromptCachingMode, PromptCachingMode.None),
        SupportsStopSequences = j.SupportsStopSequences,
        SupportsMcpToolUse = j.SupportsMcpToolUse,
        ReasoningMode = ParseEnum<ReasoningMode>(j.ReasoningMode, ReasoningMode.None),
        ThinkingFormat = ParseEnum<ThinkingFormat>(j.ThinkingFormat, ThinkingFormat.None),
        ThinkingTagPattern = j.ThinkingTagPattern,
        ThinkingFieldName = j.ThinkingFieldName,
        SupportsInterleavedThinking = j.SupportsInterleavedThinking,
        MaxThinkingTokens = j.MaxThinkingTokens,
        ToolCallingFormat = ParseEnum<ToolCallingFormat>(j.ToolCallingFormat, ToolCallingFormat.OpenAI),
    };

    private static T ParseEnum<T>(string value, T fallback) where T : struct, Enum
        => Enum.TryParse<T>(value, ignoreCase: true, out var result) ? result : fallback;

    private static PricingTier ToPricingTier(PricingTierJson j) => new()
    {
        Axis = ParseEnum(j.Axis, PricingTierAxis.ContextLength),
        MinContextLengthTokens = j.MinContextLengthTokens,
        WindowStartUtc = ParseTimeOfDay(j.WindowStartUtc),
        WindowEndUtc = ParseTimeOfDay(j.WindowEndUtc),
        DaysOfWeekUtc = ParseDaysOfWeek(j.DaysOfWeekUtc),
        InputPricePerMillion = j.InputPricePerMillion,
        OutputPricePerMillion = j.OutputPricePerMillion,
        CacheReadPricePerMillion = j.CacheReadPricePerMillion,
        CacheWritePricePerMillion = j.CacheWritePricePerMillion,
        CacheWritePrices = ToCacheWritePrices(j.CacheWritePrices),
    };

    private static List<CacheWritePrice>? ToCacheWritePrices(List<CacheWritePriceJson>? prices) => prices?
        .Where(p => ParseTtl(p.Ttl) is not null)
        .Select(p => new CacheWritePrice { Ttl = ParseTtl(p.Ttl)!.Value, PricePerMillion = p.PricePerMillion })
        .ToList();

    /// <summary>The unit of a tool fee: none written is per call; otherwise <c>call</c> or <c>request</c>.</summary>

    private static ToolFeeUnit? ParseToolFeeUnit(string? unit) => unit switch

    {

        null => ToolFeeUnit.Call,

        _ when string.Equals(unit, "call", StringComparison.OrdinalIgnoreCase) => ToolFeeUnit.Call,

        _ when string.Equals(unit, "request", StringComparison.OrdinalIgnoreCase) => ToolFeeUnit.Request,

        _ => null,

    };


    internal static DateOnly? ParseDate(string? value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var parsed)
            ? parsed
            : null;

    // "5m", "1h", "30s" — the way vendors name cache lifetimes.
    internal static TimeSpan? ParseTtl(string? value)
    {
        if (value is not { Length: >= 2 }
            || !int.TryParse(value.AsSpan(0, value.Length - 1), System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out var amount))
            return null;

        return value[^1] switch
        {
            's' => TimeSpan.FromSeconds(amount),
            'm' => TimeSpan.FromMinutes(amount),
            'h' => TimeSpan.FromHours(amount),
            _ => null,
        };
    }

    private static TimeOnly? ParseTimeOfDay(string? value) =>
        TimeOnly.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;

    // A name that does not parse drops the whole restriction (the tier then applies every day): an unreadable entry
    // overstates the cost instead of understating it.
    private static List<DayOfWeek>? ParseDaysOfWeek(List<string>? values)
    {
        if (values is null or []) return null;
        var days = new List<DayOfWeek>(values.Count);
        foreach (var value in values)
        {
            if (!Enum.TryParse<DayOfWeek>(value, ignoreCase: true, out var day) || !Enum.IsDefined(day)) return null;
            days.Add(day);
        }
        return days;
    }
}

internal sealed record ProviderData(
    string ProviderName,
    IReadOnlyDictionary<string, ModelInfo> Models,
    IReadOnlyList<AliasRule> AliasRules,
    DateOnly? LastUpdated,
    IReadOnlyDictionary<string, CapabilityTier> Lines);
