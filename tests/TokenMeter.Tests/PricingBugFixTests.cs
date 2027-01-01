namespace TokenMeter.Tests;

// Migrated from ModelPricingData API → ModelCatalog + ModelInfo (Task 7 refactoring)
public class PricingBugFixTests
{
    #region Prefix alias collision (longest prefix match)

    [Theory]
    [InlineData("gpt-4o-2024-08-06", "gpt-4o")]
    [InlineData("gpt-4o-mini-2024-07-18", "gpt-4o-mini")]
    [InlineData("gpt-4-turbo-2024-04-09", "gpt-4-turbo")]
    [InlineData("gpt-4.1-mini-2025-04-14", "gpt-4.1-mini")]
    [InlineData("gpt-4.1-nano-2025-04-14", "gpt-4.1-nano")]
    public void FindModel_PrefixCollision_ReturnsLongestMatch(string input, string expectedModelId)
    {
        var model = ModelCatalog.FindModel(input);

        Assert.NotNull(model);
        Assert.Equal(expectedModelId, model.ModelId);
    }

    [Theory]
    [InlineData("o1-mini-2025-01-31", "o1-mini")]
    [InlineData("o3-mini-2025-01-31", "o3-mini")]
    [InlineData("o3-pro-2025-06-10", "o3-pro")]
    public void FindModel_ReasoningModelPrefixCollision_ReturnsLongestMatch(string input, string expectedModelId)
    {
        var model = ModelCatalog.FindModel(input);

        Assert.NotNull(model);
        Assert.Equal(expectedModelId, model.ModelId);
    }

    [Fact]
    public void FindModel_Gpt4Exact_ReturnsGpt4NotGpt4o()
    {
        var model = ModelCatalog.FindModel("gpt-4");

        Assert.NotNull(model);
        Assert.Equal("gpt-4", model.ModelId);
        Assert.Equal(30.00m, model.InputPricePerMillion);
    }

    [Fact]
    public void FindModel_Gpt4DateSuffix_ReturnsGpt4()
    {
        var model = ModelCatalog.FindModel("gpt-4-0613");

        Assert.NotNull(model);
        Assert.Equal("gpt-4", model.ModelId);
    }

    [Fact]
    public void FindModel_NoPrefixAliasIsPrefixOfLongerPrefixAlias_Structural()
    {
        // Verify that for every model ID, FindModel returns itself.
        // This is a structural guard against future alias regressions.
        foreach (var (modelId, _) in ModelCatalog.All)
        {
            var found = ModelCatalog.FindModel(modelId);
            Assert.NotNull(found);
            Assert.True(string.Equals(modelId, found.ModelId, StringComparison.OrdinalIgnoreCase),
                $"FindModel(\"{modelId}\") returned \"{found.ModelId}\" instead of itself");
        }
    }

    #endregion

    #region Null/empty input guard

    [Fact]
    public void FindModel_Null_ReturnsNull()
    {
        var model = ModelCatalog.FindModel(null!);

        Assert.Null(model);
    }

    [Fact]
    public void FindModel_EmptyString_ReturnsNull()
    {
        var model = ModelCatalog.FindModel("");

        Assert.Null(model);
    }

    [Fact]
    public void FindModel_Whitespace_ReturnsNull()
    {
        var model = ModelCatalog.FindModel("   ");

        Assert.Null(model);
    }

    #endregion

    #region ModelInfoLoader validation

    [Fact]
    public void AllLoadedProviders_HaveNonEmptyNames()
    {
        foreach (var providerName in ModelCatalog.GetProviderNames())
        {
            Assert.False(string.IsNullOrWhiteSpace(providerName),
                "A provider was loaded with an empty or whitespace name");
        }
    }

    [Fact]
    public void AllLoadedProviders_HaveNonEmptyModelLists()
    {
        foreach (var (providerName, models) in ModelCatalog.ByProvider)
        {
            Assert.True(models.Count > 0,
                $"Provider '{providerName}' has no models");
        }
    }

