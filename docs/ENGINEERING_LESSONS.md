# Omnivex: lessons from playtests

Read before adding a feature. Add a rule after every playtest fix.

- **A boss fight is a duel.** Turning the spawn rate down does not remove what is already alive. Clear hunters when a boss spawns and cap reinforcements, in every stage.
- **Every player action on a boss does visible damage.** No attack should feel ignored. Weak points multiply damage; they are not the only way to deal it.
- **Cap how many enemies are bigger than the player.** Total count alone is not enough. Most hunters should be edible.
- **Balance numbers live in `FightBalance` (Core)** so tests can check hits-to-kill at the real boss size.
- **Each stage only shows life that belongs there** (germs, then fish, then town, then space), bosses included.
- **Ad buttons must work in test builds** and must say they are test ads.
