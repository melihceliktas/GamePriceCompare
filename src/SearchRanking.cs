using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace GamePriceCompare
{
    public static class SearchRanking
    {
        private static readonly string[] CompanionJunkPhrases = new string[]
        {
            "guide for", "wiki for", "map for", "cheats for", "mods for", "skins for",
            "addon for", "add-on for", "tips for", "tricks for", "helper for", "tracker for",
            "companion for", "database for", "planner for", "calculator for", "build planner",
            "wallpaper", "wallpapers", "soundboard", "ringtone", "stickers", "coloring book",
            "interactive map", "walkthrough", "fan app", "unofficial", "quiz for", "trivia for",
            "countdown for", "checklist for", "lore book", "recipe book", "companion app",
            "game guide", "strategy guide", "item tracker", "quest tracker", "boss guide"
        };

        private static readonly string[] CompanionJunkTokens = new string[]
        {
            "wiki", "guide", "cheats", "wallpaper", "wallpapers", "soundboard",
            "ringtone", "stickers", "coloring", "walkthrough", "unofficial",
            "tracker", "checklist", "planner", "calculator", "quiz", "trivia",
            "companion", "maps"
        };

        private static readonly string[] ExtraContentTokens = new string[]
        {
            "dlc", "demo", "soundtrack", "ost", "artbook", "expansion", "season",
            "pass", "upgrade", "pack", "costume", "skin", "coins", "bundle",
            "trial", "bonus", "pre-order", "preorder", "prologue"
        };

        private static readonly HashSet<string> StopWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "the", "of", "and", "a", "an", "for", "to", "in", "on", "at", "by", "with"
        };

        public static List<GameSearchItem> RankPcGamesByRelevance(List<GameSearchItem> games, string query)
        {
            if (games == null || games.Count <= 1)
            {
                return games ?? new List<GameSearchItem>();
            }
            List<GameSearchItem> ranked = new List<GameSearchItem>(games);
            ranked.Sort(delegate(GameSearchItem a, GameSearchItem b)
            {
                double sa = ScoreTitleMatch(a.Title, query, false);
                double sb = ScoreTitleMatch(b.Title, query, false);
                int cmp = sb.CompareTo(sa);
                if (cmp != 0)
                {
                    return cmp;
                }
                return string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase);
            });
            return ranked;
        }

        public static double ScoreOfferRelevance(PlatformOffer offer, string query)
        {
            if (offer == null)
            {
                return -1000.0;
            }
            if (offer.IsLinkOnly)
            {
                return 0.0;
            }

            bool isMobile = offer.Platform == GamePlatform.iOS || offer.Platform == GamePlatform.Android;
            double score = ScoreTitleMatch(offer.Title, query, isMobile);

            // Popularity signal from rating volume & score.
            if (offer.RatingCount > 0)
            {
                score += Math.Log10(1.0 + (double)offer.RatingCount) * 8.5;
            }
            if (offer.Rating > 0m)
            {
                score += ((double)offer.Rating - 3.0) * 3.0;
            }

            // Slight boost for live-priced official PC/console listings on exact/strong matches.
            if (score >= 45.0 && !isMobile)
            {
                score += 6.0;
            }

            return score;
        }

        public static double ScoreTitleMatch(string title, string query, bool isMobileStore)
        {
            string normTitle = CleanForMatch(title);
            string normQuery = CleanForMatch(query);
            if (string.IsNullOrEmpty(normTitle) || string.IsNullOrEmpty(normQuery))
            {
                return 0.0;
            }

            double score = 0.0;
            List<string> qTokens = ExtractSignificantTokens(normQuery);
            List<string> tTokens = ExtractSignificantTokens(normTitle);
            if (qTokens.Count == 0)
            {
                qTokens = ExtractAllTokens(normQuery);
            }
            if (tTokens.Count == 0)
            {
                tTokens = ExtractAllTokens(normTitle);
            }

            if (normTitle == normQuery)
            {
                score = 130.0;
            }
            else if (normTitle.StartsWith(normQuery + " ", StringComparison.Ordinal))
            {
                score = 100.0;
            }
            else if (normTitle.Contains(": " + normQuery) || normTitle.EndsWith(" " + normQuery, StringComparison.Ordinal))
            {
                // E.g. "The Legend of Zelda: Breath of the Wild" for "breath of the wild"
                score = 98.0;
            }
            else if (normTitle.Contains(normQuery))
            {
                score = 84.0;
            }
            else
            {
                int matched = 0;
                for (int i = 0; i < qTokens.Count; i++)
                {
                    if (ContainsToken(tTokens, qTokens[i]))
                    {
                        matched++;
                    }
                }
                double ratio = qTokens.Count > 0 ? ((double)matched / (double)qTokens.Count) : 0.0;
                if (matched == qTokens.Count && qTokens.Count > 0)
                {
                    score = 76.0;
                }
                else
                {
                    score = ratio * 48.0;
                }
            }

            // Favor tighter titles (base game beats "Game Name Digital Artbook & Soundtrack Edition").
            int extraTokens = Math.Max(0, tTokens.Count - qTokens.Count);
            score -= Math.Min(extraTokens * 2.5, 22.0);

            // Penalize companion apps / guides / wallpapers / quizzes unless user explicitly searched for them.
            if (IsLikelyCompanionOrJunk(title, query))
            {
                score -= isMobileStore ? 120.0 : 85.0;
            }

            // Penalize DLC / demo / soundtrack / artbook / currency packs unless searched.
            if (HasUnrequestedExtraContent(normTitle, normQuery))
            {
                score -= 28.0;
            }

            return score;
        }

        public static bool IsLikelyCompanionOrJunk(string title, string query)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return true;
            }
            string lowerTitle = title.ToLowerInvariant();
            string lowerQuery = (query ?? string.Empty).ToLowerInvariant();

            for (int i = 0; i < CompanionJunkPhrases.Length; i++)
            {
                string phrase = CompanionJunkPhrases[i];
                if (lowerTitle.Contains(phrase) && !lowerQuery.Contains(phrase))
                {
                    return true;
                }
            }

            List<string> tTokens = ExtractAllTokens(CleanForMatch(title));
            List<string> qTokens = ExtractAllTokens(CleanForMatch(query));
            for (int i = 0; i < CompanionJunkTokens.Length; i++)
            {
                string bad = CompanionJunkTokens[i];
                if (ContainsToken(tTokens, bad) && !ContainsToken(qTokens, bad))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool HasStrongQueryMatch(string title, string query)
        {
            string normTitle = CleanForMatch(title);
            string normQuery = CleanForMatch(query);
            if (string.IsNullOrEmpty(normTitle) || string.IsNullOrEmpty(normQuery))
            {
                return false;
            }
            if (normTitle.Contains(normQuery))
            {
                return true;
            }
            List<string> qTokens = ExtractSignificantTokens(normQuery);
            if (qTokens.Count == 0)
            {
                qTokens = ExtractAllTokens(normQuery);
            }
            List<string> tTokens = ExtractSignificantTokens(normTitle);
            if (tTokens.Count == 0)
            {
                tTokens = ExtractAllTokens(normTitle);
            }

            int matched = 0;
            for (int i = 0; i < qTokens.Count; i++)
            {
                if (ContainsToken(tTokens, qTokens[i]))
                {
                    matched++;
                }
            }
            if (qTokens.Count <= 2)
            {
                return matched == qTokens.Count;
            }
            return ((double)matched / (double)qTokens.Count) >= 0.75;
        }

        public static string BuildCanonicalGroupKey(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return string.Empty;
            }
            string s = title.ToLowerInvariant();
            s = s.Replace("™", "").Replace("®", "").Replace("©", "");
            s = Regex.Replace(s, "\\b(nintendo switch edition|xbox one|xbox series x\\|s|ps4|ps5|standard edition|game of the year edition|goty|definitive edition|complete edition|remastered)\\b", " ");
            s = Regex.Replace(s, "[^a-z0-9]+", "");
            return s;
        }

        public static void BuildGroupedSearchResults(
            PlatformSearchResult result,
            string query,
            GamePlatform requestedPlatform,
            ExchangeRatesSnapshot rates,
            string targetCurrencyCode)
        {
            List<PlatformOffer> keptLive = new List<PlatformOffer>();
            List<PlatformOffer> fallbackLinks = new List<PlatformOffer>();
            int filteredCount = 0;

            bool strictMobileFilter = requestedPlatform == GamePlatform.All;

            foreach (PlatformOffer offer in result.Offers)
            {
                if (offer.IsLinkOnly)
                {
                    fallbackLinks.Add(offer);
                    continue;
                }

                bool isMobile = offer.Platform == GamePlatform.iOS || offer.Platform == GamePlatform.Android;
                bool isJunk = IsLikelyCompanionOrJunk(offer.Title, query);
                bool strongMatch = HasStrongQueryMatch(offer.Title, query);

                if (isJunk)
                {
                    offer.IsJunkFiltered = true;
                    filteredCount++;
                    continue;
                }

                if (isMobile && strictMobileFilter && !strongMatch)
                {
                    offer.IsJunkFiltered = true;
                    filteredCount++;
                    continue;
                }

                // On mobile-only searches, still drop completely unrelated titles if there are better matches.
                offer.RelevanceScore = ScoreOfferRelevance(offer, query);
                if (offer.RelevanceScore < 18.0 && strictMobileFilter)
                {
                    offer.IsJunkFiltered = true;
                    filteredCount++;
                    continue;
                }

                keptLive.Add(offer);
            }

            // On single-platform mobile searches, drop weak irrelevant noise if strong matches exist.
            if (requestedPlatform == GamePlatform.iOS || requestedPlatform == GamePlatform.Android)
            {
                bool anyStrong = false;
                for (int i = 0; i < keptLive.Count; i++)
                {
                    if (HasStrongQueryMatch(keptLive[i].Title, query))
                    {
                        anyStrong = true;
                        break;
                    }
                }
                if (anyStrong)
                {
                    List<PlatformOffer> onlyStrong = new List<PlatformOffer>();
                    for (int i = 0; i < keptLive.Count; i++)
                    {
                        if (HasStrongQueryMatch(keptLive[i].Title, query))
                        {
                            onlyStrong.Add(keptLive[i]);
                        }
                        else
                        {
                            filteredCount++;
                        }
                    }
                    keptLive = onlyStrong;
                }
            }

            // Sort keptLive offers by relevance/popularity (highest first) for display order reference.
            keptLive.Sort(delegate(PlatformOffer a, PlatformOffer b)
            {
                int cmp = b.RelevanceScore.CompareTo(a.RelevanceScore);
                if (cmp != 0)
                {
                    return cmp;
                }
                return string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase);
            });

            // Group offers by canonical game title so Search Results shows games (not duplicate store rows).
            Dictionary<string, GroupedGameEntry> groupMap = new Dictionary<string, GroupedGameEntry>(StringComparer.OrdinalIgnoreCase);
            List<GroupedGameEntry> groups = new List<GroupedGameEntry>();

            foreach (PlatformOffer offer in keptLive)
            {
                string key = BuildCanonicalGroupKey(offer.Title);
                if (string.IsNullOrEmpty(key))
                {
                    key = offer.Title.ToLowerInvariant();
                }

                GroupedGameEntry entry;
                if (!groupMap.TryGetValue(key, out entry))
                {
                    entry = new GroupedGameEntry();
                    entry.CanonicalKey = key;
                    entry.DisplayTitle = offer.Title;
                    entry.ThumbUrl = offer.ThumbUrl;
                    entry.RelevanceScore = offer.RelevanceScore;
                    entry.MaxRatingCount = offer.RatingCount;
                    groupMap[key] = entry;
                    groups.Add(entry);
                }
                else
                {
                    if (offer.RelevanceScore > entry.RelevanceScore)
                    {
                        entry.RelevanceScore = offer.RelevanceScore;
                        entry.DisplayTitle = offer.Title;
                    }
                    if (string.IsNullOrWhiteSpace(entry.ThumbUrl) && !string.IsNullOrWhiteSpace(offer.ThumbUrl))
                    {
                        entry.ThumbUrl = offer.ThumbUrl;
                    }
                    if (offer.RatingCount > entry.MaxRatingCount)
                    {
                        entry.MaxRatingCount = offer.RatingCount;
                    }
                }

                entry.Offers.Add(offer);
                if (!entry.Platforms.Contains(offer.Platform))
                {
                    entry.Platforms.Add(offer.Platform);
                }
            }

            // Inside each grouped game, sort its price listings strictly LOWEST -> HIGHEST!
            foreach (GroupedGameEntry entry in groups)
            {
                MultiPlatformAggregator.SortAndMarkCheapest(entry.Offers, rates, targetCurrencyCode);
                if (entry.Offers.Count > 0 && !entry.Offers[0].IsLinkOnly)
                {
                    entry.BestLiveOffer = entry.Offers[0];
                }
                // Cross-platform availability bonus boosts real popular multi-platform games!
                if (entry.Platforms.Count > 1)
                {
                    entry.RelevanceScore += (entry.Platforms.Count - 1) * 14.0;
                }
            }

            // Sort the GAMES list by MOST RELEVANT & POPULAR (highest score first)!
            groups.Sort(delegate(GroupedGameEntry a, GroupedGameEntry b)
            {
                int cmp = b.RelevanceScore.CompareTo(a.RelevanceScore);
                if (cmp != 0)
                {
                    return cmp;
                }
                int pc = b.Platforms.Count.CompareTo(a.Platforms.Count);
                if (pc != 0)
                {
                    return pc;
                }
                return string.Compare(a.DisplayTitle, b.DisplayTitle, StringComparison.OrdinalIgnoreCase);
            });

            // Re-order flat fallbackLinks neatly without duplicating platforms that already have live matches in All mode.
            List<PlatformOffer> cleanedFallbacks = new List<PlatformOffer>();
            foreach (PlatformOffer fb in fallbackLinks)
            {
                cleanedFallbacks.Add(fb);
            }

            result.Offers = keptLive;
            result.Games = groups;
            result.FallbackLinks = cleanedFallbacks;
            result.FilteredJunkCount = filteredCount;
            result.PcGames = RankPcGamesByRelevance(result.PcGames, query);

            // Update status pills to reflect actual post-filter live match counts.
            if (result.Statuses != null)
            {
                for (int i = 0; i < result.Statuses.Count; i++)
                {
                    PlatformSearchStatus st = result.Statuses[i];
                    if (st.Platform == GamePlatform.PC || st.IsDirectLinkFallback)
                    {
                        continue;
                    }
                    int liveForPlat = 0;
                    for (int j = 0; j < keptLive.Count; j++)
                    {
                        if (keptLive[j].Platform == st.Platform)
                        {
                            liveForPlat++;
                        }
                    }
                    st.OfferCount = liveForPlat;
                    st.Message = liveForPlat > 0
                        ? (liveForPlat.ToString(CultureInfo.CurrentCulture) + " offer(s)")
                        : "no direct match";
                }
            }
        }

        private static bool HasUnrequestedExtraContent(string normTitle, string normQuery)
        {
            List<string> tTokens = ExtractAllTokens(normTitle);
            List<string> qTokens = ExtractAllTokens(normQuery);
            for (int i = 0; i < ExtraContentTokens.Length; i++)
            {
                string tok = ExtraContentTokens[i];
                if (ContainsToken(tTokens, tok) && !ContainsToken(qTokens, tok))
                {
                    return true;
                }
            }
            return false;
        }

        private static string CleanForMatch(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return string.Empty;
            }
            string lower = raw.ToLowerInvariant().Replace("™", "").Replace("®", "").Replace("©", "");
            lower = lower.Replace("'", "").Replace("’", "");
            StringBuilder sb = new StringBuilder();
            bool prevSpace = true;
            for (int i = 0; i < lower.Length; i++)
            {
                char ch = lower[i];
                if ((ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9'))
                {
                    sb.Append(ch);
                    prevSpace = false;
                }
                else if (ch == ':')
                {
                    if (!prevSpace)
                    {
                        sb.Append(": ");
                        prevSpace = true;
                    }
                }
                else if (!prevSpace)
                {
                    sb.Append(' ');
                    prevSpace = true;
                }
            }
            return sb.ToString().Trim();
        }

        private static List<string> ExtractAllTokens(string cleaned)
        {
            List<string> tokens = new List<string>();
            if (string.IsNullOrWhiteSpace(cleaned))
            {
                return tokens;
            }
            string[] parts = cleaned.Replace(":", " ").Split(' ');
            for (int i = 0; i < parts.Length; i++)
            {
                string t = parts[i].Trim();
                if (t.Length > 0)
                {
                    tokens.Add(t);
                }
            }
            return tokens;
        }

        private static List<string> ExtractSignificantTokens(string cleaned)
        {
            List<string> all = ExtractAllTokens(cleaned);
            List<string> sig = new List<string>();
            for (int i = 0; i < all.Count; i++)
            {
                if (!StopWords.Contains(all[i]))
                {
                    sig.Add(all[i]);
                }
            }
            return sig;
        }

        private static bool ContainsToken(List<string> tokens, string target)
        {
            for (int i = 0; i < tokens.Count; i++)
            {
                if (string.Equals(tokens[i], target, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
