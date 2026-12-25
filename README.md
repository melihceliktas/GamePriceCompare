# Game Price Compare (Windows Desktop App)

A standalone C# WPF Windows application that compares video game prices across **PC, Nintendo Switch, Xbox, PlayStation, iOS, and Android**, plus a built-in **Recommendations** sub-app based on your favorite games.

No extra SDKs or runtimes are needed — it compiles directly with Windows' built-in `.NET Framework` compiler (`csc.exe`).

## Run the Website
1. **Full Multi-Platform Mode (recommended)** — run:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\start-website.ps1
   ```
   This starts `GamePriceCompareWeb.exe` on `http://127.0.0.1:5180/` and opens your browser. It reuses the exact same C# backend (so Nintendo Switch, Xbox, PlayStation, iOS, Android, PC, and SteamSpy recommendations all work with zero CORS issues, and favorites are shared with the desktop app!).
2. **Static Browser Mode** — open [web/index.html](web/index.html) directly (or deploy the `web\` folder to GitHub Pages / Netlify / Vercel). In static mode, PC prices via CheapShark, live exchange rates, `localStorage` favorites, and the built-in recommendation catalog work directly in the browser.

## Run the Desktop App
Double-click `GamePriceCompare.exe`.

## Platforms & Sources
- **PC**: CheapShark API (Steam, GOG, Epic Games Store, Humble Store, GreenManGaming, Fanatical, GamersGate, etc. + historical low)
- **Nintendo Switch**: Nintendo Europe eShop Solr API (live EUR prices converted to your selected currency, discounts, cover art, direct eShop links)
- **Xbox**: Microsoft Store Display Catalog API (`autosuggest` + `products?bigIds=...` for live prices, MSRP, discounts, box art, Xbox Store links)
- **iOS**: Apple iTunes Search API (official App Store game prices, currency, ratings, direct App Store links)
- **PlayStation**: PlayStation Store public Chihiro endpoint when reachable, with automatic direct `store.playstation.com` search link fallback if blocked
- **Android**: Google Play Store best-effort search parsing with automatic direct `play.google.com` search link fallback

## Features
- **Platform selector bar**: switch between `All Platforms`, `PC`, `Nintendo Switch`, `Xbox`, `PlayStation`, `iOS`, and `Android`
- **Smart search ranking vs. price sorting**:
  - The **Games list** ranks titles by **relevance & popularity** (exact title matches, multi-platform availability, review volume, and automatic filtering of companion/guide/wallpaper/quiz junk on mobile app stores)
  - Each game's **Price Listings page** sorts every store/platform offer for *that* game **lowest → highest**, highlighting `BEST` and discount badges
- **In-app currency selector** (`USD`, `EUR`, `TRY`, `GBP`, `CAD`, `AUD`, `JPY`, `BRL`, `PLN`, `CHF`, `SEK`, `NOK`, `CNY`, `KRW`, `INR`, `UAH`) with live cross-currency conversion via `open.er-api.com` (plus offline fallback rates)
- **Direct store links** opened safely in your default browser
- **Recommendations sub-app (`★ Recommendations` tab)**:
  - Save your favorite games (either via **☆ Add Favorite** in Price Compare or the inline search inside Recommendations) — stored locally in `%APPDATA%\GamePriceCompare\favorites.json`
  - Builds a taste profile from your favorites' tags, genres, developers, and publishers via the free **SteamSpy API** (with **Steam Store API** & built-in catalog fallback if unavailable)
  - Ranks matching games with a `% MATCH` badge, clear "why you might like it" reasons, community rating %, converted price, quick filters (`All Picks`, `On Sale`, `Budget (< $20)`, `90%+ Positive`), and a one-click **Compare Prices →** button back into the price comparator

## Rebuild from Source
```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

## Notes
- Stores report native prices in different currencies (e.g., USD on CheapShark/iOS US/Xbox US, EUR on Nintendo eShop EU). The app converts everything through USD into your selected display currency, so final checkout prices may vary depending on regional store pricing and taxes.
- PlayStation Store and Google Play do not offer open keyless pricing APIs; when live requests are blocked or omit prices, the app clearly marks them as **STORE LINK** cards that open the official store search page.
- Source files live in `src\`:
  - `Models.cs` — data models, platform helpers, currency cross-conversion, fallback rates
  - `FavoritesStore.cs` — persistent local favorites list (`%APPDATA%\GamePriceCompare\favorites.json`)
  - `ApiClients.cs` — CheapShark API + exchange rate API clients & JSON parsing
  - `PlatformClients.cs` — iOS, Nintendo Switch, Xbox, PlayStation, Android clients & multi-platform aggregator
  - `RecommendationEngine.cs` — SteamSpy / Steam Store taste profiler, recommender & fallback catalog
  - `MainWindow.cs` — dark-mode WPF desktop shell & PC Price Compare view
  - `MultiPlatformView.cs` — Platform selector bar & unified cross-platform comparison view
  - `RecommendationsView.cs` — Favorites & Recommendations sub-app view
  - `Program.cs` — application entry point
