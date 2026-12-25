(function () {
  "use strict";

  const CURRENCIES = [
    { code: "USD", symbol: "$", decimals: 2, after: false },
    { code: "EUR", symbol: "€", decimals: 2, after: false },
    { code: "TRY", symbol: "₺", decimals: 2, after: false },
    { code: "GBP", symbol: "£", decimals: 2, after: false },
    { code: "CAD", symbol: "C$", decimals: 2, after: false },
    { code: "AUD", symbol: "A$", decimals: 2, after: false },
    { code: "JPY", symbol: "¥", decimals: 0, after: false },
    { code: "BRL", symbol: "R$", decimals: 2, after: false },
    { code: "PLN", symbol: "zł", decimals: 2, after: true },
    { code: "CHF", symbol: "CHF ", decimals: 2, after: false },
    { code: "SEK", symbol: " kr", decimals: 2, after: true },
    { code: "NOK", symbol: " kr", decimals: 2, after: true },
    { code: "CNY", symbol: "¥", decimals: 2, after: false },
    { code: "KRW", symbol: "₩", decimals: 0, after: false },
    { code: "INR", symbol: "₹", decimals: 2, after: false },
    { code: "UAH", symbol: "₴", decimals: 2, after: true }
  ];

  const FALLBACK_RATES = {
    USD: 1, EUR: 0.92, TRY: 35, GBP: 0.79, CAD: 1.4, AUD: 1.54, JPY: 152,
    BRL: 5.8, PLN: 4.05, CHF: 0.88, SEK: 10.7, NOK: 11, CNY: 7.25, KRW: 1400, INR: 84.5, UAH: 41.5
  };

  const PLATFORMS = [
    { key: "All", label: "All Platforms", short: "All" },
    { key: "PC", label: "PC", short: "PC" },
    { key: "Switch", label: "Nintendo Switch", short: "Switch" },
    { key: "Xbox", label: "Xbox", short: "Xbox" },
    { key: "PlayStation", label: "PlayStation", short: "PS" },
    { key: "iOS", label: "iOS", short: "iOS" },
    { key: "Android", label: "Android", short: "Android" }
  ];

  const QUICK_QUERIES = {
    All: ["Elden Ring", "Hollow Knight", "Breath of the Wild", "Minecraft", "Stardew Valley", "Baldur's Gate 3"],
    PC: ["Hollow Knight", "Elden Ring", "The Witcher 3", "Red Dead Redemption 2", "Cyberpunk 2077", "Baldur's Gate 3"],
    Switch: ["Breath of the Wild", "Mario Kart", "Hollow Knight", "Stardew Valley", "Hades", "Metroid"],
    Xbox: ["Halo", "Forza", "Elden Ring", "Starfield", "Hollow Knight", "Minecraft"],
    PlayStation: ["Spider-Man", "God of War", "The Last of Us", "Elden Ring", "Cyberpunk 2077", "Bloodborne"],
    iOS: ["Minecraft", "Stardew Valley", "Terraria", "Balatro", "Monument Valley", "Dead Cells"],
    Android: ["Minecraft", "Stardew Valley", "Terraria", "Balatro", "Dead Cells", "Monument Valley"]
  };

  const STATIC_CATALOG = [
    { steamAppId: "367520", title: "Hollow Knight", developer: "Team Cherry", priceUsd: 14.99, posPct: 97, tags: ["Metroidvania", "Souls-like", "Platformer", "Atmospheric", "Difficult", "Indie"] },
    { steamAppId: "1057090", title: "Ori and the Will of the Wisps", developer: "Moon Studios", priceUsd: 29.99, posPct: 96, tags: ["Metroidvania", "Platformer", "Atmospheric", "Story Rich"] },
    { steamAppId: "774361", title: "Blasphemous", developer: "The Game Kitchen", priceUsd: 24.99, posPct: 90, tags: ["Metroidvania", "Souls-like", "Dark Fantasy", "Pixel Graphics", "Difficult"] },
    { steamAppId: "1868140", title: "Nine Sols", developer: "RedCandleGames", priceUsd: 29.99, posPct: 95, tags: ["Metroidvania", "Souls-like", "Difficult", "Action", "Story Rich"] },
    { steamAppId: "588650", title: "Dead Cells", developer: "Motion Twin", priceUsd: 24.99, posPct: 97, tags: ["Roguelike", "Metroidvania", "Action", "Pixel Graphics", "Difficult"] },
    { steamAppId: "1145360", title: "Hades", developer: "Supergiant Games", priceUsd: 24.99, posPct: 98, tags: ["Roguelike", "Action RPG", "Hack and Slash", "Story Rich", "Mythology"] },
    { steamAppId: "646570", title: "Slay the Spire", developer: "Mega Crit", priceUsd: 24.99, posPct: 97, tags: ["Roguelike", "Deckbuilder", "Card Game", "Turn-Based", "Strategy"] },
    { steamAppId: "2379780", title: "Balatro", developer: "LocalThunk", priceUsd: 14.99, posPct: 97, tags: ["Roguelike", "Deckbuilder", "Card Game", "Strategy", "Indie"] },
    { steamAppId: "1245620", title: "ELDEN RING", developer: "FromSoftware", priceUsd: 59.99, posPct: 92, tags: ["Souls-like", "Open World", "Dark Fantasy", "Action RPG", "Difficult"] },
    { steamAppId: "814380", title: "Sekiro: Shadows Die Twice", developer: "FromSoftware", priceUsd: 59.99, posPct: 95, tags: ["Souls-like", "Action", "Difficult", "Stealth", "Dark Fantasy"] },
    { steamAppId: "1627720", title: "Lies of P", developer: "NEOWIZ", priceUsd: 59.99, posPct: 92, tags: ["Souls-like", "Dark Fantasy", "Action RPG", "Difficult", "Story Rich"] },
    { steamAppId: "292030", title: "The Witcher 3: Wild Hunt", developer: "CD PROJEKT RED", priceUsd: 39.99, posPct: 96, tags: ["Open World", "RPG", "Story Rich", "Choices Matter", "Fantasy"] },
    { steamAppId: "1091500", title: "Cyberpunk 2077", developer: "CD PROJEKT RED", priceUsd: 59.99, posPct: 84, tags: ["Cyberpunk", "Open World", "RPG", "Sci-fi", "Story Rich", "FPS"] },
    { steamAppId: "1174180", title: "Red Dead Redemption 2", developer: "Rockstar Games", priceUsd: 59.99, posPct: 91, tags: ["Open World", "Story Rich", "Western", "Action", "Atmospheric"] },
    { steamAppId: "1086940", title: "Baldur's Gate 3", developer: "Larian Studios", priceUsd: 59.99, posPct: 96, tags: ["RPG", "Turn-Based", "Choices Matter", "Fantasy", "Story Rich", "Co-op"] },
    { steamAppId: "435150", title: "Divinity: Original Sin 2", developer: "Larian Studios", priceUsd: 44.99, posPct: 95, tags: ["RPG", "Turn-Based", "Choices Matter", "Fantasy", "Co-op", "Strategy"] },
    { steamAppId: "413150", title: "Stardew Valley", developer: "ConcernedApe", priceUsd: 14.99, posPct: 98, tags: ["Farming Sim", "Cozy", "Life Sim", "Pixel Graphics", "Co-op", "RPG"] },
    { steamAppId: "105600", title: "Terraria", developer: "Re-Logic", priceUsd: 9.99, posPct: 97, tags: ["Sandbox", "Survival", "Open World", "Crafting", "Pixel Graphics", "Co-op"] },
    { steamAppId: "427520", title: "Factorio", developer: "Wube Software", priceUsd: 35.0, posPct: 97, tags: ["Automation", "Base Building", "Strategy", "Sandbox", "Sci-fi", "Co-op"] },
    { steamAppId: "294100", title: "RimWorld", developer: "Ludeon Studios", priceUsd: 34.99, posPct: 98, tags: ["Colony Sim", "Base Building", "Strategy", "Survival", "Sci-fi", "Sandbox"] },
    { steamAppId: "264710", title: "Subnautica", developer: "Unknown Worlds", priceUsd: 29.99, posPct: 96, tags: ["Survival", "Open World", "Exploration", "Sci-fi", "Crafting", "Atmospheric"] },
    { steamAppId: "753640", title: "Outer Wilds", developer: "Mobius Digital", priceUsd: 24.99, posPct: 95, tags: ["Exploration", "Puzzle", "Mystery", "Sci-fi", "Space", "Atmospheric"] },
    { steamAppId: "504230", title: "Celeste", developer: "Maddy Makes Games", priceUsd: 19.99, posPct: 97, tags: ["Platformer", "Difficult", "Pixel Graphics", "Story Rich", "Indie"] },
    { steamAppId: "2050650", title: "Resident Evil 4", developer: "CAPCOM", priceUsd: 39.99, posPct: 97, tags: ["Horror", "Survival Horror", "Action", "Third Person", "Zombies"] }
  ];

  const LOCAL_FAVS_KEY = "gpc_web_favorites_v1";

  const state = {
    useLocalApi: false,
    activeTab: "compare",
    selectedPlatform: "All",
    currency: CURRENCIES[0],
    rates: { ...FALLBACK_RATES },
    ratesLive: false,
    stores: {},
    lastQuery: "",
    lastPlatformResult: null,
    selectedGameKey: null,
    showingPcDetailOverride: false,
    pcGames: [],
    selectedPcGameId: null,
    pcDetail: null,
    favorites: [],
    lastRecResult: null,
    recFilter: "ALL",
    searchSeq: 0
  };

  const els = {};

  function cacheElements() {
    [
      "searchForm", "searchInput", "searchBtn", "topDealsBtn",
      "currencySelect", "refreshRatesBtn",
      "tabCompare", "tabRecommend", "tabRecommendLabel", "modeBadge",
      "compareView", "recommendView", "platformPills",
      "resultsHeader", "resultsContainer", "compareEmpty", "compareDetail",
      "favHeader", "favClearBtn", "favSearchForm", "favSearchInput", "favSearchBtn", "favDropdown", "favListContainer",
      "tasteEmpty", "tasteTags", "recSubtitle", "findRecsBtn", "recFilterBar", "recEmpty", "recListContainer",
      "statusMessage", "rateStatus", "storeStatus"
    ].forEach((id) => { els[id] = document.getElementById(id); });
  }

  function escapeHtml(value) {
    return String(value == null ? "" : value)
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#39;");
  }

  function safeStoreUrl(url) {
    try {
      const parsed = new URL(url);
      if (parsed.protocol !== "https:") return "#";
      const h = parsed.hostname.toLowerCase();
      if (
        (h === "www.cheapshark.com" && parsed.pathname.toLowerCase().startsWith("/redirect")) ||
        h === "apps.apple.com" || h === "itunes.apple.com" ||
        h.endsWith(".nintendo.co.uk") || h.endsWith(".nintendo.com") || h.endsWith(".nintendo.eu") ||
        h === "nintendo.co.uk" || h === "nintendo.com" ||
        h === "www.xbox.com" || h === "xbox.com" || h === "www.microsoft.com" || h === "apps.microsoft.com" ||
        h === "store.playstation.com" || h === "play.google.com"
      ) {
        return parsed.toString();
      }
      return "#";
    } catch {
      return "#";
    }
  }

  function normalizeTitle(title) {
    return String(title || "").toLowerCase().replace(/[^a-z0-9]/g, "");
  }

  function getRate(code) {
    const key = String(code || "USD").toUpperCase();
    const val = state.rates[key];
    return val && val > 0 ? val : 1;
  }

  function convertMoney(amount, fromCode, toCode) {
    const from = String(fromCode || "USD").toUpperCase();
    const to = String(toCode || "USD").toUpperCase();
    if (from === to) return Number(amount || 0);
    const usd = Number(amount || 0) / getRate(from);
    return usd * getRate(to);
  }

  function formatMoney(amount, fromCode) {
    const num = Number(amount || 0);
    if (num <= 0) return "Free";
    const converted = convertMoney(num, fromCode || "USD", state.currency.code);
    const formatted = converted.toLocaleString(undefined, {
      minimumFractionDigits: state.currency.decimals,
      maximumFractionDigits: state.currency.decimals
    });
    if (state.currency.after) {
      return formatted + (state.currency.symbol.startsWith(" ") ? state.currency.symbol : " " + state.currency.symbol);
    }
    return state.currency.symbol + formatted;
  }

  function setStatus(msg, isError) {
    els.statusMessage.textContent = msg;
    const footer = els.statusMessage.closest(".statusbar");
    if (footer) footer.classList.toggle("error", !!isError);
  }

  function updateRateStatus() {
    if (state.currency.code === "USD") {
      els.rateStatus.textContent = state.ratesLive ? "Prices in USD (live FX ready)" : "Prices in USD (offline FX fallback)";
      return;
    }
    const rate = getRate(state.currency.code);
    els.rateStatus.textContent = `1 USD = ${rate.toFixed(rate < 10 ? 4 : 2)} ${state.currency.code} (${state.ratesLive ? "live" : "approx. offline"})`;
  }

  function updateFavCount() {
    const n = state.favorites.length;
    els.tabRecommendLabel.textContent = n > 0 ? `★ Recommendations (${n})` : "★ Recommendations";
    els.favHeader.textContent = `MY FAVORITES (${n})`;
    els.favClearBtn.classList.toggle("hidden", n === 0);
  }

  function isFavorite(gameId, steamAppId, title) {
    const norm = normalizeTitle(title);
    return state.favorites.some((f) =>
      (gameId && f.gameId && String(f.gameId) === String(gameId)) ||
      (steamAppId && f.steamAppId && String(f.steamAppId) === String(steamAppId)) ||
      (norm && normalizeTitle(f.title) === norm)
    );
  }

  async function init() {
    cacheElements();
    renderCurrencyOptions();
    renderPlatformPills();
    bindEvents();

    // Detect if running via our local C# API proxy server
    if (location.protocol.startsWith("http")) {
      try {
        const res = await fetch("/api/health", { cache: "no-store" });
        if (res.ok) {
          const info = await res.json();
          if (info && info.status === "ok") {
            state.useLocalApi = true;
          }
        }
      } catch {
        state.useLocalApi = false;
      }
    }

    if (state.useLocalApi) {
      els.modeBadge.textContent = "● Live Multi-Platform API";
      els.modeBadge.classList.add("live-proxy");
      els.modeBadge.title = "Connected to local C# server (PC, Switch, Xbox, PlayStation, iOS, Android + SteamSpy recommendations)";
    } else {
      els.modeBadge.textContent = "● Static Browser Mode";
      els.modeBadge.classList.add("static-mode");
      els.modeBadge.title = "Running directly in browser (PC via CheapShark live; run start-website.ps1 for full Switch/Xbox/PS/iOS/Android live APIs)";
    }

    renderQuickSuggestions();
    await Promise.all([loadStores(), loadRates(), loadFavorites()]);
    els.searchInput.focus();
  }

  function renderCurrencyOptions() {
    els.currencySelect.innerHTML = CURRENCIES.map(
      (c) => `<option value="${c.code}">${c.code} (${c.symbol.trim()})</option>`
    ).join("");
  }

  function renderPlatformPills() {
    els.platformPills.innerHTML = PLATFORMS.map((p) => {
      const active = state.selectedPlatform === p.key;
      const cls = active ? `plat-btn active plat-${p.key}` : "plat-btn";
      return `<button type="button" class="${cls}" data-platform="${p.key}">${escapeHtml(p.label)}</button>`;
    }).join("");

    els.platformPills.querySelectorAll(".plat-btn").forEach((btn) => {
      btn.addEventListener("click", () => selectPlatform(btn.dataset.platform));
    });
  }

  function bindEvents() {
    els.searchForm.addEventListener("submit", (e) => {
      e.preventDefault();
      switchTab("compare");
      runActiveSearch(els.searchInput.value);
    });

    els.topDealsBtn.addEventListener("click", () => {
      switchTab("compare");
      state.selectedPlatform = "PC";
      renderPlatformPills();
      loadTopDeals();
    });

    els.currencySelect.addEventListener("change", () => {
      state.currency = CURRENCIES.find((c) => c.code === els.currencySelect.value) || CURRENCIES[0];
      updateRateStatus();
      rerenderActiveViews();
    });

    els.refreshRatesBtn.addEventListener("click", async () => {
      setStatus("Refreshing exchange rates...", false);
      await loadRates();
      rerenderActiveViews();
      setStatus(state.ratesLive ? "Exchange rates updated." : "Using offline fallback exchange rates.", !state.ratesLive);
    });

    els.tabCompare.addEventListener("click", () => switchTab("compare"));
    els.tabRecommend.addEventListener("click", () => switchTab("recommend"));

    els.favSearchForm.addEventListener("submit", (e) => {
      e.preventDefault();
      searchGamesToFavorite(els.favSearchInput.value);
    });

    els.favClearBtn.addEventListener("click", async () => {
      await clearFavorites();
      state.lastRecResult = null;
      renderFavorites();
      renderTasteProfile();
      renderRecommendations();
      setStatus("Cleared all favorites.", false);
    });

    els.findRecsBtn.addEventListener("click", generateRecommendations);
  }

  function switchTab(tab) {
    state.activeTab = tab;
    const isRec = tab === "recommend";
    els.compareView.classList.toggle("hidden", isRec);
    els.recommendView.classList.toggle("hidden", !isRec);
    els.tabCompare.classList.toggle("active", !isRec);
    els.tabRecommend.classList.toggle("active", isRec);
    if (isRec) {
      renderFavorites();
      renderRecommendations();
    }
  }

  async function selectPlatform(platform) {
    state.selectedPlatform = platform;
    state.showingPcDetailOverride = false;
    state.selectedGameKey = null;
    renderPlatformPills();
    const q = els.searchInput.value.trim();
    if (q.length >= 2) {
      await runActiveSearch(q);
    } else {
      renderQuickSuggestions();
      showCompareEmpty(
        "Searching on " + (PLATFORMS.find((p) => p.key === platform) || PLATFORMS[0]).label,
        "Enter a game title above or pick a popular suggestion on the left."
      );
      setStatus("Platform set to " + platform + ".", false);
    }
  }

  async function loadStores() {
    try {
      const url = state.useLocalApi ? "/api/stores" : "https://www.cheapshark.com/api/1.0/stores";
      const res = await fetch(url);
      const data = await res.json();
      const map = {};
      let active = 0;
      if (Array.isArray(data)) {
        data.forEach((s) => {
          const id = s.storeId || s.storeID;
          const name = s.storeName;
          const icon = s.iconUrl || (s.images && s.images.icon ? "https://www.cheapshark.com" + s.images.icon : "");
          if (id) {
            map[id] = { id, name, icon, isActive: s.isActive === true || s.isActive === 1 };
            if (map[id].isActive) active++;
          }
        });
      }
      state.stores = map;
      els.storeStatus.textContent = `PC stores: ${active} active`;
    } catch {
      els.storeStatus.textContent = "PC stores: unavailable";
    }
  }

  async function loadRates() {
    try {
      const url = state.useLocalApi ? "/api/rates" : "https://open.er-api.com/v6/latest/USD";
      const res = await fetch(url);
      const data = await res.json();
      if (state.useLocalApi && data && data.rates) {
        state.rates = data.rates;
        state.ratesLive = !!data.isLive;
      } else if (data && data.result === "success" && data.conversion_rates) {
        state.rates = data.conversion_rates;
        state.ratesLive = true;
      }
    } catch {
      state.ratesLive = false;
    }
    updateRateStatus();
  }

  async function loadFavorites() {
    if (state.useLocalApi) {
      try {
        const res = await fetch("/api/favorites");
        if (res.ok) {
          state.favorites = await res.json();
          updateFavCount();
          renderFavorites();
          return;
        }
      } catch {
        // Fallback below
      }
    }
    try {
      const raw = localStorage.getItem(LOCAL_FAVS_KEY);
      state.favorites = raw ? JSON.parse(raw) : [];
    } catch {
      state.favorites = [];
    }
    updateFavCount();
    renderFavorites();
  }

  async function toggleFavorite(item) {
    const exists = isFavorite(item.gameId, item.steamAppId, item.title);
    if (state.useLocalApi) {
      try {
        if (exists) {
          await fetch("/api/favorites", {
            method: "DELETE",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(item)
          });
        } else {
          await fetch("/api/favorites", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(item)
          });
        }
        await loadFavorites();
      } catch {
        setStatus("Could not update favorites on server.", true);
      }
    } else {
      if (exists) {
        const norm = normalizeTitle(item.title);
        state.favorites = state.favorites.filter((f) =>
          !(
            (item.gameId && f.gameId && String(f.gameId) === String(item.gameId)) ||
            (item.steamAppId && f.steamAppId && String(f.steamAppId) === String(item.steamAppId)) ||
            (norm && normalizeTitle(f.title) === norm)
          )
        );
      } else {
        state.favorites.push({
          gameId: item.gameId || "",
          steamAppId: item.steamAppId || "",
          title: item.title,
          thumbUrl: item.thumbUrl || ""
        });
      }
      try { localStorage.setItem(LOCAL_FAVS_KEY, JSON.stringify(state.favorites)); } catch {}
      updateFavCount();
      renderFavorites();
    }
    setStatus(exists ? `Removed "${item.title}" from favorites.` : `Added "${item.title}" to favorites!`, false);
    rerenderActiveViews();
  }

  async function clearFavorites() {
    if (state.useLocalApi) {
      try {
        await fetch("/api/favorites", {
          method: "DELETE",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({ clearAll: true })
        });
      } catch {}
    }
    state.favorites = [];
    try { localStorage.setItem(LOCAL_FAVS_KEY, "[]"); } catch {}
    updateFavCount();
  }

  function renderQuickSuggestions() {
    const list = QUICK_QUERIES[state.selectedPlatform] || QUICK_QUERIES.All;
    const platObj = PLATFORMS.find((p) => p.key === state.selectedPlatform) || PLATFORMS[0];
    els.resultsHeader.textContent = `POPULAR ON ${platObj.label.toUpperCase()}`;
    els.resultsContainer.innerHTML =
      `<div class="suggestion-hint">Pick a title to compare instantly:</div>` +
      list.map((t) => `<button type="button" class="btn btn-ghost suggestion-btn" data-q="${escapeHtml(t)}">${escapeHtml(t)}</button>`).join("");
    els.resultsContainer.querySelectorAll(".suggestion-btn").forEach((btn) => {
      btn.addEventListener("click", () => {
        els.searchInput.value = btn.dataset.q;
        runActiveSearch(btn.dataset.q);
      });
    });
  }

  function showCompareEmpty(title, desc) {
    els.compareDetail.classList.add("hidden");
    els.compareEmpty.classList.remove("hidden");
    els.compareEmpty.innerHTML = `<div class="empty-icon">🎮</div><h2>${escapeHtml(title)}</h2><p>${escapeHtml(desc)}</p>`;
  }

  async function runActiveSearch(rawQuery) {
    const query = String(rawQuery || "").trim();
    if (query.length < 2) {
      setStatus("Please enter at least 2 characters to search.", true);
      return;
    }
    state.lastQuery = query;
    const seq = ++state.searchSeq;
    setSearchBusy(true);
    state.showingPcDetailOverride = false;
    els.resultsHeader.textContent = `SEARCHING ${state.selectedPlatform.toUpperCase()}...`;
    showCompareEmpty(`Searching ${state.selectedPlatform === "All" ? "all platforms" : state.selectedPlatform}...`, `Looking up "${query}" across stores.`);
    setStatus(`Searching for "${query}"...`, false);

    try {
      if (state.useLocalApi) {
        const res = await fetch(
          `/api/search?q=${encodeURIComponent(query)}&platform=${encodeURIComponent(state.selectedPlatform)}&currency=${encodeURIComponent(state.currency.code)}`
        );
        if (!res.ok) throw new Error(`HTTP ${res.status}`);
        const data = await res.json();
        if (seq !== state.searchSeq) return;

        if (state.selectedPlatform === "PC") {
          state.pcGames = data.pcGames || [];
          state.lastPlatformResult = null;
          if (state.pcGames.length > 0) {
            state.selectedPcGameId = state.pcGames[0].gameId;
            renderPcSidebar();
            await loadPcDetail(state.pcGames[0].gameId);
          } else {
            renderPcSidebar();
            showCompareEmpty("No PC games found", `No matches for "${query}". Try a shorter title.`);
          }
        } else {
          state.lastPlatformResult = data;
          state.pcGames = data.pcGames || [];
          state.selectedGameKey = data.games && data.games.length > 0 ? data.games[0].canonicalKey : null;
          renderMultiPlatformSidebar();
          renderMultiPlatformDetail();
          const filtered = data.filteredJunkCount > 0 ? ` (${data.filteredJunkCount} junk/companion apps filtered)` : "";
          setStatus(`Found ${data.games ? data.games.length : 0} game(s) ranked by popularity & relevance${filtered}.`, false);
        }
      } else {
        // Static browser mode: live PC via CheapShark + direct store search fallback links for consoles/mobile
        await runStaticBrowserSearch(query, seq);
      }
    } catch (err) {
      if (seq !== state.searchSeq) return;
      els.resultsHeader.textContent = "SEARCH ERROR";
      showCompareEmpty("Search failed", err.message || "Could not reach price APIs.");
      setStatus("Search failed: " + (err.message || err), true);
    } finally {
      if (seq === state.searchSeq) setSearchBusy(false);
    }
  }

  async function runStaticBrowserSearch(query, seq) {
    const res = await fetch(`https://www.cheapshark.com/api/1.0/games?title=${encodeURIComponent(query)}&limit=20`);
    const rawGames = await res.json();
    if (seq !== state.searchSeq) return;

    const games = (Array.isArray(rawGames) ? rawGames : []).map((g) => ({
      gameId: g.gameID,
      steamAppId: g.steamAppID || "",
      title: g.external,
      cheapestUsd: Number(g.cheapest || 0),
      thumbUrl: g.thumb || ""
    }));
    // Rank exact / closer titles first
    const qLow = query.toLowerCase();
    games.sort((a, b) => {
      const sa = a.title.toLowerCase() === qLow ? 3 : a.title.toLowerCase().startsWith(qLow) ? 2 : a.title.toLowerCase().includes(qLow) ? 1 : 0;
      const sb = b.title.toLowerCase() === qLow ? 3 : b.title.toLowerCase().startsWith(qLow) ? 2 : b.title.toLowerCase().includes(qLow) ? 1 : 0;
      return sb - sa;
    });

    state.pcGames = games;
    if (state.selectedPlatform === "PC" || state.selectedPlatform === "All") {
      if (games.length > 0) {
        state.selectedPcGameId = games[0].gameId;
        state.showingPcDetailOverride = state.selectedPlatform === "All";
        renderPcSidebar();
        await loadPcDetail(games[0].gameId);
      } else {
        renderPcSidebar();
        showCompareEmpty("No games found", `No PC matches for "${query}". In Static Browser Mode, start start-website.ps1 for live Switch/Xbox/iOS APIs.`);
      }
      setStatus(`Found ${games.length} PC game(s) via CheapShark (start-website.ps1 enables full multi-platform APIs).`, false);
    } else {
      const links = buildStaticFallbackLinks(query, state.selectedPlatform);
      state.lastPlatformResult = { query, requestedPlatform: state.selectedPlatform, games: [], fallbackLinks: links, statuses: [], filteredJunkCount: 0 };
      renderMultiPlatformSidebar();
      renderMultiPlatformDetail();
      setStatus("Direct store link shown (run start-website.ps1 for live console/mobile pricing).", false);
    }
  }

  function buildStaticFallbackLinks(query, platform) {
    const q = encodeURIComponent(query);
    const map = {
      Switch: { platform: "Switch", storeName: "Nintendo eShop", title: `Search "${query}" on Nintendo eShop`, subtitle: "Open official Nintendo Switch eShop search", storeUrl: `https://www.nintendo.com/us/search/#q=${q}`, isLinkOnly: true },
      Xbox: { platform: "Xbox", storeName: "Xbox Store", title: `Search "${query}" on Xbox Store`, subtitle: "Open official Xbox Store search", storeUrl: `https://www.xbox.com/en-us/search?q=${q}`, isLinkOnly: true },
      PlayStation: { platform: "PlayStation", storeName: "PlayStation Store", title: `Search "${query}" on PlayStation Store`, subtitle: "Open official PlayStation Store search", storeUrl: `https://store.playstation.com/en-us/search/${q}`, isLinkOnly: true },
      iOS: { platform: "iOS", storeName: "Apple App Store", title: `Search "${query}" on App Store`, subtitle: "Open official Apple App Store search", storeUrl: `https://apps.apple.com/us/search?term=${q}`, isLinkOnly: true },
      Android: { platform: "Android", storeName: "Google Play Store", title: `Search "${query}" on Google Play`, subtitle: "Open official Google Play search", storeUrl: `https://play.google.com/store/search?q=${q}&c=apps`, isLinkOnly: true }
    };
    return map[platform] ? [map[platform]] : Object.values(map);
  }

  async function loadTopDeals() {
    const seq = ++state.searchSeq;
    setSearchBusy(true);
    els.resultsHeader.textContent = "LOADING TOP DEALS...";
    try {
      let raw;
      if (state.useLocalApi) {
        const res = await fetch("/api/pc/topdeals");
        raw = await res.json();
      } else {
        const res = await fetch("https://www.cheapshark.com/api/1.0/deals?sortBy=Deal%20Rating&pageSize=25");
        const arr = await res.json();
        const seen = new Set();
        raw = [];
        (Array.isArray(arr) ? arr : []).forEach((d) => {
          if (!seen.has(d.gameID)) {
            seen.add(d.gameID);
            raw.push({ gameId: d.gameID, steamAppId: d.steamAppID || "", title: d.title, cheapestUsd: Number(d.salePrice || 0), thumbUrl: d.thumb || "" });
          }
        });
      }
      if (seq !== state.searchSeq) return;
      state.pcGames = raw || [];
      state.lastPlatformResult = null;
      if (state.pcGames.length > 0) {
        state.selectedPcGameId = state.pcGames[0].gameId;
        renderPcSidebar();
        await loadPcDetail(state.pcGames[0].gameId);
      }
    } catch (err) {
      setStatus("Failed to load top deals: " + err.message, true);
    } finally {
      if (seq === state.searchSeq) setSearchBusy(false);
    }
  }

  async function loadPcDetail(gameId) {
    showCompareEmpty("Loading price comparison...", "Fetching offers across PC digital storefronts.");
    try {
      let detail;
      if (state.useLocalApi) {
        const res = await fetch(`/api/pc/game?id=${encodeURIComponent(gameId)}`);
        detail = await res.json();
      } else {
        const res = await fetch(`https://www.cheapshark.com/api/1.0/games?id=${encodeURIComponent(gameId)}`);
        const data = await res.json();
        const cheapestEver = data.cheapestPriceEver ? Number(data.cheapestPriceEver.price || 0) : 0;
        const offers = (data.deals || []).map((d) => {
          const st = state.stores[d.storeID] || { name: `Store #${d.storeID}`, icon: "" };
          const price = Number(d.price || 0);
          const retail = Number(d.retailPrice || 0);
          return {
            storeId: d.storeID,
            storeName: st.name,
            storeIconUrl: st.icon,
            priceUsd: price,
            retailPriceUsd: retail,
            savingsPercent: retail > 0 && price < retail ? Math.round(((retail - price) / retail) * 100) : 0,
            redirectUrl: `https://www.cheapshark.com/redirect?dealID=${d.dealID}`,
            isAllTimeLow: cheapestEver > 0 && price <= cheapestEver + 0.009
          };
        }).sort((a, b) => a.priceUsd - b.priceUsd);
        const bestPrice = offers.length > 0 ? offers[0].priceUsd : 0;
        offers.forEach((o, i) => { o.rank = i + 1; o.isCheapest = o.priceUsd <= bestPrice + 0.001; });
        detail = {
          gameId,
          title: data.info ? data.info.title : "",
          steamAppId: data.info ? data.info.steamAppID || "" : "",
          thumbUrl: data.info ? data.info.thumb || "" : "",
          hasCheapestEver: !!data.cheapestPriceEver,
          cheapestEverUsd: cheapestEver,
          cheapestEverDate: data.cheapestPriceEver && data.cheapestPriceEver.date ? new Date(data.cheapestPriceEver.date * 1000).toLocaleDateString(undefined, { month: "short", year: "numeric" }) : "",
          offers
        };
      }
      state.pcDetail = detail;
      renderPcDetail();
      setStatus(`Showing ${detail.offers.length} PC store offer(s) for "${detail.title}" sorted lowest → highest.`, false);
    } catch (err) {
      showCompareEmpty("Price lookup failed", err.message);
    }
  }

  function renderPcSidebar() {
    els.resultsHeader.textContent = `PC GAMES — MOST RELEVANT (${state.pcGames.length})`;
    els.resultsContainer.innerHTML = state.pcGames.map((g) => {
      const sel = String(g.gameId) === String(state.selectedPcGameId);
      const favMark = isFavorite(g.gameId, g.steamAppId, g.title) ? "★ " : "";
      return `
        <div class="game-card ${sel ? "selected" : ""}" data-id="${escapeHtml(g.gameId)}">
          <img class="game-thumb" src="${escapeHtml(g.thumbUrl)}" alt="" loading="lazy" onerror="this.style.visibility='hidden'" />
          <div class="game-card-body">
            <div class="game-card-title">${favMark}${escapeHtml(g.title)}</div>
            <div class="game-card-meta">
              <span class="price-from">from ${escapeHtml(formatMoney(g.cheapestUsd, "USD"))}</span>
              <span class="pill plat-PC">PC</span>
            </div>
          </div>
        </div>
      `;
    }).join("");

    els.resultsContainer.querySelectorAll(".game-card").forEach((card) => {
      card.addEventListener("click", () => {
        state.selectedPcGameId = card.dataset.id;
        state.showingPcDetailOverride = true;
        renderPcSidebar();
        loadPcDetail(card.dataset.id);
      });
    });
  }

  function renderPcDetail() {
    const d = state.pcDetail;
    if (!d) return;
    els.compareEmpty.classList.add("hidden");
    els.compareDetail.classList.remove("hidden");

    const best = d.offers && d.offers.length > 0 ? d.offers[0] : null;
    const fav = isFavorite(d.gameId, d.steamAppId, d.title);

    const rowsHtml = (d.offers || []).map((o) => `
      <div class="offer-row ${o.isCheapest ? "cheapest" : ""}">
        <div class="offer-rank">#${o.rank}</div>
        ${o.storeIconUrl ? `<img class="store-icon" src="${escapeHtml(o.storeIconUrl)}" alt="" onerror="this.style.display='none'" />` : ""}
        <div class="offer-info">
          <div class="offer-title-line">
            <span class="offer-store-name">${escapeHtml(o.storeName)}</span>
            <span class="pill plat-PC">PC</span>
            ${o.isCheapest ? `<span class="pill pill-best">BEST</span>` : ""}
            ${o.isAllTimeLow ? `<span class="pill pill-low">LOW</span>` : ""}
          </div>
        </div>
        <div class="offer-price-col">
          <div class="offer-price ${o.priceUsd <= 0 ? "free" : ""}">${escapeHtml(formatMoney(o.priceUsd, "USD"))}</div>
          ${o.savingsPercent >= 1 ? `<span class="discount-badge">-${Math.round(o.savingsPercent)}%</span>` : (o.retailPriceUsd > o.priceUsd + 0.01 ? `<div class="offer-retail">${escapeHtml(formatMoney(o.retailPriceUsd, "USD"))}</div>` : "")}
        </div>
        <div class="offer-actions">
          <a class="btn ${o.isCheapest ? "btn-deal" : "btn-ghost"} btn-sm" href="${safeStoreUrl(o.redirectUrl)}" target="_blank" rel="noopener noreferrer">Open Store ↗</a>
        </div>
      </div>
    `).join("");

    els.compareDetail.innerHTML = `
      <div class="hero-card">
        <img class="hero-cover" src="${escapeHtml(d.thumbUrl)}" alt="" onerror="this.style.visibility='hidden'" />
        <div class="hero-text">
          <h1>${escapeHtml(d.title)}</h1>
          <div class="stats-row">
            ${best ? `<div><div class="stat-label">BEST PRICE</div><div class="stat-value green">${escapeHtml(formatMoney(best.priceUsd, "USD"))}</div><div class="stat-sub">${escapeHtml(best.storeName)}</div></div>` : ""}
            ${d.hasCheapestEver ? `<div><div class="stat-label">HISTORICAL LOW</div><div class="stat-value amber">${escapeHtml(formatMoney(d.cheapestEverUsd, "USD"))}</div><div class="stat-sub">${escapeHtml(d.cheapestEverDate || "tracked history")}</div></div>` : ""}
            <div><div class="stat-label">STORES</div><div class="stat-value blue">${(d.offers || []).length}</div><div class="stat-sub">offers compared</div></div>
          </div>
        </div>
        <div class="hero-actions">
          ${best ? `<a class="btn btn-deal" href="${safeStoreUrl(best.redirectUrl)}" target="_blank" rel="noopener noreferrer">Open Best Deal ↗</a>` : ""}
          <button type="button" class="btn btn-ghost ${fav ? "btn-fav-active" : ""}" id="pcHeroFavBtn">${fav ? "★ In Favorites" : "☆ Add Favorite"}</button>
        </div>
      </div>
      <div class="list-header">
        <span class="list-header-title">PRICE LISTINGS (LOWEST → HIGHEST)</span>
        <span class="list-header-note">${state.currency.code === "USD" ? "Prices in USD" : "Converted from USD • Final checkout may vary"}</span>
      </div>
      ${rowsHtml || `<div class="empty-state"><p>No active store listings found right now.</p></div>`}
    `;

    const favBtn = document.getElementById("pcHeroFavBtn");
    if (favBtn) {
      favBtn.addEventListener("click", () => toggleFavorite({ gameId: d.gameId, steamAppId: d.steamAppId, title: d.title, thumbUrl: d.thumbUrl }));
    }
  }

  function renderMultiPlatformSidebar() {
    const r = state.lastPlatformResult;
    if (!r) return;
    const games = r.games || [];
    els.resultsHeader.textContent = `GAMES — MOST POPULAR (${games.length})`;

    let html = "";
    if (games.length > 0) {
      html += games.map((g) => {
        const sel = !state.showingPcDetailOverride && g.canonicalKey === state.selectedGameKey;
        const favMark = isFavorite("", "", g.displayTitle) ? "★ " : "";
        const bestOffer = getSortedGameOffers(g)[0];
        const pills = (g.platforms || []).map((p) => `<span class="pill plat-${escapeHtml(p)}">${escapeHtml(shortPlatform(p))}</span>`).join("");
        return `
          <div class="game-card ${sel ? "selected" : ""}" data-key="${escapeHtml(g.canonicalKey)}">
            <img class="game-thumb" src="${escapeHtml(g.thumbUrl)}" alt="" loading="lazy" onerror="this.style.visibility='hidden'" />
            <div class="game-card-body">
              <div class="game-card-title">${favMark}${escapeHtml(g.displayTitle)}</div>
              <div class="game-card-meta">
                ${bestOffer && !bestOffer.isLinkOnly ? `<span class="price-from">from ${escapeHtml(formatMoney(bestOffer.price, bestOffer.currencyCode))}</span>` : ""}
                ${pills}
              </div>
              ${g.maxRatingCount > 0 ? `<div class="rating-note">${g.maxRatingCount.toLocaleString()} store ratings</div>` : ""}
            </div>
          </div>
        `;
      }).join("");
    } else {
      html += `<div class="suggestion-hint">No verified live matches found. Check the store links on the right.</div>`;
    }

    if (r.statuses && r.statuses.length > 0) {
      html += `<div class="section-micro">SOURCES CHECKED</div><div class="source-chips">` +
        r.statuses.map((s) => `<span class="source-chip">${escapeHtml(shortPlatform(s.platform))}: ${escapeHtml(s.message)}</span>`).join("") +
        `</div>`;
    }
    if (r.filteredJunkCount > 0) {
      html += `<div class="filter-note">Filtered ${r.filteredJunkCount} companion/guide/unrelated app listing(s).</div>`;
    }
    if (state.selectedPlatform === "All" && r.pcGames && r.pcGames.length > 1) {
      html += `<div class="section-micro">OTHER PC MATCHES</div>` +
        r.pcGames.slice(0, 6).map((g) => `
          <div class="game-card" data-pc-id="${escapeHtml(g.gameId)}">
            <img class="game-thumb game-thumb-sm" src="${escapeHtml(g.thumbUrl)}" alt="" loading="lazy" onerror="this.style.visibility='hidden'" />
            <div class="game-card-body">
              <div class="game-card-title">${escapeHtml(g.title)}</div>
              <div class="game-card-meta"><span class="price-from">PC from ${escapeHtml(formatMoney(g.cheapestUsd, "USD"))}</span></div>
            </div>
          </div>
        `).join("");
    }

    els.resultsContainer.innerHTML = html;

    els.resultsContainer.querySelectorAll("[data-key]").forEach((card) => {
      card.addEventListener("click", () => {
        state.showingPcDetailOverride = false;
        state.selectedGameKey = card.dataset.key;
        renderMultiPlatformSidebar();
        renderMultiPlatformDetail();
      });
    });

    els.resultsContainer.querySelectorAll("[data-pc-id]").forEach((card) => {
      card.addEventListener("click", () => {
        state.showingPcDetailOverride = true;
        state.selectedPcGameId = card.dataset.pcId;
        renderMultiPlatformSidebar();
        loadPcDetail(card.dataset.pcId);
      });
    });
  }

  function getSortedGameOffers(entry) {
    const list = (entry.offers || []).slice();
    list.sort((a, b) => {
      if (!!a.isLinkOnly !== !!b.isLinkOnly) return a.isLinkOnly ? 1 : -1;
      return convertMoney(a.price, a.currencyCode, state.currency.code) - convertMoney(b.price, b.currencyCode, state.currency.code);
    });
    const firstLive = list.find((o) => !o.isLinkOnly);
    const lowVal = firstLive ? convertMoney(firstLive.price, firstLive.currencyCode, state.currency.code) : null;
    return list.map((o) => ({
      ...o,
      isCheapest: !o.isLinkOnly && lowVal !== null && convertMoney(o.price, o.currencyCode, state.currency.code) <= lowVal + 0.01
    }));
  }

  function renderMultiPlatformDetail() {
    const r = state.lastPlatformResult;
    if (!r || state.showingPcDetailOverride) return;

    els.compareEmpty.classList.add("hidden");
    els.compareDetail.classList.remove("hidden");

    const selected = (r.games || []).find((g) => g.canonicalKey === state.selectedGameKey) || (r.games && r.games[0]);
    let html = "";

    if (selected) {
      const sortedOffers = getSortedGameOffers(selected);
      const best = sortedOffers.find((o) => !o.isLinkOnly);
      const fav = isFavorite("", "", selected.displayTitle);

      html += `
        <div class="hero-card">
          <img class="hero-cover" src="${escapeHtml(selected.thumbUrl)}" alt="" onerror="this.style.visibility='hidden'" />
          <div class="hero-text">
            <h1>${escapeHtml(selected.displayTitle)}</h1>
            <div class="stats-row">
              ${best ? `<div><div class="stat-label">BEST PRICE</div><div class="stat-value green">${escapeHtml(formatMoney(best.price, best.currencyCode))}</div><div class="stat-sub">${escapeHtml(best.platform)} • ${escapeHtml(best.storeName)}</div></div>` : ""}
              <div><div class="stat-label">PRICE LISTINGS</div><div class="stat-value blue">${sortedOffers.length}</div><div class="stat-sub">${(selected.platforms || []).length} platform(s)</div></div>
              ${selected.maxRatingCount > 0 ? `<div><div class="stat-label">POPULARITY</div><div class="stat-value amber">${selected.maxRatingCount.toLocaleString()}</div><div class="stat-sub">store ratings</div></div>` : ""}
            </div>
          </div>
          <div class="hero-actions">
            ${best ? `<a class="btn btn-deal" href="${safeStoreUrl(best.storeUrl)}" target="_blank" rel="noopener noreferrer">Open Best Deal ↗</a>` : ""}
            <button type="button" class="btn btn-ghost ${fav ? "btn-fav-active" : ""}" id="mpHeroFavBtn">${fav ? "★ In Favorites" : "☆ Add Favorite"}</button>
          </div>
        </div>
        <div class="list-header">
          <span class="list-header-title">PRICE LISTINGS (LOWEST → HIGHEST)</span>
          <span class="list-header-note">Converted to ${state.currency.code} • Regional checkout may vary</span>
        </div>
      `;

      html += sortedOffers.map((o, idx) => renderOfferRowHtml(o, idx + 1)).join("");
    } else {
      html += `<div class="hero-card"><div class="hero-text"><h1>${escapeHtml(r.query)}</h1><p>No verified live listings matched directly. Use the official store links below.</p></div></div>`;
    }

    if (r.fallbackLinks && r.fallbackLinks.length > 0) {
      html += `<div class="list-header" style="margin-top:20px"><span class="list-header-title">CHECK OTHER STORES DIRECTLY</span></div>`;
      html += r.fallbackLinks.map((fb) => renderOfferRowHtml(fb, 0)).join("");
    }

    els.compareDetail.innerHTML = html;

    const favBtn = document.getElementById("mpHeroFavBtn");
    if (favBtn && selected) {
      favBtn.addEventListener("click", () => toggleFavorite({ gameId: "", steamAppId: "", title: selected.displayTitle, thumbUrl: selected.thumbUrl }));
    }
  }

  function renderOfferRowHtml(o, rank) {
    const plat = o.platform || "PC";
    const diffCurr = o.currencyCode && o.currencyCode.toUpperCase() !== state.currency.code && o.price > 0;
    return `
      <div class="offer-row ${o.isCheapest ? "cheapest" : ""}">
        ${rank > 0 ? `<div class="offer-rank">#${rank}</div>` : ""}
        <div class="offer-info">
          <div class="offer-title-line">
            <span class="offer-store-name">${escapeHtml(o.isLinkOnly ? o.title : o.storeName)}</span>
            <span class="pill plat-${escapeHtml(plat)}">${escapeHtml(shortPlatform(plat).toUpperCase())}</span>
            ${o.isCheapest ? `<span class="pill pill-best">BEST</span>` : ""}
            ${o.isLinkOnly ? `<span class="pill pill-link">STORE LINK</span>` : ""}
          </div>
          <div class="offer-sub">${escapeHtml(o.isLinkOnly ? o.subtitle : (o.title + (o.subtitle ? " • " + o.subtitle : "")))}</div>
        </div>
        <div class="offer-price-col">
          ${o.isLinkOnly
            ? `<div class="offer-price" style="color:var(--amber);font-size:12px">Check store</div>`
            : `<div class="offer-price ${o.price <= 0 ? "free" : ""}">${escapeHtml(formatMoney(o.price, o.currencyCode))}</div>
               ${o.discountPercent >= 1 ? `<span class="discount-badge">-${Math.round(o.discountPercent)}%</span>` : (diffCurr ? `<div class="offer-native">${escapeHtml(o.formattedNativePrice || (Number(o.price).toFixed(2) + " " + o.currencyCode))}</div>` : "")}`
          }
        </div>
        <div class="offer-actions">
          <a class="btn ${o.isCheapest ? "btn-deal" : "btn-ghost"} btn-sm" href="${safeStoreUrl(o.storeUrl)}" target="_blank" rel="noopener noreferrer">${o.isLinkOnly ? "Search Store ↗" : "Open Store ↗"}</a>
        </div>
      </div>
    `;
  }

  function shortPlatform(p) {
    return p === "PlayStation" ? "PS" : p;
  }

  function setSearchBusy(busy) {
    els.searchBtn.disabled = busy;
    els.topDealsBtn.disabled = busy;
  }

  function rerenderActiveViews() {
    if (state.showingPcDetailOverride || state.selectedPlatform === "PC") {
      if (state.pcGames.length > 0) renderPcSidebar();
      if (state.pcDetail) renderPcDetail();
    } else if (state.lastPlatformResult) {
      renderMultiPlatformSidebar();
      renderMultiPlatformDetail();
    }
    renderRecommendations();
  }

  /* ===== RECOMMENDATIONS SUB-APP ===== */
  async function searchGamesToFavorite(rawQuery) {
    const q = String(rawQuery || "").trim();
    if (q.length < 2) return;
    els.favSearchBtn.disabled = true;
    try {
      let items = [];
      if (state.useLocalApi) {
        const res = await fetch(`/api/search?q=${encodeURIComponent(q)}&platform=PC&currency=USD`);
        const data = await res.json();
        items = (data.pcGames || []).slice(0, 6);
      } else {
        const res = await fetch(`https://www.cheapshark.com/api/1.0/games?title=${encodeURIComponent(q)}&limit=6`);
        const arr = await res.json();
        items = (Array.isArray(arr) ? arr : []).map((g) => ({ gameId: g.gameID, steamAppId: g.steamAppID || "", title: g.external, thumbUrl: g.thumb || "" }));
      }
      els.favDropdown.classList.remove("hidden");
      if (items.length === 0) {
        els.favDropdown.innerHTML = `<div class="suggestion-hint" style="padding:4px">No matches found.</div>`;
        return;
      }
      els.favDropdown.innerHTML = items.map((g, i) => {
        const already = isFavorite(g.gameId, g.steamAppId, g.title);
        return `<button type="button" class="btn btn-ghost btn-sm" style="justify-content:flex-start" data-idx="${i}">${already ? "★" : "+"} ${escapeHtml(g.title)}</button>`;
      }).join("");
      els.favDropdown.querySelectorAll("button").forEach((btn) => {
        btn.addEventListener("click", async () => {
          const g = items[Number(btn.dataset.idx)];
          if (!isFavorite(g.gameId, g.steamAppId, g.title)) {
            await toggleFavorite(g);
          }
          els.favDropdown.classList.add("hidden");
          els.favSearchInput.value = "";
        });
      });
    } finally {
      els.favSearchBtn.disabled = false;
    }
  }

  function renderFavorites() {
    updateFavCount();
    if (state.favorites.length === 0) {
      const starters = ["Hollow Knight", "ELDEN RING", "Baldur's Gate 3", "Stardew Valley", "Hades", "Cyberpunk 2077"];
      els.favListContainer.innerHTML =
        `<div class="suggestion-hint">No favorites yet! Search above or quick-add a popular game:</div>` +
        starters.map((t) => `<button type="button" class="btn btn-ghost suggestion-btn" data-starter="${escapeHtml(t)}">+ ${escapeHtml(t)}</button>`).join("");
      els.favListContainer.querySelectorAll("[data-starter]").forEach((btn) => {
        btn.addEventListener("click", async () => {
          const match = STATIC_CATALOG.find((c) => c.title.toLowerCase() === btn.dataset.starter.toLowerCase());
          await toggleFavorite({
            gameId: "",
            steamAppId: match ? match.steamAppId : "",
            title: match ? match.title : btn.dataset.starter,
            thumbUrl: match ? `https://cdn.cloudflare.steamstatic.com/steam/apps/${match.steamAppId}/header.jpg` : ""
          });
        });
      });
      return;
    }

    els.favListContainer.innerHTML = state.favorites.map((f, i) => {
      const thumb = f.thumbUrl || (f.steamAppId ? `https://cdn.cloudflare.steamstatic.com/steam/apps/${f.steamAppId}/header.jpg` : "");
      return `
        <div class="fav-card">
          <img class="game-thumb game-thumb-sm" src="${escapeHtml(thumb)}" alt="" onerror="this.style.visibility='hidden'" />
          <div class="fav-card-title">${escapeHtml(f.title)}</div>
          <button type="button" class="btn btn-ghost btn-xs" title="Compare prices" data-cmp="${i}">$</button>
          <button type="button" class="btn btn-ghost btn-xs" title="Remove" data-rm="${i}">✕</button>
        </div>
      `;
    }).join("");

    els.favListContainer.querySelectorAll("[data-cmp]").forEach((btn) => {
      btn.addEventListener("click", () => {
        const f = state.favorites[Number(btn.dataset.cmp)];
        switchTab("compare");
        els.searchInput.value = f.title;
        runActiveSearch(f.title);
      });
    });
    els.favListContainer.querySelectorAll("[data-rm]").forEach((btn) => {
      btn.addEventListener("click", () => toggleFavorite(state.favorites[Number(btn.dataset.rm)]));
    });
  }

  async function generateRecommendations() {
    if (state.favorites.length === 0) {
      setStatus("Add at least one favorite game first!", true);
      return;
    }
    els.findRecsBtn.disabled = true;
    els.findRecsBtn.textContent = "Analyzing...";
    els.recListContainer.innerHTML = "";
    els.recFilterBar.classList.add("hidden");
    els.recEmpty.classList.remove("hidden");
    els.recEmpty.innerHTML = `<div class="empty-icon">✨</div><h2>Analyzing your taste profile...</h2><p>Finding games matching your favorites' tags, genres &amp; reviews.</p>`;

    try {
      let result;
      if (state.useLocalApi) {
        const res = await fetch("/api/recommendations", {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({ favorites: state.favorites })
        });
        result = await res.json();
      } else {
        result = buildStaticRecommendations(state.favorites);
      }
      state.lastRecResult = result;
      els.recSubtitle.textContent = result.usedFallbackCatalog
        ? "Using built-in curated catalog (start start-website.ps1 for live SteamSpy tags)."
        : "Powered by SteamSpy tags, genres, developers & community review scores.";
      renderTasteProfile();
      renderRecommendations();
      setStatus(result.statusMessage || "Recommendations ready.", false);
    } catch (err) {
      els.recEmpty.innerHTML = `<div class="empty-icon">⚠️</div><h2>Could not load recommendations</h2><p>${escapeHtml(err.message)}</p>`;
      setStatus("Recommendation error: " + err.message, true);
    } finally {
      els.findRecsBtn.disabled = false;
      els.findRecsBtn.textContent = "Find Recommendations";
    }
  }

  function buildStaticRecommendations(favorites) {
    const tagWeights = {};
    const favNorms = new Set(favorites.map((f) => normalizeTitle(f.title)));
    favorites.forEach((f) => {
      const match = STATIC_CATALOG.find((c) => normalizeTitle(c.title) === normalizeTitle(f.title) || (f.steamAppId && c.steamAppId === String(f.steamAppId)));
      if (match) {
        match.tags.forEach((t, idx) => { tagWeights[t] = (tagWeights[t] || 0) + (1.2 - idx * 0.1); });
      }
    });
    const topTags = Object.entries(tagWeights).sort((a, b) => b[1] - a[1]).slice(0, 8).map((e) => e[0]);
    const scored = STATIC_CATALOG
      .filter((c) => !favNorms.has(normalizeTitle(c.title)))
      .map((c) => {
        const matched = c.tags.filter((t) => tagWeights[t]);
        const score = matched.reduce((sum, t) => sum + tagWeights[t], 0) * (0.7 + 0.3 * (c.posPct / 100));
        return {
          steamAppId: c.steamAppId,
          title: c.title,
          developer: c.developer,
          thumbUrl: `https://cdn.cloudflare.steamstatic.com/steam/apps/${c.steamAppId}/header.jpg`,
          priceUsd: c.priceUsd,
          discountPercent: 0,
          positivePercent: c.posPct,
          rawScore: score,
          matchedTags: matched,
          reasonText: matched.length > 0 ? `Matches: ${matched.slice(0, 3).join(", ")} • ${c.posPct}% positive` : `${c.posPct}% positive`
        };
      })
      .filter((x) => x.rawScore > 0)
      .sort((a, b) => b.rawScore - a.rawScore)
      .slice(0, 16);

    const maxScore = scored.length > 0 ? scored[0].rawScore : 1;
    scored.forEach((item) => {
      item.matchPercent = Math.min(97, Math.max(55, Math.round(55 + 42 * (item.rawScore / maxScore))));
    });

    return {
      topProfileTags: topTags,
      items: scored,
      usedFallbackCatalog: true,
      statusMessage: `Showing ${scored.length} recommendations from built-in catalog.`
    };
  }

  function renderTasteProfile() {
    const r = state.lastRecResult;
    if (!r || !r.topProfileTags || r.topProfileTags.length === 0) {
      els.tasteEmpty.classList.remove("hidden");
      els.tasteTags.classList.add("hidden");
      return;
    }
    els.tasteEmpty.classList.add("hidden");
    els.tasteTags.classList.remove("hidden");
    els.tasteTags.innerHTML = r.topProfileTags.slice(0, 8).map((t) => `<span class="taste-chip">${escapeHtml(t)}</span>`).join("");
  }

  function renderRecommendations() {
    const r = state.lastRecResult;
    if (!r || !r.items || r.items.length === 0) {
      els.recFilterBar.classList.add("hidden");
      els.recListContainer.innerHTML = "";
      els.recEmpty.classList.remove("hidden");
      return;
    }
    els.recFilterBar.classList.remove("hidden");
    const filters = [
      { key: "ALL", label: "All Picks" },
      { key: "SALE", label: "On Sale" },
      { key: "BUDGET", label: "Budget (< $20)" },
      { key: "RATED", label: "90%+ Positive" }
    ];
    els.recFilterBar.innerHTML = filters.map(
      (f) => `<button type="button" class="btn btn-ghost btn-sm filter-btn ${state.recFilter === f.key ? "active" : ""}" data-f="${f.key}">${f.label}</button>`
    ).join("");
    els.recFilterBar.querySelectorAll(".filter-btn").forEach((btn) => {
      btn.addEventListener("click", () => { state.recFilter = btn.dataset.f; renderRecommendations(); });
    });

    const filtered = r.items.filter((item) => {
      if (state.recFilter === "SALE" && !(item.discountPercent > 0)) return false;
      if (state.recFilter === "BUDGET" && Number(item.priceUsd) > 20) return false;
      if (state.recFilter === "RATED" && Number(item.positivePercent) < 90) return false;
      return true;
    });

    if (filtered.length === 0) {
      els.recListContainer.innerHTML = "";
      els.recEmpty.classList.remove("hidden");
      els.recEmpty.innerHTML = `<h2>No picks match this filter</h2><p>Try selecting "All Picks".</p>`;
      return;
    }

    els.recEmpty.classList.add("hidden");
    els.recListContainer.innerHTML = filtered.map((item, idx) => {
      const fav = isFavorite("", item.steamAppId, item.title);
      return `
        <div class="rec-card ${item.matchPercent >= 90 ? "top-match" : ""}">
          <img class="rec-cover" src="${escapeHtml(item.thumbUrl)}" alt="" loading="lazy" onerror="this.style.visibility='hidden'" />
          <div class="rec-info">
            <div class="rec-title-row">
              <span class="rec-title">${escapeHtml(item.title)}</span>
              <span class="pill ${item.matchPercent >= 88 ? "pill-match-high" : "pill-match"}">${item.matchPercent}% MATCH</span>
            </div>
            ${item.developer ? `<div class="rec-dev">by ${escapeHtml(item.developer)}</div>` : ""}
            ${item.reasonText ? `<div class="rec-reason">${escapeHtml(item.reasonText)}</div>` : ""}
          </div>
          <div class="rec-price">
            <div class="offer-price ${item.priceUsd <= 0 || item.discountPercent > 0 ? "free" : ""}">${escapeHtml(formatMoney(item.priceUsd, "USD"))}</div>
            ${item.discountPercent > 0 ? `<span class="discount-badge">-${Math.round(item.discountPercent)}%</span>` : `<div class="offer-native">Steam ref.</div>`}
          </div>
          <div class="rec-actions">
            <button type="button" class="btn btn-primary btn-sm" data-rec-cmp="${idx}">Compare Prices →</button>
            <button type="button" class="btn btn-ghost btn-xs ${fav ? "btn-fav-active" : ""}" data-rec-fav="${idx}">${fav ? "★ Favorited" : "☆ Favorite"}</button>
          </div>
        </div>
      `;
    }).join("");

    els.recListContainer.querySelectorAll("[data-rec-cmp]").forEach((btn) => {
      btn.addEventListener("click", () => {
        const item = filtered[Number(btn.dataset.recCmp)];
        switchTab("compare");
        els.searchInput.value = item.title;
        runActiveSearch(item.title);
      });
    });

    els.recListContainer.querySelectorAll("[data-rec-fav]").forEach((btn) => {
      btn.addEventListener("click", () => {
        const item = filtered[Number(btn.dataset.recFav)];
        toggleFavorite({ gameId: "", steamAppId: item.steamAppId, title: item.title, thumbUrl: item.thumbUrl });
      });
    });
  }

  document.addEventListener("DOMContentLoaded", init);
})();
