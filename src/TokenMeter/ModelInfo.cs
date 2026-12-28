namespace TokenMeter;

/// <summary>
/// Comprehensive metadata for an LLM model, including pricing, token limits,
/// supported modalities, API capabilities, and reasoning/thinking configuration.
/// All capability flags default to <c>false</c> (opt-in).
/// All price fields use USD per 1 million tokens unless noted otherwise.
/// </summary>
public record ModelInfo
{
    // ── Identification ────────────────────────────────────────────────────────

    /// <summary>Canonical model identifier used in API calls (e.g., "gpt-4o", "claude-opus-4-6").</summary>
    public required string ModelId { get; init; }

    /// <summary>Provider name (e.g., "OpenAI", "Anthropic", "Google").</summary>
    public string? Provider { get; init; }

    /// <summary>Human-readable display name (e.g., "Claude Opus 4.7").</summary>
    public string? DisplayName { get; init; }

    /// <summary>
    /// The vendor's own name for the line this model belongs to, lower case (<c>sonnet</c>, <c>sol</c>, <c>carbon</c>) -
    /// the thing that has versions. <c>null</c> when the catalog has not placed the model on a line.
    /// </summary>
    public string? Line { get; init; }

    /// <summary>
    /// The model's generation inside its <see cref="Line"/>, comparable with the other versions of the line
    /// (<c>5.5</c> is later than <c>5.0</c>, <c>4.10</c> later than <c>4.9</c>). <c>null</c> exactly when <see cref="Line"/> is.
    /// </summary>
    public Version? Version { get; init; }

    /// <summary>
    /// The rung of the capability scale this model's <see cref="Line"/> sits on at the provider, or <c>null</c> when the
    /// line is not placed (the vendor does not say, or the model has no line). Every version of a line shares one rung.
    /// </summary>
    public CapabilityTier? Tier { get; init; }

    /// <summary>Who can call the model. Defaults to <see cref="ModelAvailability.General"/>.</summary>
    public ModelAvailability Availability { get; init; }

    // ── Model Classification ──────────────────────────────────────────────────

    /// <summary>Primary output type of the model. Defaults to <see cref="ModelType.Chat"/>.</summary>
    public ModelType ModelType { get; init; }

    /// <summary>Whether this is an instruction-tuned model (as opposed to a base/pre-trained model).</summary>
    public bool IsInstructTuned { get; init; }

    // ── Token Limits ──────────────────────────────────────────────────────────

    /// <summary>Maximum total tokens the model can process as input (context window).</summary>
    public int? ContextWindow { get; init; }

    /// <summary>Maximum tokens the model can generate in a single response.</summary>
    public int? MaxOutputTokens { get; init; }

    // ── Pricing (USD / 1M tokens) ─────────────────────────────────────────────

    /// <summary>Cost per 1 million input tokens. <c>null</c> if unknown or free.</summary>
    public decimal? InputPricePerMillion { get; init; }

    /// <summary>Cost per 1 million output tokens. <c>null</c> if unknown or free.</summary>
    public decimal? OutputPricePerMillion { get; init; }

    /// <summary>
    /// Cost per 1 million cache-read tokens (prompt cache hit).
    /// Typically a significant discount vs <see cref="InputPricePerMillion"/>.
    /// <c>null</c> if caching is not supported or price is unknown.
    /// </summary>
    public decimal? CacheReadPricePerMillion { get; init; }

    /// <summary>
    /// Cost per 1 million cache-write tokens (first-time cache population).
    /// May be higher than <see cref="InputPricePerMillion"/>.
    /// <c>null</c> if caching is not supported or price is unknown.
    /// </summary>
    public decimal? CacheWritePricePerMillion { get; init; }

    /// <summary>
    /// Per-token prices for modalities the vendor prices apart from the representative rate — audio input and audio cache
    /// reads on Gemini Flash models, image output on Gemini image models. A modality not listed is priced at the
    /// representative rate. <c>null</c> or empty when the vendor prices every modality alike.
    /// </summary>
    public IReadOnlyList<ModalityPrice>? ModalityPrices { get; init; }

