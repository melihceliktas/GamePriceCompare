// Shared helpers for Cloudflare Pages Functions (zero dependencies)

export const USER_AGENT = "GamePriceCompare/1.0 (Cloudflare Pages)";

export const FALLBACK_RATES = {
  USD: 1, EUR: 0.92, TRY: 35, GBP: 0.79, CAD: 1.4, AUD: 1.54, JPY: 152,
  BRL: 5.8, PLN: 4.05, CHF: 0.88, SEK: 10.7, NOK: 11, CNY: 7.25, KRW: 1400, INR: 84.5, UAH: 41.5
};

const COMPANION_PHRASES = [
  "guide for", "wiki for", "map for", "cheats for", "mods for", "skins for",
  "addon for", "add-on for", "tips for", "tricks for", "helper for", "tracker for",
  "companion for", "database for", "planner for", "calculator for", "build planner",
  "wallpaper", "wallpapers", "soundboard", "ringtone", "stickers", "coloring book",
  "interactive map", "walkthrough", "fan app", "unofficial", "quiz for", "trivia for",
  "countdown for", "checklist for", "lore book", "recipe book", "companion app",
  "game guide", "strategy guide", "item tracker", "quest tracker", "boss guide"
];

const COMPANION_TOKENS = new Set([
  "wiki", "guide", "cheats", "wallpaper", "wallpapers", "soundboard",
  "ringtone", "stickers", "coloring", "walkthrough", "unofficial",
  "tracker", "checklist", "planner", "calculator", "quiz", "trivia",
  "companion", "maps"
]);

const EXTRA_CONTENT_TOKENS = new Set([
  "dlc", "demo", "soundtrack", "ost", "artbook", "expansion", "season",
  "pass", "upgrade", "pack", "costume", "skin", "coins", "bundle",
  "trial", "bonus", "pre-order", "preorder", "prologue"
]);

const STOP_WORDS = new Set(["the", "of", "and", "a", "an", "for", "to", "in", "on", "at", "by", "with"]);

export function jsonResponse(payload, status = 200) {
  return new Response(JSON.stringify(payload), {
    status,
    headers: {
      "Content-Type": "application/json; charset=utf-8",
      "Cache-Control": "no-store"
    }
  });
}

export async function fetchJson(url, timeoutMs = 9000) {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), timeoutMs);
  try {
    const res = await fetch(url, {
      signal: controller.signal,
      headers: {
        "User-Agent": USER_AGENT,
        "Accept": "application/json, text/plain, */*"
      }
    });
    if (!res.ok) throw new Error(`HTTP ${res.status}`);
    return await res.json();
  } finally {
    clearTimeout(timer);
  }
}

export async function fetchText(url, timeoutMs = 9000) {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), timeoutMs);
  try {
    const res = await fetch(url, {
      signal: controller.signal,
      headers: {
        "User-Agent": USER_AGENT,
        "Accept": "text/html, text/plain, */*"
      }
    });
    if (!res.ok) throw new Error(`HTTP ${res.status}`);
    return await res.text();
  } finally {
    clearTimeout(timer);
  }
}

export function getCountryForCurrency(code) {
  const map = {
    TRY: "TR", EUR: "DE", GBP: "GB", CAD: "CA", AUD: "AU", JPY: "JP",
    BRL: "BR", PLN: "PL", CHF: "CH", SEK: "SE", NOK: "NO", CNY: "CN",
    KRW: "KR", INR: "IN", UAH: "UA"
  };
  return map[String(code || "USD").toUpperCase()] || "US";
}

export function convertMoney(amount, fromCode, toCode, rates) {
  const r = rates || FALLBACK_RATES;
  const from = String(fromCode || "USD").toUpperCase();
  const to = String(toCode || "USD").toUpperCase();
  if (from === to) return Number(amount || 0);
  const fromRate = r[from] > 0 ? r[from] : 1;
  const toRate = r[to] > 0 ? r[to] : 1;
  return (Number(amount || 0) / fromRate) * toRate;
}

export function normalizeTitle(title) {
  return String(title || "").toLowerCase().replace(/[^a-z0-9]/g, "");
}

