# Omnivex

*Eat small. Get huge. Eat the universe.*

A 3D eat-and-grow game for phones and tablets, built with Unity 6 (URP). You hatch as a tiny blob in a pond, eat everything
smaller than you, run from everything bigger, and end up swallowing stars. What you eat decides what you grow into.

**Play the web build:** https://omnivex-one.vercel.app (add `?dev=1` for the test keys).

## Five worlds

| | World | What you eat | Boss |
|---|---|---|---|
| 1 | **The Pond** | germs first, then (from evolution 7) fish | The Jelly Queen |
| 2 | **The Town** | people, cars, farm animals, houses | The Tank Crab |
| 3 | **Mega City** | hover cars, robots, trucks, towers | The Mega Mech |
| 4 | **The Planet** | elephants, whales, airliners, whole cities and forests | The Magma Titan |
| 5 | **Outer Space** | moons, planets, stars, galaxies | The Star King |

## Controls

| | Touch | Desktop |
|---|---|---|
| Move | thumbstick in the lower left corner, or press anywhere and drag | WASD / arrows, or click and drag |
| Dash | DASH button, or tap with a second finger | Space / Shift / right-click |
| Pause | pause button | Esc / P |
| Photo mode | camera button (hides everything else and saves a picture) | same |

Dev keys (Editor, development builds, and the web build with `?dev=1`): **F7** heal, **F8** boss fight, **F9** next stage,
**F10** grow one size. Add `&device=mobile` for the touch layout in a desktop browser.

## What is in it

- **Growing:** 18 sizes and six body forms, from a round blob to a star-eating ray. The camera pulls back as you grow.
- **22 powers** to choose from as you evolve. Each one shows on your body and has a real effect.
- **Feasts:** keep eating without a pause and a feast starts: faster growth, louder music, everything glows.
- **Hunts:** one small order at a time ("Eat 8 cars"), always about things that are around you right now.
- **Bosses:** one per world, each with its own moves. Bite them when they are dizzy.
- **Between runs:** player level, eggs with hats and colours, an album of everything you have eaten, daily gift and daily
  goals, achievements, the Lab (permanent upgrades), harder levels and traits. Hats and colours never make you stronger.
- **Weeks of play:** the pace of the upgrades is simulated in the tests, see [docs/CONTENT_PLAN.md](docs/CONTENT_PLAN.md).
- **Ads and purchases are simulated** in every build made from this repository. No real money, no real ads. The rules (who
  sees what, and when) are in [docs/MONETIZATION.md](docs/MONETIZATION.md).
- **Everything is original:** models, icons, music and sounds are made by the scripts in `tools/`, see
  [docs/OVERHAUL.md](docs/OVERHAUL.md).

## Build and test

- **Editor:** Unity **6000.6.9f1**. Run **Omnivex ▸ Setup Project** once, then press Play.
- **Builds:** **Omnivex ▸ Build Web**, **Build Android (APK, test)**, **Build Android (AAB, Play)**, **Build Windows**.
- **Rule tests in seconds, without Unity:** `bash tools/quicktest/run.sh`
- **All tests in Unity:** `unity test . --mode EditMode`

More: [roadmap and devlog](docs/ROADMAP.md) · [lessons learned](docs/ENGINEERING_LESSONS.md) · [launch guide](docs/LAUNCH_GUIDE.md)
