# Changelog

All notable changes to this project are documented in this file. Versions follow
[Semantic Versioning](https://semver.org/); while the major version is 0, a minor release may contain
breaking changes, and each one is marked **Breaking** with a migration note.

## [Unreleased]

### Changed
- **Azure GPT-5.6 Sol costs $5.00 / $30.00 since 2027-01-01** (was $4.00 / $20.00): cached input $0.50, cache write $6.25, and above 272K tokens
  $10.00 / $45.00 / $1.00 / $12.50. For a call made before that day the cost comes out at the new rates.

### Added
- **Gemini Embedding** (`gemini-embedding-001`): $0.15 per million input tokens, half of it in a batch. It had no row and was unpriced.
- **`gemini-3.1-pro-preview-customtools` is found by an exact lookup**, at the price of `gemini-3.1-pro-preview`, as Google lists it.

## [0.24.0] - 2026-12-29

### Fixed
- **Breaking: a cost calculated without a date uses the rates in effect today.** An announced price change was applied only where a
  date was given (`AsOf`, `CostContext.Date`), so `CalculateCost(input, output)` and its siblings, `CalculateCost(usage)` and
  `CalculateCacheStorageCost` kept the old price after the change: Gemini 4 Carbon and Gemini 4 Argon came out at half their price since 2026-12-01,
  and Gemini 3.8 / 3.7 / 3.6 Flash, 2.5 Pro and the two 3.8 Flash TTS models would have from 2027-01-01. Migration: none for a cost
  of a call made now; for another day, pass the date. Where you show a price, read it from `model.AsOf(today)`.
- **Gemini 4 Carbon and Gemini 4 Argon** carry their prices since 2026-12-01 in the row itself: $4.00 / $20.00, cached input $0.20
  (before: $2.00 / $10.00 / $0.10 with the change listed as announced).

### Added
- **`ModelInfo.PricedFor`**: the date `AsOf` gave the prices for. A cost calculated from that result stays with that day's rates.

### Changed
- **`AsOf` returns a copy also when no announced change has started by the date** (it returned the same instance), so that the result
  keeps its date. It still returns the same instance when no change is announced.

## [0.23.0] - 2026-12-27

### Added
- **Mistral 5 Flash and Mistral 5 Nano** (`mistral-5-flash`, `mistral-5-nano`; public preview): $0.21 / $0.60 with cached input $0.025, and
  $0.105 / $0.30 with cached input $0.0125; 1M context, 256K output. **GLM-5.4 hosted by Mistral** (`zai-glm-5-4`): $1.40 / $4.40, cached input $0.18.
  **Mistral Embed** (`mistral-embed`): $0.10. Before, these ids had no row and were unpriced.
- **Azure GPT-6.3 Astra** (`azure-gpt-6.3-astra`): $8.00 / $40.00, cached input $0.40, cache writes $10.00; from 272K input tokens $16.00 / $60.00.
- **Mistral deprecation and retirement dates**: Large 3, Medium 3.5 and Codestral are deprecated; Pixtral Large, Magistral, Devstral Small and Devstral
  Medium are retired.

### Changed
- **Breaking: `mistral-large-latest` and `mistral-large` are Mistral Large 4** ($0.70 / $2.10; before: Large 3 at $0.50 / $1.50), as the vendor serves
  them since the release of Large 4. The Large 3 row is now `mistral-large-2512`. Migration: name `mistral-large-2512` where you stay on Large 3.

### Fixed
- **`mistral-medium-3-5`, `zai-glm-5-3` and `zai-glm-5` are priced.** The vendor serves these names, but the catalog knew only the `latest` ones.
  GLM-5.3 also has its cached input price ($0.14).

The prices of Amazon Nova, Azure, Cohere, DeepSeek, Meta Llama, Mistral, Perplexity and Qwen were read again on 2026-12-25; the others did not change.

## [0.22.0] - 2026-12-24

### Added
- **`ModelInfo.GetPriceDateStatus(date)` says whether the catalog's prices are the ones of that day.** The catalog keeps no past prices, so a
  call from before a price change was priced at the new rates without a sign of it. It answers `InEffect`, `BeforeCurrentPrices` (the prices changed
  after that date), or `Unknown` (no change is recorded and the date is before the prices were last read). Costs are calculated as before.
  `PricesSince` and `PricesVerifiedOn` carry the dates. Nine rows with a known change have one: Gemini 2.5 Pro and Flash, GPT-5.6 Sol, Terra and Luna,
  DeepSeek V4 Pro, Llama 4 Maverick, and Mistral Medium and Small `latest`.

## [0.21.0] - 2026-12-22

### Added
- **Anthropic Claude Opus 5.6 and Sonnet 5.6** (`claude-opus-5-6`, `claude-sonnet-5-6`), at the rates of 5.5: $4.00 / $20.00 with cached input $0.20, and $2.00 / $10.00 with cached
  input $0.10. Before, both ids had no row and were unpriced.
- **Google Gemini Helium** (`gemini-helium`, also served as `gemini-4-helium`; line `helium`, version 4.0): $1.50 / $7.50, cached input $0.075,
  1M context, 65,536 output; Batch and Flex 0.5x, Fast 1.8x, cache writes $1.875 from 2027-01-12. Before, both ids had no row and were unpriced.
- **Google Gemini Nano Banana 3** (`gemini-nano-banana-3`): $1.50 / $7.50, image output $30.00.

### Changed
- **`anthropic:advanced` resolves to `claude-opus-5-6` (before: `claude-opus-5-5`) and `anthropic:balanced` to `claude-sonnet-5-6` (before: `claude-sonnet-5-5`).** Sonnet 5.6
  cannot turn thinking off, which 5.5 could.
- **`claude-opus-4-5` is deprecated from 2026-11-23** and retires on 2027-01-22, with `claude-opus-5-6` as its replacement; the retired `claude-sonnet-4-5` now names `claude-sonnet-5-6`.
- **Breaking: the Google tiers moved.** `google:entry` resolves to `gemini-helium` (before: `gemini-4-hydrogen`), which the vendor released as
  its successor, and `google:advanced` to `gemini-4-neon` (before: nothing) - the vendor places Neon above Helium and names Carbon as the step after it.
  Gemini 4 Hydrogen has no tier any more; its row and prices are unchanged. Migration: name `gemini-4-hydrogen` where you want to stay on it.

### Fixed
- **`gemini-2.5-pro` and `gemini-2.5-flash` cost what the vendor bills since 2026-12-01.** The vendor answers them with `gemini-3.8-flash` and
  `gemini-3.5-flash-lite`, at those models' rates, and the catalog still held the old ones ($1.25 / $10.00 for Pro instead of $0.75 / $3.75). Grounding is
  charged per query instead of per request. Both are marked deprecated with that replacement. The old rates are gone from the catalog, so usage from
  before that date is priced at the new ones.

## [0.20.0] - 2026-12-17

### Added
- **Gemini 4 cache writes are priced apart from 2027-01-12**: 1.25x the input rate — $5.00 for `gemini-4-argon` and `gemini-4-carbon`, $1.875 for
  `gemini-4-hydrogen`, $3.75 for `gemini-4-neon`, with the Flex and Fast multipliers applied on top. Before that date a cache write still costs the
  input rate. The vendor exempts the Batch API for now and the catalog cannot say so: under `ServiceTier.Batch`, report those tokens as input,
  not as cache writes. Source: the vendor caching guide, read 2026-12-15.
- **`gemini-4-argon` is marked deprecated from 2026-12-15**, with `gemini-4-carbon` as its replacement: the vendor now answers it with Carbon, at
  Carbon's rates (the same as Argon's).

