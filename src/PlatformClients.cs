using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace GamePriceCompare
{
    public class iOSAppStoreClient
    {
        public async Task<List<PlatformOffer>> SearchAsync(string query, string countryCode, int limit)
        {
            string country = string.IsNullOrWhiteSpace(countryCode) ? "US" : countryCode.Trim().ToUpperInvariant();
            string url = string.Format(
                CultureInfo.InvariantCulture,
                "https://itunes.apple.com/search?term={0}&entity=software&genreId=6014&country={1}&limit={2}",
                Uri.EscapeDataString(query ?? string.Empty),
                Uri.EscapeDataString(country),
                limit);
            string json = await HttpHelper.GetStringAsync(url).ConfigureAwait(false);
            return ParseItunesSearchJson(json);
        }

        public static List<PlatformOffer> ParseItunesSearchJson(string json)
        {
            List<PlatformOffer> offers = new List<PlatformOffer>();
            Dictionary<string, object> root = JsonHelper.AsDict(JsonHelper.Deserialize(json));
            if (root == null || !root.ContainsKey("results"))
            {
                return offers;
            }
            IList results = JsonHelper.AsList(root["results"]);
            if (results == null)
            {
                return offers;
            }

            foreach (object obj in results)
            {
                Dictionary<string, object> d = JsonHelper.AsDict(obj);
                if (d == null)
                {
                    continue;
                }
                string title = JsonHelper.GetString(d, "trackName");
                if (string.IsNullOrWhiteSpace(title))
                {
                    continue;
                }
                decimal price = JsonHelper.GetDecimal(d, "price");
                string currency = JsonHelper.GetString(d, "currency");
                if (string.IsNullOrWhiteSpace(currency))
                {
                    currency = "USD";
                }
                string formattedPrice = JsonHelper.GetString(d, "formattedPrice");
                string seller = JsonHelper.GetString(d, "sellerName");
                decimal rating = JsonHelper.GetDecimal(d, "averageUserRating");
                int ratingCount = JsonHelper.GetInt(d, "userRatingCount");
                string url = JsonHelper.GetString(d, "trackViewUrl");
                string thumb = JsonHelper.GetString(d, "artworkUrl100");
                if (string.IsNullOrWhiteSpace(thumb))
                {
                    thumb = JsonHelper.GetString(d, "artworkUrl60");
                }

                // Skip non-game apps if genres array is present and does not contain "Games".
                if (d.ContainsKey("genres"))
                {
                    IList genres = JsonHelper.AsList(d["genres"]);
                    if (genres != null && genres.Count > 0)
                    {
                        bool isGame = false;
                        foreach (object g in genres)
                        {
                            if (string.Equals(Convert.ToString(g, CultureInfo.InvariantCulture), "Games", StringComparison.OrdinalIgnoreCase))
                            {
                                isGame = true;
                                break;
                            }
                        }
                        if (!isGame)
                        {
                            continue;
                        }
                    }
                }

                List<string> subtitleParts = new List<string>();
                if (!string.IsNullOrWhiteSpace(seller))
                {
                    subtitleParts.Add(seller);
                }
                if (rating > 0m)
                {
                    string ratingStr = ratingCount > 0
                        ? string.Format(CultureInfo.CurrentCulture, "★ {0:0.0} ({1:#,##0})", rating, ratingCount)
                        : string.Format(CultureInfo.InvariantCulture, "★ {0:0.0}", rating);
                    subtitleParts.Add(ratingStr);
                }

                PlatformOffer offer = new PlatformOffer();
                offer.Platform = GamePlatform.iOS;
                offer.StoreName = "Apple App Store";
                offer.Title = title;
                offer.Price = price;
                offer.RetailPrice = price;
                offer.CurrencyCode = currency;
                offer.FormattedNativePrice = formattedPrice;
                offer.StoreUrl = url;
                offer.ThumbUrl = thumb;
                offer.Rating = rating;
                offer.RatingCount = ratingCount;
                offer.Subtitle = string.Join("  •  ", subtitleParts.ToArray());
                offer.IsLinkOnly = false;
                offers.Add(offer);
            }
            return offers;
        }

        public static PlatformOffer BuildSearchLinkFallback(string query, string countryCode)
        {
            string country = string.IsNullOrWhiteSpace(countryCode) ? "us" : countryCode.Trim().ToLowerInvariant();
            PlatformOffer offer = new PlatformOffer();
            offer.Platform = GamePlatform.iOS;
            offer.StoreName = "Apple App Store";
            offer.Title = "Search \"" + query + "\" on App Store";
            offer.Subtitle = "Open official iOS App Store search in your browser";
            offer.StoreUrl = "https://apps.apple.com/" + country + "/search?term=" + Uri.EscapeDataString(query ?? string.Empty);
            offer.IsLinkOnly = true;
            return offer;
        }
    }

    public class NintendoSwitchClient
    {
        public async Task<List<PlatformOffer>> SearchAsync(string query, int limit)
        {
            string url = string.Format(
                CultureInfo.InvariantCulture,
                "https://searching.nintendo-europe.com/en/select?q={0}&fq=type:GAME%20AND%20system_type:nintendoswitch*game&rows={1}&wt=json",
                Uri.EscapeDataString(query ?? string.Empty),
                limit);
            string json = await HttpHelper.GetStringAsync(url).ConfigureAwait(false);
            return ParseNintendoSearchJson(json);
        }

        public static List<PlatformOffer> ParseNintendoSearchJson(string json)
        {
            List<PlatformOffer> offers = new List<PlatformOffer>();
            Dictionary<string, object> root = JsonHelper.AsDict(JsonHelper.Deserialize(json));
            if (root == null || !root.ContainsKey("response"))
            {
                return offers;
            }
            Dictionary<string, object> response = JsonHelper.AsDict(root["response"]);
            if (response == null || !response.ContainsKey("docs"))
            {
                return offers;
            }
            IList docs = JsonHelper.AsList(response["docs"]);
            if (docs == null)
            {
                return offers;
            }

            foreach (object obj in docs)
            {
                Dictionary<string, object> d = JsonHelper.AsDict(obj);
                if (d == null)
                {
                    continue;
                }
                string title = JsonHelper.GetString(d, "title");
                if (string.IsNullOrWhiteSpace(title))
                {
                    continue;
                }
                decimal regular = JsonHelper.GetDecimal(d, "price_regular_f");
                decimal lowest = JsonHelper.GetDecimal(d, "price_lowest_f");
                decimal discountPct = JsonHelper.GetDecimal(d, "price_discount_percentage_f");
                bool hasDiscountPrice = d.ContainsKey("price_discounted_f") && d["price_discounted_f"] != null;
                decimal discounted = hasDiscountPrice ? JsonHelper.GetDecimal(d, "price_discounted_f") : 0m;

                decimal activePrice = regular;
                if (hasDiscountPrice && discounted >= 0m && discounted < regular)
                {
                    activePrice = discounted;
                }
                else if (lowest > 0m && (regular <= 0m || lowest < regular))
                {
                    activePrice = lowest;
                }

                if (discountPct <= 0m && regular > 0m && activePrice < regular)
                {
                    discountPct = Math.Round(((regular - activePrice) / regular) * 100m, 0);
                }

                bool hasLivePrice = regular > 0m || activePrice > 0m;
                string relUrl = JsonHelper.GetString(d, "url");
                string storeUrl = string.Empty;
                if (!string.IsNullOrWhiteSpace(relUrl))
                {
                    if (relUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                        relUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    {
                        storeUrl = relUrl;
                    }
                    else
                    {
                        storeUrl = "https://www.nintendo.co.uk" + (relUrl.StartsWith("/", StringComparison.Ordinal) ? relUrl : ("/" + relUrl));
                    }
                }
                else
                {
                    storeUrl = "https://www.nintendo.com/us/search/#q=" + Uri.EscapeDataString(title);
                }

                string thumb = JsonHelper.GetString(d, "image_url_sq_s");
                if (string.IsNullOrWhiteSpace(thumb))
                {
                    thumb = JsonHelper.GetString(d, "image_url");
                }
                if (thumb.StartsWith("//", StringComparison.Ordinal))
                {
                    thumb = "https:" + thumb;
                }

                string publisher = JsonHelper.GetString(d, "publisher");
                PlatformOffer offer = new PlatformOffer();
                offer.Platform = GamePlatform.Switch;
                offer.StoreName = "Nintendo eShop (EU)";
                offer.Title = title;
                offer.Price = activePrice;
                offer.RetailPrice = regular > 0m ? regular : activePrice;
                offer.CurrencyCode = "EUR";
                offer.DiscountPercent = Math.Round(discountPct, 0);
                offer.StoreUrl = storeUrl;
                offer.ThumbUrl = thumb;
                offer.Subtitle = !string.IsNullOrWhiteSpace(publisher) ? publisher : "Nintendo Switch digital";
                offer.IsLinkOnly = !hasLivePrice;
                offers.Add(offer);
            }
            return offers;
        }

        public static PlatformOffer BuildSearchLinkFallback(string query)
        {
            PlatformOffer offer = new PlatformOffer();
            offer.Platform = GamePlatform.Switch;
            offer.StoreName = "Nintendo eShop";
            offer.Title = "Search \"" + query + "\" on Nintendo eShop";
            offer.Subtitle = "Open official Nintendo Switch eShop search in your browser";
            offer.StoreUrl = "https://www.nintendo.com/us/search/#q=" + Uri.EscapeDataString(query ?? string.Empty);
            offer.IsLinkOnly = true;
            return offer;
        }
    }

    public class XboxStoreClient
    {
        public async Task<List<PlatformOffer>> SearchAsync(string query, string marketCode, int limit)
        {
            string market = string.IsNullOrWhiteSpace(marketCode) ? "US" : marketCode.Trim().ToUpperInvariant();
            string autoUrl = string.Format(
                CultureInfo.InvariantCulture,
                "https://displaycatalog.mp.microsoft.com/v7.0/productFamilies/autosuggest?market={0}&languages=en-US&query={1}&productFamilyNames=Games",
                Uri.EscapeDataString(market),
                Uri.EscapeDataString(query ?? string.Empty));
            string autoJson = await HttpHelper.GetStringAsync(autoUrl).ConfigureAwait(false);
            List<string> productIds = ParseXboxAutosuggestIds(autoJson, limit);
            if (productIds.Count == 0)
            {
                return new List<PlatformOffer>();
            }

            string idsParam = string.Join(",", productIds.ToArray());
            string prodUrl = string.Format(
                CultureInfo.InvariantCulture,
                "https://displaycatalog.mp.microsoft.com/v7.0/products?bigIds={0}&market={1}&languages=en-US",
                Uri.EscapeDataString(idsParam),
                Uri.EscapeDataString(market));
            string prodJson = await HttpHelper.GetStringAsync(prodUrl).ConfigureAwait(false);
            return ParseXboxProductsJson(prodJson, market);
        }

        public static List<string> ParseXboxAutosuggestIds(string json, int limit)
        {
            List<string> ids = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, object> root = JsonHelper.AsDict(JsonHelper.Deserialize(json));
            if (root == null || !root.ContainsKey("Results"))
            {
                return ids;
            }
            IList results = JsonHelper.AsList(root["Results"]);
            if (results == null)
            {
                return ids;
            }
            foreach (object groupObj in results)
            {
                Dictionary<string, object> group = JsonHelper.AsDict(groupObj);
                if (group == null || !group.ContainsKey("Products"))
                {
                    continue;
                }
                IList products = JsonHelper.AsList(group["Products"]);
                if (products == null)
                {
                    continue;
                }
                foreach (object pObj in products)
                {
                    Dictionary<string, object> prod = JsonHelper.AsDict(pObj);
                    string id = JsonHelper.GetString(prod, "ProductId");
                    if (!string.IsNullOrWhiteSpace(id) && seen.Add(id))
                    {
                        ids.Add(id);
                        if (ids.Count >= limit)
                        {
                            return ids;
                        }
                    }
                }
            }
            return ids;
        }

        public static List<PlatformOffer> ParseXboxProductsJson(string json, string marketCode)
        {
            List<PlatformOffer> offers = new List<PlatformOffer>();
            string market = string.IsNullOrWhiteSpace(marketCode) ? "en-us" : ("en-" + marketCode.Trim().ToLowerInvariant());
            Dictionary<string, object> root = JsonHelper.AsDict(JsonHelper.Deserialize(json));
            if (root == null || !root.ContainsKey("Products"))
            {
                return offers;
            }
            IList products = JsonHelper.AsList(root["Products"]);
            if (products == null)
            {
                return offers;
            }

            foreach (object pObj in products)
            {
                Dictionary<string, object> prod = JsonHelper.AsDict(pObj);
                if (prod == null)
                {
                    continue;
                }
                string productId = JsonHelper.GetString(prod, "ProductId");
                if (string.IsNullOrWhiteSpace(productId))
                {
                    continue;
                }

                string title = string.Empty;
                string developer = string.Empty;
                string thumb = string.Empty;

                IList locProps = prod.ContainsKey("LocalizedProperties") ? JsonHelper.AsList(prod["LocalizedProperties"]) : null;
                if (locProps != null && locProps.Count > 0)
                {
                    Dictionary<string, object> lp = JsonHelper.AsDict(locProps[0]);
                    title = JsonHelper.GetString(lp, "ProductTitle");
                    developer = JsonHelper.GetString(lp, "DeveloperName");
                    if (string.IsNullOrWhiteSpace(developer))
                    {
                        developer = JsonHelper.GetString(lp, "PublisherName");
                    }
                    IList images = lp != null && lp.ContainsKey("Images") ? JsonHelper.AsList(lp["Images"]) : null;
                    thumb = PickXboxImage(images);
                }

                if (string.IsNullOrWhiteSpace(title))
                {
                    continue;
                }

                decimal listPrice = 0m;
                decimal msrp = 0m;
                string currency = "USD";
                bool foundPrice = false;
                bool foundPurchaseAction = false;

                IList skuAvails = prod.ContainsKey("DisplaySkuAvailabilities") ? JsonHelper.AsList(prod["DisplaySkuAvailabilities"]) : null;
                if (skuAvails != null)
                {
                    foreach (object saObj in skuAvails)
                    {
                        Dictionary<string, object> sa = JsonHelper.AsDict(saObj);
                        IList avails = sa != null && sa.ContainsKey("Availabilities") ? JsonHelper.AsList(sa["Availabilities"]) : null;
                        if (avails == null)
                        {
                            continue;
                        }
                        foreach (object avObj in avails)
                        {
                            Dictionary<string, object> av = JsonHelper.AsDict(avObj);
                            if (av == null || !av.ContainsKey("OrderManagementData"))
                            {
                                continue;
                            }
                            bool isPurchase = false;
                            IList actions = av.ContainsKey("Actions") ? JsonHelper.AsList(av["Actions"]) : null;
                            if (actions != null)
                            {
                                foreach (object act in actions)
                                {
                                    if (string.Equals(Convert.ToString(act, CultureInfo.InvariantCulture), "Purchase", StringComparison.OrdinalIgnoreCase))
                                    {
                                        isPurchase = true;
                                        break;
                                    }
                                }
                            }
                            Dictionary<string, object> omd = JsonHelper.AsDict(av["OrderManagementData"]);
                            Dictionary<string, object> priceObj = omd != null && omd.ContainsKey("Price") ? JsonHelper.AsDict(omd["Price"]) : null;
                            if (priceObj == null)
                            {
                                continue;
                            }
                            decimal candidateList = JsonHelper.GetDecimal(priceObj, "ListPrice");
                            decimal candidateMsrp = JsonHelper.GetDecimal(priceObj, "MSRP");
                            string candidateCurr = JsonHelper.GetString(priceObj, "CurrencyCode");
                            if (isPurchase && (!foundPurchaseAction || (candidateList > 0m && listPrice <= 0m)))
                            {
                                listPrice = candidateList;
                                msrp = candidateMsrp > 0m ? candidateMsrp : candidateList;
                                if (!string.IsNullOrWhiteSpace(candidateCurr))
                                {
                                    currency = candidateCurr;
                                }
                                foundPrice = true;
                                foundPurchaseAction = true;
                            }
                            else if (!foundPrice && (candidateList > 0m || candidateMsrp > 0m))
                            {
                                listPrice = candidateList;
                                msrp = candidateMsrp > 0m ? candidateMsrp : candidateList;
                                if (!string.IsNullOrWhiteSpace(candidateCurr))
                                {
                                    currency = candidateCurr;
                                }
                                foundPrice = true;
                            }
                        }
                    }
                }

                decimal discount = 0m;
                if (msrp > 0m && listPrice < msrp)
                {
                    discount = Math.Round(((msrp - listPrice) / msrp) * 100m, 0);
                }

                PlatformOffer offer = new PlatformOffer();
                offer.Platform = GamePlatform.Xbox;
                offer.StoreName = "Xbox / Microsoft Store";
                offer.Title = title;
                offer.Price = listPrice;
                offer.RetailPrice = msrp;
                offer.CurrencyCode = currency;
                offer.DiscountPercent = discount;
                offer.ThumbUrl = thumb;
                offer.Subtitle = !string.IsNullOrWhiteSpace(developer) ? developer : "Xbox Store listing";
                offer.StoreUrl = string.Format(
                    CultureInfo.InvariantCulture,
                    "https://www.xbox.com/{0}/games/store/_/{1}",
                    market,
                    Uri.EscapeDataString(productId));
                offer.IsLinkOnly = !foundPrice;
                offers.Add(offer);
            }
            return offers;
        }

        private static string PickXboxImage(IList images)
        {
            if (images == null)
            {
                return string.Empty;
            }
            string fallback = string.Empty;
            foreach (object imgObj in images)
            {
                Dictionary<string, object> img = JsonHelper.AsDict(imgObj);
                string uri = JsonHelper.GetString(img, "Uri");
                if (string.IsNullOrWhiteSpace(uri))
                {
                    continue;
                }
                if (uri.StartsWith("//", StringComparison.Ordinal))
                {
                    uri = "https:" + uri;
                }
                string purpose = JsonHelper.GetString(img, "ImagePurpose");
                if (string.Equals(purpose, "BoxArt", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(purpose, "BrandedKeyArt", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(purpose, "Poster", StringComparison.OrdinalIgnoreCase))
                {
                    return uri;
                }
                if (string.IsNullOrEmpty(fallback))
                {
                    fallback = uri;
                }
            }
            return fallback;
        }

        public static PlatformOffer BuildSearchLinkFallback(string query, string marketCode)
        {
            string locale = string.IsNullOrWhiteSpace(marketCode) ? "en-us" : ("en-" + marketCode.Trim().ToLowerInvariant());
            PlatformOffer offer = new PlatformOffer();
            offer.Platform = GamePlatform.Xbox;
            offer.StoreName = "Xbox Store";
            offer.Title = "Search \"" + query + "\" on Xbox Store";
            offer.Subtitle = "Open official Xbox Store search in your browser";
            offer.StoreUrl = "https://www.xbox.com/" + locale + "/search?q=" + Uri.EscapeDataString(query ?? string.Empty);
            offer.IsLinkOnly = true;
            return offer;
        }
    }

    public class PlayStationStoreClient
    {
        public async Task<List<PlatformOffer>> SearchAsync(string query, string countryCode, int limit)
        {
            string country = string.IsNullOrWhiteSpace(countryCode) ? "US" : countryCode.Trim().ToUpperInvariant();
            string url = string.Format(
                CultureInfo.InvariantCulture,
                "https://store.playstation.com/store/api/chihiro/00_09_000/tumbler/{0}/en/999/{1}?suggested_size={2}&mode=game",
                Uri.EscapeDataString(country),
                Uri.EscapeDataString(query ?? string.Empty),
                limit);
            string json = await HttpHelper.GetStringAsync(url).ConfigureAwait(false);
            return ParsePsnTumblerJson(json, country);
        }

        public static List<PlatformOffer> ParsePsnTumblerJson(string json, string countryCode)
        {
            List<PlatformOffer> offers = new List<PlatformOffer>();
            string country = string.IsNullOrWhiteSpace(countryCode) ? "us" : countryCode.Trim().ToLowerInvariant();
            Dictionary<string, object> root = JsonHelper.AsDict(JsonHelper.Deserialize(json));
            if (root == null || !root.ContainsKey("links"))
            {
                return offers;
            }
            IList links = JsonHelper.AsList(root["links"]);
            if (links == null)
            {
                return offers;
            }

            foreach (object obj in links)
            {
                Dictionary<string, object> item = JsonHelper.AsDict(obj);
                if (item == null)
                {
                    continue;
                }
                string name = JsonHelper.GetString(item, "name");
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }
                string id = JsonHelper.GetString(item, "id");
                decimal price = 0m;
                string currency = "USD";
                string displayPrice = string.Empty;
                bool hasPrice = false;

                Dictionary<string, object> defaultSku = item.ContainsKey("default_sku") ? JsonHelper.AsDict(item["default_sku"]) : null;
                if (defaultSku != null)
                {
                    displayPrice = JsonHelper.GetString(defaultSku, "display_price");
                    if (defaultSku.ContainsKey("price"))
                    {
                        decimal cents = JsonHelper.GetDecimal(defaultSku, "price");
                        price = Math.Round(cents / 100m, 2);
                        hasPrice = true;
                    }
                }
                string thumb = string.Empty;
                IList images = item.ContainsKey("images") ? JsonHelper.AsList(item["images"]) : null;
                if (images != null && images.Count > 0)
                {
                    Dictionary<string, object> img0 = JsonHelper.AsDict(images[0]);
                    thumb = JsonHelper.GetString(img0, "url");
                }

                string provider = JsonHelper.GetString(item, "provider_name");
                PlatformOffer offer = new PlatformOffer();
                offer.Platform = GamePlatform.PlayStation;
                offer.StoreName = "PlayStation Store";
                offer.Title = name;
                offer.Price = price;
                offer.RetailPrice = price;
                offer.CurrencyCode = currency;
                offer.FormattedNativePrice = displayPrice;
                offer.ThumbUrl = thumb;
                offer.Subtitle = !string.IsNullOrWhiteSpace(provider) ? provider : "PlayStation Store";
                offer.StoreUrl = !string.IsNullOrWhiteSpace(id)
                    ? ("https://store.playstation.com/en-" + country + "/product/" + Uri.EscapeDataString(id))
                    : ("https://store.playstation.com/en-" + country + "/search/" + Uri.EscapeDataString(name));
                offer.IsLinkOnly = !hasPrice;
                offers.Add(offer);
            }
            return offers;
        }

        public static PlatformOffer BuildSearchLinkFallback(string query, string countryCode)
        {
            string country = string.IsNullOrWhiteSpace(countryCode) ? "us" : countryCode.Trim().ToLowerInvariant();
            PlatformOffer offer = new PlatformOffer();
            offer.Platform = GamePlatform.PlayStation;
            offer.StoreName = "PlayStation Store";
            offer.Title = "Search \"" + query + "\" on PlayStation Store";
            offer.Subtitle = "Direct PSN link (Sony does not expose a keyless live-price search API)";
            offer.StoreUrl = "https://store.playstation.com/en-" + country + "/search/" + Uri.EscapeDataString(query ?? string.Empty);
            offer.IsLinkOnly = true;
            return offer;
        }
    }

    public class AndroidPlayStoreClient
    {
        public async Task<List<PlatformOffer>> SearchAsync(string query, int limit)
        {
            string url = "https://play.google.com/store/search?q=" + Uri.EscapeDataString(query ?? string.Empty) + "&c=apps&hl=en&gl=US";
            string html = await HttpHelper.GetStringAsync(url).ConfigureAwait(false);
            return ParsePlayStoreSearchHtml(html, query, limit);
        }

        public static List<PlatformOffer> ParsePlayStoreSearchHtml(string html, string query, int limit)
        {
            List<PlatformOffer> offers = new List<PlatformOffer>();
            if (string.IsNullOrWhiteSpace(html))
            {
                return offers;
            }

            // Best-effort extraction of Play Store app links (/store/apps/details?id=...)
            Regex rx = new Regex("href=\"(/store/apps/details\\?id=[A-Za-z0-9_\\.]+)\"[^>]*>([\\s\\S]{0,600}?)</a>", RegexOptions.IgnoreCase);
            HashSet<string> seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            MatchCollection matches = rx.Matches(html);
            foreach (Match m in matches)
            {
                string path = m.Groups[1].Value;
                int eq = path.IndexOf("id=", StringComparison.OrdinalIgnoreCase);
                if (eq < 0)
                {
                    continue;
                }
                string packageId = path.Substring(eq + 3);
                if (!seenIds.Add(packageId))
                {
                    continue;
                }

                string inner = m.Groups[2].Value;
                string title = ExtractTitleFromSnippet(inner, packageId);
                if (string.IsNullOrWhiteSpace(title))
                {
                    continue;
                }
                string priceMatch = Regex.Match(inner, "\\$\\s*[0-9]+\\.[0-9]{2}").Value;
                decimal price = 0m;
                bool hasPrice = false;
                if (!string.IsNullOrWhiteSpace(priceMatch))
                {
                    string digits = priceMatch.Replace("$", "").Trim();
                    decimal parsed;
                    if (decimal.TryParse(digits, NumberStyles.Any, CultureInfo.InvariantCulture, out parsed))
                    {
                        price = parsed;
                        hasPrice = true;
                    }
                }

                PlatformOffer offer = new PlatformOffer();
                offer.Platform = GamePlatform.Android;
                offer.StoreName = "Google Play Store";
                offer.Title = WebUtility.HtmlDecode(title).Trim();
                offer.Price = price;
                offer.RetailPrice = price;
                offer.CurrencyCode = "USD";
                offer.FormattedNativePrice = hasPrice ? priceMatch : string.Empty;
                offer.StoreUrl = "https://play.google.com" + path;
                offer.Subtitle = hasPrice ? packageId : "Android app listing — open Google Play for regional price";
                offer.IsLinkOnly = !hasPrice;
                offers.Add(offer);

                if (offers.Count >= limit)
                {
                    break;
                }
            }
            return offers;
        }

        private static string ExtractTitleFromSnippet(string htmlSnippet, string packageId)
        {
            Match imgAlt = Regex.Match(htmlSnippet, "alt=\"([^\"]{2,120})\"", RegexOptions.IgnoreCase);
            if (imgAlt.Success && !imgAlt.Groups[1].Value.Equals("Cover art", StringComparison.OrdinalIgnoreCase))
            {
                return imgAlt.Groups[1].Value;
            }
            string stripped = Regex.Replace(htmlSnippet, "<[^>]+>", " ").Trim();
            stripped = Regex.Replace(stripped, "\\s+", " ");
            if (stripped.Length >= 2 && stripped.Length <= 80)
            {
                return stripped;
            }
            return string.Empty;
        }

        public static PlatformOffer BuildSearchLinkFallback(string query)
        {
            PlatformOffer offer = new PlatformOffer();
            offer.Platform = GamePlatform.Android;
            offer.StoreName = "Google Play Store";
            offer.Title = "Search \"" + query + "\" on Google Play";
            offer.Subtitle = "Direct Play Store link (Google Play has no official keyless price API)";
            offer.StoreUrl = "https://play.google.com/store/search?q=" + Uri.EscapeDataString(query ?? string.Empty) + "&c=apps";
            offer.IsLinkOnly = true;
            return offer;
        }
    }

    public class MultiPlatformAggregator
    {
        private readonly CheapSharkApiClient _pcClient;
        private readonly iOSAppStoreClient _iosClient;
        private readonly NintendoSwitchClient _switchClient;
        private readonly XboxStoreClient _xboxClient;
        private readonly PlayStationStoreClient _psnClient;
        private readonly AndroidPlayStoreClient _androidClient;

        public MultiPlatformAggregator(CheapSharkApiClient pcClient)
        {
            _pcClient = pcClient;
            _iosClient = new iOSAppStoreClient();
            _switchClient = new NintendoSwitchClient();
            _xboxClient = new XboxStoreClient();
            _psnClient = new PlayStationStoreClient();
            _androidClient = new AndroidPlayStoreClient();
        }

        public async Task<PlatformSearchResult> SearchAsync(
            string query,
            GamePlatform platform,
            string selectedCurrencyCode,
            Dictionary<string, StoreInfo> pcStores,
            ExchangeRatesSnapshot rates)
        {
            PlatformSearchResult result = new PlatformSearchResult();
            result.Query = query;
            result.RequestedPlatform = platform;

            string country = PlatformHelper.GetCountryForCurrency(selectedCurrencyCode);
            List<Task> tasks = new List<Task>();
            object gate = new object();

            bool wantPc = platform == GamePlatform.All || platform == GamePlatform.PC;
            bool wantSwitch = platform == GamePlatform.All || platform == GamePlatform.Switch;
            bool wantXbox = platform == GamePlatform.All || platform == GamePlatform.Xbox;
            bool wantPsn = platform == GamePlatform.All || platform == GamePlatform.PlayStation;
            bool wantIos = platform == GamePlatform.All || platform == GamePlatform.iOS;
            bool wantAndroid = platform == GamePlatform.All || platform == GamePlatform.Android;

            int perPlatformLimit = platform == GamePlatform.All ? 15 : 25;

            if (wantPc)
            {
                tasks.Add(Task.Run(async delegate
                {
                    try
                    {
                        List<GameSearchItem> games = await _pcClient.SearchGamesAsync(query, platform == GamePlatform.All ? 15 : 25).ConfigureAwait(false);
                        games = SearchRanking.RankPcGamesByRelevance(games, query);
                        List<PlatformOffer> pcOffers = new List<PlatformOffer>();
                        if (games != null && games.Count > 0)
                        {
                            if (platform == GamePlatform.All)
                            {
                                // Load full store offers for the best-matching PC game (up to top 2 distinct base matches).
                                int detailFetchCount = Math.Min(games.Count, 1);
                                for (int gIdx = 0; gIdx < detailFetchCount; gIdx++)
                                {
                                    GameDetailResult detail = await _pcClient.GetGameDetailsAsync(games[gIdx].GameId, pcStores).ConfigureAwait(false);
                                    int maxStores = Math.Min(detail.Offers.Count, 10);
                                    for (int i = 0; i < maxStores; i++)
                                    {
                                        PriceOffer po = detail.Offers[i];
                                        PlatformOffer offer = new PlatformOffer();
                                        offer.Platform = GamePlatform.PC;
                                        offer.StoreName = po.StoreName;
                                        offer.Title = detail.Title;
                                        offer.Price = po.PriceUsd;
                                        offer.RetailPrice = po.RetailPriceUsd;
                                        offer.CurrencyCode = "USD";
                                        offer.DiscountPercent = po.SavingsPercent;
                                        offer.StoreUrl = po.RedirectUrl;
                                        offer.ThumbUrl = detail.ThumbUrl;
                                        offer.Subtitle = "PC digital key / storefront";
                                        offer.IsLinkOnly = false;
                                        pcOffers.Add(offer);
                                    }
                                }
                            }
                        }
                        lock (gate)
                        {
                            if (games != null)
                            {
                                result.PcGames.AddRange(games);
                            }
                            result.Offers.AddRange(pcOffers);
                            result.Statuses.Add(new PlatformSearchStatus
                            {
                                Platform = GamePlatform.PC,
                                OfferCount = games != null ? games.Count : 0,
                                IsDirectLinkFallback = false,
                                Message = games != null && games.Count > 0
                                    ? (games.Count.ToString(CultureInfo.CurrentCulture) + " game(s)")
                                    : "0 found"
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        lock (gate)
                        {
                            result.Statuses.Add(new PlatformSearchStatus
                            {
                                Platform = GamePlatform.PC,
                                OfferCount = 0,
                                IsDirectLinkFallback = true,
                                Message = "Unavailable (" + ex.Message + ")"
                            });
                        }
                    }
                }));
            }

            if (wantSwitch)
            {
                tasks.Add(Task.Run(async delegate
                {
                    try
                    {
                        List<PlatformOffer> offers = await _switchClient.SearchAsync(query, perPlatformLimit).ConfigureAwait(false);
                        bool fallback = false;
                        if (offers == null || offers.Count == 0)
                        {
                            offers = new List<PlatformOffer> { NintendoSwitchClient.BuildSearchLinkFallback(query) };
                            fallback = true;
                        }
                        lock (gate)
                        {
                            result.Offers.AddRange(offers);
                            result.Statuses.Add(new PlatformSearchStatus
                            {
                                Platform = GamePlatform.Switch,
                                OfferCount = fallback ? 0 : offers.Count,
                                IsDirectLinkFallback = fallback,
                                Message = fallback ? "direct link" : (offers.Count.ToString(CultureInfo.CurrentCulture) + " offer(s)")
                            });
                        }
                    }
                    catch
                    {
                        lock (gate)
                        {
                            result.Offers.Add(NintendoSwitchClient.BuildSearchLinkFallback(query));
                            result.Statuses.Add(new PlatformSearchStatus
                            {
                                Platform = GamePlatform.Switch,
                                OfferCount = 0,
                                IsDirectLinkFallback = true,
                                Message = "direct link"
                            });
                        }
                    }
                }));
            }

            if (wantXbox)
            {
                tasks.Add(Task.Run(async delegate
                {
                    try
                    {
                        List<PlatformOffer> offers = await _xboxClient.SearchAsync(query, country, perPlatformLimit).ConfigureAwait(false);
                        bool fallback = false;
                        if (offers == null || offers.Count == 0)
                        {
                            offers = new List<PlatformOffer> { XboxStoreClient.BuildSearchLinkFallback(query, country) };
                            fallback = true;
                        }
                        lock (gate)
                        {
                            result.Offers.AddRange(offers);
                            result.Statuses.Add(new PlatformSearchStatus
                            {
                                Platform = GamePlatform.Xbox,
                                OfferCount = fallback ? 0 : offers.Count,
                                IsDirectLinkFallback = fallback,
                                Message = fallback ? "direct link" : (offers.Count.ToString(CultureInfo.CurrentCulture) + " offer(s)")
                            });
                        }
                    }
                    catch
                    {
                        lock (gate)
                        {
                            result.Offers.Add(XboxStoreClient.BuildSearchLinkFallback(query, country));
                            result.Statuses.Add(new PlatformSearchStatus
                            {
                                Platform = GamePlatform.Xbox,
                                OfferCount = 0,
                                IsDirectLinkFallback = true,
                                Message = "direct link"
                            });
                        }
                    }
                }));
            }

            if (wantPsn)
            {
                tasks.Add(Task.Run(async delegate
                {
                    try
                    {
                        List<PlatformOffer> offers = await _psnClient.SearchAsync(query, country, perPlatformLimit).ConfigureAwait(false);
                        bool fallback = false;
                        if (offers == null || offers.Count == 0)
                        {
                            offers = new List<PlatformOffer> { PlayStationStoreClient.BuildSearchLinkFallback(query, country) };
                            fallback = true;
                        }
                        lock (gate)
                        {
                            result.Offers.AddRange(offers);
                            result.Statuses.Add(new PlatformSearchStatus
                            {
                                Platform = GamePlatform.PlayStation,
                                OfferCount = fallback ? 0 : offers.Count,
                                IsDirectLinkFallback = fallback,
                                Message = fallback ? "direct link" : (offers.Count.ToString(CultureInfo.CurrentCulture) + " offer(s)")
                            });
                        }
                    }
                    catch
                    {
                        lock (gate)
                        {
                            result.Offers.Add(PlayStationStoreClient.BuildSearchLinkFallback(query, country));
                            result.Statuses.Add(new PlatformSearchStatus
                            {
                                Platform = GamePlatform.PlayStation,
                                OfferCount = 0,
                                IsDirectLinkFallback = true,
                                Message = "direct link"
                            });
                        }
                    }
                }));
            }

            if (wantIos)
            {
                tasks.Add(Task.Run(async delegate
                {
                    try
                    {
                        List<PlatformOffer> offers = await _iosClient.SearchAsync(query, country, perPlatformLimit).ConfigureAwait(false);
                        bool fallback = false;
                        if (offers == null || offers.Count == 0)
                        {
                            offers = new List<PlatformOffer> { iOSAppStoreClient.BuildSearchLinkFallback(query, country) };
                            fallback = true;
                        }
                        lock (gate)
                        {
                            result.Offers.AddRange(offers);
                            result.Statuses.Add(new PlatformSearchStatus
                            {
                                Platform = GamePlatform.iOS,
                                OfferCount = fallback ? 0 : offers.Count,
                                IsDirectLinkFallback = fallback,
                                Message = fallback ? "direct link" : (offers.Count.ToString(CultureInfo.CurrentCulture) + " offer(s)")
                            });
                        }
                    }
                    catch
                    {
                        lock (gate)
                        {
                            result.Offers.Add(iOSAppStoreClient.BuildSearchLinkFallback(query, country));
                            result.Statuses.Add(new PlatformSearchStatus
                            {
                                Platform = GamePlatform.iOS,
                                OfferCount = 0,
                                IsDirectLinkFallback = true,
                                Message = "direct link"
                            });
                        }
                    }
                }));
            }

            if (wantAndroid)
            {
                tasks.Add(Task.Run(async delegate
                {
                    try
                    {
                        List<PlatformOffer> offers = await _androidClient.SearchAsync(query, perPlatformLimit).ConfigureAwait(false);
                        bool fallback = false;
                        if (offers == null || offers.Count == 0)
                        {
                            offers = new List<PlatformOffer> { AndroidPlayStoreClient.BuildSearchLinkFallback(query) };
                            fallback = true;
                        }
                        lock (gate)
                        {
                            result.Offers.AddRange(offers);
                            result.Statuses.Add(new PlatformSearchStatus
                            {
                                Platform = GamePlatform.Android,
                                OfferCount = fallback ? 0 : offers.Count,
                                IsDirectLinkFallback = fallback,
                                Message = fallback ? "direct link" : (offers.Count.ToString(CultureInfo.CurrentCulture) + " listing(s)")
                            });
                        }
                    }
                    catch
                    {
                        lock (gate)
                        {
                            result.Offers.Add(AndroidPlayStoreClient.BuildSearchLinkFallback(query));
                            result.Statuses.Add(new PlatformSearchStatus
                            {
                                Platform = GamePlatform.Android,
                                OfferCount = 0,
                                IsDirectLinkFallback = true,
                                Message = "direct link"
                            });
                        }
                    }
                }));
            }

            await Task.WhenAll(tasks.ToArray()).ConfigureAwait(false);

            SearchRanking.BuildGroupedSearchResults(result, query, platform, rates, selectedCurrencyCode);
            return result;
        }

        public static void SortAndMarkCheapest(
            List<PlatformOffer> offers,
            ExchangeRatesSnapshot rates,
            string targetCurrencyCode)
        {
            if (offers == null || offers.Count == 0)
            {
                return;
            }
            ExchangeRatesSnapshot fx = rates ?? ExchangeRatesSnapshot.CreateFallback();
            string target = string.IsNullOrWhiteSpace(targetCurrencyCode) ? "USD" : targetCurrencyCode;

            offers.Sort(delegate(PlatformOffer a, PlatformOffer b)
            {
                if (a.IsLinkOnly != b.IsLinkOnly)
                {
                    return a.IsLinkOnly ? 1 : -1;
                }
                decimal pa = fx.Convert(a.Price, a.CurrencyCode, target);
                decimal pb = fx.Convert(b.Price, b.CurrencyCode, target);
                int cmp = pa.CompareTo(pb);
                if (cmp != 0)
                {
                    return cmp;
                }
                int platCmp = a.Platform.CompareTo(b.Platform);
                if (platCmp != 0)
                {
                    return platCmp;
                }
                return string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase);
            });

            decimal? lowestLivePrice = null;
            for (int i = 0; i < offers.Count; i++)
            {
                offers[i].IsCheapest = false;
                if (!offers[i].IsLinkOnly)
                {
                    decimal converted = fx.Convert(offers[i].Price, offers[i].CurrencyCode, target);
                    if (!lowestLivePrice.HasValue)
                    {
                        lowestLivePrice = converted;
                    }
                    if (converted <= lowestLivePrice.Value + 0.01m)
                    {
                        offers[i].IsCheapest = true;
                    }
                }
            }
        }
    }
}
