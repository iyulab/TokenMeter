using System.Text.Json;

namespace TokenMeter.Tests;

/// <summary>
/// Model lifecycle dates, per-lifetime cache-write prices and announced price changes — what a consumer needs to move
/// an alias before a model retires and to price a call at the rate in effect when it is made.
/// </summary>
public class LifecycleAndScheduleTests
{
    #region Lifecycle

    [Fact]
    public void GetLifecycleStatus_FollowsTheDates()
    {
        var model = new ModelInfo
        {
            ModelId = "m",
            DeprecationDate = new DateOnly(2026, 9, 30),
            RetirementDate = new DateOnly(2026, 11, 30),
        };

        Assert.Equal(ModelLifecycleStatus.Active, model.GetLifecycleStatus(new DateOnly(2026, 9, 29)));
        Assert.Equal(ModelLifecycleStatus.Deprecated, model.GetLifecycleStatus(new DateOnly(2026, 9, 30)));
        Assert.Equal(ModelLifecycleStatus.Deprecated, model.GetLifecycleStatus(new DateOnly(2026, 11, 29)));
        Assert.Equal(ModelLifecycleStatus.Retired, model.GetLifecycleStatus(new DateOnly(2026, 11, 30)));
    }

    [Fact]
    public void GetLifecycleStatus_NoDates_IsActive()
        => Assert.Equal(ModelLifecycleStatus.Active, new ModelInfo { ModelId = "m" }.GetLifecycleStatus(new DateOnly(2030, 1, 1)));

    [Fact]
    public void Catalog_CarriesTheVendorsDeprecation_AndTheReplacementResolves()
    {
        var sonnet45 = ModelCatalog.FindModel("claude-sonnet-4-5-20250929");
        Assert.NotNull(sonnet45);
        Assert.Equal(new DateOnly(2026, 9, 30), sonnet45.DeprecationDate);
        Assert.Equal(new DateOnly(2026, 11, 30), sonnet45.RetirementDate);
        Assert.Equal(ModelLifecycleStatus.Deprecated, sonnet45.GetLifecycleStatus(new DateOnly(2026, 10, 9)));
        Assert.Equal("claude-sonnet-5-6", ModelCatalog.FindModel(sonnet45.ReplacementModelId)?.ModelId);

        var gpt4 = ModelCatalog.FindModel("gpt-4");
        Assert.NotNull(gpt4);
        Assert.Equal(ModelLifecycleStatus.Retired, gpt4.GetLifecycleStatus(new DateOnly(2026, 10, 23)));
    }

    [Fact]
    public void EveryLifecycleEntry_IsConsistent_AndItsReplacementIsInTheCatalog()
    {
        var problems = new List<string>();
        foreach (var model in AllModels())
        {
            if (model.RetirementDate is { } retired && model.DeprecationDate is { } deprecated && retired < deprecated)
                problems.Add($"{model.ModelId}: retires {retired} before it is deprecated {deprecated}");
            // A retirement date without a deprecation date is a planned end of life: Google publishes a shutdown date for a
            // generally available model from its release (gemini-3.1-flash-lite: May 7, 2027) and gives no announcement
            // date for older shutdowns (gemini-1.5-*).
            if (model.ReplacementModelId is { } replacement && ModelCatalog.FindModel(replacement, AliasMatchType.Prefix) is null)
                problems.Add($"{model.ModelId}: replacement '{replacement}' is not in the catalog");
        }

        Assert.Empty(problems);
    }

