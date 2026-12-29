# Omnivex: Google Play listing kit

Everything the Play Console asks for, ready to paste. Character limits are Google's.

## App details
- **App name** (30): `Omnivex: Evolve & Devour`
- **Package name:** `com.brinksoftware.omnivex` (permanent after the first upload)
- **Default language:** English (United States)
- **App or game:** Game. **Free or paid:** Free (contains ads, offers in-app purchases)
- **Category:** Game → Action (alternative: Casual)
- **Tags:** Evolution, Monster, Destruction, Roguelike, Offline
- **Contact email:** your LLC email (shown publicly on the listing)
- **Privacy policy URL:** `https://omnivex-one.vercel.app/privacy.html`

## Short description (80)
`Start as a speck in a pond. Eat, evolve and grow until you gobble up the stars.`

## Full description (4000)
```
Start as nothing. Eat everything.

You are a tiny speck in a pond. Eat something smaller and you grow. Keep eating and you climb ashore, gobble up a town, a mega city, a whole planet, and in the end the stars.

EAT. EVOLVE. GROW.
• Eat anything smaller than you, run from anything bigger
• Pick a new power every few bites: zaps, acid spit, spikes, quake dashes, a second mouth and more
• Every power changes how your creature looks and plays
• Chain your bites and start a golden FEAST where everything counts double

FIVE WORLDS
• The Pond: germs, shrimp, fish and lily pads
• The Town: people, cars, cows and houses, and an army that wants you gone
• Mega City: neon towers, hover cars and robots
• The Planet: jungles, volcanoes, oceans and capital cities
• Outer Space: moons, planets, comets, suns and whole galaxies

FIVE GIANT BOSSES
The Jelly Queen, the Tank Crab, the Mega Mech, the Magma Titan and the Star King. Each one fights differently, and each one tastes different.

ALWAYS SOMETHING NEW
• Hatch eggs and find 17 silly hats
• 17 skins, from Lava to Galaxy
• An album with everything you have ever eaten
• Upgrades you keep forever
• Three goals and a new daily run every day
• 20 Ascension levels and 24 traits for masters

PLAY YOUR WAY
• One thumb is enough: drag to move, tap to dash
• Short runs for a break, long climbs for the evening
• Plays offline
• No ads in the middle of the action, and your first games are ad-free

How big can you get?
```

## Graphics
The icon and the feature graphic are drawn by the art tools. The screenshots are real pictures of the game from the photo tool
(`bash tools/photo.sh`, then `size 1920 1080 0.72`, `dev off` and `shot store_1` to `store_8`, see `docs/OVERHAUL.md`);
`tools/art/storeshots.ps1` puts each one in a frame with a few words above it.

| Asset | Spec | File |
|---|---|---|
| App icon | 512×512 PNG, 32-bit, ≤1 MB | `docs/store/play_icon_512.png` (made by `tools/art/appicon.py`) |
| Feature graphic | 1024×500 PNG/JPG | `docs/store/feature_1024x500.png` (made by `tools/art/storeart.py`) |
| Phone screenshots | 2–8, 16:9 or 9:16, min 320 px, max 3840 px (ours: 1920×1080) | `docs/store/phone_*.jpg` |
| 7-inch tablet screenshots | up to 8 (recommended, for the tablet badge) | `tablet7_*.png` |
| 10-inch tablet screenshots | up to 8 | `tablet10_*.png` |
| Promo video (optional) | YouTube URL | — |

## Content rating questionnaire (IARC): expected answers
- Violence: **Yes**, fantasy violence against fantasy creatures and vehicles; no blood or gore, no realistic humans harmed (townsfolk are stylised figures). Expected rating: **Everyone 10+ / PEGI 7–12**.
- Sexuality, language, controlled substances, gambling: **No**
- Simulated gambling: **No**. Random items for real money: **No**. Purchases always give exactly what's shown. Eggs hold a random hat or Essence, but they are only earned by playing (or one a day for a video), never sold, not for Essence either, and the odds are printed on the egg screen
- User interaction or chat: **No**. Shares location: **No**. Digital purchases: **Yes**

## Target audience and content
- The game is for all ages, like all our games. Suggested groups: **9–12, 13–15, 16–17, 18+** (the expected rating is Everyone 10+, which speaks against 6–8). **Liam confirms the groups before this form is sent**
- Children are in the audience, so Google's **Families policy** applies. The game is built for it: a neutral birthday question, child-directed ads rated G, no reward videos and no shop under 13
- Only ad SDKs on Google's Families list may serve children. Google AdMob is on it
- Ads: **Yes, the app contains ads**

## Data safety form: expected answers (matches privacy.html)
- Collects or shares data? **Yes** (through the ads SDK)
- Data types:
  - **Device or other IDs** (advertising ID): collected and shared, for advertising/marketing and fraud prevention. Not for players under 13. Optional: adults can decline personalization.
  - **App activity → App interactions** (ad interactions): collected and shared, for advertising and analytics.
  - **App info and performance → Crash logs, Diagnostics**: collected by the ads SDK, for analytics.
  - **Approximate location** (from IP, by ad networks): shared, for advertising.
- The birthday is used on the device and thrown away, the age group never leaves the device: neither counts as collected.
- Take the final answers for the ad SDK from Google's current disclosure page for AdMob.
- Encrypted in transit: **Yes**. Users can request deletion: **Yes** (uninstall; device ad-ID reset).
- Purchases: Google Play handles payment info, so it is **not** collected by the app.

## Ads declaration
- "Does your app contain ads?" **Yes**
- Advertising ID: **Yes**, used for advertising (the `AD_ID` permission comes from the ads SDK)

## In-app products (create in Play Console → Monetize → Products)
| Product ID | Type | Price | Notes |
|---|---|---|---|
| `omx_remove_ads` | One-time (non-consumable) | $3.99 | Removes interstitials |
| `omx_starter_pack` | One-time | $2.99 | Starter Pack, offered once after run 3 |
| `omx_supporter_pack` | One-time | $4.99 | Supporter forms + 2× brood |
| `omx_essence_small` | Consumable | $0.99 | 500 Essence |
| `omx_essence_medium` | Consumable | $4.99 | 3,000 Essence |
| `omx_essence_large` | Consumable | $9.99 | 7,500 Essence |
| `omx_skin_crystal_devourer` / `omx_skin_void_leviathan` / `omx_skin_nuclear_titan` | One-time | $1.99 each | Cosmetic forms |