    #endregion

    #region DeepSeek pricing note

    [Fact]
    public void DeepSeek_ReasonerAndChat_PricingLoaded()
    {
        var chat = ModelCatalog.FindModel("deepseek-chat");
        var reasoner = ModelCatalog.FindModel("deepseek-reasoner");

        Assert.NotNull(chat);
        Assert.NotNull(reasoner);

        // Note: As of early 2026, DeepSeek R1 (reasoner) and V3 (chat) share the same
        // pricing ($0.28/$0.42 per million tokens). This may reflect a promotional rate.
        // If pricing diverges in the future, update deepseek.json accordingly.
        Assert.Equal(chat.InputPricePerMillion, reasoner.InputPricePerMillion);
        Assert.Equal(chat.OutputPricePerMillion, reasoner.OutputPricePerMillion);
    }

    #endregion

    #region GPT-5.6 mid-generation price reduction

    // The GPT-5.6 tiers were repriced after their launch rates were first catalogued:
    // the small tier dropped by 80% and the mid tier by 20%, while the large tier was
    // left unchanged. A flat catalogue has no way to signal that its numbers went stale,
    // so cost estimates stayed silently high until the data was corrected. These cases
    // pin the corrected rates and, just as importantly, pin the tier that did NOT move —
    // a bulk edit that "fixes the family" is the likeliest way to reintroduce the error.

    [Theory]
    [InlineData("gpt-5.6-luna", 0.20, 1.20, 0.02)]
    [InlineData("gpt-5.6-terra", 2.00, 12.00, 0.20)]
    // Sol: the promotional $4 / $20 / $0.40 ended; the vendor list read 2026-12-01 is $5 / $30 / $0.50.
    [InlineData("gpt-5.6-sol", 5.00, 30.00, 0.50)]
    public void Gpt56_Tiers_CarryCurrentPublishedRates(
        string modelId, decimal input, decimal output, decimal cacheRead)
    {
        var model = ModelCatalog.FindModel(modelId);

        Assert.NotNull(model);
        Assert.Equal(input, model.InputPricePerMillion);
        Assert.Equal(output, model.OutputPricePerMillion);
        Assert.Equal(cacheRead, model.CacheReadPricePerMillion);
    }

    [Fact]
    public void Gpt56_SmallTier_CostReflectsReducedRates()
    {
        var model = ModelCatalog.FindModel("gpt-5.6-luna");

        Assert.NotNull(model);

        // One million input + one million output tokens. At the pre-reduction rates this
        // returned 7.00 — a five-fold overstatement.
        Assert.Equal(1.40m, model.CalculateCost(1_000_000, 1_000_000));
    }

    [Fact]
    public void Gpt56_TierOrdering_SmallCheaperThanMidCheaperThanLarge()
    {
        // Structural guard: the tiers are priced as a ladder. Any future refresh that
        // inverts the ordering has almost certainly transcribed a row into the wrong model.
        var small = ModelCatalog.FindModel("gpt-5.6-luna");
        var mid = ModelCatalog.FindModel("gpt-5.6-terra");
        var large = ModelCatalog.FindModel("gpt-5.6-sol");

        Assert.NotNull(small);
        Assert.NotNull(mid);
        Assert.NotNull(large);

        Assert.True(small.InputPricePerMillion < mid.InputPricePerMillion);
        Assert.True(mid.InputPricePerMillion < large.InputPricePerMillion);
        Assert.True(small.OutputPricePerMillion < mid.OutputPricePerMillion);
        Assert.True(mid.OutputPricePerMillion < large.OutputPricePerMillion);
    }

    #endregion

    #region 2026-09 generations (catalogued 2026-09-15 from the vendor rate cards)