    [Fact]
    public void Catalog_CarriesGooglesShutdowns_AndAutoRoutedReplacements()
    {
        // ai.google.dev deprecations page and changelog, 2026-10-10.
        var flash35 = ModelCatalog.FindModel("gemini-3.5-flash", AliasMatchType.Exact);
        Assert.NotNull(flash35);
        Assert.Equal(new DateOnly(2026, 10, 8), flash35.DeprecationDate);
        Assert.Null(flash35.RetirementDate);
        Assert.Equal("gemini-3.6-flash", flash35.ReplacementModelId);
        Assert.Equal(ModelLifecycleStatus.Deprecated, flash35.GetLifecycleStatus(new DateOnly(2026, 10, 10)));

        var flash20 = ModelCatalog.FindModel("gemini-2.0-flash", AliasMatchType.Exact);
        Assert.NotNull(flash20);
        Assert.Equal(ModelLifecycleStatus.Deprecated, flash20.GetLifecycleStatus(new DateOnly(2026, 5, 31)));
        Assert.Equal(ModelLifecycleStatus.Retired, flash20.GetLifecycleStatus(new DateOnly(2026, 6, 1)));

        var flashLite31 = ModelCatalog.FindModel("gemini-3.1-flash-lite", AliasMatchType.Exact);
        Assert.NotNull(flashLite31);
        Assert.Equal(ModelLifecycleStatus.Active, flashLite31.GetLifecycleStatus(new DateOnly(2027, 5, 6)));
        Assert.Equal(ModelLifecycleStatus.Retired, flashLite31.GetLifecycleStatus(new DateOnly(2027, 5, 7)));
        Assert.Equal("gemini-3.5-flash-lite", flashLite31.ReplacementModelId);

        Assert.Equal(ModelLifecycleStatus.Retired,
            ModelCatalog.FindModel("gemini-1.5-pro", AliasMatchType.Exact)!.GetLifecycleStatus(new DateOnly(2025, 9, 29)));
        Assert.Equal("gemini-3.8-flash", ModelCatalog.FindModel("gemini-3.7-flash", AliasMatchType.Exact)!.ReplacementModelId);
    }

    #endregion

    #region Cache storage

    [Fact]
    public void CalculateCacheStorageCost_IsTokensTimesHoursTimesTheRate()
    {
        var pro = ModelCatalog.FindModel("gemini-3.1-pro-preview", AliasMatchType.Exact);
        Assert.NotNull(pro);
        Assert.Equal(4.50m, pro.CacheStoragePricePerMillionPerHour);

        // 1M tokens for an hour, 200K tokens for 90 minutes (linear in the time, no rounding).
        Assert.Equal(4.50m, pro.CalculateCacheStorageCost(1_000_000, TimeSpan.FromHours(1)));
        Assert.Equal(1.35m, pro.CalculateCacheStorageCost(200_000, TimeSpan.FromMinutes(90)));
        Assert.Equal(0m, pro.CalculateCacheStorageCost(1_000_000, TimeSpan.Zero));
    }

    [Fact]
    public void CalculateCacheStorageCost_FollowsTheAnnouncedRate_OnItsDate()
    {
        var flash = ModelCatalog.FindModel("gemini-3.8-flash", AliasMatchType.Exact);
        Assert.NotNull(flash);

        Assert.Equal(0.50m, flash.CalculateCacheStorageCost(1_000_000, TimeSpan.FromHours(1), new DateOnly(2026, 12, 31)));
        Assert.Equal(1.00m, flash.CalculateCacheStorageCost(1_000_000, TimeSpan.FromHours(1), new DateOnly(2027, 1, 1)));
        Assert.Equal(1.00m, flash.AsOf(new DateOnly(2027, 1, 1)).CacheStoragePricePerMillionPerHour);
    }

    [Theory]
    [InlineData("gemini-4-argon", 4.00, 5.00)]
    [InlineData("gemini-4-carbon", 4.00, 5.00)]
    [InlineData("gemini-4-hydrogen", 1.50, 1.875)]
    [InlineData("gemini-helium", 1.50, 1.875)]
    [InlineData("gemini-4-neon", 3.00, 3.75)]
    public void Gemini4_ChargesCacheWritesApart_FromTheAnnouncedDate(string modelId, double input, double write)
    {
        // ai.google.dev caching guide, 2026-12-15: from 2027-01-12 a cache write costs 1.25x "your service tier's base input
        // rate"; until then it costs the input rate.
        var model = ModelCatalog.FindModel(modelId, AliasMatchType.Exact);
        Assert.NotNull(model);
        var writes = new TokenCounts { CacheWrites = [new CacheWriteTokenCount(null, 1_000_000)] };
        decimal? On(int month, int day, int year, ServiceTier tier = ServiceTier.Standard) =>
            model.CalculateCost(writes, new CostContext { Date = new DateOnly(year, month, day), ServiceTier = tier });

        Assert.Equal((decimal)input, On(1, 11, 2027));
        Assert.Equal((decimal)write, On(1, 12, 2027));
        Assert.Equal((decimal)write / 2, On(1, 12, 2027, ServiceTier.Flex));
        Assert.Equal((decimal)write * 1.8m, On(1, 12, 2027, ServiceTier.Fast));
        Assert.Equal((decimal)input, model.AsOf(new DateOnly(2027, 1, 12)).InputPricePerMillion);
    }

