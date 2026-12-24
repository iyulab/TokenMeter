using System.Text.Json.Serialization;

namespace TokenMeter.Internal;

internal sealed class ProviderDataJson
{
    [JsonPropertyName("provider")]
    public string Provider { get; set; } = "";

    /// <summary>
    /// ISO-8601 date (yyyy-MM-dd) on which this provider's data was last verified against
    /// the vendor's published rates. Lives beside the data it describes so that a refresh
    /// cannot update one without seeing the other.
    /// </summary>
    [JsonPropertyName("lastUpdated")]
    public string? LastUpdated { get; set; }

    /// <summary>
    /// The provider's lines placed on the capability scale: line name → rung alias. A line left out is not placed (the
    /// vendor does not say where it sits). Written by hand; a rung is the line's current position, so every version of
    /// the line shares it.
    /// </summary>
    [JsonPropertyName("lines")]
    public Dictionary<string, string>? Lines { get; set; }

    [JsonPropertyName("models")]
    public List<ModelInfoJson> Models { get; set; } = [];
}

internal sealed class ModelInfoJson
{
    // Identification
    [JsonPropertyName("modelId")]
    public string ModelId { get; set; } = "";

    [JsonPropertyName("displayName")]
    public string? DisplayName { get; set; }

    // The vendor's line and the model's generation in it ("5.5"), written by hand next to the id they describe.
    [JsonPropertyName("line")]
    public string? Line { get; set; }

    [JsonPropertyName("version")]
    public string? Version { get; set; }

    // "general" (the default), "preview" or "restricted".
    [JsonPropertyName("availability")]
    public string? Availability { get; set; }

    // Classification
    [JsonPropertyName("modelType")]
    public string ModelType { get; set; } = "Chat";

    [JsonPropertyName("isInstructTuned")]
    public bool IsInstructTuned { get; set; }

    // Token limits
    [JsonPropertyName("contextWindow")]
    public int? ContextWindow { get; set; }

    [JsonPropertyName("maxOutputTokens")]
    public int? MaxOutputTokens { get; set; }

    // Pricing
    [JsonPropertyName("inputPricePerMillion")]
    public decimal? InputPricePerMillion { get; set; }

    [JsonPropertyName("outputPricePerMillion")]
    public decimal? OutputPricePerMillion { get; set; }

    [JsonPropertyName("cacheReadPricePerMillion")]
    public decimal? CacheReadPricePerMillion { get; set; }

    [JsonPropertyName("cacheWritePricePerMillion")]
    public decimal? CacheWritePricePerMillion { get; set; }

    [JsonPropertyName("cacheStoragePricePerMillionPerHour")]
    public decimal? CacheStoragePricePerMillionPerHour { get; set; }

    /// <summary>Use (<c>input</c> / <c>cacheRead</c> / <c>output</c>) → modality (<c>audio</c>, <c>image</c>, …) → price per 1M tokens.</summary>
    [JsonPropertyName("modalityPrices")]
    public Dictionary<string, Dictionary<string, decimal>>? ModalityPrices { get; set; }

    [JsonPropertyName("pricingTiers")]
    public List<PricingTierJson>? PricingTiers { get; set; }

    [JsonPropertyName("cacheWritePrices")]
    public List<CacheWritePriceJson>? CacheWritePrices { get; set; }

    /// <summary>Service tier → multiplier on every token price, e.g. <c>{ "Batch": 0.5, "Fast": 2.0 }</c>.</summary>
    [JsonPropertyName("serviceTierMultipliers")]
    public Dictionary<string, decimal>? ServiceTierMultipliers { get; set; }

    /// <summary>Region → multiplier on every token price, e.g. <c>{ "us": 1.1 }</c>.</summary>
    [JsonPropertyName("regionalMultipliers")]
    public Dictionary<string, decimal>? RegionalMultipliers { get; set; }

    /// <summary>
    /// Server-side tool → its fee per 1,000: a number is per call (<c>{ "web_search": 10.0 }</c>); an object names the unit
    /// (<c>{ "google_search": { "price": 35.0, "unit": "request" } }</c>).
    /// </summary>
    [JsonPropertyName("toolCallPricesPerThousand")]
    public Dictionary<string, ToolFeeJson>? ToolCallPricesPerThousand { get; set; }

    [JsonPropertyName("scheduledPrices")]
    public List<ScheduledPriceJson>? ScheduledPrices { get; set; }

    /// <summary>ISO-8601 date (yyyy-MM-dd), UTC — the first day the row's prices are known to apply after a change.</summary>
    [JsonPropertyName("pricesSince")]
    public string? PricesSince { get; set; }

    // Lifecycle — ISO-8601 dates (yyyy-MM-dd) as the vendor publishes them for its own API.
    [JsonPropertyName("deprecationDate")]
    public string? DeprecationDate { get; set; }

    [JsonPropertyName("retirementDate")]
    public string? RetirementDate { get; set; }

    [JsonPropertyName("replacementModelId")]
    public string? ReplacementModelId { get; set; }

    [JsonPropertyName("priceSource")]
    public string PriceSource { get; set; } = "Official";

    // Input modalities
    [JsonPropertyName("supportsImageInput")]
    public bool SupportsImageInput { get; set; }

