# Launch checklist

Everything that could be built without spending money or using your accounts is done.
What remains needs you. Ordered so the slowest thing (Unity's review queue) starts
as early as possible.

**Total cost to launch: $0.**

---

## Step 0 — The one thing I could not do (do this first)

I had no Unity Editor in the build environment, so the editor UI has **never been run
inside Unity**. The code is compiled against a transcribed copy of Unity's API at
Unity 2019.4's language level, with warnings as errors, so it will compile — but a
transcription can be subtly wrong, and I will not claim a thing is verified when it
is not.

1. Create (or open) a Unity project, 2019.4 or newer. A fresh empty project is fine.
2. Copy `unity/Assets/SafeSweep/` into the project's `Assets/` folder.
3. Wait for compilation. **The Console must be completely clean** — a single error or
   warning is the most commonly reported Asset Store rejection cause.
4. `Window → SafeSweep → Project Audit` → **Scan project**.
5. Confirm the window renders, the tabs work, and clicking an asset shows evidence.
6. Try it on a **copy** of a real project of yours. Check the Unused list for anything
   you recognise as actually used. If you find one, that is a priority bug — tell me
   the asset path and what references it.
7. Test the round trip: quarantine something, confirm it left `Assets/`, restore it,
   confirm it came back and nothing broke.

If anything fails to compile, send me the exact Console text and I will fix it.

---

## Step 1 — Publisher account (free)

1. Go to the Unity Asset Store publisher area and create a publisher profile.
2. Pick a publisher name. It appears on the listing — choose something you are happy
   to support software under.
3. Enable two-factor authentication. The payout profile requires it.

## Step 2 — Payout profile (free, but do it early)

Unity pays publishers in **USD**: monthly via PayPal, or quarterly by bank transfer
(reported ~$250 minimum, ~$20 fee). You must be the **Owner** of the Unity
Organization to create the payout profile.

This matters more than it sounds. While researching, I found that the usual
"just use Stripe" route is **closed to Israeli sellers**:

- Stripe does not support Israeli sellers.
- Gumroad explicitly excludes Israel from PayPal payouts.
- Lemon Squeezy closed to new sellers on 2026-11-16 and its replacement excludes Israel.

The Asset Store sidesteps all of that by acting as merchant of record: Unity collects
the money, handles VAT and refunds, and pays you. **Verify in the portal which payout
methods are actually offered for Israel before you rely on one**, and talk to an
accountant about declaring the income (עוסק פטור/מורשה thresholds). I am not able to
give tax advice.

## Step 3 — Publish the landing page (free)

Unity has rejected new publishers for lacking a professional web presence, so this is
not optional decoration.

```bash
# from the repository root, on your machine
git checkout claude/wizardly-carson-2dvxkd
```

Then in GitHub: **Settings → Pages → Build and deployment → Deploy from a branch**,
select this branch and the `/landing` folder — or copy `landing/index.html` to a
`docs/` folder on `main` if you prefer Pages' default.

Your URL will be `https://liav916.github.io/android-game-project/`.

Then edit `landing/index.html` and replace both `href="#" data-asset-store-link`
placeholders with the real Asset Store URL once the listing is live.

> Consider moving this to its own repository with a cleaner name
> (`safesweep` rather than `android-game-project`) before you link to it publicly.

## Step 4 — Build the package

1. Install **Asset Store Publishing Tools** from the Asset Store into your project.
2. Create a new package draft in the Publisher Portal.
3. Set the folder path to `Assets/SafeSweep`.
4. Fill the listing from `docs/01-ASSET-STORE-LISTING.md` (title, description, price,
   category `Tools → Utilities`, tags).
5. Upload the key images from `marketing/keyart/`. **Check the portal's current
   required sizes** and re-render if needed (`cd marketing && node render-keyart.js`).

## Step 5 — Run Unity's validator before submitting

The Asset Store Tools include a validator that reports likely rejection causes. Run
it and clear everything it finds. Known rejection causes to check:

- [ ] No compile errors **or warnings** on every Unity version you claim to support
- [ ] Documentation included — `Documentation/SafeSweep-Manual.md` ✔ (already present)
- [ ] No third-party assets needing licence files ✔ (zero dependencies, by design)
- [ ] Key art meets the portal's stated pixel sizes
- [ ] Publisher website set
- [ ] No links to other marketplaces anywhere in the package or listing
- [ ] Package contains no stray files (no `.git`, no OS junk, no quarantine folder)

Only claim Unity versions you have actually opened the package in. Claiming 2019.4
and shipping a compile error on 2019.4 is a rejection.

## Step 6 — Submit, then wait

Official guidance is **at least 5 business days**; community reports for new
publishers range from **2 to 10 weeks**. Contact support if you hear nothing after
two weeks.

The queue is the bottleneck, not the code — which is why Step 0 should happen now
rather than after more polish.

---

## After it is live

**Do not start building a second product until the first has sold something.** The
fastest signal available is a real buyer.

1. Replace the landing page placeholder links with the real listing URL.
2. Announce where Unity developers actually are, without spamming:
   - r/Unity3D and r/gamedev — a *post about the problem* ("how do you audit unused
     assets safely?") with the tool disclosed as yours. Read each subreddit's
     self-promotion rules first; both enforce them.
   - Unity Discussions, in threads about project bloat and cleanup.
   - A shortwrite-up on your own page explaining the Shader.Find / Project Settings
     traps. That is genuinely useful content and it ranks.
3. Watch the first reviews closely. In this category reviews are the entire moat:
   every competitor is wounded by reviews describing data loss.
4. **Treat any reported false positive as a drop-everything bug.** One review saying
   "it deleted something I was using" would undo the whole positioning.

## Milestones

| Milestone | At $24.99 (you receive $17.49/sale) |
|---|---|
| First $10 | 1 sale |
| $100 / month | ~6 sales/month |
| $500 / month | ~29 sales/month |
| $1,000 / month | ~57 sales/month |

For calibration: the most-reviewed competitor has accumulated 59 reviews over several
years. Review rates for paid dev tools are typically a low single-digit percentage of
sales, which would imply a few hundred dollars a month at a steady state — consistent
with what independent publisher write-ups report. Treat that as the realistic target
band, not a floor.

## If it does not sell

Decide on evidence, not feeling, after the listing has had ~60 days live:

- **Traffic but no sales** → pricing or listing copy. Test the $19.99 launch price.
- **No traffic** → discovery. The title's keywords and the category matter most.
- **Sales but bad reviews** → fix the product; correctness is the whole promise.
- **Nothing at all after a fair trial** → the second asset is the better use of time,
  reusing this engine. The research doc's runner-up opportunities are still scored
  and ready in `docs/00-OPPORTUNITY-RESEARCH.md`.