    // Three vendors shipped a new generation in the first week of September 2026 while every
    // provider file was inside the 30-day freshness window, so the scheduled staleness job stayed
    // green: an age check cannot see an absent model. These cases pin the new rows and the one
    // repricing found on the same read (GPT-5.6 Sol, promotional through at least 2026-11-21).
    // Claude 5.1's cache read is 0.025x base input (the 4.x/5.0 rule is 0.1x) — pinned so a
    // "fix the family" edit does not quietly restore the old multiplier.

    [Theory]
    [InlineData("claude-fable-5-2", 8.00, 40.00, 0.20)]
    [InlineData("claude-mythos-5-2", 8.00, 40.00, 0.20)]
    [InlineData("claude-fable-5-1", 10.00, 50.00, 0.25)]
    [InlineData("claude-mythos-5-1", 10.00, 50.00, 0.25)]
    [InlineData("gemini-3.8-flash", 0.75, 3.75, 0.075)]
    [InlineData("gpt-6-astra", 10.00, 50.00, 1.00)]
    public void September2026_Generations_CarryPublishedRates(
        string modelId, decimal input, decimal output, decimal cacheRead)
    {
        var model = ModelCatalog.FindModel(modelId);

        Assert.NotNull(model);
        Assert.Equal(modelId, model.ModelId);
        Assert.Equal(input, model.InputPricePerMillion);
        Assert.Equal(output, model.OutputPricePerMillion);
        Assert.Equal(cacheRead, model.CacheReadPricePerMillion);
    }

    [Fact]
    public void ClaudeFable51_DatedSnapshot_ResolvesToThe51Row_NotThe50Row()
    {
        // "claude-fable-5" is a contains-alias of the 5.0 row and also a substring of every 5.1 id;
        // the longest contains-pattern wins, so a dated 5.1 snapshot must land on the 5.1 row.
        var match = ModelCatalog.FindModelMatch("claude-fable-5-1-20260901");

        Assert.NotNull(match);
        Assert.Equal("claude-fable-5-1", match.Model.ModelId);
    }

    [Fact]
    public void ClaudeFable52_CarriesItsRateCard_AndResolvesApartFromThe50And51Rows()
    {
        // platform.claude.com pricing + models overview, read 2026-11-10: $8 / $40 per MTok, 5m cache write $10, 1h write $16,
        // cache read 0.025x ($0.20), Batch 0.5x, Fast mode $16 / $80 (2x), 1M context, 128K output, full context at one rate.
        var model = ModelCatalog.FindModel("claude-fable-5-2");

        Assert.NotNull(model);
        Assert.Equal(1_000_000, model.ContextWindow);
        Assert.Equal(128_000, model.MaxOutputTokens);
        Assert.Equal(10.00m, model.CacheWritePricePerMillion);
        Assert.Equal(0.5m, model.ServiceTierMultipliers!.Single(t => t.Tier == ServiceTier.Batch).Multiplier);
        Assert.Equal(2.0m, model.ServiceTierMultipliers!.Single(t => t.Tier == ServiceTier.Fast).Multiplier);
        // "claude-fable-5" is a contains-alias of the 5.0 row and a substring of every 5.2 id: the longest pattern must win.
        Assert.Equal("claude-fable-5-2", ModelCatalog.FindModelMatch("claude-fable-5-2")!.Model.ModelId);
        Assert.Equal("claude-fable-5-2", ModelCatalog.FindModelMatch("claude-fable-5-2-20261109")!.Model.ModelId);
        Assert.Equal("claude-fable-5-1", ModelCatalog.FindModelMatch("claude-fable-5-1")!.Model.ModelId);
    }