    /// <summary>
    /// Non-representative price bands (context-length or time-of-day) layered on top of the
    /// fields above. <c>null</c> or empty means the provider bills a single flat rate.
    /// See <see cref="CalculateCost(int, int, PricingTierContext)"/> to apply them.
    /// </summary>
    public IReadOnlyList<PricingTier>? PricingTiers { get; init; }

    /// <summary>
    /// How the price fields above were obtained. Defaults to <see cref="TokenMeter.PriceSource.Official"/>.
    /// </summary>
    public PriceSource PriceSource { get; init; }

    /// <summary>
    /// Cache-write prices per cache lifetime, for a vendor whose write price depends on it (Anthropic: 5 minutes and
    /// 1 hour). <c>null</c> when the vendor has one write price (<see cref="CacheWritePricePerMillion"/>). See
    /// <see cref="GetCacheWritePrice(TimeSpan)"/>.
    /// </summary>
    public IReadOnlyList<CacheWritePrice>? CacheWritePrices { get; init; }

    /// <summary>
    /// Price changes the vendor has announced with an effective date. The price fields above are the rates in effect
    /// when the catalog was last verified; every <c>Calculate…</c> method applies the changes that have taken effect by
    /// today (UTC) or by the date it is given, and <see cref="AsOf(DateOnly)"/> gives the price fields for a date - read
    /// them through it when you show a price.
    /// <c>null</c> when none is announced. Past prices are not kept — record the cost of a call when it is made, or ask
    /// <see cref="GetPriceDateStatus(DateOnly)"/> before pricing a past one.
    /// </summary>
    public IReadOnlyList<ScheduledPrice>? ScheduledPrices { get; init; }

    /// <summary>
    /// The first UTC date the prices above are known to apply after a change: the date the vendor gave, or the day the
    /// catalog first read the new prices when the vendor gave none (the change may then be a little older). <c>null</c> when
    /// the catalog has recorded no change. See <see cref="GetPriceDateStatus(DateOnly)"/>.
    /// </summary>
    public DateOnly? PricesSince { get; init; }

    /// <summary>
    /// The date <see cref="AsOf(DateOnly)"/> gave these prices for; the <c>Calculate…</c> methods then stay with it when they
    /// are given no date. <c>null</c> on a model that has not been through it: such a calculation uses today's rates (UTC).
    /// </summary>
    public DateOnly? PricedFor { get; init; }

    /// <summary>
    /// The date the catalog last read this provider's prices (<see cref="ModelCatalog.GetLastUpdated(string)"/>);
    /// <c>null</c> for a model you built yourself, unless you set it.
    /// </summary>
    public DateOnly? PricesVerifiedOn { get; init; }

    /// <summary>
    /// Cost per 1 million cached tokens per hour they are kept, for a vendor that bills storing an explicit prompt cache
    /// (Gemini context caching) — a charge on the cache's lifetime, apart from the requests that read it. <c>null</c> when
    /// the vendor does not bill storage or the price is unknown. See
    /// <see cref="CalculateCacheStorageCost(int, TimeSpan, DateOnly?)"/>.
    /// </summary>
    public decimal? CacheStoragePricePerMillionPerHour { get; init; }

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    /// <summary>
    /// The date the vendor deprecated the model (announced its retirement) on its own API; <c>null</c> when it has not.
    /// Partner clouds (Bedrock, Vertex AI, Azure) keep their own schedules.
    /// </summary>
    public DateOnly? DeprecationDate { get; init; }

    /// <summary>
    /// The date the vendor stops serving the model on its own API — requests fail from then on; <c>null</c> when no
    /// date is set.
    /// </summary>
    public DateOnly? RetirementDate { get; init; }

    /// <summary>The model the vendor recommends moving to, as the vendor names it; <c>null</c> when none is named.</summary>
    public string? ReplacementModelId { get; init; }

