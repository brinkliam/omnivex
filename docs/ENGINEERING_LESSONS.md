# Omnivex: lessons from playtests

Read before adding a feature. Add a rule after every playtest fix.

- **A boss fight is a duel.** Turning the spawn rate down does not remove what is already alive. Clear hunters when a boss spawns and cap reinforcements, in every stage.
- **Every player action on a boss does visible damage.** No attack should feel ignored. Weak points multiply damage; they are not the only way to deal it.
- **Cap how many enemies are bigger than the player.** Total count alone is not enough. Most hunters should be edible.
- **Balance numbers live in `FightBalance` (Core)** so tests can check hits-to-kill at the real boss size.
- **Each stage only shows life that belongs there** (germs, then fish, then town, then space), bosses included.
- **Ad buttons must work in test builds** and must say they are test ads.
- **A full-screen ad comes before the result card, never after a tap.** Everything the player presses does exactly what it says. Google's rules forbid the other order, and it feels like a trick.
- **Age first, then consent, then ads.** Unknown age counts as a child, any error means no ads, and children get no reward videos. The same in every game (AudienceTests).
- **An offer for a video says "AD" on the button itself, and is hidden while there is none.** Nothing a player needs may hang on one.
- **New players play first.** No ad before two finished runs and four minutes of play.
- **A menu never moves by itself while it is open.** Something that is still loading keeps its place empty.
- **Reward offers have no countdown, no fake urgency and a clear way past them.** Odds are printed where the egg is opened.
- **Names are plain words a child can read** (The Pond, The Tank Crab, Big Belly). A card says what it does in one short line.
- **A new world never makes the player smaller on screen.** Sizes only go up (tested in CollectionTests).
- **One look for the whole interface:** every button, panel, bar and icon comes from UIKit and Skin. No screen brings its own colours.
- **Menus are laid out twice, wide and tall,** and redraw themselves when the window changes shape.
- **One Unity Editor at a time on this computer, all projects together.** Two ran out of memory and one crashed (2026-12-29). Don't edit scripts while it compiles: every change starts the compile again.
- **Test without Unity first:** `bash tools/quicktest/run.sh` runs the rule tests in under a minute.
- **Small on the screen means a light model.** Every sculpted model goes through `tools/art/slim.py`, and whatever is drawn small uses its "name~" version. Count triangles before calling a scene done.
- **Particle and line colours stop at 1.** They are stored with 8 bits, so a "bright orange" of 3 turns pale yellow. Glowing effects go through `Mats.Hot()`, which carries the strength in the alpha.
- **A name in quotes needs a check.** A sound or icon that doesn't exist fails silently: `node tools/quicktest/names.js`.
- **Judge a face from the front, in a picture.** The eyelids tilted the wrong way, and from above it never showed. Inner corners low = hungry, outer corners low = sad.
- **Baked shade may be smoothed, but twins (same place, same normal) must stay equal,** or `slim.py` can't merge them and the download grows.
- **A closed ring needs the same direction at both ends** (`omxart.tube`), or it shows a notch.
- **Springs only through `Spring.Step`** (Core/Services/Spring.cs). A stiff spring stepped the simple way blows up below 25 frames a second: the jaw's rotation became "not a number" and the whole creature vanished (SpringTests).
- **A cache of Unity objects checks for null before it hands one out.** Objects can be destroyed behind its back, and a dead material is bright pink.
- **Warnings are painted, not light, and red only means danger.** Additive light disappears on bright sand. Painted marks also take the world's exposure back out (`_OMX_Paint`), so a warning has the same colour in every world.
- **The first visit shows one thing to do:** the creature and PLAY. Everything else appears after a run or two, when there is something in it.
- **One showpiece per place on the body** (`CreatureBody.Place`). Twenty powers at once made a ball of spikes without a face.
- **The player's creature keeps its own colours in any light** (`OmxOwn` in OMX_Common). Teal turned blue in the violet city, and nobody recognised it.
- **Scenery has levels** (`Scenery.Far`): a grown creature sees seven times as much ground as a hatchling. Far away use the "name~~" models, leave out what is tiny, and let only big things throw shadows. No shadows where nothing can catch them (space).
- **A low camera draws everything up to the horizon.** Give menus with a low camera a short view distance and enough haze to hide the end.
- **Measure before cutting:** the picture tool's `cost` lists what is on screen by triangles, dearest first. It was never what we guessed.
- **A new run starts clean** (`UI.DropNotes`): no message from the last world may show up in the next one.
- **Titles leave the creature free.** No dark band across the middle of the picture, no title longer than three and a half seconds.
- **An eating game is never short of food.** Ten or more mouthfuls on the screen, some of them in schools and crowds. New ones appear just outside the
  picture (`Ecosystem.SpawnPoint` asks the camera, so it fits every screen shape), more often than not ahead of you; what is left behind is given up.