    [Fact]
    public void Gemini4Argon_CarriesTheRatesSinceDecember_AndHalvesThemInBatch()
    {
        // ai.google.dev pricing page (Standard), 2026-10-14: $2 / $10 / cached $0.10 through 2026-11-30, then twice that;
        // Batch is half of either. Implicit caching only, so there is no storage rate.
        var argon = ModelCatalog.FindModel("gemini-4-argon", AliasMatchType.Exact);
        Assert.NotNull(argon);
        Assert.Null(argon.CacheStoragePricePerMillionPerHour);

        var usage = new TokenCounts { InputTokens = 1_000_000, CacheReadTokens = 1_000_000, OutputTokens = 1_000_000 };
        Assert.Equal(PriceDateStatus.BeforeCurrentPrices, argon.GetPriceDateStatus(new DateOnly(2026, 11, 30)));
        Assert.Equal(PriceDateStatus.InEffect, argon.GetPriceDateStatus(new DateOnly(2026, 12, 1)));
        Assert.Equal(4m + 0.20m + 20m, argon.CalculateCost(usage, new CostContext { Date = new DateOnly(2026, 12, 1) }));
        Assert.Equal((4m + 0.20m + 20m) * 0.5m,
            argon.CalculateCost(usage, new CostContext { Date = new DateOnly(2026, 12, 1), ServiceTier = ServiceTier.Batch }));
    }

    [Theory]
    [InlineData("gemini-4-carbon")]
    [InlineData("gemini-4-argon")]
    public void Gemini4_BothModelsCarryTheSameRateCard_AndEveryServiceTier(string modelId)
    {
        // aistudio.google.com/docs/pricing (Standard / Batch / Flex / Priority), 2026-11-11: Carbon and Argon list identical rates:
        // $2 / $10 / cached $0.10 through 2026-11-30, twice that from 2026-12-01; Batch and Flex are half, Priority is 1.8x
        // ($3.60 / $18.00 now, $7.20 / $36.00 after); 1M context, 65K output.
        var model = ModelCatalog.FindModel(modelId, AliasMatchType.Exact);
        Assert.NotNull(model);
        Assert.Equal(1_048_576, model.ContextWindow);

        var usage = new TokenCounts { InputTokens = 1_000_000, OutputTokens = 1_000_000 };
        Assert.Equal(24m, model.CalculateCost(1_000_000, 1_000_000));
        Assert.Equal(24m, model.CalculateCost(usage));
        Assert.Equal(12m, model.CalculateCost(usage, new CostContext { ServiceTier = ServiceTier.Batch }));
        Assert.Equal(12m, model.CalculateCost(usage, new CostContext { ServiceTier = ServiceTier.Flex }));
        Assert.Equal(7.20m + 36.00m, model.CalculateCost(usage, new CostContext { ServiceTier = ServiceTier.Fast }));
        Assert.Equal(new DateOnly(2026, 12, 1), model.PricesSince);
        Assert.Equal(14m, model.ToolCallPrices!.Single(f => f.Tool == "google_search").PricePerThousand);
    }

