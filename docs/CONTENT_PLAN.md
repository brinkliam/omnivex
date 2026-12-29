# Omnivex: launch content plan ("weeks and weeks")

Goal: a new player still has clear goals after 3–6 weeks of 2–3 short sessions a day (20–40 h), while a single session stays 5–15 minutes. Two levers do that:

1. **More world:** Stages 3–5 finish the microbe-to-cosmos fantasy. A full clear runs 60–75 minutes, but each stage is a self-contained 10–15 minute chunk, and you can start any stage you've reached before.
2. **A long meta loop:** the things that keep people coming back are progression, mastery and daily reasons to open the app. That means Rebirth with Ascension levels, a deep Genome Lab, daily and weekly challenges, achievements, a codex, and forms.

## The five stages

| # | World | Scale | What is new | Boss |
|---|---|---|---|---|
| 1 | The Pond | germ, then fish | eat small, flee big, mutations; things people dropped (duck, coins, marbles, bottle) that you hide behind first and swallow later | The Jelly Queen |
| 2 | The Town | town monster | houses that topple, traffic and farm animals, alert stars, police and army | The Tank Crab |
| 3 | Mega City | giant | neon towers and hover cars at night, robots, shielded zones | The Mega Mech |
| 4 | The Planet | planetary | continents with jungles, volcanoes, ice and capital cities, balloons, whales, jets | The Magma Titan |
| 5 | Outer Space | cosmic | only planets, moons, stars, comets, nebulas and galaxies, and all of it is food | The Star King |

All five are built. Each one reuses the shared systems (genome, mutations, pacer, toasts, FX, audio) and adds its own layout, creatures and boss.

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
- **Three daily goals** (e.g. "eat 40 cars", "clear a world without dashing") pay Essence. One goal can be rerolled per day, or more by watching an ad.

### Collection
- **Achievements (60):** each pays Essence. 12 of them unlock forms (cosmetic skins with their own colour and particles).
- **Codex:** every critter, building and boss eaten fills a page. Completing a stage's page pays a big Essence lump.
- **Mutation mastery:** using a mutation in clears levels it to bronze, silver and gold, for a small permanent buff and a visual flourish.

## Monetization fit (ads first, never pay-to-win)
The rules, the limits and every placement are in [MONETIZATION.md](MONETIZATION.md); the numbers live in `Core/Services/AdModel.cs`.

## Pacing targets (to be checked by simulation tests)
- First Stage 1 clear: run 1–2. First Stage 2 clear: around run 3–5. First Stage 3 clear: about day 2–3. First Stage 5 clear: about week 1–2.
- Lab completion: about week 4–6 for a daily player.
- A20: months, for the dedicated.
- A session never ends without some progress: Essence is always paid, even on a death in Stage 1.
