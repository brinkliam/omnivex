# The overhaul: what is new, and the tools behind it

Started 2026-12-27. Everything the player sees and hears was made again from scratch, in one style: a glossy, colourful
toy world with a cheeky hungry hero. No bought assets, no downloads: every model, picture, sound and tune comes out of
the scripts in `tools/`.

## The style in five rules

1. **Round, glossy, saturated.** Big eyes, thick lips, chunky shapes. Nothing thin, grey or noisy.
2. **The hero is always the clearest thing on the screen.** Teal and warm orange belong to the hero; the ground around it stays calm and light.
3. **Danger reads at a glance.** Angry brows and red or purple mean "bigger than you"; round, smiling and pastel mean food.
4. **Every stage has its own world.** The Pond (germs, then fish), The Town (people, cars, animals), Mega City (night and neon),
   The Planet (the globe from above), Outer Space (only planets, moons, stars, galaxies, comets, asteroids and nebulas).
5. **Plain, punchy words.** "The Jelly Queen", not "The Hollow Matriarch".

## Where things live

| What | Made by | Ends up in |
|---|---|---|
| Models (creatures, people, cars, buildings, planets, bosses) | `tools/art/*.py` | `Assets/Omnivex/Resources/Models/omx_models.bytes` |
| Icons and stickers | `tools/art/icons.py` | `Assets/Omnivex/Resources/UI/omx_icons.png` |
| App icon (phone, store, browser tab) | `tools/art/appicon.py` | `Assets/Omnivex/Branding`, `docs/store`, the web template |
| Store screenshots | photo tool, then `tools/art/storeshots.ps1` | `docs/store/phone_*.jpg` |
| Store banner, link preview, phone start-up picture | `tools/art/logo.ps1`, then `storeart.py` | `docs/store`, the web template, `Assets/Omnivex/Branding` |
| Music and sounds | `tools/audio/*.py` | `Assets/Omnivex/Resources/Music`, `.../Sfx` |
| Shaders (life, stone, ground, space, glow, particles) | by hand | `Assets/Omnivex/Resources/Shaders` |
| How long a world lasts | `GrowthPace.Par`, `Stages.BiteWorth`, `Stages.BossAt`, `Genome.EvolutionThreshold` in `Assets/Omnivex/Core` | – |
| How hard a world hits | `Stages.Danger` in `Assets/Omnivex/Core/Save/Progression.cs`, who turns up when in `Military.cs` | – |
| Light and colour of each world | `Mood.For(stage, fish)` in `Game/View/Look.cs` | – |

## Tools

- **Models:** in `tools/art`, with Blender's own Python (plain numpy, Blender itself never starts):
  `show.py <module> <out.png> [names]` draws them, `build.py` packs them all, `icons.py` draws the icon sheet.
  `slim.py` takes out triangles nobody can see; small things on the screen use the even lighter "name~" version,
  tiny ones "name~~" (`SMALL`, `FARTHEST` in `build.py`; a module's own `FAR` sculpts win).
  `slimshow.py <module> <out.png> <names>` shows sculpted, near and light versions side by side.
- **Sound:** `tools/audio`, same Python.
- **Compile check without Unity (about a minute):** `bash tools/quicktest/compile.sh all` (with the parts only a phone runs, and the tests)
- **Rule tests without Unity (about 40 s):** `bash tools/quicktest/run.sh [part of a name]`. Where Windows only runs programs it knows, it blocks this one;
  then `unity test . --mode EditMode -o Logs/test-results.xml` (three minutes) does the same.
- **Do all sounds and icons exist that the code asks for (a second):** `node tools/quicktest/names.js`
- **Pictures of the real game without a build:** `bash tools/photo.sh look1`, then write commands into
  `Logs/look/request.txt`. The pictures and `done.txt` (with every game error) appear next to it. The commands are the
  `case` lines in `Assets/Omnivex/Editor/LookCheck.cs`; `quit` closes it. The most useful ones: `hatch 3` starts a run in world 3 (first
  `save bestStage 5`), `zone Kelp_Maze` jumps to a place, `pilot on` lets the game play itself, `where` prints size, bites, chain and time, `until BossIntro 120 10` plays on until the
  boss comes (120 seconds at most, a report every 10),
  `perf` the frame time, `cost 20` what is on the screen by triangles, `refresh` loads changed scripts.
- **Playing the finished website build:** `node tools/web/drive.mjs --size=915x412 --dpr=1.5` starts an invisible browser that says it is a phone and plays
  `Builds/Web` (or `--site=https://...`) at full speed. Write commands into `Logs/web/request.txt`: `tap x y`, `stick angle seconds`, `wander 20`, `shot name`, `fps 5`
  (pictures a second, draws, triangles), `listen 5` (how loud it is), `size 412 915`, `log`, `bad` (every error of the page), `quit`.
- **Builds:** `BEE_BUILD_THREADS=2 unity run . --no-tail --log-file Logs/<new name>.log -- -executeMethod OMX.EditorTools.ProjectSetup.BuildAndroid` (or `BuildWeb`, `BuildAndroidBundle`).
  Two compile jobs at a time fit into this computer's memory, four don't when other programs are open. The phone version to try out is for 64-bit phones only; the Play bundle also has the 32-bit one.
- **One Unity Editor at a time** on this computer, over all projects. Two do not fit into its memory.