    [Fact]
    public void Gemini4Hydrogen_CarriesItsOwnRateCard_AndEveryServiceTier()
    {
        // aistudio.google.com/docs/pricing (Standard / Batch / Flex / Priority), read 2026-11-13: $1.50 input / $7.50 output
        // (thinking included) / cached $0.075 (implicit caching only); Batch and Flex are half; Priority $2.70 / $13.50 (1.8x);
        // Search and Maps grounding $14 per 1,000; 1M context; no scheduled change is listed for it (Carbon's rises on 2026-12-01).
        var model = ModelCatalog.FindModel("gemini-4-hydrogen", AliasMatchType.Exact);
        Assert.NotNull(model);
        Assert.Equal(1_048_576, model.ContextWindow);

        var usage = new TokenCounts { InputTokens = 1_000_000, OutputTokens = 1_000_000 };
        Assert.Equal(9m, model.CalculateCost(usage, new CostContext { Date = new DateOnly(2026, 11, 30) }));
        Assert.Equal(9m, model.CalculateCost(usage, new CostContext { Date = new DateOnly(2026, 12, 1) }));
        Assert.Equal(4.5m, model.CalculateCost(usage, new CostContext { ServiceTier = ServiceTier.Batch }));
        Assert.Equal(4.5m, model.CalculateCost(usage, new CostContext { ServiceTier = ServiceTier.Flex }));
        Assert.Equal(2.70m + 13.50m, model.CalculateCost(usage, new CostContext { ServiceTier = ServiceTier.Fast }));
        Assert.Equal(14m, model.ToolCallPrices!.Single(f => f.Tool == "google_search").PricePerThousand);
        Assert.Equal("gemini-4-hydrogen", ModelCatalog.FindModelMatch("models/gemini-4-hydrogen-001")!.Model.ModelId);
    }

    [Fact]
    public void GeminiHelium_CarriesItsOwnRateCard_UnderBothServedIds()
    {
        // Vendor pricing page (Standard / Batch / Flex / Priority), read 2026-12-22: $1.50 input / $7.50 output (thinking included) /
        // cached $0.075; Batch and Flex $0.75 / $3.75; Priority $2.70 / $13.50 (1.8x). The API serves it as gemini-helium
        // and as gemini-4-helium, and answers both with modelVersion gemini-helium.
        var model = ModelCatalog.FindModel("gemini-helium", AliasMatchType.Exact);
        Assert.NotNull(model);
        Assert.Same(model, ModelCatalog.FindModel("gemini-4-helium", AliasMatchType.Exact));
        Assert.Equal(1_048_576, model.ContextWindow);

        var usage = new TokenCounts { InputTokens = 1_000_000, OutputTokens = 1_000_000, CacheReadTokens = 1_000_000 };
        Assert.Equal(9.075m, model.CalculateCost(usage));
        Assert.Equal(9.075m / 2, model.CalculateCost(usage, new CostContext { ServiceTier = ServiceTier.Batch }));
        Assert.Equal(9.075m / 2, model.CalculateCost(usage, new CostContext { ServiceTier = ServiceTier.Flex }));
        Assert.Equal(2.70m + 13.50m + 0.135m, model.CalculateCost(usage, new CostContext { ServiceTier = ServiceTier.Fast }));
        Assert.Equal("gemini-helium", ModelCatalog.FindModelMatch("models/gemini-4-helium-001")!.Model.ModelId);
    }

    [Theory]
    [InlineData("gemini-2.5-pro", "gemini-3.8-flash")]
    [InlineData("gemini-2.5-flash", "gemini-3.5-flash-lite")]
    public void AModelTheVendorRoutesToAnother_CostsWhatTheOtherCosts(string modelId, string billedAs)
    {
        // Vendor deprecations page: from 2026-12-01 these ids are answered by the replacement, at its rates, grounding included.
        var routed = ModelCatalog.FindModel(modelId, AliasMatchType.Exact)!;
        var target = ModelCatalog.FindModel(billedAs, AliasMatchType.Exact)!;
        var usage = new TokenCounts
        {
            InputTokens = 300_000,
            InputTokensByModality = new Dictionary<TokenModality, int> { [TokenModality.Audio] = 100_000 },
            OutputTokens = 50_000,
            CacheReadTokens = 100_000,
            ToolCalls = new Dictionary<string, int> { ["google_search"] = 3, ["google_maps"] = 2 },
        };

        foreach (var date in new[] { new DateOnly(2026, 12, 22), new DateOnly(2027, 1, 1) })
            Assert.Equal(target.CalculateCost(usage, new CostContext { Date = date }), routed.CalculateCost(usage, new CostContext { Date = date }));
        Assert.Equal(billedAs, routed.ReplacementModelId);
        Assert.Equal(ModelLifecycleStatus.Deprecated, routed.GetLifecycleStatus(new DateOnly(2026, 12, 1)));
    }

