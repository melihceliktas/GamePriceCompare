using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace GamePriceCompare
{
    public static class WebServerProgram
    {
        private static readonly JavaScriptSerializer Serializer = new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 };
        private static readonly CheapSharkApiClient Api = new CheapSharkApiClient();
        private static readonly ExchangeRateClient RateClient = new ExchangeRateClient();
        private static readonly MultiPlatformAggregator Aggregator = new MultiPlatformAggregator(Api);
        private static readonly FavoritesStore Favorites = new FavoritesStore();
        private static readonly RecommendationEngine Recommender = new RecommendationEngine(Api);

        private static Dictionary<string, StoreInfo> _stores = new Dictionary<string, StoreInfo>(StringComparer.OrdinalIgnoreCase);
        private static ExchangeRatesSnapshot _rates = ExchangeRatesSnapshot.CreateFallback();
        private static string _webRoot;
        private static readonly object StateLock = new object();

        public static void Main(string[] args)
        {
            int port = 5180;
            bool openBrowser = true;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "--no-browser", StringComparison.OrdinalIgnoreCase))
                {
                    openBrowser = false;
                }
                else if (args[i].StartsWith("--port=", StringComparison.OrdinalIgnoreCase))
                {
                    int p;
                    if (int.TryParse(args[i].Substring(7), out p) && p >= 1024 && p <= 65535)
                    {
                        port = p;
                    }
                }
            }

            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            _webRoot = Path.GetFullPath(Path.Combine(exeDir, "web"));
            if (!Directory.Exists(_webRoot))
            {
                Console.WriteLine("ERROR: web directory not found at: " + _webRoot);
                return;
            }

            // Preload stores & exchange rates asynchronously.
            Task.Run(async delegate
            {
                try
                {
                    Dictionary<string, StoreInfo> s = await Api.GetStoresAsync().ConfigureAwait(false);
                    if (s != null && s.Count > 0)
                    {
                        lock (StateLock) { _stores = s; }
                    }
                }
                catch { }
                try
                {
                    ExchangeRatesSnapshot r = await RateClient.GetRatesAsync().ConfigureAwait(false);
                    if (r != null)
                    {
                        lock (StateLock) { _rates = r; }
                    }
                }
                catch { }
            });

            TcpListener listener = new TcpListener(IPAddress.Any, port);
            listener.Start();

            string url = string.Format(CultureInfo.InvariantCulture, "http://127.0.0.1:{0}/", port);
            Console.WriteLine("Game Price Compare Website running at " + url);
            Console.WriteLine("Press Ctrl+C to stop.");

            if (openBrowser)
            {
                try
                {
                    Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                }
                catch { }
            }

            while (true)
            {
                try
                {
                    TcpClient client = listener.AcceptTcpClient();
                    Task.Run(async delegate
                    {
                        await HandleClientAsync(client).ConfigureAwait(false);
                    });
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Listener error: " + ex.Message);
                    break;
                }
            }
        }

        private static async Task HandleClientAsync(TcpClient client)
        {
            using (client)
            {
                client.ReceiveTimeout = 10000;
                client.SendTimeout = 15000;
                NetworkStream stream = null;
                try
                {
                    stream = client.GetStream();
                    SimpleHttpRequest req = ReadHttpRequest(stream);
                    if (req == null)
                    {
                        return;
                    }

                    if (req.Path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
                    {
                        await HandleApiAsync(req, stream, req.Path.ToLowerInvariant()).ConfigureAwait(false);
                    }
                    else
                    {
                        ServeStaticFile(stream, req.Path);
                    }
                }
                catch (Exception ex)
                {
                    if (stream != null)
                    {
                        try
                        {
                            Dictionary<string, object> err = new Dictionary<string, object>();
                            err["error"] = ex.Message;
                            WriteJson(stream, 500, "Internal Server Error", err);
                        }
                        catch { }
                    }
                }
            }
        }

        private static SimpleHttpRequest ReadHttpRequest(NetworkStream stream)
        {
            // Read request headers up to \r\n\r\n
            MemoryStream headerBuf = new MemoryStream();
            byte[] single = new byte[1];
            int matchState = 0;
            const int maxHeaderBytes = 32768;

            while (headerBuf.Length < maxHeaderBytes)
            {
                int read = stream.Read(single, 0, 1);
                if (read <= 0)
                {
                    return null;
                }
                byte b = single[0];
                headerBuf.WriteByte(b);

                if (b == 13 && (matchState == 0 || matchState == 2)) matchState++;
                else if (b == 10 && matchState == 1) matchState = 2;
                else if (b == 10 && matchState == 3) break;
                else matchState = 0;
            }

            string headerText = Encoding.ASCII.GetString(headerBuf.ToArray());
            string[] lines = headerText.Split(new string[] { "\r\n" }, StringSplitOptions.None);
            if (lines.Length == 0 || string.IsNullOrWhiteSpace(lines[0]))
            {
                return null;
            }

            string[] requestLine = lines[0].Split(' ');
            if (requestLine.Length < 2)
            {
                return null;
            }

            SimpleHttpRequest req = new SimpleHttpRequest();
            req.Method = requestLine[0].Trim().ToUpperInvariant();
            string rawTarget = requestLine[1].Trim();

            int qIdx = rawTarget.IndexOf('?');
            if (qIdx >= 0)
            {
                req.Path = Uri.UnescapeDataString(rawTarget.Substring(0, qIdx));
                req.Query = ParseQueryString(rawTarget.Substring(qIdx + 1));
            }
            else
            {
                req.Path = Uri.UnescapeDataString(rawTarget);
                req.Query = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }

            int contentLength = 0;
            for (int i = 1; i < lines.Length; i++)
            {
                int colon = lines[i].IndexOf(':');
                if (colon <= 0) continue;
                string name = lines[i].Substring(0, colon).Trim();
                string value = lines[i].Substring(colon + 1).Trim();
                if (string.Equals(name, "Content-Length", StringComparison.OrdinalIgnoreCase))
                {
                    int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out contentLength);
                }
            }

            if (contentLength > 0 && contentLength <= 2 * 1024 * 1024)
            {
                byte[] bodyBytes = new byte[contentLength];
                int offset = 0;
                while (offset < contentLength)
                {
                    int r = stream.Read(bodyBytes, offset, contentLength - offset);
                    if (r <= 0) break;
                    offset += r;
                }
                req.Body = Encoding.UTF8.GetString(bodyBytes, 0, offset);
            }
            else
            {
                req.Body = string.Empty;
            }

            return req;
        }

        private static Dictionary<string, string> ParseQueryString(string raw)
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(raw))
            {
                return map;
            }
            string[] pairs = raw.Split('&');
            for (int i = 0; i < pairs.Length; i++)
            {
                if (string.IsNullOrEmpty(pairs[i])) continue;
                int eq = pairs[i].IndexOf('=');
                if (eq >= 0)
                {
                    string k = Uri.UnescapeDataString(pairs[i].Substring(0, eq).Replace("+", " "));
                    string v = Uri.UnescapeDataString(pairs[i].Substring(eq + 1).Replace("+", " "));
                    map[k] = v;
                }
                else
                {
                    map[Uri.UnescapeDataString(pairs[i].Replace("+", " "))] = string.Empty;
                }
            }
            return map;
        }

        private static string GetQueryParam(SimpleHttpRequest req, string key, string defaultValue)
        {
            string val;
            if (req.Query.TryGetValue(key, out val))
            {
                return val;
            }
            return defaultValue;
        }

        private static async Task HandleApiAsync(SimpleHttpRequest req, NetworkStream stream, string path)
        {
            if (path == "/api/health")
            {
                Dictionary<string, object> health = new Dictionary<string, object>();
                health["status"] = "ok";
                health["app"] = "GamePriceCompare";
                WriteJson(stream, 200, "OK", health);
                return;
            }

            if (path == "/api/stores")
            {
                Dictionary<string, StoreInfo> snapshot;
                lock (StateLock) { snapshot = _stores; }
                if (snapshot == null || snapshot.Count == 0)
                {
                    try
                    {
                        snapshot = await Api.GetStoresAsync().ConfigureAwait(false);
                        lock (StateLock) { _stores = snapshot; }
                    }
                    catch { snapshot = new Dictionary<string, StoreInfo>(); }
                }
                List<Dictionary<string, object>> list = new List<Dictionary<string, object>>();
                foreach (StoreInfo s in snapshot.Values)
                {
                    Dictionary<string, object> item = new Dictionary<string, object>();
                    item["storeId"] = s.StoreId;
                    item["storeName"] = s.StoreName;
                    item["isActive"] = s.IsActive;
                    item["iconUrl"] = s.IconUrl;
                    list.Add(item);
                }
                WriteJson(stream, 200, "OK", list);
                return;
            }

            if (path == "/api/rates")
            {
                ExchangeRatesSnapshot fresh = await RateClient.GetRatesAsync().ConfigureAwait(false);
                lock (StateLock) { _rates = fresh; }
                Dictionary<string, object> payload = new Dictionary<string, object>();
                payload["isLive"] = fresh.IsLive;
                payload["sourceName"] = fresh.SourceName;
                payload["lastUpdated"] = fresh.LastUpdatedText;
                payload["rates"] = fresh.RatesFromUsd;
                WriteJson(stream, 200, "OK", payload);
                return;
            }

            if (path == "/api/search")
            {
                string query = GetQueryParam(req, "q", string.Empty);
                string platStr = GetQueryParam(req, "platform", "All");
                string curr = GetQueryParam(req, "currency", "USD");
                GamePlatform platform = ParsePlatform(platStr);

                Dictionary<string, StoreInfo> storesCopy;
                ExchangeRatesSnapshot ratesCopy;
                lock (StateLock)
                {
                    storesCopy = _stores;
                    ratesCopy = _rates;
                }
                if (storesCopy == null || storesCopy.Count == 0)
                {
                    try
                    {
                        storesCopy = await Api.GetStoresAsync().ConfigureAwait(false);
                        lock (StateLock) { _stores = storesCopy; }
                    }
                    catch { storesCopy = new Dictionary<string, StoreInfo>(); }
                }

                PlatformSearchResult result = await Aggregator.SearchAsync(query.Trim(), platform, curr, storesCopy, ratesCopy).ConfigureAwait(false);
                WriteJson(stream, 200, "OK", SerializePlatformResult(result));
                return;
            }

            if (path == "/api/pc/game")
            {
                string gameId = GetQueryParam(req, "id", string.Empty);
                Dictionary<string, StoreInfo> storesCopy;
                lock (StateLock) { storesCopy = _stores; }
                if (storesCopy == null || storesCopy.Count == 0)
                {
                    try
                    {
                        storesCopy = await Api.GetStoresAsync().ConfigureAwait(false);
                        lock (StateLock) { _stores = storesCopy; }
                    }
                    catch { storesCopy = new Dictionary<string, StoreInfo>(); }
                }
                GameDetailResult detail = await Api.GetGameDetailsAsync(gameId, storesCopy).ConfigureAwait(false);
                WriteJson(stream, 200, "OK", SerializeGameDetail(detail));
                return;
            }

            if (path == "/api/pc/topdeals")
            {
                List<GameSearchItem> top = await Api.GetTopDealsAsGamesAsync(25).ConfigureAwait(false);
                List<Dictionary<string, object>> list = new List<Dictionary<string, object>>();
                foreach (GameSearchItem g in top)
                {
                    list.Add(SerializePcGame(g));
                }
                WriteJson(stream, 200, "OK", list);
                return;
            }

            if (path == "/api/favorites")
            {
                if (req.Method == "GET")
                {
                    List<FavoriteGame> all = Favorites.GetAll();
                    List<Dictionary<string, object>> list = new List<Dictionary<string, object>>();
                    foreach (FavoriteGame f in all)
                    {
                        Dictionary<string, object> d = new Dictionary<string, object>();
                        d["gameId"] = f.GameId ?? string.Empty;
                        d["steamAppId"] = f.SteamAppId ?? string.Empty;
                        d["title"] = f.Title ?? string.Empty;
                        d["thumbUrl"] = f.ThumbUrl ?? string.Empty;
                        list.Add(d);
                    }
                    WriteJson(stream, 200, "OK", list);
                    return;
                }
                Dictionary<string, object> json = string.IsNullOrWhiteSpace(req.Body)
                    ? new Dictionary<string, object>()
                    : JsonHelper.AsDict(JsonHelper.Deserialize(req.Body));
                if (req.Method == "POST")
                {
                    FavoriteGame fav = new FavoriteGame();
                    fav.GameId = JsonHelper.GetString(json, "gameId");
                    fav.SteamAppId = JsonHelper.GetString(json, "steamAppId");
                    fav.Title = JsonHelper.GetString(json, "title");
                    fav.ThumbUrl = JsonHelper.GetString(json, "thumbUrl");
                    bool added = Favorites.Add(fav);
                    Dictionary<string, object> resp = new Dictionary<string, object>();
                    resp["added"] = added;
                    resp["count"] = Favorites.Count;
                    WriteJson(stream, 200, "OK", resp);
                    return;
                }
                if (req.Method == "DELETE")
                {
                    if (json != null && json.ContainsKey("clearAll") && Convert.ToBoolean(json["clearAll"], CultureInfo.InvariantCulture))
                    {
                        Favorites.Clear();
                    }
                    else
                    {
                        Favorites.Remove(
                            JsonHelper.GetString(json, "gameId"),
                            JsonHelper.GetString(json, "steamAppId"),
                            JsonHelper.GetString(json, "title"));
                    }
                    Dictionary<string, object> resp = new Dictionary<string, object>();
                    resp["count"] = Favorites.Count;
                    WriteJson(stream, 200, "OK", resp);
                    return;
                }
            }

            if (path == "/api/recommendations" && req.Method == "POST")
            {
                List<FavoriteGame> favs = Favorites.GetAll();
                RecommendationResult rec = await Recommender.GenerateRecommendationsAsync(favs, null).ConfigureAwait(false);
                Dictionary<string, object> payload = new Dictionary<string, object>();
                payload["topProfileTags"] = rec.TopProfileTags;
                payload["usedFallbackCatalog"] = rec.UsedFallbackCatalog;
                payload["statusMessage"] = rec.StatusMessage;
                List<Dictionary<string, object>> items = new List<Dictionary<string, object>>();
                foreach (RecommendationItem it in rec.Items)
                {
                    Dictionary<string, object> d = new Dictionary<string, object>();
                    d["steamAppId"] = it.SteamAppId;
                    d["title"] = it.Title;
                    d["developer"] = it.Developer;
                    d["thumbUrl"] = it.ThumbUrl;
                    d["matchPercent"] = it.MatchPercent;
                    d["positivePercent"] = it.PositivePercent;
                    d["totalReviews"] = it.TotalReviews;
                    d["priceUsd"] = it.PriceUsd;
                    d["discountPercent"] = it.DiscountPercent;
                    d["reasonText"] = it.ReasonText;
                    items.Add(d);
                }
                payload["items"] = items;
                WriteJson(stream, 200, "OK", payload);
                return;
            }

            Dictionary<string, object> notFound = new Dictionary<string, object>();
            notFound["error"] = "Endpoint not found";
            WriteJson(stream, 404, "Not Found", notFound);
        }

        private static void ServeStaticFile(NetworkStream stream, string urlPath)
        {
            string rel = (urlPath ?? "/").TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            if (string.IsNullOrEmpty(rel))
            {
                rel = "index.html";
            }
            string rootWithSep = _webRoot.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? _webRoot
                : (_webRoot + Path.DirectorySeparatorChar);
            string fullPath = Path.GetFullPath(Path.Combine(_webRoot, rel));
            if (!fullPath.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
            {
                WriteResponse(stream, 404, "Not Found", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Not found"), false);
                return;
            }

            byte[] bytes = File.ReadAllBytes(fullPath);
            WriteResponse(stream, 200, "OK", GetContentType(fullPath), bytes, false);
        }

        private static string GetContentType(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".html") return "text/html; charset=utf-8";
            if (ext == ".css") return "text/css; charset=utf-8";
            if (ext == ".js") return "application/javascript; charset=utf-8";
            if (ext == ".json") return "application/json; charset=utf-8";
            if (ext == ".svg") return "image/svg+xml";
            if (ext == ".png") return "image/png";
            if (ext == ".jpg" || ext == ".jpeg") return "image/jpeg";
            if (ext == ".ico") return "image/x-icon";
            return "application/octet-stream";
        }

        private static void WriteJson(NetworkStream stream, int statusCode, string reason, object payload)
        {
            string json = Serializer.Serialize(payload);
            WriteResponse(stream, statusCode, reason, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(json), true);
        }

        private static void WriteResponse(NetworkStream stream, int statusCode, string reason, string contentType, byte[] body, bool noStore)
        {
            StringBuilder headers = new StringBuilder();
            headers.Append("HTTP/1.1 ").Append(statusCode).Append(' ').Append(reason).Append("\r\n");
            headers.Append("Content-Type: ").Append(contentType).Append("\r\n");
            headers.Append("Content-Length: ").Append(body.Length).Append("\r\n");
            if (noStore)
            {
                headers.Append("Cache-Control: no-store\r\n");
            }
            headers.Append("Connection: close\r\n\r\n");

            byte[] headerBytes = Encoding.ASCII.GetBytes(headers.ToString());
            stream.Write(headerBytes, 0, headerBytes.Length);
            if (body.Length > 0)
            {
                stream.Write(body, 0, body.Length);
            }
            stream.Flush();
        }

        private static GamePlatform ParsePlatform(string raw)
        {
            if (string.Equals(raw, "PC", StringComparison.OrdinalIgnoreCase)) return GamePlatform.PC;
            if (string.Equals(raw, "Switch", StringComparison.OrdinalIgnoreCase)) return GamePlatform.Switch;
            if (string.Equals(raw, "Xbox", StringComparison.OrdinalIgnoreCase)) return GamePlatform.Xbox;
            if (string.Equals(raw, "PlayStation", StringComparison.OrdinalIgnoreCase)) return GamePlatform.PlayStation;
            if (string.Equals(raw, "iOS", StringComparison.OrdinalIgnoreCase)) return GamePlatform.iOS;
            if (string.Equals(raw, "Android", StringComparison.OrdinalIgnoreCase)) return GamePlatform.Android;
            return GamePlatform.All;
        }

        private static Dictionary<string, object> SerializePlatformResult(PlatformSearchResult r)
        {
            Dictionary<string, object> root = new Dictionary<string, object>();
            root["query"] = r.Query;
            root["requestedPlatform"] = r.RequestedPlatform.ToString();
            root["filteredJunkCount"] = r.FilteredJunkCount;

            List<Dictionary<string, object>> pcGames = new List<Dictionary<string, object>>();
            foreach (GameSearchItem g in r.PcGames) pcGames.Add(SerializePcGame(g));
            root["pcGames"] = pcGames;

            List<Dictionary<string, object>> statuses = new List<Dictionary<string, object>>();
            foreach (PlatformSearchStatus s in r.Statuses)
            {
                Dictionary<string, object> sd = new Dictionary<string, object>();
                sd["platform"] = s.Platform.ToString();
                sd["offerCount"] = s.OfferCount;
                sd["isDirectLinkFallback"] = s.IsDirectLinkFallback;
                sd["message"] = s.Message;
                statuses.Add(sd);
            }
            root["statuses"] = statuses;

            List<Dictionary<string, object>> games = new List<Dictionary<string, object>>();
            foreach (GroupedGameEntry g in r.Games)
            {
                Dictionary<string, object> gd = new Dictionary<string, object>();
                gd["canonicalKey"] = g.CanonicalKey;
                gd["displayTitle"] = g.DisplayTitle;
                gd["thumbUrl"] = g.ThumbUrl;
                gd["relevanceScore"] = g.RelevanceScore;
                gd["maxRatingCount"] = g.MaxRatingCount;
                List<string> plats = new List<string>();
                foreach (GamePlatform p in g.Platforms) plats.Add(p.ToString());
                gd["platforms"] = plats;
                List<Dictionary<string, object>> offers = new List<Dictionary<string, object>>();
                foreach (PlatformOffer o in g.Offers) offers.Add(SerializePlatformOffer(o));
                gd["offers"] = offers;
                games.Add(gd);
            }
            root["games"] = games;

            List<Dictionary<string, object>> fallbacks = new List<Dictionary<string, object>>();
            foreach (PlatformOffer f in r.FallbackLinks) fallbacks.Add(SerializePlatformOffer(f));
            root["fallbackLinks"] = fallbacks;
            return root;
        }

        private static Dictionary<string, object> SerializePlatformOffer(PlatformOffer o)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["platform"] = o.Platform.ToString();
            d["storeName"] = o.StoreName;
            d["title"] = o.Title;
            d["price"] = o.Price;
            d["retailPrice"] = o.RetailPrice;
            d["currencyCode"] = o.CurrencyCode;
            d["formattedNativePrice"] = o.FormattedNativePrice;
            d["discountPercent"] = o.DiscountPercent;
            d["storeUrl"] = o.StoreUrl;
            d["thumbUrl"] = o.ThumbUrl;
            d["subtitle"] = o.Subtitle;
            d["isLinkOnly"] = o.IsLinkOnly;
            d["isCheapest"] = o.IsCheapest;
            d["ratingCount"] = o.RatingCount;
            d["rating"] = o.Rating;
            return d;
        }

        private static Dictionary<string, object> SerializePcGame(GameSearchItem g)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["gameId"] = g.GameId;
            d["steamAppId"] = g.SteamAppId;
            d["title"] = g.Title;
            d["cheapestUsd"] = g.CheapestUsd;
            d["thumbUrl"] = g.ThumbUrl;
            return d;
        }

        private static Dictionary<string, object> SerializeGameDetail(GameDetailResult detail)
        {
            Dictionary<string, object> root = new Dictionary<string, object>();
            root["gameId"] = detail.GameId;
            root["title"] = detail.Title;
            root["steamAppId"] = detail.SteamAppId;
            root["thumbUrl"] = detail.ThumbUrl;
            root["hasCheapestEver"] = detail.HasCheapestEver;
            root["cheapestEverUsd"] = detail.CheapestEverUsd;
            root["cheapestEverDate"] = detail.CheapestEverDate.HasValue
                ? detail.CheapestEverDate.Value.ToString("MMM yyyy", CultureInfo.CurrentCulture)
                : string.Empty;

            List<Dictionary<string, object>> offers = new List<Dictionary<string, object>>();
            foreach (PriceOffer po in detail.Offers)
            {
                Dictionary<string, object> d = new Dictionary<string, object>();
                d["rank"] = po.Rank;
                d["storeId"] = po.StoreId;
                d["storeName"] = po.StoreName;
                d["storeIconUrl"] = po.StoreIconUrl;
                d["priceUsd"] = po.PriceUsd;
                d["retailPriceUsd"] = po.RetailPriceUsd;
                d["savingsPercent"] = po.SavingsPercent;
                d["isCheapest"] = po.IsCheapest;
                d["isAllTimeLow"] = po.IsAllTimeLow;
                d["redirectUrl"] = po.RedirectUrl;
                offers.Add(d);
            }
            root["offers"] = offers;
            return root;
        }

        private class SimpleHttpRequest
        {
            public string Method { get; set; }
            public string Path { get; set; }
            public Dictionary<string, string> Query { get; set; }
            public string Body { get; set; }
        }
    }
}