    [JsonPropertyName("supportsAudioInput")]
    public bool SupportsAudioInput { get; set; }

    [JsonPropertyName("supportsVideoInput")]
    public bool SupportsVideoInput { get; set; }

    [JsonPropertyName("supportsDocumentInput")]
    public bool SupportsDocumentInput { get; set; }

    // API capabilities
    [JsonPropertyName("supportsToolCalling")]
    public bool SupportsToolCalling { get; set; }

    [JsonPropertyName("supportsParallelToolCalling")]
    public bool SupportsParallelToolCalling { get; set; }

    [JsonPropertyName("supportsStructuredOutput")]
    public bool SupportsStructuredOutput { get; set; }

    [JsonPropertyName("supportsJsonMode")]
    public bool SupportsJsonMode { get; set; }

    [JsonPropertyName("supportsStreaming")]
    public bool SupportsStreaming { get; set; }

    [JsonPropertyName("promptCachingMode")]
    public string PromptCachingMode { get; set; } = "None";

    [JsonPropertyName("supportsStopSequences")]
    public bool SupportsStopSequences { get; set; }

    [JsonPropertyName("supportsMcpToolUse")]
    public bool SupportsMcpToolUse { get; set; }

    // Reasoning / Thinking
    [JsonPropertyName("reasoningMode")]
    public string ReasoningMode { get; set; } = "None";

    [JsonPropertyName("thinkingFormat")]
    public string ThinkingFormat { get; set; } = "None";

    [JsonPropertyName("thinkingTagPattern")]
    public string? ThinkingTagPattern { get; set; }

    [JsonPropertyName("thinkingFieldName")]
    public string? ThinkingFieldName { get; set; }

    [JsonPropertyName("supportsInterleavedThinking")]
    public bool SupportsInterleavedThinking { get; set; }

    [JsonPropertyName("maxThinkingTokens")]
    public int? MaxThinkingTokens { get; set; }

    // Tool calling format
    [JsonPropertyName("toolCallingFormat")]
    public string ToolCallingFormat { get; set; } = "OpenAI";

    // Aliases
    [JsonPropertyName("aliases")]
    public List<AliasJson>? Aliases { get; set; }
}

internal sealed class AliasJson
{
    [JsonPropertyName("pattern")]
    public string Pattern { get; set; } = "";

    [JsonPropertyName("type")]
    public string Type { get; set; } = "exact";
}

internal sealed class CacheWritePriceJson
{
    /// <summary>Cache lifetime as a number and a unit: "5m", "1h", "30s".</summary>
    [JsonPropertyName("ttl")]
    public string Ttl { get; set; } = "";

    [JsonPropertyName("pricePerMillion")]
    public decimal PricePerMillion { get; set; }
}

internal sealed class ScheduledPriceJson
{
    /// <summary>ISO-8601 date (yyyy-MM-dd), UTC — the first day the rates apply.</summary>
    [JsonPropertyName("effectiveFrom")]
    public string EffectiveFrom { get; set; } = "";

    [JsonPropertyName("inputPricePerMillion")]
    public decimal? InputPricePerMillion { get; set; }

    [JsonPropertyName("outputPricePerMillion")]
    public decimal? OutputPricePerMillion { get; set; }

    [JsonPropertyName("cacheReadPricePerMillion")]
    public decimal? CacheReadPricePerMillion { get; set; }

    [JsonPropertyName("cacheWritePricePerMillion")]
    public decimal? CacheWritePricePerMillion { get; set; }

    [JsonPropertyName("cacheStoragePricePerMillionPerHour")]
    public decimal? CacheStoragePricePerMillionPerHour { get; set; }
}

internal sealed class PricingTierJson
{
    /// <summary>"ContextLength" or "TimeOfDay" (see <see cref="TokenMeter.PricingTierAxis"/>).</summary>
    [JsonPropertyName("axis")]
    public string Axis { get; set; } = "";

    [JsonPropertyName("minContextLengthTokens")]
    public int? MinContextLengthTokens { get; set; }

    /// <summary>"HH:mm" in UTC, e.g. "06:00".</summary>
    [JsonPropertyName("windowStartUtc")]
    public string? WindowStartUtc { get; set; }

    /// <summary>"HH:mm" in UTC, exclusive.</summary>
    [JsonPropertyName("windowEndUtc")]
    public string? WindowEndUtc { get; set; }

    /// <summary>English day names in UTC, e.g. ["Monday", …, "Friday"]; absent = every day.</summary>
    [JsonPropertyName("daysOfWeekUtc")]
    public List<string>? DaysOfWeekUtc { get; set; }

    [JsonPropertyName("inputPricePerMillion")]
    public decimal InputPricePerMillion { get; set; }

    [JsonPropertyName("outputPricePerMillion")]
    public decimal? OutputPricePerMillion { get; set; }

    [JsonPropertyName("cacheReadPricePerMillion")]
    public decimal? CacheReadPricePerMillion { get; set; }

    [JsonPropertyName("cacheWritePricePerMillion")]
    public decimal? CacheWritePricePerMillion { get; set; }

    [JsonPropertyName("cacheWritePrices")]
    public List<CacheWritePriceJson>? CacheWritePrices { get; set; }
}
