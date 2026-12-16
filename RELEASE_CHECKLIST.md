# Release checklist - Classic Sudoku (dalaga)

## A. Values to paste (nothing else in the repo needs real IDs)
File: `ClassicSudoku/AdMob.config.props`
| Property | Where to get it |
|---|---|
| `AdMobAppId` | AdMob console > Apps > Classic Sudoku > App settings (`ca-app-pub-...~...`) |
| `AdMobBannerUnitId` | AdMob > Ad units > Banner |
| `AdMobInterstitialUnitId` | AdMob > Ad units > Interstitial |
| `AdMobRewardedUnitId` | AdMob > Ad units > Rewarded (reward: 1 hint, amount 1) |
| `PrivacyPolicyUrl`, `TermsOfUseUrl` | where you host `legal/privacy.html` and `legal/terms.html` (+ `-hy` versions) |
Release builds FAIL while any value still says `REPLACE_ME`. Debug builds always use Google's test ids.

## B. Build the AAB (on your machine, signing secrets are NOT in the repo)
```
dotnet build ClassicSudoku/ClassicSudoku.csproj -f net11.0-android -c Release ^
  -p:AndroidKeyStore=true -p:AndroidSigningKeyStore=<path>.keystore ^
  -p:AndroidSigningKeyAlias=<alias> -p:AndroidSigningKeyPass=env:KEYPASS -p:AndroidSigningStorePass=env:STOREPASS
```
(or `dotnet publish -f net11.0-android -c Release` with the same properties). Output: `bin/Release/net11.0-android/*-Signed.aab`.
Raise `ApplicationVersion` (versionCode) for every upload; `ApplicationDisplayVersion` is the visible versionName.
Use Play App Signing (recommended): the keystore you pass is your *upload key*.

## C. Browser tasks
1. **AdMob** (admob.google.com): add app (Android, "not yet published" is fine) > copy App ID; create 3 ad units (banner, interstitial, rewarded);
   **Privacy & messaging**: create and PUBLISH a GDPR message (EEA/UK) and, if you want US states, the US-states message - without a published
   message the consent form never appears; Settings: set content rating/ad filters as you like. Link the app to its Play listing after publishing.
2. **Play Console > Create app**: name, default language, Game, Free, accept declarations.
3. **Set up your app** (Dashboard checklist): Privacy policy URL; App access (no restrictions); Ads (Yes); Content rating (`store/ContentRating.md`);
   Target audience (13+); Data safety (`store/DataSafety.md`); Advertising ID (Yes); Government/Financial/Health (No); App category.
4. **Main store listing**: paste texts from `store/Listing.md` (English + add Armenian translation); icon 512x512, feature graphic 1024x500, screenshots.
5. **Testing > Internal testing > Create release**: upload the signed `.aab`, add testers (your Gmail), roll out, install from the opt-in link.
6. On the tester device check the checklist in section D, then promote to Closed/Production. (New personal accounts must run a closed test
   with the required number of testers for 14 days before production.)

## D. Test on a real device before promoting
- First launch: consent form appears in EEA (use a VPN or test-device settings), no ad before you answer.
- Hint button: dialog > "Not now" shows no ad; "Watch ad" shows the ad; close early -> no hint; finish -> exactly one cell revealed.
- Airplane mode: hint says "Ad not available, try again in a moment." and gives nothing; game still plays.
- Kill the app mid-game from recents: Continue on the home screen restores board, notes, timer (paused).
- Interstitial: appears only after finishing the 3rd game (then every 3rd, at least 3 min apart), only when you tap New Game/Home.
- Rotate the phone / small phone / tablet: board and number pad visible.
