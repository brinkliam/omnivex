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

## 2. Ads: LevelPlay (ironSource) account
1. Sign up at platform.ironsrc.com (LevelPlay) as the LLC and add a payout method.
2. Add the app: Android, "not yet live", package `com.brinksoftware.omnivex`.
3. Copy the **App Key**, then create ad units: **Rewarded** and **Interstitial**.
4. Turn on the networks you want (start with LevelPlay's defaults plus AdMob and Unity Ads). AdMob needs its own account and app ID.
5. Put the App Key and the two ad unit IDs into `Assets/Omnivex/Resources/OmnivexMonetization.json` (`levelPlayAppKeyAndroid`, `rewardedAdUnitAndroid`, `interstitialAdUnitAndroid`). The game reads them at start-up, so no code changes are needed. Until a key is there, phone builds show no ads at all.
6. Keep **test mode** on until the closed test is done. Register your phone as a test device in LevelPlay.
7. Upload an `app-ads.txt` with your network lines to `https://omnivex-one.vercel.app/app-ads.txt` (or your developer website), and set the developer website on the Play listing to match.

## 3. Consent (GDPR/UK/Swiss)
- The game has its own consent screen, and no ad SDK starts until the player answers. The answer is passed to LevelPlay (`SetConsent`, `do_not_sell`, child-directed flags).
- **Not done yet:** Google requires a *Google-certified* consent form (UMP or another certified CMP) to serve AdMob ads to players in the EEA, UK and Switzerland. Until that is added (ask Claude: it's the Google UMP SDK behind the existing `IConsentPlatform`), either leave AdMob off in LevelPlay for those countries, or exclude the EEA/UK/Switzerland from the first release.

## 4. Create the app in Play Console
1. Create app → Omnivex: Evolve & Devour, Game, Free.
2. Fill in **App content** using `docs/PLAY_STORE_LISTING.md`: privacy policy, ads = yes, target audience 13+, content rating, data safety, government app = no, financial features = none.
3. Fill in the **Main store listing** with the texts and graphics from the same file.
4. **Monetize → Products → In-app products**: create each product ID from the listing kit and activate them.
5. Then set `"realBillingOnAndroid": true` in `Assets/Omnivex/Resources/OmnivexMonetization.json` and rebuild. **Never ship to production with it false**: the test store hands out purchases for free.

## 5. First upload: internal testing (about 1 hour)
1. Build the AAB with `Omnivex ▸ Build Android (AAB, Play)`, or ask Claude to. Output goes to `Builds/Android/Omnivex-1.0.0-N.aab`.
2. Testing → Internal testing → Create release, then upload the AAB. Accept **Play App Signing** (Google holds the app key; your keystore is the upload key).
3. Add yourself as a tester and install from the opt-in link. Check that purchases show real prices (licence testers aren't charged), and that test ads load.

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
