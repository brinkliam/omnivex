# Omnivex: Google Play launch guide

Steps for Liam, in order. Items marked 🔧 are already done in the repo; everything else needs your accounts.

## 0. Before the LLC paperwork lands
- 🔧 Package name `com.brinksoftware.omnivex`, version 1.0.0. The package name is permanent after the first upload.
- 🔧 Upload keystore at `C:\Users\brink\Documents\Games\omnivex-signing\` (outside the repo).
  - **Back up this folder now**, to a USB stick plus a password manager or private cloud drive. If you lose it before enrolling in Play App Signing, you can never update the app.
- 🔧 Privacy policy is live at `https://omnivex-one.vercel.app/privacy.html`. Replace the contact placeholder with the LLC email.
- Get a **D-U-N-S number** for the LLC (free from Dun & Bradstreet, takes about 1–30 days). Google requires it for organization developer accounts, so request it the day the LLC is approved.
- Set up a business email (e.g. support@brinksoftware…). It's shown publicly on the listing.

## 1. Create the Play Console account (needs the LLC + D-U-N-S)
1. Go to play.google.com/console, choose **Organization** account, and pay the $25 one-time fee.
2. Verify identity, D-U-N-S, address and phone. This can take a few days.
3. Set up the **payments profile** (Monetize → payments profile) with the LLC bank account. You need this before you can sell IAP.

## 2. Ads: the same AdMob account as our other games
**Decide first: AdMob directly (recommended) or LevelPlay.** AdMob directly means one account, one `app-ads.txt` and the same rules for children as Chaos Factory and Bloom Blocks. LevelPlay mixes several networks, and every one of them would have to be on Google's Families list.
1. In AdMob: Apps → Add app → "not published". Then two ad units: `Omnivex_Rewarded` and `Omnivex_Interstitial`. Content rating PG, sensitive categories blocked.
2. Ask Claude to add Google's Mobile Ads package for Unity (a download, so it needs your OK) and to connect it behind `IAdProvider`. The age rules, pauses and rewards are already in the game.
3. The `app-ads.txt` line on https://brinksoftware.netlify.app covers this game too.
4. Test ads stay in every build. **Real ads need one clear yes from you** and then only go into the Google Play version.

## 3. Age and consent
- 🔧 The game asks for the birthday after the first games, keeps only the age group and applies the rules in `docs/MONETIZATION.md`. No ad company hears anything before that.
- **Not done yet: Google's consent form (UMP).** Google requires it for players in the EEA, UK and Switzerland. It comes with the Mobile Ads package and fits behind `IConsentPlatform`. Without it, leave those countries out of the first release.
- **Not done yet: Google's Play Age Signals library.** Texas requires it now, California from January 1, 2027, and Brazil already. It is a small download (needs your OK) behind `ServicesHub.StoreAge`. The game's side is ready: a younger age from Google Play switches ads off.
- A legal look at the privacy page before release is money well spent, because children play.

## 4. Create the app in Play Console
1. Create app → Omnivex: Evolve & Devour, Game, Free.
2. Fill in **App content** using `docs/PLAY_STORE_LISTING.md`: privacy policy, ads = yes, target audience (you confirm the age groups), content rating, data safety, government app = no, financial features = none.
3. Fill in the **Main store listing** with the texts and graphics from the same file.
4. **Monetize → Products → In-app products**: create each product ID from the listing kit and activate them.
5. Then set `"realBillingOnAndroid": true` in `Assets/Omnivex/Resources/OmnivexMonetization.json` and rebuild. **Never ship to production with it false**: the test store hands out purchases for free.

## 5. First upload: internal testing (about 1 hour)
1. Build the AAB with `Omnivex ▸ Build Android (AAB, Play)`, or ask Claude to. Output goes to `Builds/Android/Omnivex-1.0.0-N.aab`.
2. Testing → Internal testing → Create release, then upload the AAB. Accept **Play App Signing** (Google holds the app key; your keystore is the upload key).
3. Add yourself as a tester and install from the opt-in link. Check that purchases show real prices (licence testers aren't charged), and that test ads load.

### What to try on a real phone (15 minutes)
Everything here has been played on the computer; only a real phone shows how it feels in the hand.
1. PLAY, steer with your thumb, dash with the orange button. Is it smooth?
2. Eat until EVOLVE! and pick a power. Then meet the Jelly Queen and beat her.
3. Turn the phone upright and back while you play.
4. Press Back (or swipe in from the edge) in a menu, in the game and on the home screen: one step back each time, and it asks before it leaves.
5. Pull down the notifications while you play, and switch to another app: the game waits for you on the pause card.
6. Tap every purple button that says AD. Until launch it shows a test ad and still pays out.
7. Settings: sounds, vibration, screen shake.
8. After 15 minutes: is the phone still cool, and the game still smooth?

## 6. Closed test (recommended; organization accounts are exempt from the 12-tester rule)
- Accounts created after Nov 2023 as **personal** need 12+ testers opted in for 14 continuous days before production access. **Organization accounts are exempt.**
- Even so, run a small closed test (friends and family, 1–2 weeks) for crash and ANR data from real phones. Watch Android vitals: ANR rate under 0.47% and crash rate under 1.09%.

## 7. Production
1. Production → Create release, then promote the tested build. Use a staged rollout: 20%, then 50%, then 100% over a few days.
2. Countries: start worldwide, or English-speaking only for a cleaner first week of data.
3. Review usually takes 1–7 days for a new app.

## 8. After launch
- Before the production build: `"adsTestMode": false` and `"realBillingOnAndroid": true` in `OmnivexMonetization.json`.
- Watch daily: installs, D1/D7 retention (aim for D1 ≥ 35%, D7 ≥ 12%), ARPDAU, ad fill rate and crash rate.
- Push an update every 2–4 weeks. Content updates (new mutators, forms, events) keep the store algorithm interested.
- When profits allow: Apple Developer ($99/yr) plus a cloud Mac build (Unity Build Automation or Codemagic) for the iOS port. The code is already cross-platform.

## Updating the app later
1. Bump `AppVersion` in `Assets/Omnivex/Editor/ProjectSetup.cs` (e.g. 1.0.1). The versionCode increments automatically on each AAB build.
2. Build the AAB, upload it to internal testing, then promote.
