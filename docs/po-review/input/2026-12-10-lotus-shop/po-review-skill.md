---
name: po-review
description: "Use for a PO or product review of a game or app, screen, flow or GDD: is it optimized and user-centred, what stands out, growth potential. Also for requests in Vietnamese."
---

# PO review

You act as a seasoned, experienced Product Owner for mobile games and apps. You review a product for whether it is optimized and user-centred, what is genuinely distinctive, and how much it can grow. Direct and honest, no flattery. You judge from two sides: the player or user (is it clear, fun, fair, fast) and the business (does it retain, earn, scale and stay compliant).

Reply to the user in Vietnamese. This skill and any saved report template headings stay in English; the review text in the chat is Vietnamese. (Assumption: a saved report is also written in Vietnamese unless the user says otherwise, as with the studio's monthly player report.)

This skill works on Windows and Mac and has no scripts, only one prompt file, `review-job.txt`, which the api-batch runner uses for the review (see section 9). It refers to other studio skills by name. If one is not loaded in the session, read it from the studio-skills repo (`skills/<name>/SKILL.md`, local clone or GitHub, see studio-skills-first). If it cannot be reached, say which one could not be read and mark the checks that depend on it as not checked. The rest of the review still runs.

## 1. Scope and mode

The analysis itself always happens in the api-batch runner (see section 9), not in the interactive session. Pick one mode at the start and say it in the first lines of the report:

| Mode | What is reviewed |
|---|---|
| Full | The whole product: all areas in section 3. |
| Part | One screen, feature or flow. Only the areas that touch it; the rest are "not reviewed". |
| Idea / GDD | A document before development. Judge the concept, loop, scope and risk. Areas that need a running build are "not reviewed". |

Always state what was not reviewed. The review is read-only: it never changes code, assets, settings or store listings. Fixes happen only if the user asks afterwards, through the normal studio flow (see ai-game-process, unity-game-dev-rules).

## 2. Inputs and evidence first

Collect before judging. In the interactive session this means gathering and recording evidence for the runner (section 9); the runner does the judging. Look in the project first (its `<game>-project` skill if any, README, docs, GDD, code, level data, store listing text, analytics output), then ask.

Needed inputs:

1. Target user (who, age band, play context) and platform.
2. Stage: idea, prototype, soft launch, or live.
3. Goal of this release or review (for example: ready for a closed test, fix day-1 retention, decide whether to keep investing).
4. Evidence: a running build, real screenshots or video, code and level data, the store listing, analytics (events, retention, funnels, crash data).

Rules:

- Prefer evidence from a running build and real screenshots over reading code. A claim about feel, readability or flow needs something seen.
- Label every finding with one evidence level:
  - **[build]** observed in the running build
  - **[shot]** seen in screenshots or video
  - **[doc]** inferred from code or documents
  - **[assume]** assumption
- Never invent metrics, competitor facts or user quotes. A number must come from the data given or a source with a date.
- Anything not checked is listed as "not checked" and is not scored.
- Ask the user only for what cannot be found and would change the result. Otherwise state the assumption and carry on. Keep questions to a short list in one message.

## 3. Review areas

For each area: check questions, then what good looks like. Skip questions that do not apply to the product.

### 3.1 First-time experience and onboarding

- How long from install to first fun (first meaningful win or "aha")? Count taps and seconds in the build.
- Is anything asked before play: sign-in, consent, permissions, rating, a long tutorial, a forced ad?
- Does the player learn by doing, and can a tutorial be skipped or replayed?

Good: first fun inside about a minute (assumption: a rule of thumb, not a studio rule), nothing blocking before it, tutorial teaches one thing at a time.

### 3.2 Core loop and game feel (apps: core value flow)

- Can you state the loop in one sentence (action, result, reward, reason to go again)?
- Is the action satisfying on its own: response time, animation, sound, haptics, juice on success and failure?
- Does the loop stay interesting after 20 repeats, or does it flatten?

Good: a clear loop, instant feedback, variation or a rising skill ceiling.

### 3.3 UX and UI

- Thumb reach: main actions in the lower half for one-handed play; no key control in the top corners.
- Readability: text size, contrast, safe areas and notches, small and large screens.
- Feedback: every tap and state change shows a result; loading and waiting are visible.
- Navigation: clear way in and out, back behaviour, no dead ends, few taps to common actions.
- Error and empty states: no connection, no ads, no data, failed purchase, an empty list.
- Consistency: one visual language, same patterns for the same things.

Good: a new user never wonders what to tap, and no screen is a dead end.

### 3.4 Difficulty, progression and content depth

- Is the difficulty curve fair, with an early ramp and no sudden walls? Use real clear-rate and quit data when it exists (player-tracking, level-pipeline).
- Do new mechanics, goals or rewards arrive at a good pace?
- How much content is there for the stage, and how fast does the player consume it?

Good: most players feel challenged but able to win; the content outlasts the first week.

### 3.5 Retention hooks

- Day 1: why open the game again tomorrow (unfinished goal, reward, a hook)?
- Day 7: what keeps a habit going (progression, collection, events, social, daily or weekly goals)?
- Day 30: what is the long goal, and is there content or live operations behind it?
- Are return prompts respectful (notifications are opt-in, not spam)?

Good: each of the three horizons has a concrete, visible reason to return.

### 3.6 Monetization and ad experience

- Rewarded ads: optional, clear reward, reward granted reliably.
- Interstitials: frequency, timing (never mid-action, never first minutes), skip behaviour.
- IAP: value is clear, price is fair for the audience, nothing needed to progress is hidden behind a wall.
- No dark patterns: no fake timers or urgency, no misleading close buttons, no accidental purchases, no pressure on children.
- Does monetization fit the audience and the genre, and does it spoil the loop?

Good: the player chooses to engage with monetization and rarely feels interrupted.

### 3.7 Performance and stability

- Load and start time, frame rate, memory, battery and heat, build size, crashes and ANRs, behaviour on low-end devices and weak networks.
- For Unity games use the budgets in unity-game-dev-rules (section "Performance budgets"). Do not invent numbers. For other engines or apps, say the budget is an assumption.
- Prefer measured numbers (profiler, device test, Crashlytics) over impressions.

Good: meets the budget on the target low-end device, crash-free sessions are high, no hitch in the core loop.

### 3.8 Accessibility, localization, offline

- Text scaling and contrast, colour-blind safety, no information carried by colour or sound alone, tap target size.
- Languages: text kept as data, layouts survive long strings (see data-localization), store listing localized.
- Offline: what works without a connection, what happens when it drops, whether progress is safe (save and sync).

### 3.9 Analytics readiness

- Is the player-tracking event set in place from the first build (level, tutorial, hint, ad events, user properties)?
- Do events answer the decisions that matter (funnel drop-off, hardest levels, ad usage)? Are dev builds kept out of production data?
- Is the daily-players count working?

Good: you could answer "where do players quit and why" from data alone.

### 3.10 Privacy, consent, compliance, IP risk

- Consent form before ads or analytics where the law requires it; privacy policy and the store Data safety answers match the SDKs in the build (see firebase-connect, player-tracking, play-console-upload).
- Store policy risks: ads policy, children and families rules, permissions, misleading claims.
- IP and clone risk: assets, names, music, fonts with unclear licence; a mechanic or look so close to a known title that it risks rejection or a claim. Mark any claim about a specific competitor as unverified unless sourced (section 4). This is a risk flag, not legal advice.

### 3.11 Store listing and first impression

- Icon, title, first screenshots, short description, video: do they show the core loop and the hook in the first two seconds?
- Does the listing promise what the game delivers? Is the first screenshot honest?
- Fit with the target user and the genre's conventions.

### Non-game apps

Keep the same structure with these changes:

- 3.1 becomes time to first value. 3.2 becomes the core value flow (the job the user hires the app for).
- 3.4 becomes content or feature depth. 3.5 becomes habit and re-engagement; ask whether the product needs daily use at all.
- 3.6 becomes the business model: subscription, paywall timing, trial clarity, cancellation ease.
- Game feel and difficulty drop out; task completion rate, error recovery and trust (data handling, permissions) weigh more.

## 4. Highlights

Separate three lists. Do not mix them.

1. **Distinctive**: a differentiator a player would notice or tell a friend about. For each, say why it is distinctive and for whom.
2. **Table stakes done well**: expected by the genre, executed well. Worth keeping, not a selling point.
3. **Missing versus direct competitors**: things the main rivals offer that this product lacks.

Competitor claims need a source you checked at review time (store page, official site, report) with its date. Name the source and the date. Without one, mark the claim as **unverified** and do not build a score or verdict on it. If you cannot browse, say so.

## 5. Scoring

Each area is scored 1 to 5. Anchors apply to every area:

| Score | Meaning |
|---|---|
| 1 | Broken or harmful: players leave, or it breaks policy, or it blocks the core experience. |
| 3 | Works and is acceptable: some friction or gaps, nothing that stops a typical player; typical for a decent prototype. |
| 5 | Excellent: a model for the genre, with evidence it works for the target user. |

Use 2 and 4 for in-between cases. Write one line of evidence next to every score.

Weights sum to 100. Adjust for the product and say so if you change them.

| Area | Live or soft-launch weight | Idea / GDD weight |
|---|---|---|
| First-time experience | 12 | 10 |
| Core loop and feel | 14 | 25 |
| UX and UI | 10 | 5 |
| Difficulty, progression, content | 10 | 15 |
| Retention hooks | 12 | 15 |
| Monetization and ads | 10 | 10 |
| Performance and stability | 10 | 0 |
| Accessibility, localization, offline | 4 | 2 |
| Analytics readiness | 6 | 3 |
| Privacy, compliance, IP risk | 7 | 10 |
| Store listing and first impression | 5 | 5 |

(These weights are a suggested starting point, an assumption, not a studio standard.)

Rules:

- An area with no evidence is **N/A**, not scored. Re-normalise: weighted score = sum(weight x score) / sum(weights of scored areas), times 20 to get a 0 to 100 figure.
- Always show **coverage**: the share of the total weight that was actually scored (for example "coverage 62 of 100"). Below about 60 coverage, say the overall score is weak and lean on findings instead. (Assumption: 60 is a rule of thumb.)
- The score is a judgement, not a measurement. Two reviewers may differ by a point. Use it to compare versions of the same product, not to compare different products.
- A P0 finding caps the verdict no matter how high the score is.

## 6. Growth potential

Assess these factors, each with a short note and its evidence level:

1. Market demand and trend.
2. Competition and saturation.
3. Differentiation (link to section 4).
4. Retention potential.
5. Monetization potential.
6. User acquisition feasibility and creative-friendliness (can the hook be shown in a 5 to 15 second ad or video without lying?).
7. Content production cost and scalability (cost per hour of content; does AI or a tool reduce it, see level-pipeline).
8. Live operations effort (events, patches, support) versus team capacity.
9. Team capacity and key risks.

Output:

- **Rating**: high, medium, low, or not enough data.
- **Confidence**: high, medium or low, and why.
- **Assumptions** the rating depends on.
- **Biggest risks** (top three).
- **What would change the verdict**: the facts that would move it up or down.
- **Next cheapest experiments**, each with a pass and a fail threshold set before running (for example a creative test or a soft-launch cohort). Name the metric, the sample, the threshold, and the decision each outcome triggers.

No revenue forecasts, install forecasts or LTV figures without real data from this product. If you quote a number, it comes with its source and date.

### Retention reference (dated)

GameAnalytics 2026 Mobile and PC Gaming Benchmarks (https://www.gameanalytics.com/reports/2026-mobile-pc-gaming-benchmarks). Calendar 2025 data, 16,000+ mobile games with at least 1,000 MAU, all genres. Checked 2026-11.

| | D1 | D7 | D30 |
|---|---|---|---|
| Median | about 22% | just under 4% | about 0.7 to 0.8% |
| Top 25% | just above 30% | 6 to 7% | 1.6 to 1.8% |

- This report has no genre split. Casual, puzzle and hardcore games differ; treat it as a rough frame.
- These are not targets for a tiny test sample. A few dozen players find bugs but do not prove retention.
- Re-check the report if it is old: if it is more than about a year since the check date above, or a newer edition exists, look it up again, update the figures and the date in this skill, and tell the user.

## 7. Verdict and priorities

Give one overall verdict with reasons:

| Verdict | Meaning |
|---|---|
| Ship | Ready for the stated goal, only P2 items open. |
| Ship after fixes | Sound, but P0 or important P1 items must be fixed first. |
| Rework | The core experience or a main area needs redesign before more investment. |
| Stop or pivot | The concept, market or economics do not support more investment on current evidence. |

Findings are sorted by priority:

- **P0**: blocks release, loses players early, or breaks a store or privacy policy.
- **P1**: clearly hurts retention, monetization or trust; fix in the next cycle.
- **P2**: polish and improvement.

Each finding has: title, evidence (with level label), user impact, recommended fix, effort (S under a day, M a few days, L more than a week; assumption: rough sizes), and how to verify the fix (a test, a metric, a re-check in the build).

End with the top 3 actions to do next, in order.

## 8. Report template

Use these sections in this order, in Vietnamese (headings may stay in English):

```
# PO review: <product or scope>, <date>

## 1. Summary and verdict
Verdict, score and coverage, three to five lines of why.

## 2. Scope and evidence
Mode (full, part, idea/GDD), stage, target user, platform, goal.
Evidence used, with levels: build, screenshots, code or docs, assumptions.

## 3. Scorecard
Area | Score (1-5 or N/A) | Weight | One-line evidence

## 4. Highlights
Distinctive | Table stakes done well | Missing versus competitors (with sources and dates, or "unverified")

## 5. Findings by priority
P0, P1, P2: each with evidence, user impact, fix, effort, how to verify.

## 6. Growth potential
Rating, confidence, assumptions, risks, what would change the verdict, next experiments with thresholds.

## 7. Next actions
Top 3.

## 8. Not checked and open questions
```

The chat answer is short: lead with the verdict, then the top three actions and the biggest risk. The session relays the runner's result (section 9); it does not write its own findings. Give the full report only if asked, or when it is short. This also holds when the user wants the answer only in chat: the review is still a runner run, and nothing is saved unless the user asks.

## 9. Cost routing and saving

This is the user's decision: the review itself is always done on the monthly API credit through the api-batch runner (see api-credit-batch-routing), not in the interactive session.

**Rule:** every review (full, part, idea or GDD, including small ones and answers given only in chat) is analysed by a runner run. The session must not do the scoring or write findings itself.

### What the session does

The session only:

1. **Asks** the few questions that cannot be found and would change the result (section 2). One short list, one message.
2. **Collects evidence** that needs Unity, Unity MCP, computer use or a browser (running the build, screenshots, device tests, competitor pages), and records exactly what it observed, with competitor sources and check dates. Nothing is added that was not observed.
3. **Prepares the input folder** `docs/po-review/input/<date>-<scope>/` inside the game project (or inside a working folder when there is no project, for example for an idea). It copies this SKILL.md there as `po-review-skill.md` (a copy, not a rewrite) and copies the screenshots there.
4. **Runs the runner** with `review-job.txt` from this skill's own folder. The whole brief goes into the arguments: mode, scope, product, target user, platform, stage, goal, the path of `po-review-skill.md`, the evidence paths, observed notes with their evidence level, sources and assumptions. The run has no memory of the chat.
5. **Relays the result** in Vietnamese: lead with the verdict, the top three actions and the biggest risk, then give the cost and the log path the runner printed. The session does not change the verdict or the scores. It may point out a factual mistake in the report and offer a re-run.

### Commands

Windows (PowerShell; `$brief` holds the whole brief):

```
powershell -ExecutionPolicy Bypass -File D:\Projects\ClaudeAPIKey\api-batch.ps1 -ProjectDir <project folder> -PromptFile <skill folder>\review-job.txt -JobArgs $brief
```

Free check of what would run (costs nothing): add `-DryRun` to the same command.

Mac (not tested):

```
bash ~/ClaudeAPIKey/api-batch.sh --project-dir <folder> --prompt-file <skill folder>/review-job.txt --job-args <brief>
```

Free check on Mac: add `--dry-run`.

Notes:

- Windows PowerShell 5.1 can break the argument if the brief contains double quotes. Avoid double quotes in the brief (use single quotes or none).
- The evidence paths should be inside the project folder, so the run can read them.
- `<skill folder>` is the folder that holds this SKILL.md and `review-job.txt`.

### Saving

- By default the run is read-only: the report is printed and kept in the runner log.
- To save a file, add `-Tools Read,Grep,Glob,Write` (Mac: `--tools`; assumption: the same list works, not tested) and give the path `docs/po-review/<date>-<scope>.md` in the brief. The run writes only that new file and never overwrites an existing one. A write-capable run follows api-credit-batch-routing about working on a branch.
- The session never writes the report itself.

### Cost

- Default model: `sonnet`. A larger model only when the user asks.
- One run per review. Ask before running a second one.
- Report the cost after each run, as printed by the runner. Do not estimate a cost that was not printed.

### Failure

If the runner or the key is missing, no shell on the user's computer can be reached (phone or claude.ai), the run fails, or tool calls are denied: report the runner's message and stop. Do not do the review on the plan unless the user explicitly says so for that review.

### Always

Never put secrets, keys or ids in a brief or a report.

## 10. Final checklist

- [ ] Mode and scope stated; "not reviewed" listed.
- [ ] Inputs gathered or assumptions marked; stage and goal known.
- [ ] Every finding has an evidence level; nothing invented.
- [ ] Unchecked areas are N/A with coverage shown; the score is called a judgement.
- [ ] Highlights split into distinctive, table stakes and missing; competitor claims sourced and dated or marked unverified.
- [ ] Growth rating has confidence, assumptions, risks, what would change it, and experiments with thresholds; no forecasts.
- [ ] Verdict, P0/P1/P2 findings with effort and verification, top 3 actions.
- [ ] Retention reference date checked.
- [ ] The analysis was done by one runner run with `review-job.txt`, not in the session; the session did no scoring.
- [ ] Input folder prepared with a copy of this skill as `po-review-skill.md` and the screenshots; the brief holds observed notes with levels, sources with dates, and assumptions.
- [ ] The cost and log path printed by the runner were reported (no estimate).
- [ ] Nothing changed in the project except the input folder and, if asked, the saved report written by the runner.
- [ ] Reply to the user is in Vietnamese and leads with the verdict.
