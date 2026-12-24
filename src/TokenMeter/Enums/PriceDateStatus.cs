namespace TokenMeter;

/// <summary>
/// Whether the catalog's prices are the ones that applied on a given date — see
/// <see cref="ModelInfo.GetPriceDateStatus(DateOnly)"/>.
/// </summary>
public enum PriceDateStatus
{
    /// <summary>
    /// The catalog does not know since when its prices apply, and the date is before it last read them: the cost of a call
    /// on that date may be right or wrong.
    /// </summary>
    Unknown,

    /// <summary>The prices were in effect on the date, as far as the catalog has read them.</summary>
    InEffect,

    /// <summary>
    /// The prices changed after the date (<see cref="ModelInfo.PricesSince"/>) and the earlier ones are not kept: a cost
    /// calculated for that date uses the later prices.
    /// </summary>
    BeforeCurrentPrices
}
