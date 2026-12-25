using System;
using System.Collections.Generic;
using System.Globalization;

namespace GamePriceCompare
{
    public class StoreInfo
    {
        public string StoreId { get; set; }
        public string StoreName { get; set; }
        public bool IsActive { get; set; }
        public string IconUrl { get; set; }
        public string LogoUrl { get; set; }
    }

    public class GameSearchItem
    {
        public string GameId { get; set; }
        public string SteamAppId { get; set; }
        public string Title { get; set; }
        public decimal CheapestUsd { get; set; }
        public string CheapestDealId { get; set; }
        public string ThumbUrl { get; set; }
    }

    public class PriceOffer
    {
        public int Rank { get; set; }
        public string StoreId { get; set; }
        public string StoreName { get; set; }
        public string StoreIconUrl { get; set; }
        public string DealId { get; set; }
        public decimal PriceUsd { get; set; }
        public decimal RetailPriceUsd { get; set; }
        public decimal SavingsPercent { get; set; }
        public bool IsCheapest { get; set; }
        public bool IsAllTimeLow { get; set; }

        public string RedirectUrl
        {
            get
            {
                if (string.IsNullOrWhiteSpace(DealId))
                {
                    return string.Empty;
                }
                return "https://www.cheapshark.com/redirect?dealID=" + DealId;
            }
        }
    }

    public class GameDetailResult
    {
        public string GameId { get; set; }
        public string Title { get; set; }
        public string SteamAppId { get; set; }
        public string ThumbUrl { get; set; }
        public decimal CheapestEverUsd { get; set; }
        public DateTime? CheapestEverDate { get; set; }
        public bool HasCheapestEver { get; set; }
        public List<PriceOffer> Offers { get; set; }

        public GameDetailResult()
        {
            Offers = new List<PriceOffer>();
        }
    }

    public class CurrencyOption
    {
        public string Code { get; set; }
        public string Symbol { get; set; }
        public string Name { get; set; }
        public int Decimals { get; set; }
        public bool SymbolAfter { get; set; }

        public CurrencyOption(string code, string symbol, string name, int decimals, bool symbolAfter)
        {
            Code = code;
            Symbol = symbol;
            Name = name;
            Decimals = decimals;
            SymbolAfter = symbolAfter;
        }

        public string DisplayLabel
        {
            get { return Code + " (" + Symbol + ")"; }
        }

        public override string ToString()
        {
            return DisplayLabel;
        }

        public static List<CurrencyOption> GetSupportedCurrencies()
        {
            return new List<CurrencyOption>
            {
                new CurrencyOption("USD", "$", "US Dollar", 2, false),
                new CurrencyOption("EUR", "€", "Euro", 2, false),
                new CurrencyOption("TRY", "₺", "Turkish Lira", 2, false),
                new CurrencyOption("GBP", "£", "British Pound", 2, false),
                new CurrencyOption("CAD", "C$", "Canadian Dollar", 2, false),
                new CurrencyOption("AUD", "A$", "Australian Dollar", 2, false),
                new CurrencyOption("JPY", "¥", "Japanese Yen", 0, false),
                new CurrencyOption("BRL", "R$", "Brazilian Real", 2, false),
                new CurrencyOption("PLN", "zł", "Polish Zloty", 2, true),
                new CurrencyOption("CHF", "CHF ", "Swiss Franc", 2, false),
                new CurrencyOption("SEK", " kr", "Swedish Krona", 2, true),
                new CurrencyOption("NOK", " kr", "Norwegian Krone", 2, true),
                new CurrencyOption("CNY", "¥", "Chinese Yuan", 2, false),
                new CurrencyOption("KRW", "₩", "South Korean Won", 0, false),
                new CurrencyOption("INR", "₹", "Indian Rupee", 2, false),
                new CurrencyOption("UAH", "₴", "Ukrainian Hryvnia", 2, true)
            };
        }