    [Fact]
    public void ClaudeMythos52_CarriesTheFable52RateCard_IsRestricted_AndResolvesApartFromMythos51()
    {
        // platform.claude.com pricing + Mythos 5.2 model page, read 2026-12-11: same specifications and pricing as Fable 5.2
        // ($8 / $40, cache read $0.20, 5m write $10, 1h write $16, fast mode $16 / $80), 1M context, 128K output,
        // available only to verified organizations.
        var model = ModelCatalog.FindModel("claude-mythos-5-2");

        Assert.NotNull(model);
        Assert.Equal(ModelAvailability.Restricted, model.Availability);
        Assert.Equal(1_000_000, model.ContextWindow);
        Assert.Equal(128_000, model.MaxOutputTokens);
        Assert.Equal(10.00m, model.CacheWritePricePerMillion);
        Assert.Equal(2.0m, model.ServiceTierMultipliers!.Single(t => t.Tier == ServiceTier.Fast).Multiplier);
        Assert.Equal("claude-mythos-5-2", ModelCatalog.FindModelMatch("claude-mythos-5-2-20261201")!.Model.ModelId);
        Assert.Equal("claude-mythos-5-1", ModelCatalog.FindModelMatch("claude-mythos-5-1")!.Model.ModelId);
    }

    [Fact]
    public void Gpt6Astra_LongContextTier_AppliesAbove272K()
    {
        // developers.openai.com model page: "Prompts with more than 272K input tokens are priced at
        // 2x input and cache rates and 1.5x output for the full request."
        var model = ModelCatalog.FindModel("gpt-6-astra");

        Assert.NotNull(model);
        Assert.Equal(60.00m, model.CalculateCost(1_000_000, 1_000_000, new PricingTierContext { ContextLengthTokens = 200_000 }));
        Assert.Equal(95.00m, model.CalculateCost(1_000_000, 1_000_000, new PricingTierContext { ContextLengthTokens = 300_000 }));
    }

    [Fact]
    public void ClaudeHaiku55_LongPromptRateCard_AppliesAbove100K()
    {
        // Anthropic pricing: $0.10 / $0.50 per MTok when the prompt is 100K tokens or fewer,
        // $0.50 / $2.50 when it is longer; cache reads are 0.1x the input rate.
        var model = ModelCatalog.FindModel("claude-haiku-5-5");

        Assert.NotNull(model);
        Assert.Equal(0.60m, model.CalculateCost(1_000_000, 1_000_000, new PricingTierContext { ContextLengthTokens = 100_000 }));
        Assert.Equal(3.00m, model.CalculateCost(1_000_000, 1_000_000, new PricingTierContext { ContextLengthTokens = 100_001 }));
        Assert.Equal(0.01m, model.CacheReadPricePerMillion);
    }

    [Fact]
    public void Gemini38Flash_CostBeforeAndAfterTheIntroductoryRate()
    {
        var model = ModelCatalog.FindModel("gemini-3.8-flash");

        Assert.NotNull(model);
        // The introductory rate ended with 2026; the dates are given, so the case does not depend on the day it runs.
        Assert.Equal(4.50m, model.AsOf(new DateOnly(2026, 12, 31)).CalculateCost(1_000_000, 1_000_000));
        Assert.Equal(9.00m, model.AsOf(new DateOnly(2027, 1, 1)).CalculateCost(1_000_000, 1_000_000));
    }

    #endregion

    #region cached-token pricing coverage

    // Two gaps found while auditing the catalogue against the published rate card.
    //
    // (a) Cache writes. Automatic prompt caching historically billed the first pass at the
    //     normal input rate, so leaving the cache-write price unset — and letting
    //     CalculateCost fall back to the input rate — produced the right number. The GPT-5.6
    //     tiers broke that assumption by charging a premium over input for cache writes, at
    //     which point the fallback silently understated the cache-write component.
    //
    // (b) Cached reads on the reasoning series. Those models were catalogued as having no
    //     prompt caching at all, so cache-read tokens fell back to the full input rate —
    //     an overstatement of up to four times on the cached portion of a request.