    [Fact]
    public void Gemini4Neon_CarriesItsOwnRateCard_AndEveryServiceTier()
    {
        // aistudio.google.com/docs/pricing (Standard / Batch / Flex / Priority), read 2026-11-19: $3.00 input / $15.00 output
        // (thinking included) / cached $0.15 (implicit caching only; no storage price); Batch and Flex $1.50 / $7.50; Priority
        // $5.40 / $27.00 (1.8x); Search and Maps grounding $14 per 1,000; 1M context; no dated price change is listed for it.
        var model = ModelCatalog.FindModel("gemini-4-neon", AliasMatchType.Exact);
        Assert.NotNull(model);
        Assert.Equal(1_048_576, model.ContextWindow);

        var usage = new TokenCounts { InputTokens = 1_000_000, OutputTokens = 1_000_000 };
        Assert.Equal(18m, model.CalculateCost(usage, new CostContext { Date = new DateOnly(2026, 11, 30) }));
        Assert.Equal(18m, model.CalculateCost(usage, new CostContext { Date = new DateOnly(2026, 12, 1) }));
        Assert.Equal(9m, model.CalculateCost(usage, new CostContext { ServiceTier = ServiceTier.Batch }));
        Assert.Equal(9m, model.CalculateCost(usage, new CostContext { ServiceTier = ServiceTier.Flex }));
        Assert.Equal(5.40m + 27.00m, model.CalculateCost(usage, new CostContext { ServiceTier = ServiceTier.Fast }));
        Assert.Equal(14m, model.ToolCallPrices!.Single(f => f.Tool == "google_search").PricePerThousand);
        Assert.Equal("gemini-4-neon", ModelCatalog.FindModelMatch("models/gemini-4-neon-001")!.Model.ModelId);
    }

    [Fact]
    public void Gemini4Carbon_ResolvesToItsOwnRow_NotToArgons()
    {
        Assert.Equal("gemini-4-carbon", ModelCatalog.FindModelMatch("gemini-4-carbon")!.Model.ModelId);
        Assert.Equal("gemini-4-carbon", ModelCatalog.FindModelMatch("models/gemini-4-carbon-001")!.Model.ModelId);
        Assert.Equal("gemini-4-argon", ModelCatalog.FindModelMatch("gemini-4-argon")!.Model.ModelId);
    }

    [Fact]
    public void CalculateCacheStorageCost_NoStoragePrice_IsUnknown()
    {
        var claude = ModelCatalog.FindModel("claude-opus-4-8");
        Assert.NotNull(claude);
        Assert.Null(claude.CalculateCacheStorageCost(1_000_000, TimeSpan.FromHours(1)));
    }