        public static string FormatMoney(decimal amountUsd, CurrencyOption currency, decimal rateFromUsd)
        {
            decimal converted = amountUsd * rateFromUsd;
            string format = currency.Decimals == 0 ? "#,##0" : "#,##0.00";
            string number = Math.Round(converted, currency.Decimals).ToString(format, CultureInfo.CurrentCulture);
            if (currency.SymbolAfter)
            {
                return number + (currency.Symbol.StartsWith(" ") ? currency.Symbol : " " + currency.Symbol);
            }
            return currency.Symbol + number;
        }
    }

    public class ExchangeRatesSnapshot
    {
        public Dictionary<string, decimal> RatesFromUsd { get; set; }
        public bool IsLive { get; set; }
        public string LastUpdatedText { get; set; }
        public string SourceName { get; set; }

        public ExchangeRatesSnapshot()
        {
            RatesFromUsd = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            RatesFromUsd["USD"] = 1.0m;
        }

        public decimal GetRate(string currencyCode)
        {
            if (string.IsNullOrWhiteSpace(currencyCode))
            {
                return 1.0m;
            }
            decimal rate;
            if (RatesFromUsd.TryGetValue(currencyCode, out rate) && rate > 0m)
            {
                return rate;
            }
            return 1.0m;
        }

        public decimal Convert(decimal amount, string fromCurrencyCode, string toCurrencyCode)
        {
            string from = string.IsNullOrWhiteSpace(fromCurrencyCode) ? "USD" : fromCurrencyCode.Trim().ToUpperInvariant();
            string to = string.IsNullOrWhiteSpace(toCurrencyCode) ? "USD" : toCurrencyCode.Trim().ToUpperInvariant();
            if (string.Equals(from, to, StringComparison.OrdinalIgnoreCase))
            {
                return amount;
            }
            decimal fromRate = GetRate(from);
            decimal toRate = GetRate(to);
            decimal usd = fromRate > 0m ? (amount / fromRate) : amount;
            return usd * toRate;
        }

        public decimal ToUsd(decimal amount, string fromCurrencyCode)
        {
            return Convert(amount, fromCurrencyCode, "USD");
        }

        public static ExchangeRatesSnapshot CreateFallback()
        {
            ExchangeRatesSnapshot snapshot = new ExchangeRatesSnapshot();
            snapshot.IsLive = false;
            snapshot.SourceName = "Offline fallback rates";
            snapshot.LastUpdatedText = "approximate";
            snapshot.RatesFromUsd["USD"] = 1.0m;
            snapshot.RatesFromUsd["EUR"] = 0.92m;
            snapshot.RatesFromUsd["TRY"] = 35.0m;
            snapshot.RatesFromUsd["GBP"] = 0.79m;
            snapshot.RatesFromUsd["CAD"] = 1.40m;
            snapshot.RatesFromUsd["AUD"] = 1.54m;
            snapshot.RatesFromUsd["JPY"] = 152.0m;
            snapshot.RatesFromUsd["BRL"] = 5.80m;
            snapshot.RatesFromUsd["PLN"] = 4.05m;
            snapshot.RatesFromUsd["CHF"] = 0.88m;
            snapshot.RatesFromUsd["SEK"] = 10.70m;
            snapshot.RatesFromUsd["NOK"] = 11.00m;
            snapshot.RatesFromUsd["CNY"] = 7.25m;
            snapshot.RatesFromUsd["KRW"] = 1400.0m;
            snapshot.RatesFromUsd["INR"] = 84.5m;
            snapshot.RatesFromUsd["UAH"] = 41.5m;
            return snapshot;
        }
    }

    public class FavoriteGame
    {
        public string GameId { get; set; }
        public string SteamAppId { get; set; }
        public string Title { get; set; }
        public string ThumbUrl { get; set; }
        public DateTime AddedUtc { get; set; }

        public FavoriteGame()
        {
            AddedUtc = DateTime.UtcNow;
        }
    }

    public class GameProfile
    {
        public string SteamAppId { get; set; }
        public string Title { get; set; }
        public string Developer { get; set; }
        public string Publisher { get; set; }
        public List<string> Genres { get; set; }
        public Dictionary<string, int> Tags { get; set; }
        public int PositiveReviews { get; set; }
        public int NegativeReviews { get; set; }
        public decimal PriceUsd { get; set; }
        public decimal InitialPriceUsd { get; set; }
        public int DiscountPercent { get; set; }
        public string ThumbUrl { get; set; }

