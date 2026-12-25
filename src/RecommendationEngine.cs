using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;

namespace GamePriceCompare
{
    public class RecommendationEngine
    {
        private const string SteamSpyBase = "https://steamspy.com/api.php";
        private const string SteamAppDetailsBase = "https://store.steampowered.com/api/appdetails";

        private static readonly HashSet<string> NoiseTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Singleplayer",
            "Steam Achievements",
            "Steam Cloud",
            "Steam Trading Cards",
            "Steam Workshop",
            "Full controller support",
            "Partial Controller Support",
            "Family Sharing",
            "Remote Play on TV",
            "Remote Play on Phone",
            "Remote Play on Tablet",
            "Remote Play Together",
            "Stats",
            "Steam Leaderboards",
            "Includes level editor",
            "Commentary available",
            "Captions available",
            "HDR available",
            "Valve Anti-Cheat enabled",
            "Tracked Controller Support",
            "VR",
            "Free to Play",
            "Early Access",
            "Utilities",
            "Software",
            "Design & Illustration"
        };

        private static readonly HashSet<string> BroadTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Action",
            "Adventure",
            "Indie",
            "Casual",
            "Multiplayer",
            "Single-player",
            "Multi-player",
            "Co-op",
            "Great Soundtrack",
            "Atmospheric",
            "Story Rich",
            "2D",
            "3D",
            "First-Person",
            "Third Person"
        };

        private readonly CheapSharkApiClient _cheapShark;
        private readonly Dictionary<string, GameProfile> _profileCache;
        private readonly Dictionary<string, List<GameProfile>> _tagListCache;

        public RecommendationEngine(CheapSharkApiClient cheapShark)
        {
            _cheapShark = cheapShark;
            _profileCache = new Dictionary<string, GameProfile>(StringComparer.OrdinalIgnoreCase);
            _tagListCache = new Dictionary<string, List<GameProfile>>(StringComparer.OrdinalIgnoreCase);
        }

        public async Task<RecommendationResult> GenerateRecommendationsAsync(
            List<FavoriteGame> favorites,
            Action<string> onProgress)
        {
            RecommendationResult result = new RecommendationResult();
            if (favorites == null || favorites.Count == 0)
            {
                result.StatusMessage = "Add at least one favorite game to get personalized recommendations.";
                return result;
            }

            List<GameProfile> favoriteProfiles = new List<GameProfile>();
            HashSet<string> excludedAppIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> excludedTitles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < favorites.Count; i++)
            {
                FavoriteGame fav = favorites[i];
                if (!string.IsNullOrWhiteSpace(fav.SteamAppId))
                {
                    excludedAppIds.Add(fav.SteamAppId);
                }
                string normTitle = FavoritesStore.NormalizeTitle(fav.Title);
                if (!string.IsNullOrEmpty(normTitle))
                {
                    excludedTitles.Add(normTitle);
                }

                string appId = fav.SteamAppId;
                if (string.IsNullOrWhiteSpace(appId) && _cheapShark != null)
                {
                    try
                    {
                        List<GameSearchItem> matches = await _cheapShark.SearchGamesAsync(fav.Title, 3).ConfigureAwait(false);
                        if (matches != null && matches.Count > 0 && !string.IsNullOrWhiteSpace(matches[0].SteamAppId))
                        {
                            appId = matches[0].SteamAppId;
                            excludedAppIds.Add(appId);
                        }
                    }
                    catch
                    {
                        // Continue without SteamAppId resolution.
                    }
                }

                if (onProgress != null)
                {
                    onProgress(string.Format(
                        CultureInfo.CurrentCulture,
                        "Analyzing favorite {0}/{1}: {2}...",
                        i + 1,
                        favorites.Count,
                        fav.Title));
                }

                GameProfile profile = await GetProfileWithFallbackAsync(appId, fav.Title).ConfigureAwait(false);
                if (profile != null)
                {
                    favoriteProfiles.Add(profile);
                }

                // Gentle spacing to respect public API limits on uncached lookups.
                if (i + 1 < favorites.Count)
                {
                    await Task.Delay(120).ConfigureAwait(false);
                }
            }

            // Build taste profile from favorites (or infer from title keywords if offline).
            Dictionary<string, double> tagWeights;
            Dictionary<string, int> tagHitCount;
            HashSet<string> favDevelopers;
            HashSet<string> favPublishers;
            BuildTasteProfile(favoriteProfiles, out tagWeights, out tagHitCount, out favDevelopers, out favPublishers);

            if (tagWeights.Count == 0)
            {
                // Fallback: try matching against the curated offline catalog by title.
                List<GameProfile> fallbackCatalog = BuildFallbackCatalog();
                List<GameProfile> matchedFavs = FindFallbackMatches(favorites, fallbackCatalog);
                if (matchedFavs.Count > 0)
                {
                    favoriteProfiles.AddRange(matchedFavs);
                    BuildTasteProfile(favoriteProfiles, out tagWeights, out tagHitCount, out favDevelopers, out favPublishers);
                }
            }

            List<string> topTags = PickTopSearchTags(tagWeights, tagHitCount, 4);
            result.TopProfileTags = PickTopDisplayTags(tagWeights, tagHitCount, 10);

            // Fetch live candidate games from SteamSpy tag queries.
            Dictionary<string, GameProfile> candidates = new Dictionary<string, GameProfile>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, List<string>> candidateMatchedQueryTags = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

            bool liveFetchSucceeded = false;
            if (topTags.Count > 0)
            {
                for (int i = 0; i < topTags.Count; i++)
                {
                    string tag = topTags[i];
                    if (onProgress != null)
                    {
                        onProgress(string.Format(
                            CultureInfo.CurrentCulture,
                            "Searching games matching \"{0}\" ({1}/{2})...",
                            tag,
                            i + 1,
                            topTags.Count));
                    }

                    List<GameProfile> tagGames = await GetTagGamesCachedAsync(tag).ConfigureAwait(false);
                    if (tagGames != null && tagGames.Count > 0)
                    {
                        liveFetchSucceeded = true;
                        int takeLimit = Math.Min(tagGames.Count, 80);
                        for (int j = 0; j < takeLimit; j++)
                        {
                            GameProfile g = tagGames[j];
                            if (string.IsNullOrWhiteSpace(g.SteamAppId) || string.IsNullOrWhiteSpace(g.Title))
                            {
                                continue;
                            }
                            if (excludedAppIds.Contains(g.SteamAppId))
                            {
                                continue;
                            }
                            string norm = FavoritesStore.NormalizeTitle(g.Title);
                            if (!string.IsNullOrEmpty(norm) && excludedTitles.Contains(norm))
                            {
                                continue;
                            }

                            if (!candidates.ContainsKey(g.SteamAppId))
                            {
                                candidates[g.SteamAppId] = g;
                                candidateMatchedQueryTags[g.SteamAppId] = new List<string>();
                            }
                            if (!ContainsIgnoreCase(candidateMatchedQueryTags[g.SteamAppId], tag))
                            {
                                candidateMatchedQueryTags[g.SteamAppId].Add(tag);
                            }
                        }
                    }

                    if (i + 1 < topTags.Count)
                    {
                        await Task.Delay(150).ConfigureAwait(false);
                    }
                }
            }

            if (!liveFetchSucceeded || candidates.Count == 0)
            {
                result.UsedFallbackCatalog = true;
                List<GameProfile> fallbackCatalog = BuildFallbackCatalog();
                foreach (GameProfile g in fallbackCatalog)
                {
                    if (excludedAppIds.Contains(g.SteamAppId))
                    {
                        continue;
                    }
                    string norm = FavoritesStore.NormalizeTitle(g.Title);
                    if (!string.IsNullOrEmpty(norm) && excludedTitles.Contains(norm))
                    {
                        continue;
                    }
                    candidates[g.SteamAppId] = g;
                    candidateMatchedQueryTags[g.SteamAppId] = new List<string>();
                }
            }

            List<RecommendationItem> ranked = ScoreCandidates(
                candidates,
                candidateMatchedQueryTags,
                tagWeights,
                topTags,
                favDevelopers,
                favPublishers,
                24);

            result.Items = ranked;
            if (result.UsedFallbackCatalog)
            {
                result.StatusMessage = string.Format(
                    CultureInfo.CurrentCulture,
                    "Showing {0} recommendations from built-in catalog (live SteamSpy tags unavailable).",
                    ranked.Count);
            }
            else
            {
                result.StatusMessage = string.Format(
                    CultureInfo.CurrentCulture,
                    "Found {0} personalized recommendations based on {1} favorite(s).",
                    ranked.Count,
                    favorites.Count);
            }

            return result;
        }

        private async Task<GameProfile> GetProfileWithFallbackAsync(string appId, string fallbackTitle)
        {
            if (string.IsNullOrWhiteSpace(appId))
            {
                return FindFallbackByTitle(fallbackTitle);
            }

            GameProfile cached;
            if (_profileCache.TryGetValue(appId, out cached))
            {
                return cached;
            }

            try
            {
                string url = SteamSpyBase + "?request=appdetails&appid=" + Uri.EscapeDataString(appId);
                string json = await HttpHelper.GetStringAsync(url).ConfigureAwait(false);
                GameProfile parsed = ParseSteamSpyAppDetailsJson(json);
                if (parsed != null && (parsed.Tags.Count > 0 || parsed.Genres.Count > 0))
                {
                    _profileCache[appId] = parsed;
                    return parsed;
                }
            }
            catch
            {
                // Try Steam Store fallback below.
            }

            try
            {
                string steamUrl = SteamAppDetailsBase + "?appids=" + Uri.EscapeDataString(appId);
                string json = await HttpHelper.GetStringAsync(steamUrl).ConfigureAwait(false);
                GameProfile parsed = ParseSteamStoreAppDetailsJson(appId, json);
                if (parsed != null && (parsed.Tags.Count > 0 || parsed.Genres.Count > 0))
                {
                    _profileCache[appId] = parsed;
                    return parsed;
                }
            }
            catch
            {
                // Fall back to curated offline entry below.
            }

            GameProfile fallback = FindFallbackByAppIdOrTitle(appId, fallbackTitle);
            if (fallback != null)
            {
                _profileCache[appId] = fallback;
            }
            return fallback;
        }

        private async Task<List<GameProfile>> GetTagGamesCachedAsync(string tag)
        {
            List<GameProfile> cached;
            if (_tagListCache.TryGetValue(tag, out cached))
            {
                return cached;
            }

            try
            {
                string url = SteamSpyBase + "?request=tag&tag=" + Uri.EscapeDataString(tag);
                string json = await HttpHelper.GetStringAsync(url).ConfigureAwait(false);
                List<GameProfile> parsed = ParseSteamSpyTagListJson(json);
                if (parsed != null && parsed.Count > 0)
                {
                    _tagListCache[tag] = parsed;
                    return parsed;
                }
            }
            catch
            {
                // Return empty list so caller can use other tags or fallback catalog.
            }

            return new List<GameProfile>();
        }

        public static void BuildTasteProfile(
            List<GameProfile> favorites,
            out Dictionary<string, double> tagWeights,
            out Dictionary<string, int> tagHitCount,
            out HashSet<string> developers,
            out HashSet<string> publishers)
        {
            tagWeights = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            tagHitCount = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            developers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            publishers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (GameProfile fav in favorites)
            {
                if (fav == null)
                {
                    continue;
                }
                AddCommaSeparated(developers, fav.Developer);
                AddCommaSeparated(publishers, fav.Publisher);

                // Normalize tag vote weights per game so huge AAA titles don't drown out indie games.
                int maxVote = 1;
                foreach (KeyValuePair<string, int> kv in fav.Tags)
                {
                    if (!NoiseTags.Contains(kv.Key) && kv.Value > maxVote)
                    {
                        maxVote = kv.Value;
                    }
                }

                HashSet<string> seenInGame = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (KeyValuePair<string, int> kv in fav.Tags)
                {
                    if (string.IsNullOrWhiteSpace(kv.Key) || NoiseTags.Contains(kv.Key))
                    {
                        continue;
                    }
                    double normalized = maxVote > 0 ? ((double)kv.Value / (double)maxVote) : 0.5;
                    if (normalized < 0.08)
                    {
                        continue;
                    }
                    double specificityMultiplier = BroadTags.Contains(kv.Key) ? 0.55 : 1.0;
                    double weight = (0.35 + normalized) * specificityMultiplier;
                    AddWeight(tagWeights, kv.Key, weight);
                    if (seenInGame.Add(kv.Key))
                    {
                        AddCount(tagHitCount, kv.Key);
                    }
                }

                foreach (string genre in fav.Genres)
                {
                    if (string.IsNullOrWhiteSpace(genre) || NoiseTags.Contains(genre))
                    {
                        continue;
                    }
                    if (!seenInGame.Contains(genre))
                    {
                        double specificityMultiplier = BroadTags.Contains(genre) ? 0.45 : 0.75;
                        AddWeight(tagWeights, genre, 0.55 * specificityMultiplier);
                        if (seenInGame.Add(genre))
                        {
                            AddCount(tagHitCount, genre);
                        }
                    }
                }
            }

            // Boost tags shared across multiple favorite games!
            List<string> keys = new List<string>(tagWeights.Keys);
            foreach (string key in keys)
            {
                int hits = tagHitCount.ContainsKey(key) ? tagHitCount[key] : 1;
                if (hits > 1)
                {
                    tagWeights[key] = tagWeights[key] * (1.0 + (0.45 * (hits - 1)));
                }
            }
        }

        public static List<RecommendationItem> ScoreCandidates(
            Dictionary<string, GameProfile> candidates,
            Dictionary<string, List<string>> matchedQueryTags,
            Dictionary<string, double> tagWeights,
            List<string> topSearchTags,
            HashSet<string> favDevelopers,
            HashSet<string> favPublishers,
            int maxResults)
        {
            List<RecommendationItem> items = new List<RecommendationItem>();
            double maxPossibleTagWeight = 0.0;
            foreach (string t in topSearchTags)
            {
                double w;
                if (tagWeights.TryGetValue(t, out w))
                {
                    maxPossibleTagWeight += w;
                }
            }
            if (maxPossibleTagWeight <= 0.0)
            {
                foreach (double w in tagWeights.Values)
                {
                    maxPossibleTagWeight += w;
                }
            }
            if (maxPossibleTagWeight <= 0.0)
            {
                maxPossibleTagWeight = 1.0;
            }

            foreach (KeyValuePair<string, GameProfile> kv in candidates)
            {
                GameProfile g = kv.Value;
                int totalReviews = g.PositiveReviews + g.NegativeReviews;
                if (totalReviews > 0 && totalReviews < 25)
                {
                    continue;
                }

                List<string> matchedTags = new List<string>();
                double score = 0.0;

                // 1. Cross-query tag matches (works even when SteamSpy omits nested tags in list response).
                List<string> queryMatches;
                if (matchedQueryTags.TryGetValue(g.SteamAppId, out queryMatches) && queryMatches != null)
                {
                    foreach (string qt in queryMatches)
                    {
                        if (!ContainsIgnoreCase(matchedTags, qt))
                        {
                            matchedTags.Add(qt);
                        }
                        double w;
                        if (tagWeights.TryGetValue(qt, out w))
                        {
                            score += w * 1.15;
                        }
                    }
                    if (queryMatches.Count > 1)
                    {
                        score *= (1.0 + 0.28 * (queryMatches.Count - 1));
                    }
                }

                // 2. Direct tag & genre overlap if present on the candidate.
                foreach (string t in g.Tags.Keys)
                {
                    if (NoiseTags.Contains(t) || ContainsIgnoreCase(matchedTags, t))
                    {
                        continue;
                    }
                    double w;
                    if (tagWeights.TryGetValue(t, out w))
                    {
                        score += w * 0.45;
                        matchedTags.Add(t);
                    }
                }
                foreach (string genre in g.Genres)
                {
                    if (NoiseTags.Contains(genre) || ContainsIgnoreCase(matchedTags, genre))
                    {
                        continue;
                    }
                    double w;
                    if (tagWeights.TryGetValue(genre, out w))
                    {
                        score += w * 0.30;
                        matchedTags.Add(genre);
                    }
                }

                // Sort matched tags by user weight so the best reasons appear first.
                matchedTags.Sort(delegate(string a, string b)
                {
                    double wa = tagWeights.ContainsKey(a) ? tagWeights[a] : 0.0;
                    double wb = tagWeights.ContainsKey(b) ? tagWeights[b] : 0.0;
                    return wb.CompareTo(wa);
                });

                // 3. Developer / publisher bonus.
                bool sameDeveloper = MatchesAnyToken(favDevelopers, g.Developer);
                bool samePublisher = !sameDeveloper && MatchesAnyToken(favPublishers, g.Publisher);
                if (sameDeveloper)
                {
                    score += 1.6;
                }
                else if (samePublisher)
                {
                    score += 0.6;
                }

                // 4. Community quality smoothing.
                double ratio = totalReviews > 0 ? g.PositiveRatio : 0.78;
                double qualityFactor = 0.65 + (0.45 * ratio);
                if (totalReviews >= 5000)
                {
                    qualityFactor += 0.08;
                }
                else if (totalReviews >= 1000)
                {
                    qualityFactor += 0.04;
                }
                double finalScore = score * qualityFactor;

                if (finalScore <= 0.05)
                {
                    continue;
                }

                // Convert raw score into an intuitive 45..98% match badge relative to best possible.
                List<string> reasonParts = new List<string>();
                int displayTagCount = Math.Min(matchedTags.Count, 3);
                if (displayTagCount > 0)
                {
                    List<string> topReasons = matchedTags.GetRange(0, displayTagCount);
                    reasonParts.Add("Matches: " + string.Join(", ", topReasons.ToArray()));
                }
                if (sameDeveloper)
                {
                    reasonParts.Add("Same developer");
                }
                else if (samePublisher)
                {
                    reasonParts.Add("Same publisher");
                }
                int positivePercent = totalReviews > 0 ? (int)Math.Round(ratio * 100.0) : 0;
                if (positivePercent > 0)
                {
                    reasonParts.Add(positivePercent.ToString(CultureInfo.InvariantCulture) + "% positive");
                }

                RecommendationItem item = new RecommendationItem();
                item.SteamAppId = g.SteamAppId;
                item.Title = g.Title;
                item.Developer = g.Developer;
                item.ThumbUrl = !string.IsNullOrWhiteSpace(g.ThumbUrl)
                    ? g.ThumbUrl
                    : BuildSteamHeaderUrl(g.SteamAppId);
                item.RawScore = finalScore;
                item.PositivePercent = positivePercent;
                item.TotalReviews = totalReviews;
                item.PriceUsd = g.PriceUsd;
                item.InitialPriceUsd = g.InitialPriceUsd;
                item.DiscountPercent = g.DiscountPercent;
                item.MatchedTags = matchedTags;
                item.ReasonText = string.Join("  •  ", reasonParts.ToArray());
                items.Add(item);
            }

            items.Sort(delegate(RecommendationItem a, RecommendationItem b)
            {
                int cmp = b.RawScore.CompareTo(a.RawScore);
                if (cmp != 0)
                {
                    return cmp;
                }
                return b.PositivePercent.CompareTo(a.PositivePercent);
            });

            if (items.Count > maxResults)
            {
                items.RemoveRange(maxResults, items.Count - maxResults);
            }

            // Scale MatchPercent smoothly against top result while preserving score differentiation.
            if (items.Count > 0)
            {
                double topScore = Math.Max(items[0].RawScore, maxPossibleTagWeight * 0.25);
                for (int i = 0; i < items.Count; i++)
                {
                    double normalized = items[i].RawScore / topScore;
                    int pct = (int)Math.Round(55.0 + (42.0 * Math.Min(1.0, normalized)));
                    if (pct > 97)
                    {
                        pct = 97;
                    }
                    if (pct < 45)
                    {
                        pct = 45;
                    }
                    items[i].MatchPercent = pct;
                }
            }

            return items;
        }

        public static GameProfile ParseSteamSpyAppDetailsJson(string json)
        {
            Dictionary<string, object> dict = JsonHelper.AsDict(JsonHelper.Deserialize(json));
            return ParseSteamSpyGameObject(dict);
        }

        public static List<GameProfile> ParseSteamSpyTagListJson(string json)
        {
            List<GameProfile> list = new List<GameProfile>();
            Dictionary<string, object> root = JsonHelper.AsDict(JsonHelper.Deserialize(json));
            if (root == null)
            {
                return list;
            }
            foreach (KeyValuePair<string, object> kv in root)
            {
                Dictionary<string, object> obj = JsonHelper.AsDict(kv.Value);
                GameProfile g = ParseSteamSpyGameObject(obj);
                if (g != null && !string.IsNullOrWhiteSpace(g.SteamAppId) && !string.IsNullOrWhiteSpace(g.Title))
                {
                    list.Add(g);
                }
            }
            return list;
        }

        private static GameProfile ParseSteamSpyGameObject(Dictionary<string, object> dict)
        {
            if (dict == null)
            {
                return null;
            }
            string appId = JsonHelper.GetString(dict, "appid");
            string name = JsonHelper.GetString(dict, "name");
            if (string.IsNullOrWhiteSpace(appId) || appId == "0" || string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            GameProfile profile = new GameProfile();
            profile.SteamAppId = appId;
            profile.Title = name;
            profile.Developer = JsonHelper.GetString(dict, "developer");
            profile.Publisher = JsonHelper.GetString(dict, "publisher");
            profile.PositiveReviews = JsonHelper.GetInt(dict, "positive");
            profile.NegativeReviews = JsonHelper.GetInt(dict, "negative");
            profile.DiscountPercent = JsonHelper.GetInt(dict, "discount");
            profile.ThumbUrl = BuildSteamHeaderUrl(appId);

            // SteamSpy returns prices in US cents as strings (e.g. "1999" -> $19.99).
            decimal priceCents = JsonHelper.GetDecimal(dict, "price");
            decimal initialCents = JsonHelper.GetDecimal(dict, "initialprice");
            profile.PriceUsd = Math.Round(priceCents / 100m, 2);
            profile.InitialPriceUsd = Math.Round(initialCents / 100m, 2);

            string genreStr = JsonHelper.GetString(dict, "genre");
            if (!string.IsNullOrWhiteSpace(genreStr))
            {
                string[] parts = genreStr.Split(',');
                for (int i = 0; i < parts.Length; i++)
                {
                    string trimmed = parts[i].Trim();
                    if (!string.IsNullOrEmpty(trimmed))
                    {
                        profile.Genres.Add(trimmed);
                    }
                }
            }

            if (dict.ContainsKey("tags"))
            {
                Dictionary<string, object> tagsDict = JsonHelper.AsDict(dict["tags"]);
                if (tagsDict != null)
                {
                    foreach (KeyValuePair<string, object> tkv in tagsDict)
                    {
                        int voteCount = 0;
                        if (tkv.Value != null)
                        {
                            int.TryParse(
                                Convert.ToString(tkv.Value, CultureInfo.InvariantCulture),
                                NumberStyles.Integer,
                                CultureInfo.InvariantCulture,
                                out voteCount);
                        }
                        if (!string.IsNullOrWhiteSpace(tkv.Key) && voteCount > 0)
                        {
                            profile.Tags[tkv.Key] = voteCount;
                        }
                    }
                }
            }

            return profile;
        }

        public static GameProfile ParseSteamStoreAppDetailsJson(string appId, string json)
        {
            Dictionary<string, object> root = JsonHelper.AsDict(JsonHelper.Deserialize(json));
            if (root == null || !root.ContainsKey(appId))
            {
                return null;
            }
            Dictionary<string, object> wrapper = JsonHelper.AsDict(root[appId]);
            if (wrapper == null)
            {
                return null;
            }
            if (wrapper.ContainsKey("success") && !Convert.ToBoolean(wrapper["success"], CultureInfo.InvariantCulture))
            {
                return null;
            }
            Dictionary<string, object> data = wrapper.ContainsKey("data") ? JsonHelper.AsDict(wrapper["data"]) : null;
            if (data == null)
            {
                return null;
            }

            GameProfile profile = new GameProfile();
            profile.SteamAppId = appId;
            profile.Title = JsonHelper.GetString(data, "name");
            profile.ThumbUrl = JsonHelper.GetString(data, "header_image");
            if (string.IsNullOrWhiteSpace(profile.ThumbUrl))
            {
                profile.ThumbUrl = BuildSteamHeaderUrl(appId);
            }

            if (data.ContainsKey("developers"))
            {
                IList devs = JsonHelper.AsList(data["developers"]);
                if (devs != null)
                {
                    List<string> devNames = new List<string>();
                    foreach (object d in devs)
                    {
                        if (d != null)
                        {
                            devNames.Add(Convert.ToString(d, CultureInfo.InvariantCulture));
                        }
                    }
                    profile.Developer = string.Join(", ", devNames.ToArray());
                }
            }

            if (data.ContainsKey("publishers"))
            {
                IList pubs = JsonHelper.AsList(data["publishers"]);
                if (pubs != null)
                {
                    List<string> pubNames = new List<string>();
                    foreach (object p in pubs)
                    {
                        if (p != null)
                        {
                            pubNames.Add(Convert.ToString(p, CultureInfo.InvariantCulture));
                        }
                    }
                    profile.Publisher = string.Join(", ", pubNames.ToArray());
                }
            }

            if (data.ContainsKey("genres"))
            {
                IList genres = JsonHelper.AsList(data["genres"]);
                if (genres != null)
                {
                    foreach (object g in genres)
                    {
                        Dictionary<string, object> gd = JsonHelper.AsDict(g);
                        string desc = JsonHelper.GetString(gd, "description");
                        if (!string.IsNullOrWhiteSpace(desc))
                        {
                            profile.Genres.Add(desc);
                            profile.Tags[desc] = 100;
                        }
                    }
                }
            }

            if (data.ContainsKey("categories"))
            {
                IList cats = JsonHelper.AsList(data["categories"]);
                if (cats != null)
                {
                    foreach (object c in cats)
                    {
                        Dictionary<string, object> cd = JsonHelper.AsDict(c);
                        string desc = JsonHelper.GetString(cd, "description");
                        if (!string.IsNullOrWhiteSpace(desc) && !NoiseTags.Contains(desc))
                        {
                            profile.Tags[desc] = 60;
                        }
                    }
                }
            }

            return profile;
        }

        private static List<string> PickTopSearchTags(
            Dictionary<string, double> tagWeights,
            Dictionary<string, int> tagHitCount,
            int maxCount)
        {
            List<KeyValuePair<string, double>> sorted = new List<KeyValuePair<string, double>>(tagWeights);
            sorted.Sort(delegate(KeyValuePair<string, double> a, KeyValuePair<string, double> b)
            {
                return b.Value.CompareTo(a.Value);
            });

            List<string> result = new List<string>();
            // Prefer distinctive gameplay tags over very broad tags first.
            for (int i = 0; i < sorted.Count && result.Count < maxCount; i++)
            {
                string tag = sorted[i].Key;
                if (!BroadTags.Contains(tag) && !NoiseTags.Contains(tag))
                {
                    result.Add(tag);
                }
            }
            for (int i = 0; i < sorted.Count && result.Count < maxCount; i++)
            {
                string tag = sorted[i].Key;
                if (!NoiseTags.Contains(tag) && !ContainsIgnoreCase(result, tag))
                {
                    result.Add(tag);
                }
            }
            return result;
        }

        private static List<string> PickTopDisplayTags(
            Dictionary<string, double> tagWeights,
            Dictionary<string, int> tagHitCount,
            int maxCount)
        {
            List<KeyValuePair<string, double>> sorted = new List<KeyValuePair<string, double>>(tagWeights);
            sorted.Sort(delegate(KeyValuePair<string, double> a, KeyValuePair<string, double> b)
            {
                return b.Value.CompareTo(a.Value);
            });
            List<string> result = new List<string>();
            for (int i = 0; i < sorted.Count && result.Count < maxCount; i++)
            {
                result.Add(sorted[i].Key);
            }
            return result;
        }

        private static string BuildSteamHeaderUrl(string appId)
        {
            if (string.IsNullOrWhiteSpace(appId))
            {
                return string.Empty;
            }
            return "https://cdn.cloudflare.steamstatic.com/steam/apps/" + appId + "/header.jpg";
        }

        private static void AddWeight(Dictionary<string, double> dict, string key, double amount)
        {
            double cur;
            if (dict.TryGetValue(key, out cur))
            {
                dict[key] = cur + amount;
            }
            else
            {
                dict[key] = amount;
            }
        }

        private static void AddCount(Dictionary<string, int> dict, string key)
        {
            int cur;
            if (dict.TryGetValue(key, out cur))
            {
                dict[key] = cur + 1;
            }
            else
            {
                dict[key] = 1;
            }
        }

        private static void AddCommaSeparated(HashSet<string> set, string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return;
            }
            string[] parts = raw.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                string trimmed = parts[i].Trim();
                if (!string.IsNullOrEmpty(trimmed))
                {
                    set.Add(trimmed);
                }
            }
        }

        private static bool MatchesAnyToken(HashSet<string> set, string raw)
        {
            if (set == null || set.Count == 0 || string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }
            string[] parts = raw.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                if (set.Contains(parts[i].Trim()))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool ContainsIgnoreCase(List<string> list, string target)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i], target, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static List<GameProfile> FindFallbackMatches(List<FavoriteGame> favorites, List<GameProfile> catalog)
        {
            List<GameProfile> matches = new List<GameProfile>();
            foreach (FavoriteGame fav in favorites)
            {
                GameProfile found = FindFallbackByAppIdOrTitle(fav.SteamAppId, fav.Title, catalog);
                if (found != null)
                {
                    matches.Add(found);
                }
            }
            return matches;
        }

        private static GameProfile FindFallbackByTitle(string title)
        {
            return FindFallbackByAppIdOrTitle(null, title, BuildFallbackCatalog());
        }

        private static GameProfile FindFallbackByAppIdOrTitle(string appId, string title)
        {
            return FindFallbackByAppIdOrTitle(appId, title, BuildFallbackCatalog());
        }

        private static GameProfile FindFallbackByAppIdOrTitle(string appId, string title, List<GameProfile> catalog)
        {
            string norm = FavoritesStore.NormalizeTitle(title);
            for (int i = 0; i < catalog.Count; i++)
            {
                GameProfile g = catalog[i];
                if (!string.IsNullOrWhiteSpace(appId) && g.SteamAppId == appId)
                {
                    return g;
                }
                if (!string.IsNullOrEmpty(norm) && FavoritesStore.NormalizeTitle(g.Title) == norm)
                {
                    return g;
                }
            }
            return null;
        }

        private static GameProfile MakeFallback(
            string appId,
            string title,
            string dev,
            decimal priceUsd,
            int posPct,
            string[] tags)
        {
            GameProfile p = new GameProfile();
            p.SteamAppId = appId;
            p.Title = title;
            p.Developer = dev;
            p.Publisher = dev;
            p.PriceUsd = priceUsd;
            p.InitialPriceUsd = priceUsd;
            p.PositiveReviews = posPct * 100;
            p.NegativeReviews = (100 - posPct) * 100;
            p.ThumbUrl = BuildSteamHeaderUrl(appId);
            for (int i = 0; i < tags.Length; i++)
            {
                p.Tags[tags[i]] = 100 - (i * 10);
                if (i < 2)
                {
                    p.Genres.Add(tags[i]);
                }
            }
            return p;
        }

        public static List<GameProfile> BuildFallbackCatalog()
        {
            return new List<GameProfile>
            {
                MakeFallback("367520", "Hollow Knight", "Team Cherry", 14.99m, 97, new[] { "Metroidvania", "Souls-like", "Platformer", "Atmospheric", "Difficult", "Indie" }),
                MakeFallback("1057090", "Ori and the Will of the Wisps", "Moon Studios", 29.99m, 96, new[] { "Metroidvania", "Platformer", "Atmospheric", "Beautiful", "Story Rich" }),
                MakeFallback("774361", "Blasphemous", "The Game Kitchen", 24.99m, 90, new[] { "Metroidvania", "Souls-like", "Dark Fantasy", "Pixel Graphics", "Difficult" }),
                MakeFallback("1868140", "Nine Sols", "RedCandleGames", 29.99m, 95, new[] { "Metroidvania", "Souls-like", "Difficult", "Action", "Story Rich" }),
                MakeFallback("588650", "Dead Cells", "Motion Twin", 24.99m, 97, new[] { "Roguelike", "Metroidvania", "Action", "Pixel Graphics", "Difficult" }),
                MakeFallback("1145360", "Hades", "Supergiant Games", 24.99m, 98, new[] { "Roguelike", "Action RPG", "Hack and Slash", "Story Rich", "Mythology" }),
                MakeFallback("646570", "Slay the Spire", "Mega Crit", 24.99m, 97, new[] { "Roguelike", "Deckbuilder", "Card Game", "Turn-Based", "Strategy" }),
                MakeFallback("2379780", "Balatro", "LocalThunk", 14.99m, 97, new[] { "Roguelike", "Deckbuilder", "Card Game", "Strategy", "Indie" }),
                MakeFallback("1794680", "Vampire Survivors", "poncle", 4.99m, 98, new[] { "Roguelike", "Action", "Bullet Hell", "Pixel Graphics", "Casual" }),
                MakeFallback("1245620", "ELDEN RING", "FromSoftware", 59.99m, 92, new[] { "Souls-like", "Open World", "Dark Fantasy", "Action RPG", "Difficult" }),
                MakeFallback("814380", "Sekiro: Shadows Die Twice", "FromSoftware", 59.99m, 95, new[] { "Souls-like", "Action", "Difficult", "Stealth", "Dark Fantasy" }),
                MakeFallback("374320", "DARK SOULS III", "FromSoftware", 59.99m, 94, new[] { "Souls-like", "Dark Fantasy", "Action RPG", "Difficult", "Atmospheric" }),
                MakeFallback("1627720", "Lies of P", "NEOWIZ", 59.99m, 92, new[] { "Souls-like", "Dark Fantasy", "Action RPG", "Difficult", "Story Rich" }),
                MakeFallback("292030", "The Witcher 3: Wild Hunt", "CD PROJEKT RED", 39.99m, 96, new[] { "Open World", "RPG", "Story Rich", "Choices Matter", "Fantasy" }),
                MakeFallback("1091500", "Cyberpunk 2077", "CD PROJEKT RED", 59.99m, 84, new[] { "Cyberpunk", "Open World", "RPG", "Sci-fi", "Story Rich", "FPS" }),
                MakeFallback("1174180", "Red Dead Redemption 2", "Rockstar Games", 59.99m, 91, new[] { "Open World", "Story Rich", "Western", "Action", "Atmospheric" }),
                MakeFallback("1086940", "Baldur's Gate 3", "Larian Studios", 59.99m, 96, new[] { "RPG", "Turn-Based", "Choices Matter", "Fantasy", "Story Rich", "Co-op" }),
                MakeFallback("435150", "Divinity: Original Sin 2", "Larian Studios", 44.99m, 95, new[] { "RPG", "Turn-Based", "Choices Matter", "Fantasy", "Co-op", "Strategy" }),
                MakeFallback("632470", "Disco Elysium - The Final Cut", "ZA/UM", 39.99m, 93, new[] { "RPG", "Story Rich", "Choices Matter", "Detective", "Isometric" }),
                MakeFallback("489830", "The Elder Scrolls V: Skyrim", "Bethesda Game Studios", 39.99m, 94, new[] { "Open World", "RPG", "Fantasy", "Exploration", "Moddable" }),
                MakeFallback("377160", "Fallout 4", "Bethesda Game Studios", 19.99m, 83, new[] { "Open World", "RPG", "Post-apocalyptic", "Sci-fi", "FPS" }),
                MakeFallback("413150", "Stardew Valley", "ConcernedApe", 14.99m, 98, new[] { "Farming Sim", "Cozy", "Life Sim", "Pixel Graphics", "Co-op", "RPG" }),
                MakeFallback("105600", "Terraria", "Re-Logic", 9.99m, 97, new[] { "Sandbox", "Survival", "Open World", "Crafting", "Pixel Graphics", "Co-op" }),
                MakeFallback("427520", "Factorio", "Wube Software", 35.00m, 97, new[] { "Automation", "Base Building", "Strategy", "Sandbox", "Sci-fi", "Co-op" }),
                MakeFallback("294100", "RimWorld", "Ludeon Studios", 34.99m, 98, new[] { "Colony Sim", "Base Building", "Strategy", "Survival", "Sci-fi", "Sandbox" }),
                MakeFallback("255710", "Cities: Skylines", "Colossal Order", 29.99m, 93, new[] { "City Builder", "Simulation", "Strategy", "Sandbox", "Management" }),
                MakeFallback("289070", "Sid Meier's Civilization VI", "Firaxis Games", 59.99m, 85, new[] { "Turn-Based", "Strategy", "4X", "Historical", "Multiplayer" }),
                MakeFallback("264710", "Subnautica", "Unknown Worlds", 29.99m, 96, new[] { "Survival", "Open World", "Exploration", "Sci-fi", "Crafting", "Atmospheric" }),
                MakeFallback("753640", "Outer Wilds", "Mobius Digital", 24.99m, 95, new[] { "Exploration", "Puzzle", "Mystery", "Sci-fi", "Space", "Atmospheric" }),
                MakeFallback("620", "Portal 2", "Valve", 9.99m, 99, new[] { "Puzzle", "Sci-fi", "Co-op", "Comedy", "Story Rich", "First-Person" }),
                MakeFallback("504230", "Celeste", "Maddy Makes Games", 19.99m, 97, new[] { "Platformer", "Difficult", "Pixel Graphics", "Story Rich", "Indie" }),
                MakeFallback("1332010", "Stray", "BlueTwelve Studio", 29.99m, 97, new[] { "Cyberpunk", "Atmospheric", "Exploration", "Cats", "Puzzle", "Adventure" }),
                MakeFallback("1426210", "It Takes Two", "Hazelight", 39.99m, 95, new[] { "Co-op", "Adventure", "Puzzle", "Platformer", "Story Rich" }),
                MakeFallback("2050650", "Resident Evil 4", "CAPCOM", 39.99m, 97, new[] { "Horror", "Survival Horror", "Action", "Third Person", "Zombies" }),
                MakeFallback("1196590", "Resident Evil Village", "CAPCOM", 39.99m, 95, new[] { "Horror", "Survival Horror", "First-Person", "Action", "Atmospheric" }),
                MakeFallback("1966720", "Lethal Company", "Zeekerss", 9.99m, 97, new[] { "Horror", "Co-op", "Multiplayer", "Comedy", "Sci-fi" }),
                MakeFallback("782330", "DOOM Eternal", "id Software", 39.99m, 91, new[] { "FPS", "Action", "Shooter", "Fast-Paced", "Difficult" }),
                MakeFallback("1222140", "Detroit: Become Human", "Quantic Dream", 39.99m, 94, new[] { "Choices Matter", "Story Rich", "Sci-fi", "Detective", "Cyberpunk" }),
                MakeFallback("1151640", "Horizon Zero Dawn", "Guerrilla", 49.99m, 87, new[] { "Open World", "Action RPG", "Sci-fi", "Story Rich", "Exploration" }),
                MakeFallback("1593500", "God of War", "Santa Monica Studio", 49.99m, 96, new[] { "Action", "Story Rich", "Mythology", "Action RPG", "Third Person" }),
                MakeFallback("548430", "Deep Rock Galactic", "Ghost Ship Games", 29.99m, 97, new[] { "Co-op", "FPS", "Shooter", "Sci-fi", "Multiplayer" }),
                MakeFallback("221100", "DayZ", "Bohemia Interactive", 44.99m, 74, new[] { "Survival", "Open World", "Zombies", "Multiplayer", "Shooter" })
            };
        }
    }
}
