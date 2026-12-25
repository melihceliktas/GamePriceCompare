using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace GamePriceCompare
{
    public class FavoritesStore
    {
        private readonly string _filePath;
        private readonly List<FavoriteGame> _items;
        private readonly JavaScriptSerializer _serializer;

        public FavoritesStore()
            : this(GetDefaultFilePath())
        {
        }

        public FavoritesStore(string filePath)
        {
            _filePath = filePath;
            _items = new List<FavoriteGame>();
            _serializer = new JavaScriptSerializer();
            Load();
        }

        public string FilePath
        {
            get { return _filePath; }
        }

        public List<FavoriteGame> GetAll()
        {
            return new List<FavoriteGame>(_items);
        }

        public int Count
        {
            get { return _items.Count; }
        }

        public bool Contains(string gameId, string steamAppId, string title)
        {
            return FindIndex(gameId, steamAppId, title) >= 0;
        }

        public bool Add(FavoriteGame favorite)
        {
            if (favorite == null || string.IsNullOrWhiteSpace(favorite.Title))
            {
                return false;
            }
            if (FindIndex(favorite.GameId, favorite.SteamAppId, favorite.Title) >= 0)
            {
                return false;
            }
            if (favorite.AddedUtc == DateTime.MinValue)
            {
                favorite.AddedUtc = DateTime.UtcNow;
            }
            _items.Add(favorite);
            Save();
            return true;
        }

        public bool Remove(string gameId, string steamAppId, string title)
        {
            int idx = FindIndex(gameId, steamAppId, title);
            if (idx < 0)
            {
                return false;
            }
            _items.RemoveAt(idx);
            Save();
            return true;
        }

        public void Clear()
        {
            _items.Clear();
            Save();
        }

        private int FindIndex(string gameId, string steamAppId, string title)
        {
            string normTitle = NormalizeTitle(title);
            for (int i = 0; i < _items.Count; i++)
            {
                FavoriteGame f = _items[i];
                if (!string.IsNullOrWhiteSpace(gameId) &&
                    !string.IsNullOrWhiteSpace(f.GameId) &&
                    string.Equals(f.GameId, gameId, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
                if (!string.IsNullOrWhiteSpace(steamAppId) &&
                    !string.IsNullOrWhiteSpace(f.SteamAppId) &&
                    string.Equals(f.SteamAppId, steamAppId, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
                if (!string.IsNullOrEmpty(normTitle) &&
                    NormalizeTitle(f.Title) == normTitle)
                {
                    return i;
                }
            }
            return -1;
        }

        private void Load()
        {
            _items.Clear();
            try
            {
                if (string.IsNullOrWhiteSpace(_filePath) || !File.Exists(_filePath))
                {
                    return;
                }
                string json = File.ReadAllText(_filePath, Encoding.UTF8);
                IList list = _serializer.DeserializeObject(json) as IList;
                if (list == null)
                {
                    return;
                }
                foreach (object obj in list)
                {
                    Dictionary<string, object> dict = obj as Dictionary<string, object>;
                    if (dict == null)
                    {
                        continue;
                    }
                    string title = JsonHelper.GetString(dict, "title");
                    if (string.IsNullOrWhiteSpace(title))
                    {
                        continue;
                    }
                    FavoriteGame fav = new FavoriteGame();
                    fav.GameId = JsonHelper.GetString(dict, "gameId");
                    fav.SteamAppId = JsonHelper.GetString(dict, "steamAppId");
                    fav.Title = title;
                    fav.ThumbUrl = JsonHelper.GetString(dict, "thumbUrl");
                    string addedStr = JsonHelper.GetString(dict, "addedUtc");
                    DateTime added;
                    if (!string.IsNullOrWhiteSpace(addedStr) &&
                        DateTime.TryParse(addedStr, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out added))
                    {
                        fav.AddedUtc = added;
                    }
                    _items.Add(fav);
                }
            }
            catch
            {
                // Ignore corrupt local file rather than crashing on startup.
            }
        }

        private void Save()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_filePath))
                {
                    return;
                }
                string dir = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrWhiteSpace(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                List<Dictionary<string, object>> payload = new List<Dictionary<string, object>>();
                foreach (FavoriteGame fav in _items)
                {
                    Dictionary<string, object> row = new Dictionary<string, object>();
                    row["gameId"] = fav.GameId ?? string.Empty;
                    row["steamAppId"] = fav.SteamAppId ?? string.Empty;
                    row["title"] = fav.Title ?? string.Empty;
                    row["thumbUrl"] = fav.ThumbUrl ?? string.Empty;
                    row["addedUtc"] = fav.AddedUtc.ToString("o", CultureInfo.InvariantCulture);
                    payload.Add(row);
                }
                string json = _serializer.Serialize(payload);
                File.WriteAllText(_filePath, json, Encoding.UTF8);
            }
            catch
            {
                // Non-fatal; favorites remain available in memory for this session.
            }
        }

        public static string GetDefaultFilePath()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(Path.Combine(appData, "GamePriceCompare"), "favorites.json");
        }

        public static string NormalizeTitle(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return string.Empty;
            }
            StringBuilder sb = new StringBuilder();
            string lower = title.ToLowerInvariant();
            for (int i = 0; i < lower.Length; i++)
            {
                char ch = lower[i];
                if ((ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9'))
                {
                    sb.Append(ch);
                }
            }
            return sb.ToString();
        }
    }
}