## [0.19.0] - 2026-12-15

### Added
- **OpenAI GPT-6.3 Astra** (`gpt-6.3-astra`, line `astra`, version 6.3): $8.00 / $40.00, cached input $0.40, cache write $10.00; above
  272K input $16.00 / $60.00. Context is 1.05M and output is 128K. Batch is 0.5x and Fast is 2x; there is no Flex. It is now the latest `frontier` OpenAI model
  (before: `gpt-6.2-astra`).
- **OpenAI healthcare configurations** `gpt-6.3-astra-healthcare`, `gpt-6-luna-healthcare` and `gpt-6.1-terra-healthcare` cost the same as
  their base models. They have Fast at 2x and no Batch or Flex. They carry no tier line, the same as the other healthcare rows. Before, these
  three ids and `gpt-6.3-astra` had no row and were unpriced.
- **Anthropic Claude Mythos 5.2** (`claude-mythos-5-2`): the same rate card as Fable 5.2 — $8.00 / $40.00, cached input $0.20 (0.025x),
  cache write $10.00 (5m) / $16.00 (1h), 1M context, 128K output; Batch 0.5x, Fast mode 2x ($16 / $80), US data residency 1.1x. Marked
  `Restricted` (verified organizations only), so it is never the latest model of a tier. Before, the id had no row and was unpriced.
  Source: the vendor price page and the model page, read 2026-12-11; the Anthropic file's `lastUpdated` is 2026-12-10 (UTC) (no other price changed).

### Fixed
- **Gemini output limits now match what the vendor serves.** `gemini-4-argon` and `gemini-4-carbon` stated a
  `MaxOutputTokens` of 65536 where the vendor serves 32768, so a client sizing its output to the catalog value was refused or cut.
  `gemini-4-hydrogen`, `gemini-3.5-flash`, `gemini-3.1-pro-preview`, `gemini-3.1-flash-lite` (and `-preview`), `gemini-3-flash-preview`
  and the three `gemini-2.5-*` rows had no output limit and now state 65536; the last four also move their context window from 1000000 to
  the served 1048576. Source: the vendor model endpoint (`GET /v1beta/models`), read 2026-12-13. Prices are unchanged.

## [0.18.0] - 2026-12-01

### Added
- **The dated snapshot names OpenAI serves for its chat and reasoning models now resolve exactly.** `gpt-4.1-2025-04-14`,
  `gpt-4o-2024-08-06`, `gpt-5-2025-08-07`, `gpt-5.4-2026-03-05`, `gpt-5.5-pro-2026-04-23`, `o3-2025-04-16` and the other 14 listed by
  the vendor's model endpoint on 2026-12-01 are exact aliases of the row they were already priced by (the rate is unchanged). Before,
  only the prefix pass found them, so `ModelCatalog.FindModel(id, AliasMatchType.Exact)` returned null and a gateway that refuses
  fuzzy matches had no price for them. `FindModelMatch` now reports `Exact` instead of `Prefix` for these ids. Audio, image,
  realtime, speech and moderation snapshots are not per-token chat rows and are not added; retired snapshots the vendor no longer
  serves are not added either.
- **Rows for the ids OpenAI serves as healthcare model configurations, three Azure models.** `gpt-6-astra-healthcare`,
  `gpt-6.1-sol-healthcare`, `gpt-6.2-astra-healthcare` and `gpt-6.2-sol-healthcare` now resolve to their own rows (before, the base
  model's prefix alias answered for them): Standard rates, long context above 272K, Fast 2x only (no Batch or Flex rate is listed for
  them), and no cache-write rate on the two older ones. The price page lists them as configurations of the base model and states no
  capabilities of their own, so the capability fields are the base model's. They carry no `Line`, so no tier alias resolves to them.
  OpenAI calls the rates promotional, available at least through 2026-12-31. Azure: `azure-gpt-6.2-astra`, `azure-gpt-6.2-sol`,
  `azure-gpt-6.1-terra` (Global Standard).