    [Fact]
    public void CalculateCacheStorageCost_RejectsNegativeInput()
    {
        var model = new ModelInfo { ModelId = "m", CacheStoragePricePerMillionPerHour = 1m };
        Assert.Throws<ArgumentOutOfRangeException>(() => model.CalculateCacheStorageCost(-1, TimeSpan.FromHours(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => model.CalculateCacheStorageCost(1, TimeSpan.FromHours(-1)));
    }

    [Fact]
    public void GeminiModels_WithExplicitCaching_CarryTheirStorageRate()
    {
        // Vendor pricing page (Standard), 2026-12-22. gemini-2.5-pro and gemini-2.5-flash are answered and billed as their replacements.
        var expected = new Dictionary<string, decimal>
        {
            ["gemini-3.8-flash"] = 0.50m, ["gemini-3.6-flash"] = 0.50m, ["gemini-3.5-flash-lite"] = 1.00m,
            ["gemini-3.1-flash-lite"] = 1.00m, ["gemini-3.1-pro-preview"] = 4.50m, ["gemini-3-flash-preview"] = 1.00m,
            ["gemini-2.5-pro"] = 0.50m, ["gemini-2.5-flash"] = 1.00m, ["gemini-2.5-flash-lite"] = 1.00m,
        };
        var actual = expected.Keys.ToDictionary(id => id, id => ModelCatalog.FindModel(id, AliasMatchType.Exact)?.CacheStoragePricePerMillionPerHour);
        Assert.Equal(expected.ToDictionary(kv => kv.Key, kv => (decimal?)kv.Value), actual);
    }

    #endregion

    #region Cache write per lifetime

    [Fact]
    public void AnthropicModels_PriceTheOneHourWriteAtTwiceInput()
    {
        var problems = AllModels()
            .Where(m => m.Provider == "Anthropic" && m.CacheWritePricePerMillion is not null)
            .Where(m => m.GetCacheWritePrice(TimeSpan.FromHours(1)) != m.InputPricePerMillion * 2
                     || m.GetCacheWritePrice(TimeSpan.FromMinutes(5)) != m.CacheWritePricePerMillion)
            .Select(m => m.ModelId)
            .ToList();

        Assert.Empty(problems);
    }

    [Fact]
    public void CalculateCost_WithTtl_PricesTheWriteAtThatLifetime()
    {
        var opus = ModelCatalog.FindModel("claude-opus-4-8");
        Assert.NotNull(opus);

        // 1M cache-write tokens: 5-minute 6.25, 1-hour 10.00 (input 5.00).
        Assert.Equal(6.25m, opus.CalculateCost(0, 0, 0, 1_000_000, TimeSpan.FromMinutes(5)));
        Assert.Equal(10.00m, opus.CalculateCost(0, 0, 0, 1_000_000, TimeSpan.FromHours(1)));
        Assert.Equal(opus.CalculateCost(1000, 2000, 3000, 4000), opus.CalculateCost(1000, 2000, 3000, 4000, TimeSpan.FromMinutes(5)));
    }

    [Fact]
    public void GetCacheWritePrice_UnknownLifetime_FallsBackToTheDefaultWritePrice()
    {
        var model = new ModelInfo
        {
            ModelId = "m",
            CacheWritePricePerMillion = 1.25m,
            CacheWritePrices = [new CacheWritePrice { Ttl = TimeSpan.FromHours(1), PricePerMillion = 2m }],
        };

        Assert.Equal(1.25m, model.GetCacheWritePrice(TimeSpan.FromMinutes(30)));
        Assert.Equal(2m, model.GetCacheWritePrice(TimeSpan.FromHours(1)));
    }

    #endregion

    #region Announced price changes

    [Fact]
    public void AsOf_AppliesTheAnnouncedGeminiFlashRates_FromTheirEffectiveDate()
    {
        var flash = ModelCatalog.FindModel("gemini-3.8-flash");
        Assert.NotNull(flash);

        var before = flash.AsOf(new DateOnly(2026, 12, 31));
        Assert.Equal(0.75m, before.InputPricePerMillion);
        Assert.Equal(3.75m, before.OutputPricePerMillion);

        var after = flash.AsOf(new DateOnly(2027, 1, 1));
        Assert.Equal(1.50m, after.InputPricePerMillion);
        Assert.Equal(7.50m, after.OutputPricePerMillion);
        Assert.Equal(0.15m, after.CacheReadPricePerMillion);
        Assert.Equal(1.50m + 7.50m, after.CalculateCost(1_000_000, 1_000_000));
    }

    [Fact]
    public void AsOf_MovesPerLifetimeWritePrices_WithTheDefaultWritePrice()
    {
        var model = new ModelInfo
        {
            ModelId = "m",
            InputPricePerMillion = 1m,
            OutputPricePerMillion = 5m,
            CacheWritePricePerMillion = 1.25m,
            CacheWritePrices = [new CacheWritePrice { Ttl = TimeSpan.FromHours(1), PricePerMillion = 2m }],
            ScheduledPrices = [new ScheduledPrice { EffectiveFrom = new DateOnly(2027, 1, 1), InputPricePerMillion = 2m, CacheWritePricePerMillion = 2.5m }],
        };

        var before = model.AsOf(new DateOnly(2026, 12, 31));
        Assert.Equal(1m, before.InputPricePerMillion);
        Assert.Equal(2m, before.GetCacheWritePrice(TimeSpan.FromHours(1)));
        var after = model.AsOf(new DateOnly(2027, 1, 1));
        Assert.Equal(2m, after.InputPricePerMillion);
        Assert.Equal(5m, after.OutputPricePerMillion);
        Assert.Equal(4m, after.GetCacheWritePrice(TimeSpan.FromHours(1)));
    }

    #endregion

    #region Costs without a date

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    // Every price doubles on the given day.
    private static ModelInfo DoublingOn(DateOnly day) => new()
    {
        ModelId = "m",
        InputPricePerMillion = 1m,
        OutputPricePerMillion = 5m,
        CacheReadPricePerMillion = 0.1m,
        CacheWritePricePerMillion = 1.25m,
        CacheWritePrices = [new CacheWritePrice { Ttl = TimeSpan.FromHours(1), PricePerMillion = 2m }],
        CacheStoragePricePerMillionPerHour = 0.5m,
        ScheduledPrices =
        [
            new ScheduledPrice
            {
                EffectiveFrom = day,
                InputPricePerMillion = 2m,
                OutputPricePerMillion = 10m,
                CacheReadPricePerMillion = 0.2m,
                CacheWritePricePerMillion = 2.5m,
                CacheStoragePricePerMillionPerHour = 1m,
            },
        ],
    };

    private static decimal?[] CostsWithoutADate(ModelInfo model)
    {
        var usage = new TokenCounts { InputTokens = 1_000_000, OutputTokens = 1_000_000 };
        var calculator = CostCalculator.CustomOnly();
        calculator.RegisterModel(model);
        return
        [
            model.CalculateCost(1_000_000, 1_000_000),
            model.CalculateCost(0, 0, 1_000_000, 1_000_000),
            model.CalculateCost(0, 0, 0, 1_000_000, TimeSpan.FromHours(1)),
            model.CalculateCost(1_000_000, 1_000_000, default(PricingTierContext)),
            model.CalculateCost(usage),
            model.CalculateCacheStorageCost(1_000_000, TimeSpan.FromHours(1)),
            calculator.CalculateCost("m", 1_000_000, 1_000_000),
            calculator.CalculateCost("m", usage),
        ];
    }

    private static readonly decimal?[] OldRates = [6m, 1.35m, 2m, 6m, 6m, 0.5m, 6m, 6m];
    private static readonly decimal?[] NewRates = [12m, 2.7m, 4m, 12m, 12m, 1m, 12m, 12m];

    [Fact]
    public void ACostWithoutADate_UsesTheRatesInEffectToday()
    {
        Assert.Equal(NewRates, CostsWithoutADate(DoublingOn(Today.AddDays(-1))));
        Assert.Equal(OldRates, CostsWithoutADate(DoublingOn(Today.AddDays(2))));
    }

    [Fact]
    public void ACostFromAsOf_StaysWithItsDate_WheneverItIsCalculated()
    {
        var changed = DoublingOn(Today.AddDays(-1));
        Assert.Equal(OldRates, CostsWithoutADate(changed.AsOf(Today.AddDays(-10))));

        var changes = DoublingOn(Today.AddDays(10));
        Assert.Equal(NewRates, CostsWithoutADate(changes.AsOf(Today.AddDays(10))));
        Assert.Equal(Today.AddDays(10), changes.AsOf(Today.AddDays(10)).PricedFor);
    }

    [Fact]
    public void NoAnnouncedPrice_IsOlderThanTheDayTheProviderWasRead()
    {
        // A change that had taken effect when the prices were read belongs in the row itself (with pricesSince).
        var overdue = AllModels()
            .Where(m => m.ScheduledPrices?.Any(p => p.EffectiveFrom <= m.PricesVerifiedOn) == true)
            .Select(m => m.ModelId);
        Assert.Empty(overdue);
    }

    #endregion

    #region Price date

    [Theory]
    [InlineData("2026-11-30", PriceDateStatus.BeforeCurrentPrices)]
    [InlineData("2026-12-01", PriceDateStatus.InEffect)]
    [InlineData("2027-01-01", PriceDateStatus.InEffect)]
    public void GetPriceDateStatus_AModelWhosePricesChanged_SaysWhichDatesTheyCover(string date, PriceDateStatus expected)
        => Assert.Equal(expected, ModelCatalog.FindModel("gemini-2.5-pro")!.GetPriceDateStatus(DateOnly.Parse(date, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void GetPriceDateStatus_NoRecordedChange_IsUnknownBeforeTheDayThePricesWereRead()
    {
        var model = new ModelInfo { ModelId = "m", InputPricePerMillion = 1m, OutputPricePerMillion = 1m };
        Assert.Equal(PriceDateStatus.Unknown, model.GetPriceDateStatus(new DateOnly(2026, 6, 1)));

        var read = model with { PricesVerifiedOn = new DateOnly(2026, 6, 1) };
        Assert.Equal(PriceDateStatus.Unknown, read.GetPriceDateStatus(new DateOnly(2026, 5, 31)));
        Assert.Equal(PriceDateStatus.InEffect, read.GetPriceDateStatus(new DateOnly(2026, 6, 1)));
    }

    [Fact]
    public void GetPriceDateStatus_AnAnnouncedChange_CoversItsOwnDates_AndLeavesEarlierOnesAsTheyWere()
    {
        var model = new ModelInfo
        {
            ModelId = "m",
            InputPricePerMillion = 1m,
            OutputPricePerMillion = 1m,
            ScheduledPrices = [new ScheduledPrice { EffectiveFrom = new DateOnly(2026, 9, 1), InputPricePerMillion = 2m }],
        };

        Assert.Equal(PriceDateStatus.InEffect, model.GetPriceDateStatus(new DateOnly(2026, 9, 1)));
        Assert.Equal(PriceDateStatus.Unknown, model.GetPriceDateStatus(new DateOnly(2026, 8, 31)));
        // The rates of September asked about August: they had not started.
        Assert.Equal(PriceDateStatus.BeforeCurrentPrices, model.AsOf(new DateOnly(2026, 9, 1)).GetPriceDateStatus(new DateOnly(2026, 8, 31)));
    }

    [Fact]
    public void EveryCatalogModel_KnowsWhenItsPricesWereRead_AndNoneChangedAfterThat()
    {
        foreach (var model in AllModels())
        {
            Assert.Equal(ModelCatalog.GetLastUpdated(model.Provider!), model.PricesVerifiedOn);
            Assert.True(model.PricesSince is null || model.PricesSince <= model.PricesVerifiedOn, model.ModelId);
        }
    }

    #endregion

    #region Data — every new entry in the embedded JSON loads

    [Fact]
    public void EveryLifecycleDate_TtlAndScheduledDate_InTheData_Loads()
    {
        var problems = new List<string>();
        var asm = typeof(ModelCatalog).Assembly;
        foreach (var name in asm.GetManifestResourceNames().Where(n => n.EndsWith(".json", StringComparison.Ordinal)))
        {
            using var stream = asm.GetManifestResourceStream(name)!;
            using var doc = JsonDocument.Parse(stream);
            foreach (var model in doc.RootElement.GetProperty("models").EnumerateArray())
            {
                var id = model.GetProperty("modelId").GetString()!;
                var loaded = ModelCatalog.FindModel(id, AliasMatchType.Exact);
                foreach (var (field, value) in new[] { ("deprecationDate", loaded?.DeprecationDate), ("retirementDate", loaded?.RetirementDate), ("pricesSince", loaded?.PricesSince) })
                {
                    if (model.TryGetProperty(field, out _) && value is null)
                        problems.Add($"{id}: {field} does not parse");
                }
                if (model.TryGetProperty("cacheWritePrices", out var ttls) && ttls.GetArrayLength() != (loaded?.CacheWritePrices?.Count ?? 0))
                    problems.Add($"{id}: a cacheWritePrices ttl does not parse");
                if (model.TryGetProperty("scheduledPrices", out var scheduled) && scheduled.GetArrayLength() != (loaded?.ScheduledPrices?.Count ?? 0))
                    problems.Add($"{id}: a scheduledPrices effectiveFrom does not parse");
            }
        }

        Assert.Empty(problems);
    }

    #endregion

    private static IEnumerable<ModelInfo> AllModels()
        => ModelCatalog.GetProviderNames().SelectMany(ModelCatalog.GetByProvider);
}
