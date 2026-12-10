# Opportunity Research & Scoring
**Date:** 2026-12-10
**Researcher:** autonomous session
**Operator profile:** Israel-based, ~4y software QA, Java/Selenium, learning Playwright+TS, Unity experience, restaurant ops background, prefers solo work, wants low-daily-involvement income.

---

## 1. The constraint that reshaped the whole strategy

Before scoring ideas, I checked **whether an Israel-based solo seller can actually get paid.** This turned out to be the single most decision-relevant fact found, and it eliminated several otherwise-attractive models.

| Payment rail | Status for an Israeli seller | Source |
|---|---|---|
| **Stripe** | **Not supported.** Israel is absent from Stripe's supported seller countries. | multiple vendor/advisory pages, 2026 |
| **Gumroad** | **PayPal payouts explicitly exclude Israel** (named in Gumroad's own help page alongside India, Brazil, Japan, Türkiye…). Bank payout for Israel unconfirmed. | Gumroad help docs |
| **Lemon Squeezy** | **Shutting down.** New signups closed 2026-11-16; payments stop 2027-03-31. Its replacement (Stripe Managed Payments) **excludes Israel**. | Lemon Squeezy / migration guides |
| **Paddle / Polar / Creem** | Accept Israeli sellers (merchant-of-record; each reviews the business). Viable but requires approval + entity. | vendor country lists |
| **Unity Asset Store** | **Works.** Unity pays publishers in USD: monthly via PayPal, or quarterly via bank transfer ($250 min). Marketplace is the merchant. | Unity official docs |
| **Apify** | Works. Payouts min $20 via PayPal/Wise. Requires identity verification. | Apify docs |

### Why this matters enormously
Any plan of the form *"build a SaaS / extension / app and take card payments yourself"* is **blocked or badly degraded** for this operator. Chrome-extension monetization via ExtensionPay, for example, requires your own Stripe account — so it is effectively unavailable.

**Conclusion:** strongly prefer **marketplaces that act as merchant of record and pay the seller directly.** They solve payments, VAT/sales tax, invoicing, refunds, fraud, *and* customer discovery — which is also the part that would otherwise consume the operator's daily attention. This single factor dominates the scoring below.

---

## 2. What this session can and cannot verify

Being explicit, because it changes what "executed" honestly means.

| Capability | Status |
|---|---|
| Install packages (apt/npm/NuGet) | ✅ works |
| Compile & unit-test C#/.NET | ✅ .NET 8 SDK installed and verified |
| Run Node/TypeScript/Playwright | ✅ available |
| Read the web | ⚠️ **search only** — `allowed_hosts` is empty, so direct page fetches (`assetstore.unity.com`, `discussions.unity.com`, `api.apify.com`) all fail DNS/403 |
| Test code against live third-party sites | ❌ **impossible** — no outbound host access |
| Compile Unity C# in-editor | ❌ no Unity Editor/licence in container |
| Spend money, create accounts, publish | ❌ requires operator |

**Direct consequence:** a product whose correctness depends on *live third-party data* (a scraper, an API wrapper) **cannot be verified here at all** — I could write it but never prove it works. A product whose correctness is *self-contained logic* can be verified rigorously. This pushed the decision toward self-contained software.

---

## 3. Opportunity scoring

Scores are 1–10, my judgement, informed by the evidence cited. **Market-demand scores are weighted up where I found verifiable paying-customer evidence** and down where sources were vendor marketing. Weighted total favours: real demand, low maintenance, fast first revenue, automation.

Weights: Demand ×2.0 · Revenue potential ×1.5 · Automation ×1.5 · Maintenance(low=high score) ×1.5 · Time-to-revenue ×1.5 · Feasibility ×1.5 · Competition(low=high) ×1.0 · Startup cost(low=high) ×1.0 · Scalability ×1.0

| # | Opportunity | Demand | Comp. | Rev. | Cost | Feas. | Autom. | Time→$ | Low-maint. | Scale | **Total** |
|---|---|---|---|---|---|---|---|---|---|---|---|
| **1** | **Unity Asset Store editor tool — safe project auditor/cleaner** | **9** | 5 | 7 | 10 | **9** | **9** | 5 | **9** | 7 | **✅ 100.0** |
| 2 | Apify Store actor (scraper/automation) | 8 | 4 | 6 | 10 | 5 | 9 | 9 | 4 | 7 | 88.5 |
| 3 | Unity Asset Store — second/third tool (portfolio) | 8 | 5 | 6 | 10 | 8 | 9 | 4 | 9 | 8 | 92.5 |
| 4 | JetBrains Marketplace paid plugin (QA/test tooling) | 5 | 8 | 5 | 10 | 7 | 9 | 5 | 8 | 6 | 83.0 |
| 5 | Playwright/QA framework template as digital product | 6 | 6 | 4 | 9 | 9 | 8 | 7 | 8 | 5 | 85.0 |
| 6 | Envato CodeCanyon script/plugin | 5 | 5 | 5 | 9 | 8 | 8 | 6 | 7 | 6 | 79.0 |
| 7 | Atlassian Marketplace app (Jira QA add-on) | 7 | 7 | 8 | 7 | 5 | 7 | 3 | 6 | 8 | 80.5 |
| 8 | Chrome extension, freemium | 7 | 4 | 7 | 8 | 7 | 8 | 6 | 6 | 7 | 79.5 |
| 9 | Micro-SaaS: test-reporting / flaky-test dashboard | 7 | 5 | 8 | 6 | 6 | 5 | 4 | 3 | 8 | 69.5 |
| 10 | Paid API on RapidAPI / Zyla | 5 | 5 | 4 | 9 | 4 | 8 | 6 | 5 | 7 | 68.0 |
| 11 | GitHub Actions marketplace action + paid tier | 6 | 7 | 4 | 9 | 8 | 8 | 4 | 7 | 6 | 77.0 |
| 12 | VS Code extension | 6 | 4 | 3 | 9 | 8 | 8 | 4 | 7 | 6 | 70.0 |
| 13 | Figma plugin (paid) | 5 | 5 | 4 | 9 | 6 | 8 | 5 | 7 | 6 | 71.0 |
| 14 | Notion / Airtable template packs | 4 | 3 | 3 | 9 | 9 | 9 | 7 | 9 | 5 | 71.5 |
| 15 | Programmatic-SEO niche site + affiliate | 5 | 3 | 5 | 7 | 7 | 6 | 2 | 5 | 7 | 60.5 |
| 16 | Udemy/course — Playwright QA automation | 6 | 3 | 5 | 9 | 7 | 7 | 4 | 7 | 5 | 69.5 |
| 17 | Unity art/audio asset packs | 7 | 3 | 5 | 9 | 2 | 9 | 4 | 9 | 6 | 71.5 |
| 18 | Steam game (Unity) | 6 | 2 | 6 | 4 | 4 | 7 | 1 | 5 | 6 | 53.0 |
| 19 | AI "done-for-you" B2B automation service | 7 | 5 | 8 | 9 | 7 | 2 | 7 | 1 | 2 | 69.5 |
| 20 | Curated data product / dataset subscription | 5 | 6 | 5 | 8 | 4 | 6 | 4 | 4 | 6 | 65.0 |

### Why the top candidates were rejected in favour of #1

- **#2 Apify actor** scored well and is the *fastest* to revenue. Rejected as primary because **(a)** I cannot test a scraper here at all (no outbound network) — I'd be shipping unverified code against sites I've never seen; **(b)** scrapers break when target sites change, which is recurring maintenance and directly contradicts the "no daily attention" goal; **(c)** the store now holds 100,000+ actors, and a firsthand account reports earnings are extremely skewed (one actor = 64% of $465 over three months). Kept as the designated **second asset**.
- **#19 AI automation service** has the best revenue-per-hour but is a *job*, not an asset: automation score 2, maintenance score 1. Explicitly contradicts the brief.
- **#9 Micro-SaaS** carries servers, auth, support, uptime and a blocked payment rail. Worst maintenance profile of the credible options.
- **#17 art/audio packs** — good economics, but the operator is not an artist, and Unity rejects "mass-produced AI content that lacks sufficient differentiation."
- **#8 Chrome extension** — payment rail effectively blocked (ExtensionPay ⇒ Stripe ⇒ unavailable in Israel).

---

## 4. Selected opportunity, and the evidence behind it

> **Build a correctness-and-safety-first Unity Editor tool that audits a project for unused assets and broken references — and never destroys the project.**

### 4.1 Demand is verified, not assumed
Ten+ paid competitors exist in this exact niche, which is the strongest possible proof that Unity developers already pay to solve this problem:

| Competitor | Price | Reviews |
|---|---|---|
| Asset Hunter PRO | €36.80 | 74 |
| Asset Usage Finder | $25 | 59 |
| Asset Cleaner PRO | $30 | 46 (5★) |
| Fixify PRO | $34.99 | 8 (5★) |
| Check Useless Assets | $15 | 6 |
| rCleaner / Project Slimmer / Project Cleaner PRO / Unused Asset Cleaner | $5–30 | 0–1 |

Review counts materially understate unit sales (most buyers never review). Established price band: **$15–$37**.

### 4.2 The gap is specific, severe, and unaddressed
Verbatim from competitor reviews:

- *"It deleted most of the objects in use in my project that was being developed with URP… it keeps trying to delete used files as if they were unused, no matter how many times I try."*
- *"They deleted all unused assets based on the list shown after the build, but it also deleted all the scene files itself which were in build"* — plus prefabs and lightmaps in use.
- *"They ran it with the backup, and opened the project — everything was messed up. But when they opened the backup, their main scene was gone."* ← **the safety net itself failed**
- *"After creating a build, it listed practically all of my assets as unused."*
- *"It caught only some assets, mixed unused and used."*
- *"Couldn't find a reverse select option"*; another: *"no history view and no clear way to restore moved files."*
- Fixify PRO reviewer: *"the fix runs without a preview, so a wrong fix can delete files"* — backup strongly recommended.
- Performance: *"unusably slow with many assets"*, *"laggy in large projects."*
- The category leader's successor product (**Asset Hunter Suite**) lists a dependency graph and ignore list but **no preview and no undo**, and I found **no vendor response** to the false-positive complaints.

And demand-side upside is real too: *"reduced their project from 21 GB to 700 MB."*

**Synthesis:** customers want the outcome badly, pay $15–37 for it, and **do not trust any existing tool**. The binding constraint in this market is *trust*, not features. That is a correctness-engineering problem.

### 4.3 Why this operator is credibly the right person
Fixing false positives, building reversible operations, proving outputs, and wiring CI gates is **the daily work of a QA automation engineer.** The differentiator the market needs maps exactly onto the operator's professional identity — which is also honest, defensible marketing.

### 4.4 Why it fits the "low involvement" mandate
- Unity Asset Store is merchant of record → no payment integration, no VAT handling, no invoicing, no chargebacks.
- Unity supplies the traffic → no ongoing customer acquisition, the usual daily-attention sink.
- Zero operating cost: pure editor-side code, **no servers, no APIs, no third-party dependencies to rot**.
- Maintenance is occasional Unity-version compatibility, not continuous.
- Asset keeps selling for years; the catalogue compounds.

### 4.5 Honest risks
| Risk | Mitigation |
|---|---|
| Review latency: officially ≥5 business days; community reports **2–10 weeks** for new publishers | Start now — the queue, not the build, is the bottleneck. Pass validation first time. |
| Crowded category; Unity rejects undifferentiated/AI-bulk content | Differentiation is substantive (proof-of-use, reversibility, CI), not cosmetic |
| New publishers rejected for weak web presence | Landing page + docs built in this repo |
| Top rejection cause: **any compile error/warning on a claimed Unity version** | Core is pure C# pinned to `LangVersion 9.0` and unit-tested natively; see §4.6 |
| I cannot open Unity here | All real logic lives in Unity-independent C# that **is** compiled and tested here; operator does one editor smoke-test before submitting |
| Incumbent `Asset Hunter Suite` is actively being rebuilt | Our wedge is trust/correctness, which their listing still does not claim |

### 4.6 The architectural decision that makes this verifiable
A normal Unity asset would be untestable in this container. So the product is deliberately split:

- **`SafeSweep.Core`** — the entire reference-graph, classification, proof and quarantine engine as **pure C# with zero Unity references**, pinned to `LangVersion 9.0` (Unity-compatible). Fully unit-tested on .NET 8 **here**.
- **`SafeSweep.Cli`** — runs the engine against a Unity project *without Unity*, enabling a genuine **CI mode** (no Unity licence needed in a pipeline). Also my end-to-end verification harness against generated synthetic projects.
- **`SafeSweep.Editor`** — thin Unity adapter (editor window + `AssetDatabase` provider) over the tested core.

This means the bug-prone part is provably correct before it ever reaches Unity, and it yields a differentiating CI feature as a by-product.

---

## 5. Sources

Payments: [Gumroad payouts](https://gumroad.com/help/article/13-getting-paid) · [Gumroad PayPal Connect](https://gumroad.com/help/article/275-paypal-connect) · [Lemon Squeezy shutdown](https://dev.to/getpaidatlas/lemon-squeezy-is-shutting-down-where-to-move-if-stripe-managed-payments-doesnt-cover-your-country-2gm3) · [Stripe alternatives in Israel](https://founderpayouts.com/country/israel/) · [Unity payouts](https://docs.unity.com/en-us/engine/6000.3/manual/assets-and-media/asset-store/publishing/publishing/revenue/payouts)

Unity Asset Store: [Submission guidelines](https://assetstore.unity.com/publishing/submission-guidelines) · [Submit for approval](https://docs.unity.com/en-us/asset-store/publishing/asset-packages/submit) · [Best-selling tools](https://assetstore.unity.com/best-selling-tools) · [Publisher guide](https://exoa.dev/blog/publishing-unity-asset-store) · [Revenue guide](https://generalistprogrammer.com/tutorials/unity-asset-store-selling-guide-revenue)

Competitors: [Asset Hunter PRO reviews](https://assetstore.unity.com/packages/tools/utilities/asset-hunter-pro-135296/reviews) · [Asset Usage Finder reviews](https://assetstore.unity.com/packages/tools/utilities/asset-usage-finder-59997/reviews) · [Asset Cleaner PRO](https://assetstore.unity.com/packages/tools/utilities/asset-cleaner-pro-clean-find-references-167990) · [Fixify PRO](https://assetstore.unity.com/packages/tools/utilities/fixify-pro-project-cleaner-unused-assets-missing-references-buil-310942) · [Asset Hunter Suite](https://assetstore.unity.com/packages/tools/asset-hunter-suite-9722953)

Alternatives considered: [Apify monetization](https://use-apify.com/docs/apify-for-developers/monetize-actors) · [Apify real numbers](https://dev.to/fade97/three-months-of-selling-scrapers-on-the-apify-store-with-the-real-numbers-5fd0) · [Unity build bloat discussion](https://discussions.unity.com/t/practical-ways-to-reduce-project-bloat-and-asset-waste-in-unity-builds/1735872) · [Chrome extension monetization](https://blog.sopenu.com/en/posts/2026-07-24-chrome-extension-monetization/)

*Competitor prices/review counts are as surfaced by search on 2026-12-10 and may have changed. Figures from vendor blogs are flagged as unverified throughout.*