- **Capability tiers: ask for "the latest model of a tier" and list "the latest of each tier".** The catalog now places a vendor's lines
  (Haiku, Sonnet, Opus, Fable; Luna, Terra, Sol, Astra; Hydrogen, Carbon) on one five-rung scale - `entry < basic < balanced <
  advanced < frontier` - and a model carries its `Line`, a comparable `Version`, its `Tier` and its `Availability` (`General`,
  `Preview`, `Restricted`). New and separate from `FindModel` (which still never crosses a version number):
  `ModelCatalog.Resolve("anthropic:balanced")` / `Resolve(provider, CapabilityTier, ResolveOptions?)` returns a `TierResolution`
  (the catalog model, the rung it sits on, whether a fallback rung answered, and the id to send), and
  `ModelCatalog.List(ModelQuery)` lists `LatestPerTier` or `All` - the scope is required, there is no default. A rung with no line is
  `null`, never the neighbour; `ResolveOptions.Fallback` (`Lower` / `Higher`) opts in and the result says it substituted. An
  `Available` id list (a provider's live model list) narrows both, and a dated snapshot of a model counts as that model.
  Lifecycle is judged on `AsOf` (default today): a deprecated or retired model is not the latest.
  **Placed today** (what each alias resolves to now): Anthropic `entry` Haiku 5.5, `balanced` Sonnet 5.5, `advanced` Opus 5.5,
  `frontier` Fable 5.2; OpenAI `entry` GPT-6 Luna, `balanced` GPT-6.1 Terra, `advanced` GPT-6.2 Sol, `frontier` GPT-6.2 Astra;
  Google `entry` Gemini 4 Hydrogen, `frontier` Gemini 4 Carbon. Gemini 4 Neon and Argon are not placed (the vendor documents no
  order for them), and Anthropic's Mythos is `Restricted` (verified organizations only), so it is never the latest of a rung. Other
  providers have no lines yet. A catalog refresh that moves what an alias resolves to changes `tier-latest.snapshot` in the test
  project and needs a line here.
- **`ModelInfo.Availability`**: `General`, `Preview` (the `-preview` ids) or `Restricted`.

### Changed
- **Prices re-checked against the vendors on 2026-11-24; three rows moved.** `command-r-plus` (the bare alias is Command R+ 04-2024)
  2.50 / 10.00 -> **3.00 / 15.00**, now marked deprecated 2025-09-15 with `command-r-plus-08-2024` as the replacement;
  `mistral-large-4` 0.68 / 2.09 -> **0.70 / 2.10**; `llama-4-maverick` 0.1875 / 0.6525 -> **0.35 / 1.00** (the one host the reference
  aggregator still lists). Amazon Nova, Azure (existing rows), DeepSeek, Qwen, Perplexity and OpenAI rows that are still listed are
  unchanged. A caller that priced those three ids sees the new numbers.
- **xAI prices re-read against the vendor on 2026-12-01; no price moved.** The Grok 4.7 / 4.6 / 4.5 / 4.3 / 4.20 rows and their 200K
  tiers match the models page and the API's model endpoint. `grok-build-0.1` and `grok-code-fast-1` are no longer listed or served
  by the vendor (the endpoint answers 404 for both); their rows stay for pricing past usage, unverified since 2026-09-23.
- **GPT-5.6 Sol is priced at its list rate again: 5.00 / 30.00, cached 0.50, 30-minute cache write 6.25.** The promotional
  4.00 / 20.00 / 0.40 / 5.00 has ended on the vendor's price list (read 2026-12-01); above 272K prompt tokens the band is
  10.00 / 45.00, cached 1.00, write 12.50 (was 8.00 / 30.00 / 0.80 / 10.00). Batch, Flex and Fast keep their 0.5 / 0.5 / 2x
  multipliers. Every other OpenAI per-token row was compared with the list the same day and is unchanged. `azure-gpt-5.6-sol` is
  unchanged: Azure's own meters still read 4.00 / 20.00 (Retail Prices API, Global Standard, 2026-12-01).

### Fixed
- **GPT-4.1, GPT-4.1 mini, GPT-4o, GPT-4o mini, o3 and GPT-5.3 Codex price the service tiers the vendor lists for them.** Their rows
  had no service-tier multipliers, so a cost asked for `ServiceTier.Fast` or `Batch` returned `null` although the vendor publishes
  those rates. Fast is now 1.75x (GPT-4.1, GPT-4.1 mini, o3), 1.7x (GPT-4o), 5/3 (GPT-4o mini) and 2x (GPT-5.3 Codex); Batch 0.5x for
  the first five; Flex 0.5x for o3. Tiers the vendor does not list for a model still return `null`.
- **Breaking: a dated or newer id is no longer priced as a shorter model family.** A month-year snapshot (`command-r-plus-04-2024`,
  `command-a-03-2025`, `command-r7b-12-2024`) was read as a new version: the first was priced as `command-r` (0.50 / 1.50 instead of
  3.00 / 15.00), the third likewise, and the second had no price. All now resolve to the model they are a snapshot of. And when a
  longer family refuses an id for naming a further version or a variant, a shorter prefix alias no longer takes it: `command-r-plus-2`
  returns `null` where it returned Command R. Migration: treat `null` as "price unknown"; add a custom row if you need the old guess.

## [0.17.0] - 2026-11-23

### Added
- **Gemini 4 Neon** (`gemini-4-neon`, 1M context, 65K output): $3.00 / $15.00 per 1M tokens (thinking included), cached input $0.15 (implicit caching only); Batch and Flex 0.5x,
  Priority (Fast) 1.8x ($5.40 / $27.00); Google Search and Maps grounding $14 / 1,000. The vendor serves the id and the pricing page lists it with no dated change; before, it had
  no row, so it was unpriced.
- **OpenAI GPT-6.2 Sol** (`gpt-6.2-sol`, 1.05M context, 128K output): $2.00 / $10.00, cached input $0.10, cache write $2.50 (30-minute); above 272K input $4.00 / $15.00
  (cached $0.20, write $5.00). **GPT-6.2 Astra** (`gpt-6.2-astra`): $8.00 / $40.00, cached input $0.40, cache write $10.00; above 272K input $16.00 / $60.00 (cached $0.80,
  write $20.00). Batch 0.5x and Fast 2x as the pricing page lists them; the page has no Flex row for either, so the rows carry no Flex multiplier, and the Ultrafast tiers
  are not modelled. Before, both ids were served by the vendor and had no row, so they were unpriced.
- **Gemini 4 Hydrogen** (`gemini-4-hydrogen`, 1M context): $1.50 / $7.50 per 1M tokens (thinking included), cached input $0.075 (implicit caching only); Batch and Flex 0.5x, Priority (Fast) 1.8x ($2.70 / $13.50); Google Search and Maps grounding $14 / 1,000; no scheduled price change is listed for it. Served by the vendor and absent from the catalog until now. The vendor page does not state its modalities, structured-output support or a max-output figure, so the row declares only tool calling (the page bills function declarations) and automatic caching and leaves the rest at the catalog defaults until a refresh reads them.
- **Gemini 4 Carbon** (`gemini-4-carbon`, 1M context, 65K output): the same rates as Gemini 4 Argon - $2 / $10 per 1M tokens, cached input $0.10,
  through 2026-11-30, and $4 / $20 / $0.20 from 2026-12-01 (a scheduled price); Google Search and Maps grounding $14 / 1,000. Served by the vendor and
  absent from the catalog until now.
- **Anthropic Claude Fable 5.2** (`claude-fable-5-2`): $8.00 / $40.00, cached input $0.20 (0.025x), cache write $10.00 (5m) / $16.00 (1h), 1M context, 128K output; Batch 0.5x, Fast mode 2x ($16 / $80), US data residency 1.1x. Before, the id had no row and was unpriced (the dateless id is its own pinned snapshot; a dated suffix resolves to this row, not to Fable 5 or 5.1). Source: the vendor price page and models overview, read 2026-11-10; the Anthropic file's `lastUpdated` is 2026-11-10.
- **OpenAI GPT-6.1 Terra** (`gpt-6.1-terra`): $1.00 / $5.00, cached input $0.05, cache write $1.25, 1.05M context; above 272K
  input $2.00 / $7.50 (cached $0.10, write $2.50). Before, the id had no row and was unpriced.

### Fixed
- **`gpt-4o-2024-05-13` is priced $5.00 / $15.00** (its own row), as the price page lists it. Before, the dated id fell under the
  `gpt-4o` prefix and was priced as the current GPT-4o ($2.50 / $10.00) — half the cost. The rest of the OpenAI file was
  re-read against the page on 2026-10-28 (every standard text-token row, the realtime and audio text rates, Codex 5.3,
  embeddings, TTS and transcription): no other difference.

### Changed
- **Gemini 4 Argon is also priced for Flex (0.5x) and Priority (`ServiceTier.Fast`, 1.8x)**, as the vendor lists them for both Gemini 4 models;
  the row carried only Batch. The Google file was re-read against the pricing page on 2026-11-11 (input, output and cached input of every
  model of the file that the page lists, the 2026-12-01 and 2027-01-01 increases included): no other price changed. `gemini-3.7-flash`, `gemini-3.5-flash` and the
  Gemini 2.0 / 1.5 rows are no longer on the page and were not re-checked.
- **The Anthropic file was re-read against the pricing page on 2026-10-28** (base input, 5-minute cache write, cache read and output
  for every model the page lists, Haiku 5.5's over-100K band included): no price changed; the file's `lastUpdated` moves with it.
  The legacy Claude 3 rows the page no longer lists were not re-checked.
- **The xAI file was re-read against the models page on 2026-10-28** (every Grok row: input, cached input, output and the rates
  at 200K prompt tokens and above): no price changed; the file's `lastUpdated` moves with it.

## [0.16.0] - 2026-10-25

### Added
- **Perplexity Sonar on the Agent API** (`perplexity/sonar`): $0.25 / $2.50, cached input $0.0625. Before, the id had no row
  and was unpriced.
- **The Sonar chat-completions models report `Deprecated`** — `sonar`, `sonar-pro`, `sonar-reasoning-pro` and
  `sonar-deep-research` from 2026-09-27 (Perplexity ended support; requests are still served, reformulated as Agent API
  requests), `sonar-reasoning` from 2025-12-15. No `ReplacementModelId`: Perplexity maps them to Agent API effort levels, not
  to a model. Their rates are unchanged.

### Changed
- **Llama 4 Maverick is $0.1875 / $0.6525** (was $0.20 / $0.80): the host the row followed no longer serves it; the figure is
  now the lowest listed host rate (still marked `PriceSource.ThirdParty`). Llama 4 Scout re-checked, unchanged ($0.10 / $0.30).

## [0.15.0] - 2026-10-20

### Added
- **Azure GPT-6.1 Sol, GPT-6 Sol and GPT-6 Luna** (`azure-gpt-6.1-sol` · `azure-gpt-6-sol` · `azure-gpt-6-luna`, Global standard): the
  OpenAI rates — $2 / $10 (cached $0.10 · $0.20), Luna $0.10 / $0.50 — with their long-context tier over 272K and cache writes.
- **Mistral Large 4** (`mistral-large-4`, also `mistral-large-4-0`): $0.68 / $2.09, cached input $0.07, 1M context — Mistral's
  current sale price (list $1.36 / $4.18). Before, the id fell under the `mistral-large` alias and was priced as Mistral Large 3
  ($0.50 / $1.50).
- **Codestral Embed** (`codestral-embed`, embedding): $0.15 input. Before, `codestral-embed-2505` fell under the `codestral` alias
  and was priced as the chat model ($0.30 / $0.90).
- **Qwen3.7 Max** (`qwen3.7-max`): $2.50 / $7.50, and **Qwen3.6 Plus** (`qwen3.6-plus`): $0.50 / $3.00 up to 256K input,
  $2.00 / $6.00 above (Model Studio, international).

### Fixed
- **A family alias no longer prices a newer version of the family.** An alias ending in a family name (`mistral-large`,
  `codestral`) matched any id that went on with a version number — `mistral-large-5` was priced as Mistral Large 3. One or
  two digits after a hyphen or underscore (ending the id or followed by a separator) now read as a version the catalog does
  not know, the rule aliases ending in a number already followed; a snapshot date (`-2512`) or a size (`-17b`) still matches.
  `grok-code-fast-1` keeps resolving through an exact alias.

### Changed
- **`command-r` is marked deprecated** (`DeprecationDate` 2025-09-15, `ReplacementModelId` `command-r-08-2024`) and named
  «Command R (03-2024)»: Cohere's alias resolves to the March 2024 model, whose legacy price ($0.50 / $1.50) the row keeps.

## [0.14.0] - 2026-10-20

### Added
- **Grounding with Google Maps has a fee on the ten Gemini models that offer it** (tool `google_maps`): Gemini 2.5 Pro,
  Flash and Flash-Lite $25 / 1,000 grounded prompts (one fee per request, like their Search grounding); Gemini 3 and newer
  $14 / 1,000 search queries (per query). A map-grounded request was priced as unknown before.
- **A time-of-day tier can be limited to days of the week** (`PricingTier.DaysOfWeekUtc`, JSON `daysOfWeekUtc`;
  `PricingTierContext.CallDayUtc`). The unified `CalculateCost(TokenCounts, CostContext)` reads the day from
  `CostContext.Date`; a call whose day is unknown still pays the tier.

### Fixed
- **DeepSeek charges peak rates on weekdays only.** Its peak windows (01:00–04:00 and 06:00–10:00 UTC) apply Monday to
  Friday; the catalog applied them every day, so a weekend call in those hours was priced at double the rate. Chinese
  public holidays (also off-peak) are not modelled and still price at peak.
- **A long cached prompt on OpenAI and Azure GPT-5.6 / GPT-6 models is priced at the long-context cache-write rate.** Their
  long-context tiers (over 272K input tokens) stated no cache-write price, so cache writes fell back to the short-context
  rate — half the vendors' long-context price (e.g. `gpt-6-astra` $12.50 instead of $25.00 per 1M).
- **The package links to the repository as its project site** (`PackageProjectUrl`) — its nuget.org page had no project link.

## [0.13.1] - 2026-10-14

### Added
- **Gemini 4 Argon** (`gemini-4-argon`, 1M context, 64K output, thinking): $2 / $10 per 1M tokens, cached input $0.10,
  through 2026-11-30, and $4 / $20 / $0.20 from 2026-12-01 (a scheduled price); Batch at half; Google Search grounding
  $14 / 1,000 queries. Implicit caching only, so no storage rate. Served by the vendor and absent from the catalog until now.

## [0.13.0] - 2026-10-13

### Fixed
- **A Gemini 2.5 request that ran several Google Search queries is charged one grounding fee.** Gemini 2.5 bills Search
  grounding per grounded prompt ($35 / 1,000), Gemini 3 per search query ($14 / 1,000); `CalculateCost` multiplied both by
  the number of calls, so a 2.5 request with three queries cost three fees. The 0.9.0 entry below calls both prices «per
  1,000 grounded prompts» — the 3.x price is per query.

### Changed
- **Breaking** — **a tool fee says what it counts.** `ToolCallPrice.Unit` (`ToolFeeUnit.Call` — every call the response
  reports, the default; `ToolFeeUnit.Request` — once per request that used the tool), and `PricePerThousandCalls` is
  renamed `PricePerThousand`. `CalculateCost` applies the unit; `TokenCounts.ToolCalls` stays the count the response
  reports. Migration: read `PricePerThousand` instead of `PricePerThousandCalls`; a fee you build yourself is per call
  unless you set `Unit`.

## [0.12.0] - 2026-10-12

### Added
- **Embedding models are priced.** `text-embedding-3-small` ($0.02 / 1M input), `text-embedding-3-large` ($0.13) and
  `text-embedding-ada-002` ($0.10) for OpenAI, `gemini-embedding-2` ($0.20 text; image, audio and video input in `ModalityPrices`;
  Batch half price) for Google. They are `ModelType.Embedding` rows: `GetByType(ModelType.Embedding)` lists them and
  `CalculateCost(inputTokens, 0)` prices them.

### Changed
- **Exact lookup finds the vendors' undated Claude aliases.** `FindModelMatch("claude-sonnet-4-5", AliasMatchType.Exact)` (and
  `claude-haiku-4-5`, `claude-opus-4-5`) returned `null` and reached its row only through the Contains pass; `claude-3-5-sonnet-latest`,
  `claude-3-5-haiku-latest` and `claude-3-opus-latest` are exact too. A test now requires every dated exact alias's undated name to
  resolve exactly to the same row.
- **Breaking** — the Claude 4.5 rows' `ModelId` is the vendor's name: `claude-sonnet-4-5`, `claude-haiku-4-5`, `claude-opus-4-5` (were
  `claude-4-5-sonnet`, `claude-4-5-haiku`, `claude-4-5-opus`). Looking up the former ids still resolves exactly; code that compares
  `ModelInfo.ModelId` with them must use the new names.
- **The nuget.org «Release Notes» of every package link to the GitHub release of its version**, whose notes are this CHANGELOG's section for that version.

## [0.11.0] - 2026-10-10

### Added
- **OpenAI realtime, audio, speech and transcription models.** `gpt-realtime-2.1`, `gpt-realtime-2.1-mini`,
  `gpt-realtime-2`, `gpt-realtime-1.5`, `gpt-realtime-mini`, `gpt-realtime` (text rate plus audio and image input,
  audio and image cache-read and audio output as modality prices), `gpt-audio-1.5`, `gpt-audio-mini`, `gpt-audio`,
  `gpt-4o-mini-tts` (`TextToSpeech`, output = audio), `gpt-4o-transcribe`, `gpt-4o-mini-transcribe` and
  `gpt-4o-transcribe-diarize` (`SpeechToText`), from OpenAI's pricing and model pages (2026-10-10).

### Changed
- **Breaking: a speech, transcription, search, realtime or image id no longer resolves to the chat model whose name it
  contains.** `gpt-4o-audio-preview`, `gpt-4o-realtime-preview`, `gpt-4o-mini-tts`, `gpt-4o-transcribe` and
  `gpt-4o-search-preview` matched `gpt-4o` / `gpt-4o-mini` through their `contains` aliases and were priced as chat
  output. A fuzzy match is now not taken when the rest of the id names a variant (`audio`, `realtime`, `tts`, `transcribe`,
  `search`, `image`, `embedding`, `live`, `translate`, `moderation`); such an id resolves only by a row or alias of its own
  and is otherwise unknown (`null`). Migration: register those models with `CostCalculator.RegisterModel` if you price them.

### Fixed
- **The catalog loads in applications that disable reflection-based JSON** (Native AOT, trimmed or file-based apps):
  `ModelCatalog` threw `TypeInitializationException` there. The embedded catalog is now read with source-generated
  metadata, and the package is marked `IsAotCompatible`.

## [0.10.0] - 2026-10-10

### Added
- **Explicit-cache storage cost.** `ModelInfo.CacheStoragePricePerMillionPerHour` and
  `CalculateCacheStorageCost(cachedTokens, storedFor, date)` price keeping tokens in an explicit prompt cache, apart from
  the requests that read it (linear in the time; service tiers and regions do not apply). `ScheduledPrice` carries a
  storage change. Filled for Gemini from Google's pricing page (2026-10-10): 3.8 Flash and 3.6 Flash $0.50 per 1M tokens
  per hour ($1.00 from 2027-01-01), 3.1 Pro Preview and 2.5 Pro $4.50, 3.5 Flash-Lite, 3.1 Flash-Lite, 3 Flash Preview,
  2.5 Flash and 2.5 Flash-Lite $1.00.
- **Per-token modality prices.** `ModelInfo.ModalityPrices` (`ModalityPrice`: `TokenModality` × `TokenUse` Input /
  CacheRead / Output) and `TokenCounts.InputTokensByModality` / `CacheReadTokensByModality` / `OutputTokensByModality` —
  breakdowns of the totals, as vendors report them. `CalculateCost(TokenCounts, CostContext)` prices the tokens of a
  modality the model prices apart at that rate (before service-tier and regional multipliers); a breakdown larger than its
  total throws. Filled from Google's pricing page (2026-10-10): audio input / audio cache read on Gemini 2.5 Flash
  (1.00 / 0.10), 2.5 Flash-Lite (0.30 / 0.03), 3 Flash Preview (1.00 / 0.10) and 3.1 Flash-Lite (0.50 / 0.05).
- **Gemini image and speech models.** `gemini-nano-banana-2.1`, `gemini-3.1-flash-image` (deprecated 2026-10-06),
  `gemini-3.1-flash-lite-image` and `gemini-3-pro-image` (`ImageGeneration`, image output 30 – 120 per 1M tokens), and
  `gemini-3.8-flash-tts`, `gemini-3.8-flash-lite-tts` (with their 2027-01-01 rates), `gemini-3.1-flash-tts-preview`,
  `gemini-2.5-flash-preview-tts`, `gemini-2.5-pro-preview-tts` (`TextToSpeech`, output = audio). These ids used to match
  the chat model whose name they contain and were priced as chat output.
- **Google model lifecycle.** From Google's deprecations page and changelog (2026-10-10): `gemini-3.5-flash` deprecated
  2026-10-08 for `gemini-3.6-flash`; `gemini-3.7-flash` → `gemini-3.8-flash` and `gemini-3-flash-preview` →
  `gemini-3.6-flash` as replacements; `gemini-3.1-flash-lite` shuts down no earlier than 2027-05-07 (`gemini-3.5-flash-lite`);
  `gemini-3-pro-preview`, `gemini-3.1-flash-lite-preview`, `gemini-2.0-flash(-lite)` and `gemini-1.5-pro/flash` carry
  their past shutdown dates and report `Retired`.

### Removed
- **Breaking: `ModelInfo.ImageInputPrice` and `AudioInputPricePerSecond`.** No catalog row set them and no calculation read
  them. Migration: per-token modality rates are in `ModalityPrices`; a per-image or per-second price of your own belongs in
  your own data.

## [0.9.0] - 2026-10-10

### Added
- **One cost calculation per request.** `ModelInfo.CalculateCost(TokenCounts, CostContext)` prices uncached input, cache
  reads, cache writes by lifetime (`CacheWriteTokenCount(Ttl, Tokens)`), output and server-side tool calls together, in
  this order: the rates of `CostContext.Date` (`AsOf`) → the long-context or time-of-day tier → the
  `CostContext.ServiceTier` multiplier → the `CostContext.Region` multiplier → per-call tool fees.
  `CostContext.At(instant)` sets the date and time of day from one timestamp. A service tier the model is not offered at,
  or a tool with no fee, gives `null` — an unknown price, not the standard one.
- **Service tiers, data residency and server tool fees.** `ModelInfo.ServiceTierMultipliers` (`ServiceTier.Batch` /
  `Flex` / `Fast`), `RegionalMultipliers` and `ToolCallPrices`, with `TokenCounts.ToolCalls` keyed by the vendor's tool
  name. Filled from the vendors' pricing pages (2026-10-10): OpenAI gpt-5 – gpt-6 families Batch/Flex 0.5x, Fast 2x
  (gpt-5.5 2.5x, gpt-5-mini 1.8x, none for the nano models), Pro models Batch 0.5x, `web_search` $10 and `file_search`
  $2.50 per 1,000 calls; Anthropic Batch 0.5x, fast mode 2x on Opus 5.5 / 5 / 4.8, `inference_geo: "us"` 1.1x on Claude
  4.6 and later, `web_search` $10 per 1,000; Gemini `google_search` $14 (3.x) and $35 (2.5) per 1,000 grounded prompts.
- **Tiers carry cache-write prices.** `PricingTier.CacheWritePricePerMillion` and `CacheWritePrices`; Claude Haiku 5.5's
  over-100K tier has its 5-minute and 1-hour write prices.
- **Gemini long-context tiers and cache-read prices.** Gemini 2.5 Pro (over 200K: input 2.50, output 15.00, cache read
  0.25) and 3.1 Pro Preview (4.00 / 18.00 / 0.40); cache-read prices for 2.5 Pro, 3.1 Pro Preview, 3 Flash Preview,
  2.5 Flash and 2.5 Flash-Lite (Google pricing page, 2026-10-10).
- **Per-provider freshness.** `ModelCatalog.GetLastUpdated(providerName)`.
- **A calculator that does not guess a self-hosted model.** `CostCalculator.Default(AliasMatchType maxFuzziness)` bounds
  how an unregistered id is matched against the catalog.

### Changed
- **Breaking: `ICostCalculator` has a new member**, `CalculateCost(string modelId, TokenCounts usage, CostContext context)`.
  Migration: an implementation of the interface adds it — delegating to `GetModel(modelId)?.CalculateCost(usage, context)`
  is the built-in behaviour.
- **A tier is decided by the request's prompt length.** `PricingTierContext.ContextLengthTokens` is documented as every
  input token, cache reads and writes included — the vendors' rule — not «prompt + expected completion». The calculation
  did not change; a caller that added the expected completion should pass the prompt length alone.

## [0.8.0] - 2026-10-09

### Added
- **Model lifecycle.** `ModelInfo.DeprecationDate`, `RetirementDate` and `ReplacementModelId`, with
  `GetLifecycleStatus(asOf)` → `Active` / `Deprecated` / `Retired` computed from the dates. Filled for Anthropic
  (10 models) and OpenAI (18) from the vendors' deprecation pages — e.g. `claude-sonnet-4-5` retires 2026-11-30 for
  `claude-sonnet-5-5`, `gpt-4`/`o1`/`o4-mini` on 2026-10-23.
- **Cache-write prices per cache lifetime.** `ModelInfo.CacheWritePrices` and `GetCacheWritePrice(ttl)`, and a
  `CalculateCost(..., cacheWriteTtl)` overload. Every Anthropic model carries its 5-minute and 1-hour write prices
  (1-hour = 2x input).
- **Announced price changes.** `ModelInfo.ScheduledPrices` and `AsOf(date)`, which returns the model with the rates in
  effect on a date. Gemini 3.8/3.7/3.6 Flash carry their 2027-01-01 rates (input 1.50, output 7.50, cache read 0.15).

### Fixed
- **Claude Sonnet 5.5 cache reads cost 0.10 per MTok**, not 0.20 (0.05x input, per Anthropic's pricing page).

### Documentation
- How reasoning tokens are billed and counted per vendor (Gemini reports them apart from candidate tokens).

## [0.7.10] - 2026-10-08

### Added
- **Claude Haiku 5.5** (`claude-haiku-5-5`, 1M context, 128K output): $0.10 / $0.50 per 1M tokens when the prompt is
  100K tokens or fewer, $0.50 / $2.50 above that (a `ContextLength` pricing tier from 100,001 tokens); cache read
  $0.01 ($0.05 above 100K), cache write $0.125. Served by the vendor and absent from the catalog until now.

## [0.7.9] - 2026-10-05

### Changed
- **The packages now carry the LICENSE text**, so an application that redistributes them can ship the MIT notice
  from the package itself.

### Fixed
- **Fuzzy matching no longer crosses a version token: an unknown newer id resolves to nothing instead of to the older
  model whose alias it contains.** `claude-sonnet-5-5` used to match the `claude-sonnet-5` row through its `contains`
  alias and was priced and described as that model. An alias that ends in a version number no longer matches an id that
  continues the number (`-5`, `.5`, a further digit); snapshot and deployment suffixes (`-20250929`, `-2025-08-07`,
  `-0309`, `-latest`, `-v1`) still match.

### Added
- **Claude Sonnet 5.5** ($2 / $10, cache read $0.20, adaptive thinking optional) and **GPT-6.1 Sol** ($2 / $10, cached
  input $0.10; above 272K input tokens $4 / $15 / $0.20) — both served by the vendors, neither in the catalog.
- **GPT-5.1, GPT-5.2, GPT-5.2 Pro, GPT-5 Pro, o1-pro and Gemini 3.1 Flash-Lite (GA)** from the vendors' price pages, and
  `grok-4.20-multi-agent-0309` as an exact alias of Grok 4.20 (same rates). All served today; before this release
  `gpt-5.1`/`gpt-5.2` were priced as GPT-5 by a fuzzy alias, and the Pro rows were absent.

## [0.7.8] - 2026-09-24

### Fixed
- **GPT-5.6 Sol cache writes are $5.00 per 1M** (1.25 × its $4 input). The row carried the key twice — the new rate
  was added above the old $6.25 instead of replacing it, and the loader kept the last one. GPT-5.6 Terra and Luna had
  the same duplicate with equal values. The catalog loader now rejects a key written twice
  (`AllowDuplicateProperties = false`), so this cannot recur silently.

- **OpenAI GPT-5.4, GPT-5.4 Pro, GPT-5.5, GPT-5.5 Pro and GPT-5.6 Sol/Terra/Luna now carry the long-context band.**
  Above 272K input tokens OpenAI bills the whole request at 2× input and cached input and 1.5× output; these rows had
  no band, so a long prompt was priced at the short-context rate. GPT-5.6 Sol stays at $4 / $20 — OpenAI's promotional
  price "at least through November 21, 2026" (it was $5 / $30 before 2026-08-21).

### Added
- **Azure GPT-5.4, GPT-5.4 Pro, GPT-5.4 mini, GPT-5.4 nano, GPT-5.5, GPT-5.6 Sol/Terra/Luna and GPT-6 Astra**, from the
  Azure Retail Prices API (Global Standard; Data Zone is 1.1×), flagged `Official`. Before, these ids fell under the
  `azure-gpt-5` prefix and were priced as GPT-5 ($1.25 / $10). Each has Azure's long-context band from 272K prompt
  tokens (Azure states the threshold for GPT-5.4; the others use the same 272K as OpenAI's list for these models).
  Cache writes on the long band are not expressible per tier and bill at the short-band rate.

### Not added (still unpublished by the vendor)
- Azure GPT-6 Sol and Luna (Azure: "in processing for publishing"). Azure GPT-5.5 Pro: Azure has no meter for it
  (Retail Prices API, 2026-09-24), so `azure-gpt-5.5-pro` resolves to the GPT-5.5 row. Amazon Nova 2 Pro and Omni (priced in the AWS Price
  List, but not announced as generally available on Bedrock). Perplexity Agent API models (no context window
  published per model; the Sonar API ends 2026-09-27, its rows stay for past usage).

## [0.7.7] - 2026-09-23

### Changed
- **Amazon Nova, Azure and Qwen prices now come from the vendors' own price lists**, and their rows are flagged
  `PriceSource.Official` (they were `ThirdParty`). Sources: the AWS Price List API (Bedrock offer), the Azure Retail
  Prices API (Foundry Models, Global Standard meters) and the Model Studio pricing page (International).
- **Qwen corrected.** `qwen-max` (now the legacy Qwen Max) is $1.60 / $6.40 with a 128K context; it was $0.78 /
  $3.90 and 262K. `qwen-plus` is $0.40 / $1.20 up to 256K prompt tokens and $1.20 / $3.60 above (it was $0.26 /
  $0.78). `qwen3-max*` ids no longer fall under `qwen-max`: they have their own row.
- **Meta Llama: Maverick output is $0.80** (was $0.696, from no traceable source). Meta hosts no token API; the rows
  follow DeepInfra's list price and stay flagged `ThirdParty`.
- **Cohere: Command A is flagged `ThirdParty`.** Cohere's pricing page no longer lists it.
- Azure `gpt-35-turbo` is $0.55 / $1.65 (regional meter, it has no Global Standard price).

### Added
- Qwen3 Max (with its 32K and 128K prompt-length bands), Qwen3.8 Max, Qwen3.7 Plus (256K band), Qwen3.8 Flash,
  Qwen Flash (256K band).
- Azure GPT-5 mini, GPT-5 nano, GPT-5 pro, GPT-5.1, GPT-5.2.
- Cohere `command-r-08-2024` ($0.15 / $0.60) and `command-r-plus-08-2024` ($2.50 / $10.00). The `command-r` and
  `command-r-plus` ids, retired on 2025-09-15, keep their last rows for past usage.
- Cache-read rates for every Amazon Nova model and for Azure GPT-4o, GPT-4.1 (all three sizes) and o4-mini.

## [0.7.6] - 2026-09-23

### Added
- **Claude Opus 5.5 (`claude-opus-5-5`) is in the catalog at its published rates** — $4 input / $20 output
  per MTok, $5 cache write, $0.20 cache read (0.05x input), 1M context, 128K output, reasoning always on.
  Before this, the id (and platform-prefixed forms such as `anthropic.claude-opus-5-5`) matched the
  `claude-opus-5` alias and was priced as Opus 5 ($5 / $25).
- **GPT-6 Sol (`gpt-6-sol`, $2 / $10) and GPT-6 Luna (`gpt-6-luna`, $0.10 / $0.50)**, each with the
  published long-context band (past 272K prompt tokens: 2x input and cache read, 1.5x output).
- **Grok 4.7 (`grok-4.7`, $2 / $6, cache read $0.50)** with its 200K-token band ($4 / $12).
- **DeepSeek V4.1 Flash (`deepseek-flash`, off-peak $0.15 / $0.60, cache read $0.003)** with its peak
  windows ($0.30 / $1.20).
- **Ministral 3 (3B / 8B / 14B) and GLM-5.3 on Mistral (`zai-glm-latest`, $1.40 / $4.40).**
- Cache-write rates for GPT-6 Astra/Sol/Luna and GPT-5.6, and cache-read rates on every xAI long-context band.

### Changed
- **Ids a vendor now serves as another model resolve to that model and its price.** xAI answers
  `grok-4`, `grok-4-0709`, `grok-4-latest`, every `grok-3*` id, `grok-4-fast` (`-reasoning` /
  `-non-reasoning`) and `grok-4-1-fast*` as Grok 4.3 ($1.25 / $2.50; the old rows said $3 / $15 for
  `grok-4` and `grok-3`), and `grok-code-fast-1` as Grok Build 0.1. DeepSeek bills `deepseek-v4-flash` as
  V4.1 Flash. Those rows are gone; looking the ids up returns the serving model. Ids that can no longer
  be called at all keep their last row (the catalog also prices past usage).
- **The dotted `grok-4.1-fast*` rows and `grok-4-fast-thinking` are gone and do not resolve.** xAI answers
  those names with not-found (its ids are hyphenated, `grok-4-1-fast-*`), so no model was ever priced
  under them.
- Context windows corrected to the vendor pages: Mistral Medium 3.5 and Small 4 (256K), Codestral (128K),
  Devstral (256K), Magistral (128K), Sonar Deep Research (128K). `devstral-latest` now resolves to Devstral 2.

## [0.7.5] - 2026-09-15

This file starts at 0.7.5. Changes in earlier releases were not recorded here; the commit history is
the record for them.