        public GameProfile()
        {
            Genres = new List<string>();
            Tags = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }

        public double PositiveRatio
        {
            get
            {
                int total = PositiveReviews + NegativeReviews;
                if (total <= 0)
                {
                    return 0.0;
                }
                return (double)PositiveReviews / (double)total;
            }
        }
    }

    public class RecommendationItem
    {
        public string SteamAppId { get; set; }
        public string Title { get; set; }
        public string Developer { get; set; }
        public string ThumbUrl { get; set; }
        public int MatchPercent { get; set; }
        public double RawScore { get; set; }
        public int PositivePercent { get; set; }
        public int TotalReviews { get; set; }
        public decimal PriceUsd { get; set; }
        public decimal InitialPriceUsd { get; set; }
        public int DiscountPercent { get; set; }
        public List<string> MatchedTags { get; set; }
        public string ReasonText { get; set; }

        public RecommendationItem()
        {
            MatchedTags = new List<string>();
        }
    }

    public class RecommendationResult
    {
        public List<string> TopProfileTags { get; set; }
        public List<RecommendationItem> Items { get; set; }
        public bool UsedFallbackCatalog { get; set; }
        public string StatusMessage { get; set; }

        public RecommendationResult()
        {
            TopProfileTags = new List<string>();
            Items = new List<RecommendationItem>();
        }
    }

    public enum GamePlatform
    {
        All,
        PC,
        Switch,
        Xbox,
        PlayStation,
        iOS,
        Android
    }

    public static class PlatformHelper
    {
        public static string GetDisplayName(GamePlatform platform)
        {
            switch (platform)
            {
                case GamePlatform.All: return "All Platforms";
                case GamePlatform.PC: return "PC";
                case GamePlatform.Switch: return "Nintendo Switch";
                case GamePlatform.Xbox: return "Xbox";
                case GamePlatform.PlayStation: return "PlayStation";
                case GamePlatform.iOS: return "iOS";
                case GamePlatform.Android: return "Android";
                default: return platform.ToString();
            }
        }

        public static string GetShortLabel(GamePlatform platform)
        {
            switch (platform)
            {
                case GamePlatform.All: return "All";
                case GamePlatform.PC: return "PC";
                case GamePlatform.Switch: return "Switch";
                case GamePlatform.Xbox: return "Xbox";
                case GamePlatform.PlayStation: return "PS";
                case GamePlatform.iOS: return "iOS";
                case GamePlatform.Android: return "Android";
                default: return platform.ToString();
            }
        }

        public static string GetAccentHex(GamePlatform platform)
        {
            switch (platform)
            {
                case GamePlatform.PC: return "#38BDF8";
                case GamePlatform.Switch: return "#EF4444";
                case GamePlatform.Xbox: return "#22C55E";
                case GamePlatform.PlayStation: return "#818CF8";
                case GamePlatform.iOS: return "#E2E8F0";
                case GamePlatform.Android: return "#84CC16";
                default: return "#38BDF8";
            }
        }

        public static string GetBadgeBgHex(GamePlatform platform)
        {
            switch (platform)
            {
                case GamePlatform.PC: return "#10283A";
                case GamePlatform.Switch: return "#3B1316";
                case GamePlatform.Xbox: return "#0E2A1A";
                case GamePlatform.PlayStation: return "#1E224A";
                case GamePlatform.iOS: return "#242B35";
                case GamePlatform.Android: return "#1E2F10";
                default: return "#10283A";
            }
        }

        public static string GetCountryForCurrency(string currencyCode)
        {
            if (string.IsNullOrWhiteSpace(currencyCode))
            {
                return "US";
            }
            switch (currencyCode.Trim().ToUpperInvariant())
            {
                case "TRY": return "TR";
                case "EUR": return "DE";
                case "GBP": return "GB";
                case "CAD": return "CA";
                case "AUD": return "AU";
                case "JPY": return "JP";
                case "BRL": return "BR";
                case "PLN": return "PL";
                case "CHF": return "CH";
                case "SEK": return "SE";
                case "NOK": return "NO";
                case "CNY": return "CN";
                case "KRW": return "KR";
                case "INR": return "IN";
                case "UAH": return "UA";
                default: return "US";
            }
        }