    /// <summary>
    /// The model's lifecycle state on <paramref name="asOf"/>: <see cref="ModelLifecycleStatus.Retired"/> from
    /// <see cref="RetirementDate"/>, <see cref="ModelLifecycleStatus.Deprecated"/> from <see cref="DeprecationDate"/>,
    /// otherwise <see cref="ModelLifecycleStatus.Active"/>. Computed from the dates rather than stored, so a catalog
    /// read months after it was published still answers correctly.
    /// </summary>
    public ModelLifecycleStatus GetLifecycleStatus(DateOnly asOf)
    {
        if (RetirementDate is { } retired && asOf >= retired) return ModelLifecycleStatus.Retired;
        if (DeprecationDate is { } deprecated && asOf >= deprecated) return ModelLifecycleStatus.Deprecated;
        return ModelLifecycleStatus.Active;
    }

    // ── Input Modalities ──────────────────────────────────────────────────────

    /// <summary>Model accepts image data in requests.</summary>
    public bool SupportsImageInput { get; init; }

    /// <summary>Model accepts audio data in requests.</summary>
    public bool SupportsAudioInput { get; init; }

    /// <summary>Model accepts video data in requests.</summary>
    public bool SupportsVideoInput { get; init; }

    /// <summary>Model accepts document files (PDF, DOCX, etc.) natively in requests.</summary>
    public bool SupportsDocumentInput { get; init; }

    // ── API Capabilities ──────────────────────────────────────────────────────

    /// <summary>Model supports tool/function calling.</summary>
    public bool SupportsToolCalling { get; init; }

    /// <summary>Model can invoke multiple tools in a single turn (parallel tool calls).</summary>
    public bool SupportsParallelToolCalling { get; init; }

    /// <summary>
    /// Model enforces strict JSON Schema output (constrained decoding).
    /// Guarantees syntactically valid JSON conforming to the provided schema.
    /// </summary>
    public bool SupportsStructuredOutput { get; init; }

    /// <summary>
    /// Model supports JSON mode — guides output toward JSON but does not guarantee schema compliance.
    /// Weaker than <see cref="SupportsStructuredOutput"/>.
    /// </summary>
    public bool SupportsJsonMode { get; init; }

    /// <summary>Model supports server-sent event (SSE) streaming responses.</summary>
    public bool SupportsStreaming { get; init; }

    /// <summary>
    /// How prompt caching is implemented. <see cref="PromptCachingMode.None"/> means no caching support.
    /// </summary>
    public PromptCachingMode PromptCachingMode { get; init; }

    /// <summary>Model respects custom stop sequences in requests.</summary>
    public bool SupportsStopSequences { get; init; }

    /// <summary>Model has native MCP (Model Context Protocol) tool integration.</summary>
    public bool SupportsMcpToolUse { get; init; }

    // ── Reasoning / Thinking ──────────────────────────────────────────────────

    /// <summary>
    /// Whether and how the model supports extended reasoning.
    /// <see cref="ReasoningMode.None"/> means no reasoning support.
    /// </summary>
    public ReasoningMode ReasoningMode { get; init; }

    /// <summary>
    /// How reasoning/thinking content is delivered in the API response.
    /// <see cref="ThinkingFormat.None"/> means thinking is not exposed.
    /// </summary>
    public ThinkingFormat ThinkingFormat { get; init; }

    /// <summary>
    /// The inline tag pattern used when <see cref="ThinkingFormat"/> is <see cref="ThinkingFormat.InlineTag"/>.
    /// Example: <c>"&lt;think&gt;...&lt;/think&gt;"</c> for DeepSeek R1.
    /// </summary>
    public string? ThinkingTagPattern { get; init; }

    /// <summary>
    /// The response field name used when <see cref="ThinkingFormat"/> is <see cref="ThinkingFormat.SeparateField"/>.
    /// Example: <c>"reasoning_content"</c> for OpenAI o-series.
    /// </summary>
    public string? ThinkingFieldName { get; init; }