function cleanForMatch(raw) {
  return String(raw || "")
    .toLowerCase()
    .replace(/[™®©]/g, "")
    .replace(/['’]/g, "")
    .replace(/[^a-z0-9:]+/g, " ")
    .replace(/:/g, ": ")
    .replace(/\s+/g, " ")
    .trim();
}

function allTokens(cleaned) {
  return cleaned ? cleaned.replace(/:/g, " ").split(" ").filter(Boolean) : [];
}

function sigTokens(cleaned) {
  const all = allTokens(cleaned);
  const sig = all.filter((t) => !STOP_WORDS.has(t));
  return sig.length > 0 ? sig : all;
}

export function isLikelyCompanionOrJunk(title, query) {
  if (!title) return true;
  const lt = title.toLowerCase();
  const lq = String(query || "").toLowerCase();
  for (const phrase of COMPANION_PHRASES) {
    if (lt.includes(phrase) && !lq.includes(phrase)) return true;
  }
  const tTok = new Set(allTokens(cleanForMatch(title)));
  const qTok = new Set(allTokens(cleanForMatch(query)));
  for (const bad of COMPANION_TOKENS) {
    if (tTok.has(bad) && !qTok.has(bad)) return true;
  }
  return false;
}

export function hasStrongQueryMatch(title, query) {
  const nt = cleanForMatch(title);
  const nq = cleanForMatch(query);
  if (!nt || !nq) return false;
  if (nt.includes(nq)) return true;
  const qTok = sigTokens(nq);
  const tTok = new Set(sigTokens(nt));
  const matched = qTok.filter((t) => tTok.has(t)).length;
  if (qTok.length <= 2) return matched === qTok.length;
  return qTok.length > 0 && matched / qTok.length >= 0.75;
}

export function scoreTitleMatch(title, query, isMobile) {
  const nt = cleanForMatch(title);
  const nq = cleanForMatch(query);
  if (!nt || !nq) return 0;

  const qTok = sigTokens(nq);
  const tTok = sigTokens(nt);
  const tSet = new Set(tTok);
  let score = 0;

  if (nt === nq) score = 130;
  else if (nt.startsWith(nq + " ")) score = 100;
  else if (nt.includes(": " + nq) || nt.endsWith(" " + nq)) score = 98;
  else if (nt.includes(nq)) score = 84;
  else {
    const matched = qTok.filter((t) => tSet.has(t)).length;
    if (qTok.length > 0 && matched === qTok.length) score = 76;
    else score = qTok.length > 0 ? (matched / qTok.length) * 48 : 0;
  }

  const extra = Math.max(0, tTok.length - qTok.length);
  score -= Math.min(extra * 2.5, 22);

  if (isLikelyCompanionOrJunk(title, query)) score -= isMobile ? 120 : 85;

  const allT = new Set(allTokens(nt));
  const allQ = new Set(allTokens(nq));
  for (const tok of EXTRA_CONTENT_TOKENS) {
    if (allT.has(tok) && !allQ.has(tok)) {
      score -= 28;
      break;
    }
  }
  return score;
}

export function scoreOfferRelevance(offer, query) {
  if (!offer || offer.isLinkOnly) return 0;
  const isMobile = offer.platform === "iOS" || offer.platform === "Android";
  let score = scoreTitleMatch(offer.title, query, isMobile);
  if (offer.ratingCount > 0) score += Math.log10(1 + offer.ratingCount) * 8.5;
  if (offer.rating > 0) score += (offer.rating - 3) * 3;
  if (score >= 45 && !isMobile) score += 6;
  return score;
}

export function rankPcGames(games, query) {
  return (games || []).slice().sort((a, b) => {
    const sb = scoreTitleMatch(b.title, query, false);
    const sa = scoreTitleMatch(a.title, query, false);
    if (sb !== sa) return sb - sa;
    return String(a.title).localeCompare(String(b.title));
  });
}

export function canonicalGroupKey(title) {
  return String(title || "")
    .toLowerCase()
    .replace(/[™®©]/g, "")
    .replace(/\b(nintendo switch edition|xbox one|xbox series x\|s|ps4|ps5|standard edition|game of the year edition|goty|definitive edition|complete edition|remastered)\b/g, " ")
    .replace(/[^a-z0-9]+/g, "");
}

export function sortAndMarkCheapest(offers, rates, targetCurrency) {
  offers.sort((a, b) => {
    if (!!a.isLinkOnly !== !!b.isLinkOnly) return a.isLinkOnly ? 1 : -1;
    const pa = convertMoney(a.price, a.currencyCode, targetCurrency, rates);
    const pb = convertMoney(b.price, b.currencyCode, targetCurrency, rates);
    if (pa !== pb) return pa - pb;
    return String(a.title).localeCompare(String(b.title));
  });
  let lowest = null;
  for (const o of offers) {
    o.isCheapest = false;
    if (!o.isLinkOnly) {
      const p = convertMoney(o.price, o.currencyCode, targetCurrency, rates);
      if (lowest === null) lowest = p;
      if (p <= lowest + 0.01) o.isCheapest = true;
    }
  }
}

export function buildGroupedSearchResults(offers, statuses, pcGames, query, requestedPlatform, rates, targetCurrency) {
  const strictMobile = requestedPlatform === "All";
  let kept = [];
  const fallbackLinks = [];
  let filteredJunkCount = 0;

  for (const offer of offers) {
    if (offer.isLinkOnly) {
      fallbackLinks.push(offer);
      continue;
    }
    const isMobile = offer.platform === "iOS" || offer.platform === "Android";
    if (isLikelyCompanionOrJunk(offer.title, query)) {
      filteredJunkCount++;
      continue;
    }
    if (isMobile && strictMobile && !hasStrongQueryMatch(offer.title, query)) {
      filteredJunkCount++;
      continue;
    }
    offer.relevanceScore = scoreOfferRelevance(offer, query);
    if (offer.relevanceScore < 18 && strictMobile) {
      filteredJunkCount++;
      continue;
    }
    kept.push(offer);
  }

  if (requestedPlatform === "iOS" || requestedPlatform === "Android") {
    if (kept.some((o) => hasStrongQueryMatch(o.title, query))) {
      const strongOnly = kept.filter((o) => hasStrongQueryMatch(o.title, query));
      filteredJunkCount += kept.length - strongOnly.length;
      kept = strongOnly;
    }
  }

  kept.sort((a, b) => b.relevanceScore - a.relevanceScore || String(a.title).localeCompare(String(b.title)));

  const map = new Map();
  const games = [];
  for (const offer of kept) {
    const key = canonicalGroupKey(offer.title) || offer.title.toLowerCase();
    let entry = map.get(key);
    if (!entry) {
      entry = {
        canonicalKey: key,
        displayTitle: offer.title,
        thumbUrl: offer.thumbUrl || "",
        relevanceScore: offer.relevanceScore,
        maxRatingCount: offer.ratingCount || 0,
        platforms: [],
        offers: []
      };
      map.set(key, entry);
      games.push(entry);
    } else {
      if (offer.relevanceScore > entry.relevanceScore) {
        entry.relevanceScore = offer.relevanceScore;
        entry.displayTitle = offer.title;
      }
      if (!entry.thumbUrl && offer.thumbUrl) entry.thumbUrl = offer.thumbUrl;
      if ((offer.ratingCount || 0) > entry.maxRatingCount) entry.maxRatingCount = offer.ratingCount;
    }
    entry.offers.push(offer);
    if (!entry.platforms.includes(offer.platform)) entry.platforms.push(offer.platform);
  }

  for (const g of games) {
    sortAndMarkCheapest(g.offers, rates, targetCurrency);
    if (g.platforms.length > 1) g.relevanceScore += (g.platforms.length - 1) * 14;
  }

  games.sort((a, b) =>
    b.relevanceScore - a.relevanceScore ||
    b.platforms.length - a.platforms.length ||
    String(a.displayTitle).localeCompare(String(b.displayTitle))
  );

  for (const st of statuses) {
    if (st.platform === "PC" || st.isDirectLinkFallback) continue;
    const count = kept.filter((o) => o.platform === st.platform).length;
    st.offerCount = count;
    st.message = count > 0 ? `${count} offer(s)` : "no direct match";
  }

  return {
    query,
    requestedPlatform,
    filteredJunkCount,
    pcGames: rankPcGames(pcGames, query),
    statuses,
    games,
    fallbackLinks
  };
}

export async function getLiveRates() {
  try {
    const data = await fetchJson("https://open.er-api.com/v6/latest/USD", 6000);
    if (data && data.result === "success" && data.conversion_rates) {
      return {
        isLive: true,
        sourceName: "open.er-api.com",
        lastUpdated: data.time_last_update_utc || "",
        rates: data.conversion_rates
      };
    }
  } catch {}
  return {
    isLive: false,
    sourceName: "Offline fallback rates",
    lastUpdated: "approximate",
    rates: { ...FALLBACK_RATES }
  };
}

export async function getCheapSharkStores() {
  try {
    const data = await fetchJson("https://www.cheapshark.com/api/1.0/stores", 7000);
    if (!Array.isArray(data)) return [];
    return data.map((s) => ({
      storeId: s.storeID,
      storeName: s.storeName,
      isActive: s.isActive === 1 || s.isActive === true,
      iconUrl: s.images && s.images.icon ? `https://www.cheapshark.com${s.images.icon}` : ""
    }));
  } catch {
    return [];
  }
}