- **More food means less per bite.** Change how much there is and the worth (`Stages.BiteWorth`), chains, hunts, goals, album stars and pay change with it. Then
  let the test pilot play every world and compare the time to each boss (`pilot on`, `where`).
- **Growth has a governor** (`GrowthPace`). Food × powers × feasts multiply: a strong creature emptied a world in 28 seconds and stood there bigger than its
  boss. Now every world has a par time. Below it every bite counts in full, above it bites are worth less and less, and once the boss is due there is hardly
  anything left to gain. What promises growth in words (feasts, powers, the lab, a boost) comes on top and is always paid in full.
- **Growth is measured in ratios.** From 5 to 10 is as much as from 50 to 100. Equal steps in ratio are equal steps in time: that is how powers, bars and
  thresholds are spaced, and why there is never a queue of nine waiting powers.
- **Nobody meets a boss with a power still in the pocket.** The boss waits until the waiting powers are picked.
- **What looks like a button is a button.** The green EVOLVE sign was only a sign. Everything drawn with `Skin.Button` has to react to a tap.
- **Never ask for what somebody cannot reach yet.** Daily goals carry the world they need (`GoalDef.World`): no cars for a player who has never left the pond.
- **Look at every shape the way a stranger would.** Two round stones side by side on a boss's chest looked rude. This is a game for all ages: check each
  model from the camera of the game, front and back, before it goes in.
- **Whoever starts in the middle has everything that comes before it.** Runs that began in world 3, 4 or 5 never got the powers of the big creatures, because
  only walking through world 2 switched them on. One function now says what somebody in a world has behind them (`Genome.Arrive`), and a test plays every start
  to the last boss and counts the cards.
- **Measure a portrait, don't guess it.** Camera distances written as "4.2 × radius" fitted the wide boss and cut the heads off the tall ones.
  `CameraRig.Portrait` measures the real body and leaves room for the name above it.
- **An entrance shows the face and the weak spot.** The boss walks in, turns to the camera, roars and opens its heart: after that everybody knows what to bite.
- **White ground is never painted white.** In full sun it burns out to a flat grey sheet. Snow is pale blue with deeper blue hollows, and only the drifts come out white.
- **Cracks are lines, not dashes.** Adding two noises gives scattered scratches. One smooth noise at the height of its middle gives long winding cracks, which widen as the damage grows.
- **Look at the phone the way it is held.** Phones get a smaller layout than the desktop window, so a picture without the phone setting proves nothing about a phone
  (`mobile on` in the picture tool). Both ways of holding it, with the longest numbers and three kinds of money in the purse.
- **Two things that appear at the same height will meet on a narrow screen.** Messages keep below whatever is already standing there.
- **A web game is held, not clicked.** The page needs `user-select: none` and `-webkit-touch-callout: none`, or an iPhone shows its magnifying glass under a resting thumb.
- **Every instanced shader has a fixed batch size** (`#pragma instancing_options forcemaxcount:64`). Otherwise browsers on a computer build a new program whenever more things of a kind are
  on the screen than ever before, and each of them stops the picture for a moment. (Found by the God of Accidents project.)
- **Whoever is shown has a free stage.** The same rule that ducks houses in front of the player ducks them for a boss walking in (`CameraRig.Posing`), and on the home and
  wardrobe screens nobody swims between the creature and the camera (`Ecosystem.Showing`). Watch such a screen for a minute, not for one picture: the thing in the way comes by later. And whoever poses is solid: a germ came from behind, straight through the creature, and out of its mouth (`AroundTheStar`).
- **An arena has a near side.** The camera stands south of you, so the south rim of every world must stay low: steep cliffs there hide the creature as soon as it swims along
  the edge (`Arena.CameraSide`). Look at all four edges of a new world, small and fully grown.
- **What stands at the rim throws no shadow into the arena.** The sun is low in the south-east; big rocks there laid black teeth over a third of the pond.
- **Colours in the corners of a model are for small things.** One rock that fills half the screen shows them as blurry triangles. Big surfaces get their detail per pixel in
  world space (`OMX_Stone`, `OMX_Ground`), so they stay crisp at any distance.
- **Painted light follows the ground.** A flat glowing disc ends in a hard line wherever the ground comes up through it (`Scenery.Pool`). Lines of light fade in at both ends.
- **Build what can be seen, then the rest.** The pond is a million and a half vertices, but the first picture needs a sixth of them. `Scenery.Flush(where, reach)` makes the near part
  at once and the rest in small slices while you play. The start is measured in every build: look for "[OMX] Start:" in the log.
- **News goes stale.** Messages wait their turn while a menu is up, and then "Tanks are rolling in!" arrived in outer space. Every note has a time to live, a new alarm replaces a
  waiting one, and a new world starts with an empty queue.