    /// <summary>
    /// Model supports interleaved thinking — reasoning steps can occur between tool calls
    /// (e.g., Anthropic Adaptive Reasoning / extended thinking with tool use).
    /// </summary>
    public bool SupportsInterleavedThinking { get; init; }

    /// <summary>Maximum tokens that can be allocated for the thinking/reasoning phase.</summary>
    public int? MaxThinkingTokens { get; init; }

    // ── Tool Calling Wire Format ───────────────────────────────────────────────

    /// <summary>
    /// Wire format for tool invocation and result exchange.
    /// Determines how to construct tool-calling requests and parse responses.
    /// Defaults to <see cref="ToolCallingFormat.OpenAI"/> (most common).
    /// </summary>
    public ToolCallingFormat ToolCallingFormat { get; init; }

    // ── Price modifiers ───────────────────────────────────────────────────────

    /// <summary>
    /// The service tiers this model is offered at besides <see cref="TokenMeter.ServiceTier.Standard"/>, each as a multiplier
    /// on every token price. A tier not listed is not offered (or its price is not in the catalog) —
    /// <see cref="CalculateCost(TokenCounts, CostContext)"/> returns null for it rather than the standard price.
    /// </summary>
    public IReadOnlyList<ServiceTierMultiplier>? ServiceTierMultipliers { get; init; }

    /// <summary>
    /// Regional surcharges, each as a multiplier on every token price. A region not listed is priced at the standard rate.
    /// </summary>
    public IReadOnlyList<RegionalMultiplier>? RegionalMultipliers { get; init; }

    /// <summary>
    /// Fees for the vendor's server-side tools, each with the unit the vendor counts (<see cref="ToolCallPrice.Unit"/>).
    /// A tool not listed has no fee in the catalog —
    /// <see cref="CalculateCost(TokenCounts, CostContext)"/> returns null when the usage calls it.
    /// </summary>
    public IReadOnlyList<ToolCallPrice>? ToolCallPrices { get; init; }

    // ── Cost Calculation ──────────────────────────────────────────────────────