        public static bool IsAllowedStoreUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return false;
            }
            Uri parsed;
            if (!Uri.TryCreate(url, UriKind.Absolute, out parsed))
            {
                return false;
            }
            if (!string.Equals(parsed.Scheme, "https", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            string host = parsed.Host.ToLowerInvariant();
            if (host == "www.cheapshark.com" && parsed.AbsolutePath.StartsWith("/redirect", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (host == "apps.apple.com" || host == "itunes.apple.com")
            {
                return true;
            }
            if (host.EndsWith(".nintendo.co.uk", StringComparison.Ordinal) ||
                host.EndsWith(".nintendo.com", StringComparison.Ordinal) ||
                host.EndsWith(".nintendo.eu", StringComparison.Ordinal) ||
                host == "nintendo.co.uk" ||
                host == "nintendo.com")
            {
                return true;
            }
            if (host == "www.xbox.com" || host == "xbox.com" ||
                host == "www.microsoft.com" || host == "apps.microsoft.com")
            {
                return true;
            }
            if (host == "store.playstation.com")
            {
                return true;
            }
            if (host == "play.google.com")
            {
                return true;
            }
            return false;
        }
    }

    public class PlatformOffer
    {
        public GamePlatform Platform { get; set; }
        public string StoreName { get; set; }
        public string Title { get; set; }
        public decimal Price { get; set; }
        public decimal RetailPrice { get; set; }
        public string CurrencyCode { get; set; }
        public string FormattedNativePrice { get; set; }
        public decimal DiscountPercent { get; set; }
        public string StoreUrl { get; set; }
        public string ThumbUrl { get; set; }
        public string Subtitle { get; set; }
        public bool IsLinkOnly { get; set; }
        public bool IsCheapest { get; set; }
        public int RatingCount { get; set; }
        public decimal Rating { get; set; }
        public double RelevanceScore { get; set; }
        public bool IsJunkFiltered { get; set; }

        public PlatformOffer()
        {
            CurrencyCode = "USD";
            StoreName = string.Empty;
            Title = string.Empty;
            FormattedNativePrice = string.Empty;
            StoreUrl = string.Empty;
            ThumbUrl = string.Empty;
            Subtitle = string.Empty;
        }
    }

    public class GroupedGameEntry
    {
        public string CanonicalKey { get; set; }
        public string DisplayTitle { get; set; }
        public string ThumbUrl { get; set; }
        public double RelevanceScore { get; set; }
        public int MaxRatingCount { get; set; }
        public List<GamePlatform> Platforms { get; set; }
        public List<PlatformOffer> Offers { get; set; }
        public PlatformOffer BestLiveOffer { get; set; }

        public GroupedGameEntry()
        {
            CanonicalKey = string.Empty;
            DisplayTitle = string.Empty;
            ThumbUrl = string.Empty;
            Platforms = new List<GamePlatform>();
            Offers = new List<PlatformOffer>();
        }
    }

    public class PlatformSearchStatus
    {
        public GamePlatform Platform { get; set; }
        public int OfferCount { get; set; }
        public bool IsDirectLinkFallback { get; set; }
        public string Message { get; set; }
    }

    public class PlatformSearchResult
    {
        public string Query { get; set; }
        public GamePlatform RequestedPlatform { get; set; }
        public List<PlatformOffer> Offers { get; set; }
        public List<GroupedGameEntry> Games { get; set; }
        public List<PlatformOffer> FallbackLinks { get; set; }
        public List<PlatformSearchStatus> Statuses { get; set; }
        public List<GameSearchItem> PcGames { get; set; }
        public int FilteredJunkCount { get; set; }

        public PlatformSearchResult()
        {
            Offers = new List<PlatformOffer>();
            Games = new List<GroupedGameEntry>();
            FallbackLinks = new List<PlatformOffer>();
            Statuses = new List<PlatformSearchStatus>();
            PcGames = new List<GameSearchItem>();
        }
    }
}