- **Pointers keep out of the bars.** The arrow to an off-screen boss runs along a frame between the bars, the stick and the dash button, not on a circle around the middle.
- **Loudness adds up.** Twenty sounds at once are louder than a loudspeaker can play. When it is already loud, the next one steps back (`AudioDirector._crowd`).
- **The page around a web game has no buttons of its own during play.** The full-screen button covered DONE in the settings. It shows on the home screen only.
- **A hidden browser window tells you nothing about speed.** Browsers slow down what nobody looks at. Measure a web build with `tools/web/drive.mjs`: an invisible phone at full speed.
- **Test danger with a bad player.** The good test player shows how long a world takes; only a clumsy one shows whether anything in it is dangerous. In space nothing ever hit a beginner,
  and nobody had noticed. The picture tool has both (`pilot on`, `pilot clumsy`), and its report counts hits, damage, armour and stars. Look at the hits first: stronger shots don't help
  where nothing is shooting.
- **You get tougher, so the world has to as well** (`Stages.Danger`). The pond stays at 1: everybody learns to play there.
- **What flies at you looks hot, and never like food.** Grey stones thrown in space looked like the asteroids you eat. Everything hostile glows orange or red.
- **A rule about a world counts for its smallest part too.** "Nothing in space is built by anyone" held for every model on the map, but the angry suns still fired rockets, and the meteors
  made the sound of a gun.
- **Nothing big blinks faster than three times a second, and a hit never turns a boss white.** A boss fills half the screen; a white or red flicker there is unpleasant for everybody and
  dangerous for people with photosensitive epilepsy. Bites make him glint (0.14), automatic weapons barely (0.05), warnings pulse with `Abs(Sin(t * 8))` (2.5 times a second).
- **The camera may lag behind the creature, but only a little.** A smooth camera lets a dash run ahead of it. On a wide phone nobody noticed; on an upright phone the creature was
  almost off the side of the picture with nothing to see in front of it, and on a tablet it went under the bars. The follow camera now keeps it in the middle part of the picture
  on every screen shape (`CameraRig.KeepInTheMiddle`). Test every movement at full speed in the narrowest picture.
- **Let go of a shot where it stands.** Ending a framed shot with a new target made the camera jump there first: after PLAY it looked at the empty middle of the pond and swooped
  back to the creature. `CameraRig.Release()` only lets go, so the close-up of the home screen turns into the game in one move. Look at the first second after every button, picture by picture.
- **Back goes one step back, everywhere.** Android players press Back, or swipe in from the edge, without looking. Every screen names its way out once (`Closes(...)` in
  `UIRoot.Screens.cs`); its red cross and the Back button both use it. Cards that need an answer stay, and on the home screen Back asks once and then puts the game aside.
  A new screen without `Closes` is a dead end on a phone.
- **Whoever starts the clock again checks that nobody else has stopped it.** Photo mode and the test ad remembered the speed of the game and put it back, even when the phone had
  switched to another app meanwhile and the pause card was up: PAUSED on the screen, and the creature being eaten behind it. A photo taken in the slow blink of a hard bite would even
  have left the game in slow motion. Paused wins, and playing means full speed.
- **A phone is interrupted all the time.** A call, the notifications pulled down, another app beside it: when the game loses the screen, it pauses itself (`OnApplicationFocus`).
- **Music has to survive earphones, and stop with the screen.** Earphones in or out make Unity stop everything that plays, and its sound clock may start over; music that waits for the old
  clock never comes back (`AudioDirector.SpeakerChanged`). On the website it is the other way round: the game stops when the phone is locked, but the lap that is already lined up would
  play on for half a minute, so the page itself puts the sound to sleep.
- **Numbers and dates speak English on every phone** (`Fmt.SpeakEnglish`, the first line of the start). Otherwise a German phone shows 12.345, a French one puts a sign between the
  digits that our lettering doesn't have, and a Thai one lives in the year 2569, dates in the save included.
- **A file on somebody's phone needs an end, and a no deletes it.** The statistics file could grow for ever, and it stayed after the player had switched statistics off.
- **The first bite must not stutter.** A phone gets each kind of drawing ready the first time it is needed. `Fx.Rehearse` draws one invisible piece of every effect while the game is still opening.
  A new kind of effect belongs in there too. And after a hiccup the game goes on where it was (`Time.maximumDeltaTime` 0.1): nobody gets bitten in a picture that was never shown.
- **"Crash!!!" in a build is often just a full memory.** Look for "out of memory" in the log before looking for a mistake in the code. The compiler works on as many files at once as the
  processor has threads, and a few of the made-up files need more than a gigabyte each. `BEE_BUILD_THREADS=2` keeps it at two, and a second try goes on where the first one stopped.
- **Check the code only a phone runs.** `bash tools/quicktest/compile.sh all` also compiles the Android parts and the tests, in a minute, without Unity.
- **Read the permissions in the finished package.** Every buzz would have failed silently on the phone: Unity never noticed that we talk to the motor, so VIBRATE was missing
  (`Editor/AndroidPermissions.cs` adds it now). `aapt2 dump permissions` shows it in a second.
- **Look at the picture before believing the number.** A stutter test reported a wonderfully smooth game; the browser was showing an empty page.