    [Theory]
    // Sol: 1.25 x its $5 input (the vendor's 30-minute write, read 2026-12-01 after the $4 promotion ended).
    [InlineData("gpt-5.6-sol", 6.25)]
    [InlineData("gpt-5.6-terra", 2.50)]
    [InlineData("gpt-5.6-luna", 0.25)]
    public void CacheWrite_PricedAboveInput_IsNotLeftToTheInputFallback(string modelId, decimal cacheWrite)
    {
        var model = ModelCatalog.FindModel(modelId);

        Assert.NotNull(model);
        Assert.Equal(cacheWrite, model.CacheWritePricePerMillion);

        // A premium over input is exactly the case the fallback cannot express.
        Assert.True(model.CacheWritePricePerMillion > model.InputPricePerMillion);

        // One million cache-write tokens, nothing else: the vendor rate, not the input rate.
        Assert.Equal(cacheWrite, model.CalculateCost(0, 0, 0, 1_000_000));
    }

    [Theory]
    [InlineData("o1", 7.50)]
    [InlineData("o3", 0.50)]
    [InlineData("o3-mini", 0.55)]
    [InlineData("o4-mini", 0.275)]
    public void ReasoningSeries_CachedReads_ArePricedAndAdvertised(string modelId, decimal cacheRead)
    {
        var model = ModelCatalog.FindModel(modelId);

        Assert.NotNull(model);
        Assert.Equal(cacheRead, model.CacheReadPricePerMillion);

        // Price and capability flag have to agree — a discounted rate with caching reported
        // as unsupported is how the gap stayed invisible.
        Assert.Equal(PromptCachingMode.Automatic, model.PromptCachingMode);
        Assert.True(model.CacheReadPricePerMillion < model.InputPricePerMillion);
    }

    [Fact]
    public void PricedCacheRead_ImpliesCachingIsAdvertised_Structural()
    {
        // Structural guard across every provider: a model that carries a cache-read price
        // must not simultaneously claim it has no prompt caching.
        foreach (var (modelId, model) in ModelCatalog.All)
        {
            if (model.CacheReadPricePerMillion is null) continue;

            Assert.True(model.PromptCachingMode != PromptCachingMode.None,
                $"\"{modelId}\" has a cache-read price but reports PromptCachingMode.None");
        }
    }

    #endregion

    #region Flagship models absent from the catalogue

    // Auditing every provider against its published rate card showed the prices that were
    // present were largely right — what had gone stale was the model list. Current flagship
    // models were missing entirely, so looking them up returned nothing (or, worse, fuzzy-
    // matched an older sibling whose limits and rates do not describe them).

    // Vendors now serve these legacy ids as another model and bill them at that model's rate —
    // xAI: GET /v1/language-models/<id> answers with the target (2026-09-23); DeepSeek: "requests
    // are served by the DeepSeek-V4.1-Flash model and billed at the Flash price". Keeping their
    // old rows would price grok-4 / grok-3 at 3 / 15 against an actual 1.25 / 2.5. Ids that can
    // no longer be called at all keep their last row (the catalog also prices past usage).
    [Theory]
    [InlineData("grok-4", "grok-4.3")]
    [InlineData("grok-4-0709", "grok-4.3")]
    [InlineData("grok-3", "grok-4.3")]
    [InlineData("grok-3-mini", "grok-4.3")]
    [InlineData("grok-3-mini-fast", "grok-4.3")]
    [InlineData("grok-3-latest", "grok-4.3")]
    [InlineData("grok-4-latest", "grok-4.3")]
    [InlineData("grok-4-fast-reasoning", "grok-4.3")]
    [InlineData("grok-4-1-fast-non-reasoning", "grok-4.3")]
    [InlineData("grok-code-fast-1", "grok-build-0.1")]
    [InlineData("grok-4.7", "grok-4.7")]
    [InlineData("deepseek-v4-flash", "deepseek-flash")]
    [InlineData("deepseek-v4-flash-vision-exp", "deepseek-flash")]
    public void LegacyIds_ResolveToTheModelThatServesThem(string requested, string servedAs)
    {
        var match = ModelCatalog.FindModelMatch(requested);

        Assert.NotNull(match);
        Assert.Equal(servedAs, match.Model.ModelId);
    }