    /// <summary>
    /// Calculates total cost for a request with input and output tokens, at the rates in effect today (UTC) or, on a model
    /// from <see cref="AsOf(DateOnly)"/>, on its date.
    /// Returns <c>null</c> if pricing is unknown for this model.
    /// </summary>
    public decimal? CalculateCost(int inputTokens, int outputTokens)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(inputTokens);
        ArgumentOutOfRangeException.ThrowIfNegative(outputTokens);
        var model = InEffect();
        if (model.InputPricePerMillion is not { } inputPrice || model.OutputPricePerMillion is not { } outputPrice) return null;
        return (inputTokens / 1_000_000m) * inputPrice
             + (outputTokens / 1_000_000m) * outputPrice;
    }

    /// <summary>
    /// Calculates total cost including prompt cache tokens.
    /// Cache tokens without a specific price fall back to <see cref="InputPricePerMillion"/>.
    /// Returns <c>null</c> if base pricing is unknown.
    /// </summary>
    public decimal? CalculateCost(
        int inputTokens, int outputTokens,
        int cacheReadTokens, int cacheWriteTokens)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(inputTokens);
        ArgumentOutOfRangeException.ThrowIfNegative(outputTokens);
        ArgumentOutOfRangeException.ThrowIfNegative(cacheReadTokens);
        ArgumentOutOfRangeException.ThrowIfNegative(cacheWriteTokens);
        var model = InEffect();
        if (model.InputPricePerMillion is not { } inputPrice || model.OutputPricePerMillion is not { } outputPrice) return null;

        var inputCost = (inputTokens / 1_000_000m) * inputPrice;
        var outputCost = (outputTokens / 1_000_000m) * outputPrice;
        var cacheReadCost = (cacheReadTokens / 1_000_000m) * (model.CacheReadPricePerMillion ?? inputPrice);
        var cacheWriteCost = (cacheWriteTokens / 1_000_000m) * (model.CacheWritePricePerMillion ?? inputPrice);

        return inputCost + outputCost + cacheReadCost + cacheWriteCost;
    }

    /// <summary>
    /// Calculates total cost including prompt cache tokens written with a specific cache lifetime: the write is priced at
    /// <see cref="GetCacheWritePrice(TimeSpan)"/> for <paramref name="cacheWriteTtl"/>. Otherwise the same as
    /// <see cref="CalculateCost(int, int, int, int)"/>.
    /// </summary>
    public decimal? CalculateCost(
        int inputTokens, int outputTokens,
        int cacheReadTokens, int cacheWriteTokens, TimeSpan cacheWriteTtl)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cacheWriteTokens);
        var model = InEffect();
        var cost = model.CalculateCost(inputTokens, outputTokens, cacheReadTokens, 0);
        if (cost is null) return null;
        var writePrice = model.GetCacheWritePrice(cacheWriteTtl) ?? model.InputPricePerMillion!.Value;
        return cost + (cacheWriteTokens / 1_000_000m) * writePrice;
    }

    /// <summary>
    /// The cache-write price for entries that live <paramref name="ttl"/>: the matching <see cref="CacheWritePrices"/>
    /// entry, else <see cref="CacheWritePricePerMillion"/> (the vendor's default lifetime). <c>null</c> when the
    /// catalog has no cache-write price.
    /// </summary>
    public decimal? GetCacheWritePrice(TimeSpan ttl)
        => CacheWritePrices?.FirstOrDefault(p => p.Ttl == ttl)?.PricePerMillion ?? CacheWritePricePerMillion;

    /// <summary>
    /// This model with the rates in effect on <paramref name="date"/> (UTC): every <see cref="ScheduledPrices"/> entry
    /// whose <see cref="ScheduledPrice.EffectiveFrom"/> is on or before it is applied, oldest first, and
    /// <see cref="PricedFor"/> is the date, so a cost calculated from the result uses that day's rates whenever it is
    /// calculated. Returns this instance when no price change is announced. A per-lifetime cache-write price (<see cref="CacheWritePrices"/>) keeps its ratio to
    /// the default write price when a change moves that price.
    /// </summary>
    public ModelInfo AsOf(DateOnly date)
    {
        if (ScheduledPrices is null or []) return this;

        var result = this with { PricedFor = date };
        foreach (var change in ScheduledPrices.Where(p => p.EffectiveFrom <= date).OrderBy(p => p.EffectiveFrom))
        {
            var oldWrite = result.CacheWritePricePerMillion;
            var newWrite = change.CacheWritePricePerMillion ?? oldWrite;
            result = result with
            {
                InputPricePerMillion = change.InputPricePerMillion ?? result.InputPricePerMillion,
                OutputPricePerMillion = change.OutputPricePerMillion ?? result.OutputPricePerMillion,
                CacheReadPricePerMillion = change.CacheReadPricePerMillion ?? result.CacheReadPricePerMillion,
                CacheWritePricePerMillion = newWrite,
                CacheStoragePricePerMillionPerHour = change.CacheStoragePricePerMillionPerHour ?? result.CacheStoragePricePerMillionPerHour,
                CacheWritePrices = oldWrite is > 0 && newWrite is { } write && write != oldWrite
                    ? result.CacheWritePrices?.Select(p => p with { PricePerMillion = p.PricePerMillion * write / oldWrite.Value }).ToList()
                    : result.CacheWritePrices,
                PricesSince = change.EffectiveFrom,
            };
        }
        return result;
    }

    // The rates a calculation without a date uses: the date this model was priced for, else today.
    private ModelInfo InEffect() => PricedFor is null ? AsOf(DateOnly.FromDateTime(DateTime.UtcNow)) : this;

    /// <summary>
    /// Whether the prices a cost for <paramref name="date"/> (UTC) is calculated with are the ones that applied that day.
    /// The catalog keeps no past prices, so <see cref="CalculateCost(TokenCounts, CostContext)"/> prices an earlier call at
    /// the current rates without a sign of it; ask here first when you settle calls after the fact.
    /// <see cref="PriceDateStatus.BeforeCurrentPrices"/> when the prices changed after the date,
    /// <see cref="PriceDateStatus.Unknown"/> when the catalog cannot tell.
    /// </summary>
    /// <remarks>
    /// Announced changes (<see cref="ScheduledPrices"/>) are taken into account. A date after
    /// <see cref="PricesVerifiedOn"/> answers <see cref="PriceDateStatus.InEffect"/>, although the vendor may have changed
    /// its prices since: that is what <see cref="ModelCatalog.IsDataStale(int)"/> is about.
    /// </remarks>
    public PriceDateStatus GetPriceDateStatus(DateOnly date)
    {
        if (AsOf(date).PricesSince is { } since)
            return since <= date ? PriceDateStatus.InEffect : PriceDateStatus.BeforeCurrentPrices;
        return PricesVerifiedOn <= date ? PriceDateStatus.InEffect : PriceDateStatus.Unknown;
    }

    /// <summary>
    /// The cost of one request, every part priced the way the vendor prices it, in this order: the rates in effect on
    /// <see cref="CostContext.Date"/> (<see cref="AsOf(DateOnly)"/>; today, UTC, when it is null) → the <see cref="PricingTiers"/> entry its prompt length
    /// (<see cref="TokenCounts.PromptTokens"/> — cache reads and writes included) or call time falls in, applied to the
    /// whole request → the <see cref="CostContext.ServiceTier"/> multiplier → the <see cref="CostContext.Region"/>
    /// multiplier (both on every token price) → per-call fees for server-side tools. Cache reads are priced at the read
    /// price and each cache write at the price for its lifetime; a price the catalog lacks falls back tier → model rate →
    /// input price for cache tokens. Tokens a usage reports in a modality the model prices apart
    /// (<see cref="ModalityPrices"/>; <see cref="TokenCounts.InputTokensByModality"/> and its siblings) are priced at that
    /// modality's price instead of the input, cache-read or output price — a modality price is not tier-adjusted.
    /// Returns <c>null</c> when the model has no input or output price, is not offered at the requested service tier, or
    /// has no fee for a tool the usage calls — an unknown price, never the standard one.
    /// </summary>
    public decimal? CalculateCost(TokenCounts usage, CostContext context = default)
    {
        ArgumentNullException.ThrowIfNull(usage);
        ArgumentOutOfRangeException.ThrowIfNegative(usage.InputTokens);
        ArgumentOutOfRangeException.ThrowIfNegative(usage.CacheReadTokens);
        ArgumentOutOfRangeException.ThrowIfNegative(usage.OutputTokens);
        foreach (var write in usage.CacheWrites ?? [])
            ArgumentOutOfRangeException.ThrowIfNegative(write.Tokens);
        ValidateBreakdown(usage.InputTokensByModality, usage.InputTokens, nameof(TokenCounts.InputTokensByModality));
        ValidateBreakdown(usage.CacheReadTokensByModality, usage.CacheReadTokens, nameof(TokenCounts.CacheReadTokensByModality));
        ValidateBreakdown(usage.OutputTokensByModality, usage.OutputTokens, nameof(TokenCounts.OutputTokensByModality));

        var model = context.Date is { } date ? AsOf(date) : InEffect();
        if (model.InputPricePerMillion is null || model.OutputPricePerMillion is null) return null;

        var tier = model.FindApplicableTier(new PricingTierContext
        {
            ContextLengthTokens = usage.PromptTokens,
            CallTimeUtc = context.CallTimeUtc,
            CallDayUtc = context.Date?.DayOfWeek,
        });

        var inputPrice = tier?.InputPricePerMillion ?? model.InputPricePerMillion.Value;
        var outputPrice = tier?.OutputPricePerMillion ?? model.OutputPricePerMillion.Value;
        var readPrice = tier?.CacheReadPricePerMillion ?? model.CacheReadPricePerMillion ?? inputPrice;

        var cost = (usage.InputTokens / 1_000_000m) * inputPrice
                 + (usage.OutputTokens / 1_000_000m) * outputPrice
                 + (usage.CacheReadTokens / 1_000_000m) * readPrice;

        foreach (var write in usage.CacheWrites ?? [])
        {
            var writePrice = WritePrice(tier, write.Ttl) ?? model.WritePrice(write.Ttl) ?? inputPrice;
            cost += (write.Tokens / 1_000_000m) * writePrice;
        }

        cost += model.ModalityAdjustment(usage.InputTokensByModality, TokenUse.Input, inputPrice)
              + model.ModalityAdjustment(usage.CacheReadTokensByModality, TokenUse.CacheRead, readPrice)
              + model.ModalityAdjustment(usage.OutputTokensByModality, TokenUse.Output, outputPrice);

        if (context.ServiceTier != ServiceTier.Standard)
        {
            if (model.ServiceTierMultipliers?.FirstOrDefault(m => m.Tier == context.ServiceTier) is not { } serviceTier)
                return null;
            cost *= serviceTier.Multiplier;
        }

        if (context.Region is { } region
            && model.RegionalMultipliers?.FirstOrDefault(m => string.Equals(m.Region, region, StringComparison.OrdinalIgnoreCase)) is { } regional)
        {
            cost *= regional.Multiplier;
        }

        foreach (var (tool, calls) in usage.ToolCalls ?? new Dictionary<string, int>())
        {
            ArgumentOutOfRangeException.ThrowIfNegative(calls);
            if (calls == 0)
                continue;
            if (model.ToolCallPrices?.FirstOrDefault(p => string.Equals(p.Tool, tool, StringComparison.OrdinalIgnoreCase)) is not { } fee)
                return null;
            // A per-request fee is charged once however many calls the response reports.
            var billed = fee.Unit == ToolFeeUnit.Request ? 1 : calls;
            cost += (billed / 1_000m) * fee.PricePerThousand;
        }

        return cost;
    }

    /// <summary>
    /// The cost of keeping <paramref name="cachedTokens"/> in an explicit prompt cache for <paramref name="storedFor"/> — the
    /// storage time the vendor bills — at the rate in effect on <paramref name="date"/> (UTC; <c>null</c> for today's
    /// rate). Linear in the time, with no rounding. Service tiers and regional multipliers do not apply: the vendor bills
    /// storage at the standard rate. Requests that read the cache are priced by
    /// <see cref="CalculateCost(TokenCounts, CostContext)"/> as cache reads.
    /// Returns <c>null</c> when the model has no storage price — an unknown price, not a free one.
    /// </summary>
    public decimal? CalculateCacheStorageCost(int cachedTokens, TimeSpan storedFor, DateOnly? date = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cachedTokens);
        ArgumentOutOfRangeException.ThrowIfLessThan(storedFor, TimeSpan.Zero);

        var model = date is { } d ? AsOf(d) : InEffect();
        if (model.CacheStoragePricePerMillionPerHour is not { } price) return null;
        return (cachedTokens / 1_000_000m) * price * (storedFor.Ticks / (decimal)TimeSpan.TicksPerHour);
    }

    // What pricing the breakdown's tokens at their modality's price changes against the base price they were counted at.
    private decimal ModalityAdjustment(IReadOnlyDictionary<TokenModality, int>? breakdown, TokenUse use, decimal basePrice)
    {
        if (breakdown is null or { Count: 0 } || ModalityPrices is null or []) return 0m;

        var adjustment = 0m;
        foreach (var (modality, tokens) in breakdown)
        {
            if (ModalityPrices.FirstOrDefault(p => p.Modality == modality && p.Use == use) is { } price)
                adjustment += (tokens / 1_000_000m) * (price.PricePerMillion - basePrice);
        }
        return adjustment;
    }

    private static void ValidateBreakdown(IReadOnlyDictionary<TokenModality, int>? breakdown, int total, string name)
    {
        if (breakdown is null) return;
        var sum = 0L;
        foreach (var tokens in breakdown.Values)
        {
            if (tokens < 0)
                throw new ArgumentOutOfRangeException(name, tokens, "A modality's token count cannot be negative.");
            sum += tokens;
        }
        if (sum > total)
            throw new ArgumentException($"The modality breakdown adds up to {sum} tokens, more than the {total} it divides.", name);
    }

    // The tier's write price for a lifetime: its per-lifetime entry, else its default-lifetime price.
    private static decimal? WritePrice(PricingTier? tier, TimeSpan? ttl)
        => tier is null
            ? null
            : (ttl is { } t ? tier.CacheWritePrices?.FirstOrDefault(p => p.Ttl == t)?.PricePerMillion : null)
                ?? tier.CacheWritePricePerMillion;

    // The model's write price for a lifetime (null lifetime = the vendor's default).
    private decimal? WritePrice(TimeSpan? ttl)
        => ttl is { } t ? GetCacheWritePrice(t) : CacheWritePricePerMillion;

    /// <summary>
    /// Calculates cost for input/output token usage, applying a matching <see cref="PricingTiers"/>
    /// entry (if any) instead of the representative rate. Supplying a <paramref name="context"/>
    /// with both fields <c>null</c> — or a model with no <see cref="PricingTiers"/> — reproduces
    /// <see cref="CalculateCost(int, int)"/> exactly.
    /// </summary>
    public decimal? CalculateCost(int inputTokens, int outputTokens, PricingTierContext context)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(inputTokens);
        ArgumentOutOfRangeException.ThrowIfNegative(outputTokens);
        var model = InEffect();
        if (model.InputPricePerMillion is not { } baseInput || model.OutputPricePerMillion is not { } baseOutput) return null;

        var tier = FindApplicableTier(context);
        var inputPrice = tier?.InputPricePerMillion ?? baseInput;
        var outputPrice = tier?.OutputPricePerMillion ?? baseOutput;

        return (inputTokens / 1_000_000m) * inputPrice
             + (outputTokens / 1_000_000m) * outputPrice;
    }

    /// <summary>
    /// Selects the <see cref="PricingTiers"/> entry that applies to <paramref name="context"/>, if
    /// any. A <see cref="PricingTierAxis.ContextLength"/> match picks the highest qualifying
    /// threshold; a <see cref="PricingTierAxis.TimeOfDay"/> match picks the first window containing
    /// <see cref="PricingTierContext.CallTimeUtc"/>. Returns <c>null</c> when no tier applies —
    /// callers fall back to the representative rate.
    /// </summary>
    private PricingTier? FindApplicableTier(PricingTierContext context)
    {
        if (PricingTiers is null or []) return null;

        PricingTier? bestByContext = null;
        PricingTier? bestByTime = null;

        foreach (var tier in PricingTiers)
        {
            switch (tier.Axis)
            {
                case PricingTierAxis.ContextLength:
                    if (context.ContextLengthTokens is int len
                        && tier.MinContextLengthTokens is int min
                        && len >= min
                        && (bestByContext?.MinContextLengthTokens is not int bestMin || min > bestMin))
                    {
                        bestByContext = tier;
                    }
                    break;

                case PricingTierAxis.TimeOfDay:
                    if (context.CallTimeUtc is TimeOnly time
                        && tier.WindowStartUtc is TimeOnly start
                        && tier.WindowEndUtc is TimeOnly end
                        && time >= start && time < end
                        && (tier.DaysOfWeekUtc is null || context.CallDayUtc is not DayOfWeek day
                            || tier.DaysOfWeekUtc.Contains(day)))
                    {
                        bestByTime = tier;
                    }
                    break;
            }
        }

        // A model billed on two independent axes at once (not seen in the catalog today): the
        // higher rate is the conservative, never-understate choice.
        if (bestByContext is not null && bestByTime is not null)
        {
            return bestByContext.InputPricePerMillion >= bestByTime.InputPricePerMillion
                ? bestByContext : bestByTime;
        }
        return bestByContext ?? bestByTime;
    }
}
