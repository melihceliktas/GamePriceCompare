using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Media.Imaging;

namespace GamePriceCompare
{
    public static class HttpHelper
    {
        private static readonly HttpClient SharedClient;

        static HttpHelper()
        {
            ServicePointManager.SecurityProtocol =
                SecurityProtocolType.Tls12 |
                SecurityProtocolType.Tls11 |
                SecurityProtocolType.Tls;

            HttpClientHandler handler = new HttpClientHandler();
            handler.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;

            SharedClient = new HttpClient(handler);
            SharedClient.Timeout = TimeSpan.FromSeconds(15);
            SharedClient.DefaultRequestHeaders.TryAddWithoutValidation(
                "User-Agent",
                "GamePriceCompare/1.0 (Windows Desktop App)");
            SharedClient.DefaultRequestHeaders.TryAddWithoutValidation(
                "Accept",
                "application/json, text/plain, */*");
        }

        public static async Task<string> GetStringAsync(string url)
        {
            using (HttpResponseMessage response = await SharedClient.GetAsync(url).ConfigureAwait(false))
            {
                if (!response.IsSuccessStatusCode)
                {
                    throw new HttpRequestException(
                        string.Format(
                            CultureInfo.InvariantCulture,
                            "HTTP {0} ({1})",
                            (int)response.StatusCode,
                            response.ReasonPhrase));
                }
                return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            }
        }

        public static async Task<byte[]> GetBytesAsync(string url)
        {
            using (HttpResponseMessage response = await SharedClient.GetAsync(url).ConfigureAwait(false))
            {
                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }
                return await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
            }
        }