    // xAI answers these with not-found (its ids are hyphenated: grok-4-1-fast-*), so there is no
    // model behind them to price — they must not quietly borrow a neighbour's row.
    [Theory]
    [InlineData("grok-4-fast-thinking")]
    [InlineData("grok-4.1-fast-thinking")]
    public void XaiIdsThatDoNotExist_DoNotResolve(string requested)
    {
        Assert.Null(ModelCatalog.FindModelMatch(requested));
    }

    // "claude-opus-5" is a contains alias, so every id that embeds "claude-opus-5-5" (platform
    // prefixes, the bare id before its own row existed) used to be priced as Opus 5. The longer
    // alias must win, and its cache-read rate is 0.05x input rather than the usual 0.1x.
    [Theory]
    [InlineData("anthropic.claude-opus-5-5")]
    [InlineData("us.anthropic.claude-opus-5-5")]
    public void OpusFiveFive_PrefixedIds_ResolveToFiveFive_NotFive(string modelId)
    {
        var match = ModelCatalog.FindModelMatch(modelId);

        Assert.NotNull(match);
        Assert.Equal("claude-opus-5-5", match.Model.ModelId);
        Assert.Equal(0.20m, match.Model.CacheReadPricePerMillion);
    }

    [Theory]
    [InlineData("claude-opus-5-5", 4.00, 20.00)]
    [InlineData("claude-opus-5", 5.00, 25.00)]
    [InlineData("claude-haiku-5-5", 0.10, 0.50)]
    [InlineData("gpt-6-sol", 2.00, 10.00)]
    [InlineData("gpt-6-luna", 0.10, 0.50)]
    [InlineData("grok-4.7", 2.00, 6.00)]
    [InlineData("claude-mythos-5", 10.00, 50.00)]
    [InlineData("gemini-3.6-flash", 0.75, 3.75)]
    [InlineData("gemini-3.5-flash-lite", 0.30, 2.50)]
    [InlineData("deepseek-flash", 0.15, 0.60)]
    [InlineData("deepseek-v4-pro", 0.66, 1.98)]
    public void CurrentFlagshipModels_ResolveExactly_AndCarryPublishedRates(
        string modelId, decimal input, decimal output)
    {
        var match = ModelCatalog.FindModelMatch(modelId);

        Assert.NotNull(match);
        Assert.Equal(modelId, match.Model.ModelId);
        Assert.Equal(input, match.Model.InputPricePerMillion);
        Assert.Equal(output, match.Model.OutputPricePerMillion);

        // Every one of these carries a context window; a catalogue entry that cannot state
        // the limit is only half an answer for the caller sizing a request.
        Assert.NotNull(match.Model.ContextWindow);
    }

    [Fact]
    public void ModelIdThatIsAPrefixOfAnother_DoesNotSwallowTheLongerOne()
    {
        // "gemini-3.5-flash" is a proper prefix of "gemini-3.5-flash-lite", and the two are
        // priced an order of magnitude apart. Longest-match has to pick the specific one.
        var lite = ModelCatalog.FindModel("gemini-3.5-flash-lite");
        var flash = ModelCatalog.FindModel("gemini-3.5-flash");

        Assert.NotNull(lite);
        Assert.NotNull(flash);
        Assert.Equal("gemini-3.5-flash-lite", lite.ModelId);
        Assert.Equal("gemini-3.5-flash", flash.ModelId);
        Assert.True(lite.InputPricePerMillion < flash.InputPricePerMillion);
    }

