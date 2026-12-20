# Omnivex: launch content plan ("weeks and weeks")

Goal: a new player still has clear goals after 3–6 weeks of 2–3 short sessions a day (20–40 h), while a single session stays 5–15 minutes. Two levers do that:

1. **More world:** Stages 3–5 finish the microbe-to-cosmos fantasy. A full clear runs 60–75 minutes, but each stage is a self-contained 10–15 minute chunk, and you can start any stage you've reached before.
2. **A long meta loop:** the things that keep people coming back are progression, mastery and daily reasons to open the app. That means Rebirth with Ascension levels, a deep Genome Lab, daily and weekly challenges, achievements, a codex, and forms.

## The five stages

| # | Stage | Scale | Core new mechanic | Boss |
|---|---|---|---|---|
| 1 | Vireth Tidepool (built) | microbe | eat small, flee big, mutations | The Hollow Matriarch |
| 2 | Harrowgate (built) | town monster | demolition, alert stars, military escalation | The Bastion |
| 3 | Kessler Metropolis | kaiju | skyscrapers and districts, shielded zones, evacuation convoys, a rival kaiju that competes for food | Rival kaiju "Thornmaw", then the Aegis Mech |
| 4 | Planet Devourer | planetary | an orbital view of a spinning world: eat continents region by region, cities fire orbital lasers, oceans drain, the crust cracks | The Core Warden (planetary defence AI) |
| 5 | The Hungering Dark | cosmic | a star system: drag in asteroids, moons and planets, absorb a star, dodge comets and fleets | The Choir (an ancient entity, 3 phases) |

Each stage reuses the shared systems (genome, mutations, pacer, toasts, FX, audio) and adds one world script plus one boss script, like Stages 1 and 2 do. Stage 3 extends the Town generator (bigger blocks, towers, highways). Stages 4 and 5 use a new "orbital arena" (sphere and system), where the camera pulls out and the creature's silhouette dominates the frame.

**Stage select:** once a stage is cleared, a run can start there with a matching starting size, at 60% Essence (so going back through earlier stages is still worthwhile).

## The meta loop

### Essence and the Genome Lab (expanded)
- The Lab grows from 2,980 Essence total to about 45,000, in four rings. Early nodes are cheap and impactful (felt in the first hour); late nodes are small multipliers and quality-of-life perks.
- New nodes include:
  - a starting biomass boost
  - extra reroll and banish charges
  - a "pick 4 mutations" offer
  - stage-start skips
  - more mutation slots
  - an offline "brood" that gathers Essence while you're away (capped at 8 h, so it's a reason to come back daily)

### Rebirth and Ascension (the long tail)
- Clearing Stage 5 unlocks **Rebirth**. The universe resets: Lab ranks stay, and you earn **Eons** for the clear.
- Each Rebirth raises the **Ascension level** (A1–A20). Each level adds one modifier: tougher bosses, faster military, fewer offers, an elite bias, and so on. Each level also raises Essence and Eon payouts.
- Eons buy **Primordial Traits**: permanent, build-defining perks such as starting with a random rare mutation, or "your volt arcs chain once more". There are 24 traits.
- A20 is the bragging-rights summit. 20 full clears at 60–75 minutes is 20–25 hours alone, on top of the 5–10 hours it takes to first clear Stage 5.

### Daily and weekly
- **Daily seed:** one fixed world plus a mutator each day (e.g. "Glass Cannon", "Feast or Famine", "Volt Storm"). Clearing it pays bonus Essence. A streak (7/14/30 days) unlocks forms.
- **Weekly Trial:** a harder mutator combo on a fixed seed, ranked against your own best score. Rewards a Primordial Trait reroll token and Eons.
- **Three daily goals** (e.g. "devour 40 cars", "clear a stage without dashing", "watch the cure ad once") pay Essence. One goal can be rerolled per day, or more by watching an ad.

### Collection
- **Achievements (60):** each pays Essence. 12 of them unlock forms (cosmetic skins with their own colour and particles).
- **Codex:** every critter, building and boss eaten fills a page. Completing a stage's page pays a big Essence lump.
- **Mutation mastery:** using a mutation in clears levels it to bronze, silver and gold, for a small permanent buff and a visual flourish.

## Monetization fit (ads first, never pay-to-win)
Rewarded ads, where the player chooses to watch:
- double the run's Essence
- revive once per run
- an extra reroll
- a Feeding Frenzy start
- double the daily gift
- an extra daily-goal reroll
- speed up the offline brood

Interstitials:
- only between runs
- never in the first 3 runs
- at least 3 minutes apart
- at most 1 per 2 runs
- removed by the "No Ads" purchase

IAP (Google Play):
- **No Ads** ($3.99): removes interstitials; rewarded ads stay optional and still give rewards.
- **Essence packs** ($0.99–$9.99).
- **Starter Pack** ($2.99, shown once after run 3): Essence, a form and a Lab node.
- **Supporter Pack** ($4.99): exclusive forms plus 2x offline brood.

## Pacing targets (to be checked by simulation tests)
- First Stage 1 clear: run 1–2. First Stage 2 clear: around run 3–5. First Stage 3 clear: about day 2–3. First Stage 5 clear: about week 1–2.
- Lab completion: about week 4–6 for a daily player.
- A20: months, for the dedicated.
- A session never ends without some progress: Essence is always paid, even on a death in Stage 1.

## Build order
1. Meta framework (Core, unit-tested): Essence economy v2, expanded Lab, Rebirth/Ascension/Eons/traits, daily seed and goals, achievements, codex rewards, offline brood. Save v3 with migration.
2. Stage select and the stage framework refactor (stage descriptors instead of `Stage == 2` checks).
3. Stage 3, Kessler Metropolis: towers, districts, rival kaiju, the Aegis Mech.
4. Orbital arena, then Stage 4 (Core Warden).
5. Stage 5 (The Choir), then the Rebirth flow.
6. UI: the meta hub (Lab rings, Ascension, Daily, Achievements, Codex), plus the results-screen rewards.
7. Balance simulations, then a device pass.