        public static BitmapImage DecodeFrozenBitmap(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
            {
                return null;
            }
            using (MemoryStream stream = new MemoryStream(bytes))
            {
                BitmapImage image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                image.EndInit();
                image.Freeze();
                return image;
            }
        }
    }

    public static class JsonHelper
    {
        private static readonly JavaScriptSerializer Serializer;

        static JsonHelper()
        {
            Serializer = new JavaScriptSerializer();
            Serializer.MaxJsonLength = 16 * 1024 * 1024;
        }

        public static object Deserialize(string json)
        {
            return Serializer.DeserializeObject(json);
        }

        public static Dictionary<string, object> AsDict(object value)
        {
            return value as Dictionary<string, object>;
        }

        public static IList AsList(object value)
        {
            return value as IList;
        }

        public static string GetString(Dictionary<string, object> dict, string key)
        {
            if (dict == null || !dict.ContainsKey(key) || dict[key] == null)
            {
                return string.Empty;
            }
            return Convert.ToString(dict[key], CultureInfo.InvariantCulture);
        }

        public static decimal GetDecimal(Dictionary<string, object> dict, string key)
        {
            string raw = GetString(dict, key);
            if (string.IsNullOrWhiteSpace(raw))
            {
                return 0m;
            }
            decimal parsed;
            if (decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out parsed))
            {
                return parsed;
            }
            return 0m;
        }

        public static long GetLong(Dictionary<string, object> dict, string key)
        {
            if (dict == null || !dict.ContainsKey(key) || dict[key] == null)
            {
                return 0L;
            }
            long parsed;
            if (long.TryParse(Convert.ToString(dict[key], CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
            {
                return parsed;
            }
            return 0L;
        }

        public static int GetInt(Dictionary<string, object> dict, string key)
        {
            return (int)GetLong(dict, key);
        }
    }

    public class CheapSharkApiClient
    {
        private const string BaseUrl = "https://www.cheapshark.com/api/1.0";
        private const string SiteOrigin = "https://www.cheapshark.com";

        public async Task<Dictionary<string, StoreInfo>> GetStoresAsync()
        {
            string json = await HttpHelper.GetStringAsync(BaseUrl + "/stores").ConfigureAwait(false);
            return ParseStoresJson(json);
        }

        public async Task<List<GameSearchItem>> SearchGamesAsync(string query, int limit)
        {
            string encoded = Uri.EscapeDataString(query ?? string.Empty);
            string url = string.Format(
                CultureInfo.InvariantCulture,
                "{0}/games?title={1}&limit={2}",
                BaseUrl,
                encoded,
                limit);
            string json = await HttpHelper.GetStringAsync(url).ConfigureAwait(false);
            return ParseSearchJson(json);
        }

        public async Task<GameDetailResult> GetGameDetailsAsync(
            string gameId,
            Dictionary<string, StoreInfo> stores)
        {
            string encoded = Uri.EscapeDataString(gameId ?? string.Empty);
            string url = BaseUrl + "/games?id=" + encoded;
            string json = await HttpHelper.GetStringAsync(url).ConfigureAwait(false);
            return ParseGameDetailsJson(gameId, json, stores);
        }

        public async Task<List<GameSearchItem>> GetTopDealsAsGamesAsync(int limit)
        {
            string url = string.Format(
                CultureInfo.InvariantCulture,
                "{0}/deals?sortBy=Deal%20Rating&pageSize={1}",
                BaseUrl,
                limit);
            string json = await HttpHelper.GetStringAsync(url).ConfigureAwait(false);
            return ParseTopDealsJson(json);
        }

        public static Dictionary<string, StoreInfo> ParseStoresJson(string json)
        {
            Dictionary<string, StoreInfo> map = new Dictionary<string, StoreInfo>(StringComparer.OrdinalIgnoreCase);
            IList items = JsonHelper.AsList(JsonHelper.Deserialize(json));
            if (items == null)
            {
                return map;
            }

            foreach (object obj in items)
            {
                Dictionary<string, object> dict = JsonHelper.AsDict(obj);
                if (dict == null)
                {
                    continue;
                }
                string id = JsonHelper.GetString(dict, "storeID");
                if (string.IsNullOrWhiteSpace(id))
                {
                    continue;
                }
                Dictionary<string, object> images = dict.ContainsKey("images") ? JsonHelper.AsDict(dict["images"]) : null;
                string iconPath = JsonHelper.GetString(images, "icon");
                string logoPath = JsonHelper.GetString(images, "logo");

                StoreInfo info = new StoreInfo();
                info.StoreId = id;
                info.StoreName = JsonHelper.GetString(dict, "storeName");
                info.IsActive = JsonHelper.GetInt(dict, "isActive") == 1;
                info.IconUrl = BuildAbsoluteUrl(iconPath);
                info.LogoUrl = BuildAbsoluteUrl(logoPath);
                map[id] = info;
            }
            return map;
        }

        public static List<GameSearchItem> ParseSearchJson(string json)
        {
            List<GameSearchItem> results = new List<GameSearchItem>();
            IList items = JsonHelper.AsList(JsonHelper.Deserialize(json));
            if (items == null)
            {
                return results;
            }

            foreach (object obj in items)
            {
                Dictionary<string, object> dict = JsonHelper.AsDict(obj);
                if (dict == null)
                {
                    continue;
                }
                string gameId = JsonHelper.GetString(dict, "gameID");
                if (string.IsNullOrWhiteSpace(gameId))
                {
                    continue;
                }
                GameSearchItem item = new GameSearchItem();
                item.GameId = gameId;
                item.SteamAppId = JsonHelper.GetString(dict, "steamAppID");
                item.Title = JsonHelper.GetString(dict, "external");
                item.CheapestUsd = JsonHelper.GetDecimal(dict, "cheapest");
                item.CheapestDealId = JsonHelper.GetString(dict, "cheapestDealID");
                item.ThumbUrl = BuildAbsoluteUrl(JsonHelper.GetString(dict, "thumb"));
                results.Add(item);
            }
            return results;
        }

        public static List<GameSearchItem> ParseTopDealsJson(string json)
        {
            List<GameSearchItem> results = new List<GameSearchItem>();
            HashSet<string> seenGameIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            IList items = JsonHelper.AsList(JsonHelper.Deserialize(json));
            if (items == null)
            {
                return results;
            }

            foreach (object obj in items)
            {
                Dictionary<string, object> dict = JsonHelper.AsDict(obj);
                if (dict == null)
                {
                    continue;
                }
                string gameId = JsonHelper.GetString(dict, "gameID");
                if (string.IsNullOrWhiteSpace(gameId) || !seenGameIds.Add(gameId))
                {
                    continue;
                }
                GameSearchItem item = new GameSearchItem();
                item.GameId = gameId;
                item.SteamAppId = JsonHelper.GetString(dict, "steamAppID");
                item.Title = JsonHelper.GetString(dict, "title");
                item.CheapestUsd = JsonHelper.GetDecimal(dict, "salePrice");
                item.CheapestDealId = JsonHelper.GetString(dict, "dealID");
                item.ThumbUrl = BuildAbsoluteUrl(JsonHelper.GetString(dict, "thumb"));
                results.Add(item);
            }
            return results;
        }

        public static GameDetailResult ParseGameDetailsJson(
            string gameId,
            string json,
            Dictionary<string, StoreInfo> stores)
        {
            GameDetailResult detail = new GameDetailResult();
            detail.GameId = gameId;

            Dictionary<string, object> root = JsonHelper.AsDict(JsonHelper.Deserialize(json));
            if (root == null)
            {
                return detail;
            }

            Dictionary<string, object> info = root.ContainsKey("info") ? JsonHelper.AsDict(root["info"]) : null;
            if (info != null)
            {
                detail.Title = JsonHelper.GetString(info, "title");
                detail.SteamAppId = JsonHelper.GetString(info, "steamAppID");
                detail.ThumbUrl = BuildAbsoluteUrl(JsonHelper.GetString(info, "thumb"));
            }

            Dictionary<string, object> cheapestEver = root.ContainsKey("cheapestPriceEver")
                ? JsonHelper.AsDict(root["cheapestPriceEver"])
                : null;
            if (cheapestEver != null && cheapestEver.ContainsKey("price"))
            {
                detail.HasCheapestEver = true;
                detail.CheapestEverUsd = JsonHelper.GetDecimal(cheapestEver, "price");
                long unix = JsonHelper.GetLong(cheapestEver, "date");
                if (unix > 0)
                {
                    DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                    detail.CheapestEverDate = epoch.AddSeconds(unix).ToLocalTime();
                }
            }

            IList deals = root.ContainsKey("deals") ? JsonHelper.AsList(root["deals"]) : null;
            if (deals != null)
            {
                foreach (object dealObj in deals)
                {
                    Dictionary<string, object> dealDict = JsonHelper.AsDict(dealObj);
                    if (dealDict == null)
                    {
                        continue;
                    }
                    string storeId = JsonHelper.GetString(dealDict, "storeID");
                    StoreInfo storeInfo = null;
                    if (stores != null)
                    {
                        stores.TryGetValue(storeId, out storeInfo);
                    }

                    decimal price = JsonHelper.GetDecimal(dealDict, "price");
                    decimal retail = JsonHelper.GetDecimal(dealDict, "retailPrice");
                    decimal savings = 0m;
                    if (retail > 0m && price < retail)
                    {
                        savings = Math.Round(((retail - price) / retail) * 100m, 0);
                    }

                    PriceOffer offer = new PriceOffer();
                    offer.StoreId = storeId;
                    offer.StoreName = storeInfo != null && !string.IsNullOrWhiteSpace(storeInfo.StoreName)
                        ? storeInfo.StoreName
                        : ("Store #" + storeId);
                    offer.StoreIconUrl = storeInfo != null ? storeInfo.IconUrl : string.Empty;
                    offer.DealId = JsonHelper.GetString(dealDict, "dealID");
                    offer.PriceUsd = price;
                    offer.RetailPriceUsd = retail;
                    offer.SavingsPercent = savings;
                    if (detail.HasCheapestEver && price <= detail.CheapestEverUsd + 0.009m)
                    {
                        offer.IsAllTimeLow = true;
                    }
                    detail.Offers.Add(offer);
                }
            }

            detail.Offers.Sort(delegate(PriceOffer a, PriceOffer b)
            {
                int cmp = a.PriceUsd.CompareTo(b.PriceUsd);
                if (cmp != 0)
                {
                    return cmp;
                }
                return string.Compare(a.StoreName, b.StoreName, StringComparison.OrdinalIgnoreCase);
            });

            if (detail.Offers.Count > 0)
            {
                decimal bestPrice = detail.Offers[0].PriceUsd;
                for (int i = 0; i < detail.Offers.Count; i++)
                {
                    detail.Offers[i].Rank = i + 1;
                    detail.Offers[i].IsCheapest = detail.Offers[i].PriceUsd <= bestPrice + 0.001m;
                }
            }

            return detail;
        }

        private static string BuildAbsoluteUrl(string pathOrUrl)
        {
            if (string.IsNullOrWhiteSpace(pathOrUrl))
            {
                return string.Empty;
            }
            if (pathOrUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                pathOrUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return pathOrUrl;
            }
            if (pathOrUrl.StartsWith("//", StringComparison.Ordinal))
            {
                return "https:" + pathOrUrl;
            }
            if (!pathOrUrl.StartsWith("/", StringComparison.Ordinal))
            {
                return SiteOrigin + "/" + pathOrUrl;
            }
            return SiteOrigin + pathOrUrl;
        }
    }

    public class ExchangeRateClient
    {
        private const string Endpoint = "https://open.er-api.com/v6/latest/USD";

        public async Task<ExchangeRatesSnapshot> GetRatesAsync()
        {
            try
            {
                string json = await HttpHelper.GetStringAsync(Endpoint).ConfigureAwait(false);
                ExchangeRatesSnapshot parsed = ParseRatesJson(json);
                if (parsed != null && parsed.RatesFromUsd.Count > 1)
                {
                    return parsed;
                }
            }
            catch
            {
                // Fall back to approximate bundled rates below.
            }
            return ExchangeRatesSnapshot.CreateFallback();
        }

        public static ExchangeRatesSnapshot ParseRatesJson(string json)
        {
            Dictionary<string, object> root = JsonHelper.AsDict(JsonHelper.Deserialize(json));
            if (root == null)
            {
                return null;
            }
            string result = JsonHelper.GetString(root, "result");
            if (!string.Equals(result, "success", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            Dictionary<string, object> ratesDict = root.ContainsKey("conversion_rates")
                ? JsonHelper.AsDict(root["conversion_rates"])
                : null;
            if (ratesDict == null)
            {
                return null;
            }

            ExchangeRatesSnapshot snapshot = new ExchangeRatesSnapshot();
            snapshot.IsLive = true;
            snapshot.SourceName = "open.er-api.com";
            foreach (KeyValuePair<string, object> pair in ratesDict)
            {
                decimal val;
                if (pair.Value != null &&
                    decimal.TryParse(Convert.ToString(pair.Value, CultureInfo.InvariantCulture),
                        NumberStyles.Any, CultureInfo.InvariantCulture, out val) &&
                    val > 0m)
                {
                    snapshot.RatesFromUsd[pair.Key] = val;
                }
            }
            snapshot.RatesFromUsd["USD"] = 1.0m;

            long unix = JsonHelper.GetLong(root, "time_last_update_unix");
            if (unix > 0)
            {
                DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                snapshot.LastUpdatedText = epoch.AddSeconds(unix).ToLocalTime().ToString("yyyy-MM-dd HH:mm");
            }
            else
            {
                snapshot.LastUpdatedText = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            }

            return snapshot;
        }
    }
}
