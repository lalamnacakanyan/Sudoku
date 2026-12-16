# Play Console: Data safety answer sheet (Classic Sudoku)

Where: Play Console > your app > **Policy and programs > App content > Data safety**.
Date prepared: 2026-12-16. The developer ("dalaga") has **no server, no accounts, no analytics SDK**, so everything below
comes from the single third-party SDK: **Google Mobile Ads (AdMob) + UMP**.
Source for the SDK facts: Google's page "Google Play's Data safety section" for the Mobile Ads SDK
(https://developers.google.com/admob/android/privacy/play-data-disclosure): the SDK automatically collects and shares
IP address, user product interactions, diagnostic information and device/account identifiers (Android ad ID, app set ID)
for advertising, analytics and fraud prevention; all of it is encrypted in transit (TLS).
**Re-check that page before you submit** (the page I read describes the legacy SDK 25.6.0; this app uses the Next-Gen
Google Mobile Ads SDK through Plugin.AdMob, which Google documents on the same site).

## Section 1 - Data collection and security

| Question | Answer | Why |
|---|---|---|
| Does your app collect or share any of the required user data types? | **Yes** | The AdMob SDK collects/shares the data types below. "Collect" includes data an SDK in your app sends off the device. |
| Is all of the user data collected by your app encrypted in transit? | **Yes** | Google states Mobile Ads SDK data is sent over TLS. The app itself sends nothing. |
| Do you provide a way for users to request that their data be deleted? | **No** (if the form forces a choice) | The developer holds no data and has no accounts. Users can reset/delete their advertising ID in Android settings, and uninstalling removes all local data. The privacy policy explains this and gives dalagagames@gmail.com. If Play asks "app lets users create an account": **No**. |
| Is your app committed to follow the Play Families Policy? | **No** | Target audience is 13+, not children (see below). |

## Section 2 - Data types (tick ONLY these)

For each: **Collected = Yes, Shared = Yes, Ephemeral processing = No, Required (users cannot turn it off in-app)**.
Purposes for every row: **Advertising or marketing; Analytics; Fraud prevention, security, and compliance**
(this is exactly the purpose set Google lists for the SDK; do NOT add "App functionality" or "Personalization" unless you change how the app works).

| Play data category / type | Collected | Shared | What it is in this app |
|---|---|---|---|
| **Location > Approximate location** | Yes | Yes | The SDK sends the IP address, from which Google derives a general location. |
| **App activity > App interactions** | Yes | Yes | Ad impressions, taps, video views, app launches (SDK "user product interactions"). |
| **App info and performance > Diagnostics** | Yes | Yes | SDK/app performance and crash information collected by the SDK. (Also tick **Crash logs** if the form lists it separately.) |
| **Device or other IDs** | Yes | Yes | Android advertising ID, app set ID. |

**Not collected / not shared (answer "No" for all):** Personal info (name, email, user IDs, address, phone, race, political,
religion, sexual orientation, other), Financial info (payments, purchase history, credit info), Health and fitness,
Messages, Photos and videos, Audio, Files and docs, Calendar, Contacts, Web browsing, Precise location, App activity
(in-app search history, installed apps, other user-generated content, other actions).
The app has **no in-app purchases** today (the "Remove ads" purchase is only a disabled hook). If you enable it later, update
Financial info > Purchase history and the content rating answers.

## Section 3 - Related declarations you will be asked in App content

| Declaration | Answer | Why |
|---|---|---|
| Privacy policy URL | `https://<your host>/classic-sudoku/privacy.html` (the file in `legal/`) | Mandatory. Must be public, not a PDF. |
| Ads | **Yes, my app contains ads** | Banner, interstitial, rewarded (AdMob). |
| Advertising ID | **Yes**, the app uses the advertising ID. Purposes: **Advertising or marketing**, **Analytics**, **Fraud prevention** | `AD_ID` permission is in the manifest (required from target API 33). If you answered No, Play would flag the manifest. |
| Target audience and content | **13-15, 16-17, 18+** (do NOT tick any age under 13) | The privacy policy and terms say 13+. Ticking under-13 would trigger the Families policy and child-directed ad rules the app is not built for. |
| App access | All functionality available without special access | No login. |
| Government app / Financial features / Health / News | **No** to all | |
| Data collected by the developer | None | No server. |

## What must stay true (or the form becomes wrong)
- No analytics/crash SDK (Firebase, AppCenter, Sentry...) may be added without updating this sheet and the policy.
- Ad requests only after UMP consent (implemented). If you ever pass `tagForChildDirectedTreatment`, the Families policy applies.