    // An id ending in "-latest" is a moving pointer, not a pinned release. When the provider
    // advances it to a new version, the rate has to move with it — otherwise the entry keeps
    // quoting a superseded version's price under a name that no longer refers to it. Two of
    // these were understating cost by more than three times.
    [Theory]
    [InlineData("mistral-large-latest", 0.70, 2.10)]
    [InlineData("mistral-medium-latest", 1.50, 7.50)]
    [InlineData("mistral-small-latest", 0.15, 0.60)]
    public void EvergreenModelIds_QuoteTheVersionTheyCurrentlyResolveTo(
        string modelId, decimal input, decimal output)
    {
        var model = ModelCatalog.FindModel(modelId);

        Assert.NotNull(model);
        Assert.Equal(input, model.InputPricePerMillion);
        Assert.Equal(output, model.OutputPricePerMillion);
    }

    #endregion

    #region Capability metadata audit (non-price fields)

    // Auditing capability flags (not prices) on the 4 providers just re-verified for
    // pricing (0.7.2) turned up gaps unrelated to price — modalities and context windows that
    // were never filled in, or were carrying a stale/incorrect figure. Cross-referenced against
    // each vendor's own published FAQ/spec via a third-party host page (same PriceSource.ThirdParty
    // sourcing as the price fields on these models).

    [Theory]
    [InlineData("amazon-nova-lite", true, true, false)]   // image + video; no document input
    [InlineData("amazon-nova-2-lite", true, true, true)]  // image + video + document (PDF)
    public void AmazonNova_MultimodalFlags_MatchVendorFaq(
        string modelId, bool image, bool video, bool document)
    {
        var model = ModelCatalog.FindModel(modelId);

        Assert.NotNull(model);
        Assert.Equal(image, model.SupportsImageInput);
        Assert.Equal(video, model.SupportsVideoInput);
        Assert.Equal(document, model.SupportsDocumentInput);
    }

    [Fact]
    public void AzureO4Mini_CachingMirrorsOpenAIsO4Mini()
    {
        // azure-o4-mini carried no promptCachingMode/cacheReadPricePerMillion at all, unlike every
        // other reasoning-tier Azure model — an omission, not a documented Azure limitation (Azure
        // mirrors OpenAI's o4-mini, which does support automatic caching at a discounted rate).
        var azure = ModelCatalog.FindModel("azure-o4-mini");
        var openai = ModelCatalog.FindModel("o4-mini");

        Assert.NotNull(azure);
        Assert.NotNull(openai);
        Assert.Equal(openai.PromptCachingMode, azure.PromptCachingMode);
        Assert.Equal(openai.CacheReadPricePerMillion, azure.CacheReadPricePerMillion);
    }

    [Theory]
    [InlineData("llama-4-maverick")]
    [InlineData("llama-4-scout")]
    public void MetaLlama4Family_SupportsImageInputAndStructuredOutput(string modelId)
    {
        // Both models accept text+image input and support response_format JSON-schema structured
        // output per their vendor page — neither flag was set in the catalogue.
        var model = ModelCatalog.FindModel(modelId);

        Assert.NotNull(model);
        Assert.True(model.SupportsImageInput);
        Assert.True(model.SupportsStructuredOutput);
    }

    [Theory]
    [InlineData("qwen-max", 128000, 65536)]
    [InlineData("qwen-plus", 1000000, 32768)]
    public void Qwen_ContextWindow_MatchesVendorSpec_NotAnOlderGenerationsLimit(
        string modelId, int contextWindow, int maxOutputTokens)
    {
        // (0.7.7: qwen-max is now the legacy Qwen Max, 128K per Model Studio; Qwen3 Max has its own row.)
        // Both entries carried a flat 128K context window — Qwen3 Max's real window is 262,144 and
        // Qwen Plus's is 1,000,000; the stale figure understated both by a wide margin (roughly
        // 2x and 8x respectively). Structured output was also unset despite both models supporting
        // response_format JSON-schema output.
        var model = ModelCatalog.FindModel(modelId);

        Assert.NotNull(model);
        Assert.Equal(contextWindow, model.ContextWindow);
        Assert.Equal(maxOutputTokens, model.MaxOutputTokens);
        Assert.True(model.SupportsStructuredOutput);
    }

