# Monetization

Status: **test ads and a test store, no real money.** Every version shows a labelled TEST AD and contacts no ad company. Real ads need keys, one clear yes from Liam, and only ever go into the Google Play version.

The rules below are the same in all our games. The code is in `Assets/Omnivex/Core/Services/` and the tests in `Assets/Omnivex/Tests/AudienceTests.cs`.

## Who gets what

The game is for all ages. It asks for the birthday once a year, keeps only the age group, and applies the group's rules. The birthday itself is never saved.

| | Under 13, or not answered | 13 to 15 | 16 and 17 | 18 and over |
|---|---|---|---|---|
| Ads between runs | rated G, child-directed (none before the answer) | rated PG, not personalised | rated PG, not personalised | rated PG, personalised only with a yes |
| Videos for a reward | **none** | yes | yes | yes |
| Shop | no | yes | yes | yes |
| Statistics question | not asked, nothing recorded | not asked, nothing recorded | asked | asked |

- **Order, always:** age group, then consent, then the ad network starts and hears the age tags, then the first request. An error anywhere means no ads.
- **Google Play's own age signal** can only take ads away. If it says younger than the birthday, there are no ads and the younger age counts everywhere.
- **Reward videos for children stay off** until Google confirms they meet the Families rules.

## First play, then ads

- No ad before the second finished run **and** four minutes of play, counted over all days (`FirstAds`).
- The birthday question comes one step earlier, between two runs: never as the first thing after opening the game, never because somebody tapped an offer.
- After that every natural break may hold an ad.

## Placements

| Placement | Type | Where | Reward | Per session / day |
|---|---|---|---|---|
| `rw_double_essence` | reward | results, DOUBLE IT | x2 run Essence | 8 / 20 |
| `rw_mutation_reroll` | reward | evolve screen, NEW CARDS (after the free rolls); swapping a second daily goal | new cards / a new goal | 6 / 20 |
| `rw_take_two` | reward | evolve screen, TAKE TWO, once per run, never in the first run | pick two cards | 3 / 10 |
| `rw_second_chance` | reward | knocked out, KEEP GOING, **twice per run** | back on the spot with 50% health | 4 / 12 |
| `rw_world_prize` | reward | a world is eaten, ONE MORE EGG | one more egg | 4 / 12 |
| `rw_feeding_frenzy` | reward | home (BOOST START) and pause menu (FRENZY) | +50% growth for 90 s | 2 / 6 |
| `rw_daily_boost` | reward | daily gift | x2 daily gift | 1 / 1 |
| `rw_bonus_egg` | reward | egg screen, no eggs left | one egg | 1 / 1 |
| `rw_cosmetic_progress` | reward | STYLE screen | +1 skin shard | 3 / 6 |
| `int_after_run` | break | the run is over, its results are not up yet | | every run, 90 s apart |
| `int_stage_complete` | break | a world is eaten, its prize is not up yet | | every world, 90 s apart |

All reward videos together: 12 per session.

**Ads in breaks never appear**
- after a tap. They come before the result card, so every button does what it says. The game waits for 0.7 s without a touch, and after 3 s of steady tapping it skips the ad
- during play, evolution, boss fights, cinematics or the knocked-out screen
- in the first minute of a session, within 90 s of the last ad or video, or twice without play in between
- for players who bought **No Ads**

**Offers for a video**
- The button itself carries an "AD" tag and says what you get
- It is hidden when there is no video to show. While one is loading, its place stays empty so nothing moves
- Nothing a player needs hangs on one. There is always another button that goes on
- No countdowns, no sad faces, no hiding the way past
- One video, one reward, and only when the network says it was watched to the end. A video that didn't come leaves the choice open

There are no banners. If they come, only on menus and with a clear gap to every button.

Eggs are earned by playing (one per level, one per ten album stars, one for each world the first time). They are never sold, and their odds are on the egg screen.

## How it fits together

```
RunController / UIRoot -> AdManager -> IAdProvider
                                        |- MockAdProvider: the TEST AD (website, test builds)
                                        |- LevelPlayAdProvider: written, needs its package and keys
```

The game only ever names a **placement**. Age, consent, caps, pauses and the exactly-once reward live in `AdManager`. `AdConfig.Default()` holds the numbers; an optional `Resources/RemoteConfigDefaults.json` overrides them.

## Shop (test store now, 13 and over)

Products and prices are in `PLAY_STORE_LISTING.md`. Nothing on sale makes you stronger in a fight. Entitlements come only from validated receipts, and test receipts count only while `testMode` is on.

## Statistics

Recorded only after a yes, on the device only, without personal data. Events: `session_start`, `run_start`, `run_end`, `tier_up`, `death`, `evolution_*`, `boss_*`, `revive`, `world_prize`, `lab_buy`, `iap_*`, `ad_*`.

## To go live

See `LAUNCH_GUIDE.md`, steps 2 and 3.
