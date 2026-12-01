namespace TokenMeter.Tests;

/// <summary>
/// GPT-4.1, GPT-4.1 mini, GPT-4o, GPT-4o mini, o3 and GPT-5.3 Codex are listed in the vendor's Fast table (and the first five in
/// its Batch table, o3 in Flex), but their rows carried no service-tier multiplier, so a cost asked for those tiers returned null.
/// The expected figures are the vendor's per-tier rates read on 2026-12-01 (developers.openai.com/api/docs/pricing).
/// </summary>
public class OlderOpenAiServiceTierTests
{
    private static readonly TokenCounts Usage = new() { InputTokens = 1_000_000, OutputTokens = 1_000_000 };

    [Theory]
    // id, Fast input, Fast output (per 1M tokens, from the Fast table)
    [InlineData("gpt-4.1", 3.50, 14.00)]
    [InlineData("gpt-4.1-mini", 0.70, 2.80)]
    [InlineData("gpt-4o", 4.25, 17.00)]
    [InlineData("gpt-4o-mini", 0.25, 1.00)]
    [InlineData("o3", 3.50, 14.00)]
    [InlineData("gpt-5.3-codex", 3.50, 28.00)]
    public void FastTier_IsPricedAtTheVendorsFastRate(string id, double input, double output)
    {
        var model = ModelCatalog.FindModel(id, AliasMatchType.Exact)!;

        var cost = model.CalculateCost(Usage, new CostContext { ServiceTier = ServiceTier.Fast });

        Assert.NotNull(cost);
        // gpt-4o-mini's Fast rate is exactly 5/3 of Standard; the stored multiplier is rounded to 7 places.
        Assert.InRange(cost!.Value, (decimal)(input + output) - 0.0001m, (decimal)(input + output) + 0.0001m);
    }

    [Theory]
    // id, Batch input, Batch output
    [InlineData("gpt-4.1", 1.00, 4.00)]
    [InlineData("gpt-4.1-mini", 0.20, 0.80)]
    [InlineData("gpt-4o", 1.25, 5.00)]
    [InlineData("gpt-4o-mini", 0.075, 0.30)]
    [InlineData("o3", 1.00, 4.00)]
    public void BatchTier_IsPricedAtTheVendorsBatchRate(string id, double input, double output)
    {
        var model = ModelCatalog.FindModel(id, AliasMatchType.Exact)!;

        var cost = model.CalculateCost(Usage, new CostContext { ServiceTier = ServiceTier.Batch });

        Assert.Equal((decimal)(input + output), cost);
    }

    [Fact]
    public void TiersTheVendorDoesNotList_StayUnpriced()
    {
        // Flex is listed for o3 only; GPT-5.3 Codex has neither Batch nor Flex.
        Assert.NotNull(ModelCatalog.FindModel("o3", AliasMatchType.Exact)!
            .CalculateCost(Usage, new CostContext { ServiceTier = ServiceTier.Flex }));
        Assert.Null(ModelCatalog.FindModel("gpt-4o", AliasMatchType.Exact)!
            .CalculateCost(Usage, new CostContext { ServiceTier = ServiceTier.Flex }));
        Assert.Null(ModelCatalog.FindModel("gpt-5.3-codex", AliasMatchType.Exact)!
            .CalculateCost(Usage, new CostContext { ServiceTier = ServiceTier.Batch }));
    }
}