    #endregion
    #region A family alias does not price a newer version of the family

    [Theory]
    // These ids fell under a family alias (`mistral-large`, `codestral`) and were priced as another model.
    [InlineData("mistral-large-4", "mistral-large-4")]
    [InlineData("mistral-large-4-0", "mistral-large-4")]
    [InlineData("codestral-embed", "codestral-embed")]
    [InlineData("codestral-embed-2505", "codestral-embed")]
    // A snapshot or a size after a family alias still resolves to that row.
    [InlineData("mistral-large-2512", "mistral-large-2512")]
    [InlineData("mistral-medium-3-5", "mistral-medium-latest")]
    [InlineData("mistral-embed-2312", "mistral-embed")]
    // The vendor moved these names to Large 4.
    [InlineData("mistral-large-latest", "mistral-large-4")]
    [InlineData("mistral-large", "mistral-large-4")]
    [InlineData("mistral-5-0-flash", "mistral-5-flash")]
    [InlineData("mistral-5-0-nano", "mistral-5-nano")]
    [InlineData("zai-glm-5-4", "zai-glm-5-4")]
    [InlineData("zai-glm-5-3", "zai-glm-latest")]
    [InlineData("zai-glm-5", "zai-glm-latest")]
    [InlineData("azure-gpt-6.3-astra", "azure-gpt-6.3-astra")]
    [InlineData("codestral-2508", "codestral-latest")]
    public void FamilyAlias_ResolvesToTheRowTheIdNames(string id, string expectedModelId)
    {
        var model = ModelCatalog.FindModel(id);

        Assert.NotNull(model);
        Assert.Equal(expectedModelId, model.ModelId);
    }

    [Theory]
    [InlineData("mistral-large-5")]
    [InlineData("mistral-large-5-1")]
    [InlineData("codestral-3")]
    public void FamilyAlias_DoesNotPriceAnUnknownNewerVersion(string id)
    {
        Assert.Null(ModelCatalog.FindModel(id));
    }

    [Fact]
    public void CommandR_IsTheDeprecatedMarch2024Model()
    {
        var model = ModelCatalog.FindModel("command-r");

        Assert.NotNull(model);
        Assert.Equal(0.50m, model.InputPricePerMillion);
        Assert.Equal("command-r-08-2024", model.ReplacementModelId);
        Assert.NotNull(model.DeprecationDate);
    }

    [Fact]
    public void PerplexitySonar_AgentApiId_HasItsOwnRow()
    {
        // The Agent API names the model `perplexity/sonar`; no alias of the chat-completions rows reaches it.
        var match = ModelCatalog.FindModelMatch("perplexity/sonar");

        Assert.NotNull(match);
        Assert.Equal(AliasMatchType.Exact, match.MatchKind);
        Assert.Equal(0.25m, match.Model.InputPricePerMillion);
        Assert.Equal(2.50m, match.Model.OutputPricePerMillion);
        Assert.Equal(0.0625m, match.Model.CacheReadPricePerMillion);
    }

    [Theory]
    [InlineData("sonar")]
    [InlineData("sonar-pro")]
    [InlineData("sonar-reasoning-pro")]
    [InlineData("sonar-deep-research")]
    public void PerplexitySonarChatCompletions_IsDeprecatedButNotRetired(string modelId)
    {
        // Support ended 2026-09-27; synchronous requests are still served (reformulated as Agent API requests).
        var model = ModelCatalog.FindModel(modelId);

        Assert.NotNull(model);
        Assert.Equal(ModelLifecycleStatus.Active, model.GetLifecycleStatus(new DateOnly(2026, 9, 26)));
        Assert.Equal(ModelLifecycleStatus.Deprecated, model.GetLifecycleStatus(new DateOnly(2026, 9, 27)));
        Assert.Null(model.RetirementDate);
    }

    #endregion
}
