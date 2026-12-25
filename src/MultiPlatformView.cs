using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace GamePriceCompare
{
    public partial class MainWindow
    {
        private readonly GamePlatform[] _allPlatforms = new GamePlatform[]
        {
            GamePlatform.All,
            GamePlatform.PC,
            GamePlatform.Switch,
            GamePlatform.Xbox,
            GamePlatform.PlayStation,
            GamePlatform.iOS,
            GamePlatform.Android
        };

        private WrapPanel _platformBarPanel;
        private GamePlatform _selectedPlatform = GamePlatform.All;
        private PlatformSearchResult _lastPlatformResult;
        private GroupedGameEntry _selectedGroupedGame;
        private bool _showingPcDetailOverride;
        private int _platformRequestSeq;

        private Border BuildPlatformBar()
        {
            Border bar = new Border();
            bar.Background = BgWindow;
            bar.BorderBrush = BorderSubtle;
            bar.BorderThickness = new Thickness(0, 0, 0, 1);
            bar.Padding = new Thickness(20, 8, 20, 8);

            DockPanel dock = new DockPanel();
            dock.LastChildFill = true;

            TextBlock label = new TextBlock();
            label.Text = "PLATFORM";
            label.FontSize = 10;
            label.FontWeight = FontWeights.Bold;
            label.Foreground = TextMuted;
            label.VerticalAlignment = VerticalAlignment.Center;
            label.Margin = new Thickness(0, 0, 12, 0);
            DockPanel.SetDock(label, Dock.Left);
            dock.Children.Add(label);

            _platformBarPanel = new WrapPanel();
            _platformBarPanel.VerticalAlignment = VerticalAlignment.Center;
            RenderPlatformButtons();
            dock.Children.Add(_platformBarPanel);

            bar.Child = dock;
            return bar;
        }

        private void RenderPlatformButtons()
        {
            if (_platformBarPanel == null)
            {
                return;
            }
            _platformBarPanel.Children.Clear();

            foreach (GamePlatform platform in _allPlatforms)
            {
                GamePlatform captured = platform;
                bool active = _selectedPlatform == platform;
                string accentHex = PlatformHelper.GetAccentHex(platform);
                string bgHex = PlatformHelper.GetBadgeBgHex(platform);

                Button btn = new Button();
                btn.Content = PlatformHelper.GetDisplayName(platform);
                btn.Style = (Style)Resources["GhostButton"];
                btn.Padding = new Thickness(12, 5, 12, 5);
                btn.Margin = new Thickness(0, 0, 7, 0);
                btn.FontSize = 12;
                btn.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
                btn.BorderBrush = active ? CreateBrush(accentHex) : BorderSubtle;
                btn.Background = active ? CreateBrush(bgHex) : BgCard;
                btn.Foreground = active ? TextPrimary : TextSecondary;
                btn.Click += async delegate(object s, RoutedEventArgs args)
                {
                    await SelectPlatformAsync(captured);
                };
                _platformBarPanel.Children.Add(btn);
            }
        }

        private async Task SelectPlatformAsync(GamePlatform platform)
        {
            _selectedPlatform = platform;
            _showingPcDetailOverride = false;
            _selectedGroupedGame = null;
            RenderPlatformButtons();

            string currentQuery = (_searchBox.Text ?? string.Empty).Trim();
            if (currentQuery.Length >= 2)
            {
                await RunActiveSearchAsync(currentQuery);
            }
            else
            {
                RenderQuickStartSuggestions();
                ShowDetailEmpty(
                    "Searching on " + PlatformHelper.GetDisplayName(platform) +
                    ".\n\nEnter a game title above or pick a popular suggestion on the left.\nResults are ranked by relevance & popularity; each game's price listings are sorted lowest → highest.");
                SetStatus("Platform set to " + PlatformHelper.GetDisplayName(platform) + ".", false);
            }
        }

        private string[] GetQuickQueriesForPlatform(GamePlatform platform)
        {
            switch (platform)
            {
                case GamePlatform.Switch:
                    return new string[] { "Breath of the Wild", "Mario Kart", "Hollow Knight", "Stardew Valley", "Hades", "Metroid" };
                case GamePlatform.Xbox:
                    return new string[] { "Halo", "Forza", "Elden Ring", "Starfield", "Hollow Knight", "Minecraft" };
                case GamePlatform.PlayStation:
                    return new string[] { "Spider-Man", "God of War", "The Last of Us", "Elden Ring", "Cyberpunk 2077", "Bloodborne" };
                case GamePlatform.iOS:
                    return new string[] { "Minecraft", "Stardew Valley", "Terraria", "Balatro", "Monument Valley", "Dead Cells" };
                case GamePlatform.Android:
                    return new string[] { "Minecraft", "Stardew Valley", "Terraria", "Balatro", "Dead Cells", "Monument Valley" };
                default:
                    return _quickQueries;
            }
        }

        private async Task RunActiveSearchAsync(string rawQuery)
        {
            string query = (rawQuery ?? string.Empty).Trim();
            if (query.Length < 2)
            {
                SetStatus("Please enter at least 2 characters to search.", true);
                return;
            }

            if (_selectedPlatform == GamePlatform.PC)
            {
                _showingPcDetailOverride = false;
                _selectedGroupedGame = null;
                await RunSearchAsync(query);
                return;
            }

            await RunPlatformSearchAsync(query);
        }

        private async Task RunPlatformSearchAsync(string query)
        {
            int reqId = ++_platformRequestSeq;
            _showingPcDetailOverride = false;
            _selectedGroupedGame = null;
            SetSearchBusy(true);
            string platLabel = PlatformHelper.GetDisplayName(_selectedPlatform);
            SetStatus("Searching " + platLabel + " for \"" + query + "\"...", false);
            _resultsHeader.Text = "SEARCHING " + PlatformHelper.GetShortLabel(_selectedPlatform).ToUpperInvariant() + "...";
            ShowDetailEmpty("Searching " + platLabel + " stores for \"" + query + "\"...");

            try
            {
                PlatformSearchResult result = await _platformAggregator.SearchAsync(
                    query,
                    _selectedPlatform,
                    _selectedCurrency.Code,
                    _stores,
                    _rates);

                if (reqId != _platformRequestSeq)
                {
                    return;
                }

                _lastPlatformResult = result;
                _currentResults = result.PcGames ?? new List<GameSearchItem>();
                _currentDetail = null;
                _selectedGame = null;

                if (result.Games != null && result.Games.Count > 0)
                {
                    _selectedGroupedGame = result.Games[0];
                }

                RenderActivePlatformSidebar();
                RenderPlatformOffersView();

                string filteredNote = result.FilteredJunkCount > 0
                    ? (" (" + result.FilteredJunkCount.ToString(CultureInfo.CurrentCulture) + " irrelevant/companion app(s) filtered)")
                    : string.Empty;

                SetStatus(
                    string.Format(
                        CultureInfo.CurrentCulture,
                        "Showing {0} game(s) ranked by popularity & relevance for \"{1}\"{2}.",
                        result.Games != null ? result.Games.Count : 0,
                        query,
                        filteredNote),
                    false);
            }
            catch (Exception ex)
            {
                if (reqId != _platformRequestSeq)
                {
                    return;
                }
                _resultsHeader.Text = "SEARCH ERROR";
                ShowDetailEmpty("Unable to search " + platLabel + ".\n\nDetails: " + ex.Message);
                SetStatus("Search failed: " + ex.Message, true);
            }
            finally
            {
                if (reqId == _platformRequestSeq)
                {
                    SetSearchBusy(false);
                }
            }
        }

        private void RenderActivePlatformSidebar()
        {
            if (_selectedPlatform == GamePlatform.PC)
            {
                RenderSearchResults();
                return;
            }
            if (_lastPlatformResult == null)
            {
                RenderQuickStartSuggestions();
                return;
            }

            _resultsPanel.Children.Clear();

            int gameCount = _lastPlatformResult.Games != null ? _lastPlatformResult.Games.Count : 0;
            _resultsHeader.Text = string.Format(
                CultureInfo.CurrentCulture,
                "GAMES — MOST POPULAR ({0})",
                gameCount);

            // Re-sort offers inside each game for current currency without changing game popularity order.
            if (_lastPlatformResult.Games != null)
            {
                foreach (GroupedGameEntry entry in _lastPlatformResult.Games)
                {
                    MultiPlatformAggregator.SortAndMarkCheapest(entry.Offers, _rates, _selectedCurrency.Code);
                    entry.BestLiveOffer = entry.Offers.Count > 0 && !entry.Offers[0].IsLinkOnly ? entry.Offers[0] : null;
                }
            }

            if (gameCount > 0)
            {
                foreach (GroupedGameEntry entry in _lastPlatformResult.Games)
                {
                    GroupedGameEntry captured = entry;
                    bool isSelected = !_showingPcDetailOverride && _selectedGroupedGame != null &&
                        string.Equals(_selectedGroupedGame.CanonicalKey, entry.CanonicalKey, StringComparison.OrdinalIgnoreCase);

                    Border card = new Border();
                    card.Background = isSelected ? BgCardHover : BgCard;
                    card.BorderBrush = isSelected ? BorderHighlight : BorderSubtle;
                    card.BorderThickness = new Thickness(1);
                    card.CornerRadius = new CornerRadius(8);
                    card.Padding = new Thickness(9);
                    card.Margin = new Thickness(0, 0, 0, 8);
                    card.Cursor = Cursors.Hand;

                    Grid grid = new Grid();
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(68) });
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                    Border imgFrame = new Border();
                    imgFrame.Width = 62;
                    imgFrame.Height = 44;
                    imgFrame.CornerRadius = new CornerRadius(5);
                    imgFrame.Background = BgInput;
                    imgFrame.ClipToBounds = true;
                    imgFrame.HorizontalAlignment = HorizontalAlignment.Left;
                    imgFrame.VerticalAlignment = VerticalAlignment.Center;

                    Image thumb = new Image();
                    thumb.Stretch = Stretch.UniformToFill;
                    imgFrame.Child = thumb;
                    LoadImageAsync(thumb, entry.ThumbUrl);
                    Grid.SetColumn(imgFrame, 0);
                    grid.Children.Add(imgFrame);

                    StackPanel stack = new StackPanel();
                    stack.VerticalAlignment = VerticalAlignment.Center;
                    stack.Margin = new Thickness(4, 0, 2, 0);

                    bool isFav = _favorites.Contains(string.Empty, string.Empty, entry.DisplayTitle);
                    TextBlock t = new TextBlock();
                    t.Text = (isFav ? "★ " : string.Empty) + entry.DisplayTitle;
                    t.Foreground = TextPrimary;
                    t.FontWeight = FontWeights.SemiBold;
                    t.FontSize = 13;
                    t.TextTrimming = TextTrimming.CharacterEllipsis;
                    stack.Children.Add(t);

                    WrapPanel metaRow = new WrapPanel();
                    metaRow.Margin = new Thickness(0, 3, 0, 0);

                    if (entry.BestLiveOffer != null)
                    {
                        TextBlock p = new TextBlock();
                        p.Text = "from " + FormatOfferPrice(entry.BestLiveOffer);
                        p.Foreground = isSelected ? DealGreen : TextSecondary;
                        p.FontWeight = FontWeights.SemiBold;
                        p.FontSize = 11;
                        p.Margin = new Thickness(0, 0, 6, 0);
                        p.VerticalAlignment = VerticalAlignment.Center;
                        metaRow.Children.Add(p);
                    }

                    foreach (GamePlatform plat in entry.Platforms)
                    {
                        Border miniPill = new Border();
                        miniPill.Background = CreateBrush(PlatformHelper.GetBadgeBgHex(plat));
                        miniPill.BorderBrush = CreateBrush(PlatformHelper.GetAccentHex(plat));
                        miniPill.BorderThickness = new Thickness(1);
                        miniPill.CornerRadius = new CornerRadius(3);
                        miniPill.Padding = new Thickness(4, 0, 4, 0);
                        miniPill.Margin = new Thickness(0, 0, 3, 2);
                        miniPill.Child = new TextBlock
                        {
                            Text = PlatformHelper.GetShortLabel(plat),
                            Foreground = CreateBrush(PlatformHelper.GetAccentHex(plat)),
                            FontSize = 9,
                            FontWeight = FontWeights.Bold
                        };
                        metaRow.Children.Add(miniPill);
                    }

                    stack.Children.Add(metaRow);

                    if (entry.MaxRatingCount > 0)
                    {
                        stack.Children.Add(new TextBlock
                        {
                            Text = string.Format(CultureInfo.CurrentCulture, "{0:#,##0} store ratings", entry.MaxRatingCount),
                            Foreground = TextMuted,
                            FontSize = 10,
                            Margin = new Thickness(0, 1, 0, 0)
                        });
                    }

                    Grid.SetColumn(stack, 1);
                    grid.Children.Add(stack);

                    card.Child = grid;
                    card.MouseEnter += delegate(object s, MouseEventArgs args)
                    {
                        if (_showingPcDetailOverride || _selectedGroupedGame == null || _selectedGroupedGame.CanonicalKey != captured.CanonicalKey)
                        {
                            card.Background = BgCardHover;
                        }
                    };
                    card.MouseLeave += delegate(object s, MouseEventArgs args)
                    {
                        if (_showingPcDetailOverride || _selectedGroupedGame == null || _selectedGroupedGame.CanonicalKey != captured.CanonicalKey)
                        {
                            card.Background = BgCard;
                        }
                    };
                    card.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs args)
                    {
                        _showingPcDetailOverride = false;
                        _selectedGame = null;
                        _selectedGroupedGame = captured;
                        RenderActivePlatformSidebar();
                        RenderPlatformOffersView();
                    };
                    _resultsPanel.Children.Add(card);
                }
            }
            else
            {
                _resultsPanel.Children.Add(new TextBlock
                {
                    Text = "No direct live game matches found on " + PlatformHelper.GetDisplayName(_selectedPlatform) + ".\nUse the direct store links on the right.",
                    Foreground = TextMuted,
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(6, 6, 6, 12)
                });
            }

            // Sources checked summary
            if (_lastPlatformResult.Statuses != null && _lastPlatformResult.Statuses.Count > 0)
            {
                TextBlock statusHeading = new TextBlock();
                statusHeading.Text = "SOURCES CHECKED";
                statusHeading.FontSize = 10;
                statusHeading.FontWeight = FontWeights.Bold;
                statusHeading.Foreground = TextMuted;
                statusHeading.Margin = new Thickness(4, 10, 4, 6);
                _resultsPanel.Children.Add(statusHeading);

                WrapPanel statusWrap = new WrapPanel();
                statusWrap.Margin = new Thickness(2, 0, 2, 10);
                foreach (PlatformSearchStatus st in _lastPlatformResult.Statuses)
                {
                    string shortName = PlatformHelper.GetShortLabel(st.Platform);
                    string accent = PlatformHelper.GetAccentHex(st.Platform);
                    string bg = PlatformHelper.GetBadgeBgHex(st.Platform);
                    Border chip = new Border();
                    chip.Background = CreateBrush(bg);
                    chip.BorderBrush = st.IsDirectLinkFallback || st.OfferCount == 0 ? BorderSubtle : CreateBrush(accent);
                    chip.BorderThickness = new Thickness(1);
                    chip.CornerRadius = new CornerRadius(5);
                    chip.Padding = new Thickness(7, 3, 7, 3);
                    chip.Margin = new Thickness(0, 0, 5, 5);
                    chip.Child = new TextBlock
                    {
                        Text = shortName + ": " + st.Message,
                        Foreground = st.IsDirectLinkFallback || st.OfferCount == 0 ? TextSecondary : TextPrimary,
                        FontSize = 10,
                        FontWeight = FontWeights.SemiBold
                    };
                    statusWrap.Children.Add(chip);
                }
                _resultsPanel.Children.Add(statusWrap);
            }

            if (_lastPlatformResult.FilteredJunkCount > 0)
            {
                _resultsPanel.Children.Add(new TextBlock
                {
                    Text = string.Format(
                        CultureInfo.CurrentCulture,
                        "Filtered {0} companion/guide/unrelated app listing(s).",
                        _lastPlatformResult.FilteredJunkCount),
                    Foreground = TextMuted,
                    FontSize = 10,
                    Margin = new Thickness(4, 0, 4, 10),
                    TextWrapping = TextWrapping.Wrap
                });
            }

            // Additional PC matches drill-down in All Platforms mode
            if (_selectedPlatform == GamePlatform.All &&
                _lastPlatformResult.PcGames != null &&
                _lastPlatformResult.PcGames.Count > 1)
            {
                TextBlock pcHeading = new TextBlock();
                pcHeading.Text = "OTHER PC MATCHES";
                pcHeading.FontSize = 10;
                pcHeading.FontWeight = FontWeights.Bold;
                pcHeading.Foreground = TextMuted;
                pcHeading.Margin = new Thickness(4, 6, 4, 6);
                _resultsPanel.Children.Add(pcHeading);

                int takePc = Math.Min(_lastPlatformResult.PcGames.Count, 8);
                for (int i = 0; i < takePc; i++)
                {
                    GameSearchItem game = _lastPlatformResult.PcGames[i];
                    bool isSelected = _showingPcDetailOverride && _selectedGame != null && _selectedGame.GameId == game.GameId;
                    _resultsPanel.Children.Add(BuildPcSearchCard(game, isSelected, true));
                }
            }
        }

        private Border BuildPcSearchCard(GameSearchItem game, bool isSelected, bool switchToPcDetail)
        {
            GameSearchItem captured = game;
            decimal usdRate = _rates.GetRate(_selectedCurrency.Code);

            Border card = new Border();
            card.Background = isSelected ? BgCardHover : BgCard;
            card.BorderBrush = isSelected ? BorderHighlight : BorderSubtle;
            card.BorderThickness = new Thickness(1);
            card.CornerRadius = new CornerRadius(8);
            card.Padding = new Thickness(9);
            card.Margin = new Thickness(0, 0, 0, 8);
            card.Cursor = Cursors.Hand;

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(86) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border imgFrame = new Border();
            imgFrame.Width = 80;
            imgFrame.Height = 40;
            imgFrame.CornerRadius = new CornerRadius(4);
            imgFrame.Background = BgInput;
            imgFrame.ClipToBounds = true;
            imgFrame.HorizontalAlignment = HorizontalAlignment.Left;
            imgFrame.VerticalAlignment = VerticalAlignment.Center;

            Image thumb = new Image();
            thumb.Stretch = Stretch.UniformToFill;
            imgFrame.Child = thumb;
            LoadImageAsync(thumb, game.ThumbUrl);
            Grid.SetColumn(imgFrame, 0);
            grid.Children.Add(imgFrame);

            StackPanel textStack = new StackPanel();
            textStack.VerticalAlignment = VerticalAlignment.Center;
            textStack.Margin = new Thickness(4, 0, 2, 0);

            bool isFav = _favorites.Contains(game.GameId, game.SteamAppId, game.Title);
            TextBlock title = new TextBlock();
            title.Text = (isFav ? "★ " : string.Empty) + game.Title;
            title.Foreground = TextPrimary;
            title.FontWeight = FontWeights.SemiBold;
            title.FontSize = 13;
            title.TextTrimming = TextTrimming.CharacterEllipsis;
            textStack.Children.Add(title);

            TextBlock priceText = new TextBlock();
            priceText.Text = "PC from " + CurrencyOption.FormatMoney(game.CheapestUsd, _selectedCurrency, usdRate);
            priceText.Foreground = isSelected ? DealGreen : TextSecondary;
            priceText.FontWeight = isSelected ? FontWeights.SemiBold : FontWeights.Normal;
            priceText.FontSize = 12;
            priceText.Margin = new Thickness(0, 3, 0, 0);
            textStack.Children.Add(priceText);

            Grid.SetColumn(textStack, 1);
            grid.Children.Add(textStack);

            card.Child = grid;

            card.MouseEnter += delegate(object s, MouseEventArgs args)
            {
                if (_selectedGame == null || _selectedGame.GameId != captured.GameId)
                {
                    card.Background = BgCardHover;
                }
            };
            card.MouseLeave += delegate(object s, MouseEventArgs args)
            {
                if (_selectedGame == null || _selectedGame.GameId != captured.GameId)
                {
                    card.Background = BgCard;
                }
            };
            card.MouseLeftButtonUp += async delegate(object s, MouseButtonEventArgs args)
            {
                _selectedGame = captured;
                if (switchToPcDetail)
                {
                    _showingPcDetailOverride = true;
                    RenderActivePlatformSidebar();
                }
                else
                {
                    RenderSearchResults();
                }
                await LoadGameDetailsAsync(captured);
            };

            return card;
        }

        private void RenderPlatformOffersView()
        {
            if (_lastPlatformResult == null || _showingPcDetailOverride)
            {
                return;
            }

            _detailEmptyText.Visibility = Visibility.Collapsed;
            _detailContent.Visibility = Visibility.Visible;
            _detailContent.Children.Clear();

            GroupedGameEntry selected = _selectedGroupedGame;
            if (selected == null && _lastPlatformResult.Games != null && _lastPlatformResult.Games.Count > 0)
            {
                selected = _lastPlatformResult.Games[0];
                _selectedGroupedGame = selected;
            }

            if (selected != null)
            {
                MultiPlatformAggregator.SortAndMarkCheapest(selected.Offers, _rates, _selectedCurrency.Code);
                PlatformOffer bestLive = selected.Offers.Count > 0 && !selected.Offers[0].IsLinkOnly ? selected.Offers[0] : null;
                selected.BestLiveOffer = bestLive;

                // ===== HERO CARD FOR SELECTED GAME =====
                Border hero = new Border();
                hero.Background = BgCard;
                hero.BorderBrush = BorderSubtle;
                hero.BorderThickness = new Thickness(1);
                hero.CornerRadius = new CornerRadius(10);
                hero.Padding = new Thickness(18);
                hero.Margin = new Thickness(0, 0, 0, 18);

                Grid heroGrid = new Grid();
                heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(172) });
                heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                Border heroImgFrame = new Border();
                heroImgFrame.Width = 158;
                heroImgFrame.Height = 90;
                heroImgFrame.CornerRadius = new CornerRadius(6);
                heroImgFrame.Background = BgInput;
                heroImgFrame.ClipToBounds = true;
                heroImgFrame.HorizontalAlignment = HorizontalAlignment.Left;
                heroImgFrame.VerticalAlignment = VerticalAlignment.Center;

                Image heroImg = new Image();
                heroImg.Stretch = Stretch.UniformToFill;
                heroImgFrame.Child = heroImg;
                LoadImageAsync(heroImg, selected.ThumbUrl);
                Grid.SetColumn(heroImgFrame, 0);
                heroGrid.Children.Add(heroImgFrame);

                StackPanel heroInfo = new StackPanel();
                heroInfo.VerticalAlignment = VerticalAlignment.Center;
                heroInfo.Margin = new Thickness(4, 0, 14, 0);

                TextBlock heroTitle = new TextBlock();
                heroTitle.Text = selected.DisplayTitle;
                heroTitle.FontSize = 21;
                heroTitle.FontWeight = FontWeights.Bold;
                heroTitle.Foreground = TextPrimary;
                heroTitle.TextWrapping = TextWrapping.Wrap;
                heroInfo.Children.Add(heroTitle);

                WrapPanel stats = new WrapPanel();
                stats.Margin = new Thickness(0, 10, 0, 0);

                if (bestLive != null)
                {
                    stats.Children.Add(CreateStatBlock(
                        "BEST PRICE",
                        FormatOfferPrice(bestLive),
                        PlatformHelper.GetDisplayName(bestLive.Platform) + " • " + bestLive.StoreName,
                        DealGreen));
                }
                stats.Children.Add(CreateStatBlock(
                    "PRICE LISTINGS",
                    selected.Offers.Count.ToString(CultureInfo.CurrentCulture),
                    selected.Platforms.Count.ToString(CultureInfo.CurrentCulture) + " platform(s)",
                    AccentBlue));
                if (selected.MaxRatingCount > 0)
                {
                    stats.Children.Add(CreateStatBlock(
                        "POPULARITY",
                        selected.MaxRatingCount.ToString("#,##0", CultureInfo.CurrentCulture),
                        "store ratings",
                        BadgeAmber));
                }
                heroInfo.Children.Add(stats);
                Grid.SetColumn(heroInfo, 1);
                heroGrid.Children.Add(heroInfo);

                StackPanel actionStack = new StackPanel();
                actionStack.VerticalAlignment = VerticalAlignment.Center;

                if (bestLive != null)
                {
                    Button openBest = new Button();
                    openBest.Content = "Open Best Deal ↗";
                    openBest.Style = (Style)Resources["DealButton"];
                    openBest.Padding = new Thickness(16, 10, 16, 10);
                    string bestUrl = bestLive.StoreUrl;
                    openBest.Click += delegate(object s, RoutedEventArgs args)
                    {
                        OpenDealUrl(bestUrl);
                    };
                    actionStack.Children.Add(openBest);
                }

                bool isFav = _favorites.Contains(string.Empty, string.Empty, selected.DisplayTitle);
                Button favBtn = new Button();
                favBtn.Content = isFav ? "★ In Favorites" : "☆ Add Favorite";
                favBtn.Style = (Style)Resources["GhostButton"];
                favBtn.Margin = new Thickness(0, 8, 0, 0);
                favBtn.Padding = new Thickness(12, 6, 12, 6);
                favBtn.Foreground = isFav ? BadgeAmber : TextPrimary;
                favBtn.BorderBrush = isFav ? BadgeAmber : BorderSubtle;
                favBtn.Click += delegate(object s, RoutedEventArgs args)
                {
                    ToggleFavorite(string.Empty, string.Empty, selected.DisplayTitle, selected.ThumbUrl);
                    RenderActivePlatformSidebar();
                    RenderPlatformOffersView();
                };
                actionStack.Children.Add(favBtn);

                Grid.SetColumn(actionStack, 2);
                heroGrid.Children.Add(actionStack);

                hero.Child = heroGrid;
                _detailContent.Children.Add(hero);

                // ===== PRICE LISTING SECTION HEADER (LOWEST -> HIGHEST) =====
                Grid secGrid = new Grid();
                secGrid.Margin = new Thickness(4, 0, 4, 8);
                secGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                secGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                secGrid.Children.Add(new TextBlock
                {
                    Text = "PRICE LISTINGS (LOWEST → HIGHEST)",
                    FontSize = 11,
                    FontWeight = FontWeights.Bold,
                    Foreground = TextSecondary
                });

                TextBlock fxNote = new TextBlock
                {
                    Text = "Converted to " + _selectedCurrency.Code + " • Regional checkout may vary",
                    FontSize = 11,
                    Foreground = TextMuted
                };
                Grid.SetColumn(fxNote, 1);
                secGrid.Children.Add(fxNote);
                _detailContent.Children.Add(secGrid);

                for (int i = 0; i < selected.Offers.Count; i++)
                {
                    _detailContent.Children.Add(BuildOfferRowCard(selected.Offers[i], i + 1));
                }
            }
            else
            {
                Border emptyCard = new Border();
                emptyCard.Background = BgCard;
                emptyCard.BorderBrush = BorderSubtle;
                emptyCard.BorderThickness = new Thickness(1);
                emptyCard.CornerRadius = new CornerRadius(10);
                emptyCard.Padding = new Thickness(20);
                emptyCard.Margin = new Thickness(0, 0, 0, 18);
                emptyCard.Child = new TextBlock
                {
                    Text = "No verified live listings matched \"" + _lastPlatformResult.Query + "\" on " +
                           PlatformHelper.GetDisplayName(_lastPlatformResult.RequestedPlatform) +
                           ". Check the official store links below or try a shorter title.",
                    Foreground = TextSecondary,
                    FontSize = 13,
                    TextWrapping = TextWrapping.Wrap
                };
                _detailContent.Children.Add(emptyCard);
            }

            // ===== DIRECT STORE FALLBACK LINKS =====
            if (_lastPlatformResult.FallbackLinks != null && _lastPlatformResult.FallbackLinks.Count > 0)
            {
                _detailContent.Children.Add(new TextBlock
                {
                    Text = "CHECK OTHER STORES DIRECTLY",
                    FontSize = 11,
                    FontWeight = FontWeights.Bold,
                    Foreground = TextMuted,
                    Margin = new Thickness(4, 16, 4, 8)
                });

                foreach (PlatformOffer fb in _lastPlatformResult.FallbackLinks)
                {
                    _detailContent.Children.Add(BuildOfferRowCard(fb, 0));
                }
            }
        }

        private Border BuildOfferRowCard(PlatformOffer offer, int rank)
        {
            PlatformOffer captured = offer;
            string platHex = PlatformHelper.GetAccentHex(offer.Platform);
            string platBg = PlatformHelper.GetBadgeBgHex(offer.Platform);

            Border row = new Border();
            row.Background = offer.IsCheapest ? DealGreenBg : BgCard;
            row.BorderBrush = offer.IsCheapest ? DealGreen : BorderSubtle;
            row.BorderThickness = new Thickness(1);
            row.CornerRadius = new CornerRadius(8);
            row.Padding = new Thickness(14, 11, 14, 11);
            row.Margin = new Thickness(0, 0, 0, 8);

            Grid rowGrid = new Grid();
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(rank > 0 ? 48 : 10) });
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(145) });
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            if (rank > 0)
            {
                TextBlock rankText = new TextBlock();
                rankText.Text = "#" + rank.ToString(CultureInfo.CurrentCulture);
                rankText.FontWeight = FontWeights.Bold;
                rankText.FontSize = 14;
                rankText.Foreground = offer.IsCheapest ? DealGreen : TextMuted;
                rankText.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(rankText, 0);
                rowGrid.Children.Add(rankText);
            }

            StackPanel info = new StackPanel();
            info.VerticalAlignment = VerticalAlignment.Center;
            info.Margin = new Thickness(2, 0, 12, 0);

            WrapPanel titleRow = new WrapPanel();
            TextBlock storeTitle = new TextBlock();
            storeTitle.Text = offer.IsLinkOnly ? offer.Title : offer.StoreName;
            storeTitle.Foreground = TextPrimary;
            storeTitle.FontWeight = FontWeights.SemiBold;
            storeTitle.FontSize = 14;
            storeTitle.VerticalAlignment = VerticalAlignment.Center;
            titleRow.Children.Add(storeTitle);

            titleRow.Children.Add(CreatePill(
                PlatformHelper.GetShortLabel(offer.Platform).ToUpperInvariant(),
                CreateBrush(platHex),
                platBg));

            if (offer.IsCheapest)
            {
                titleRow.Children.Add(CreatePill("BEST", DealGreen, "#0B2416"));
            }
            if (offer.IsLinkOnly)
            {
                titleRow.Children.Add(CreatePill("STORE LINK", BadgeAmber, "#2B1E05"));
            }
            info.Children.Add(titleRow);

            string subText = offer.IsLinkOnly
                ? offer.Subtitle
                : (string.IsNullOrWhiteSpace(offer.Subtitle) ? offer.Title : (offer.Title + "  •  " + offer.Subtitle));
            TextBlock sub = new TextBlock();
            sub.Text = subText;
            sub.Foreground = TextSecondary;
            sub.FontSize = 11;
            sub.Margin = new Thickness(0, 3, 0, 0);
            sub.TextTrimming = TextTrimming.CharacterEllipsis;
            info.Children.Add(sub);

            Grid.SetColumn(info, 1);
            rowGrid.Children.Add(info);

            StackPanel priceStack = new StackPanel();
            priceStack.VerticalAlignment = VerticalAlignment.Center;
            priceStack.HorizontalAlignment = HorizontalAlignment.Right;
            priceStack.Margin = new Thickness(0, 0, 14, 0);

            if (offer.IsLinkOnly)
            {
                priceStack.Children.Add(new TextBlock
                {
                    Text = "Open store",
                    Foreground = BadgeAmber,
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Right
                });
            }
            else
            {
                TextBlock mainPrice = new TextBlock();
                mainPrice.Text = FormatOfferPrice(offer);
                mainPrice.Foreground = offer.IsCheapest || offer.Price <= 0m ? DealGreen : TextPrimary;
                mainPrice.FontWeight = FontWeights.Bold;
                mainPrice.FontSize = 16;
                mainPrice.HorizontalAlignment = HorizontalAlignment.Right;
                priceStack.Children.Add(mainPrice);

                if (offer.DiscountPercent >= 1m)
                {
                    Border discBadge = new Border();
                    discBadge.Background = DealGreen;
                    discBadge.CornerRadius = new CornerRadius(4);
                    discBadge.Padding = new Thickness(6, 1, 6, 1);
                    discBadge.HorizontalAlignment = HorizontalAlignment.Right;
                    discBadge.Margin = new Thickness(0, 2, 0, 0);
                    discBadge.Child = new TextBlock
                    {
                        Text = "-" + offer.DiscountPercent.ToString("0", CultureInfo.CurrentCulture) + "%",
                        Foreground = CreateBrush("#052E16"),
                        FontWeight = FontWeights.Bold,
                        FontSize = 10
                    };
                    priceStack.Children.Add(discBadge);
                }
                else if (!string.Equals(offer.CurrencyCode, _selectedCurrency.Code, StringComparison.OrdinalIgnoreCase) && offer.Price > 0m)
                {
                    TextBlock nativeText = new TextBlock();
                    nativeText.Text = string.IsNullOrWhiteSpace(offer.FormattedNativePrice)
                        ? string.Format(CultureInfo.InvariantCulture, "{0:0.00} {1}", offer.Price, offer.CurrencyCode)
                        : (offer.FormattedNativePrice + " " + offer.CurrencyCode);
                    nativeText.Foreground = TextMuted;
                    nativeText.FontSize = 10;
                    nativeText.HorizontalAlignment = HorizontalAlignment.Right;
                    priceStack.Children.Add(nativeText);
                }
            }
            Grid.SetColumn(priceStack, 2);
            rowGrid.Children.Add(priceStack);

            Button openBtn = new Button();
            openBtn.Content = offer.IsLinkOnly ? "Search Store ↗" : "Open Store ↗";
            openBtn.Style = offer.IsCheapest
                ? (Style)Resources["DealButton"]
                : (Style)Resources["GhostButton"];
            openBtn.MinWidth = 112;
            openBtn.Click += delegate(object s, RoutedEventArgs args)
            {
                OpenDealUrl(captured.StoreUrl);
            };
            Grid.SetColumn(openBtn, 3);
            rowGrid.Children.Add(openBtn);

            row.Child = rowGrid;
            return row;
        }

        private string FormatOfferPrice(PlatformOffer offer)
        {
            if (offer.Price <= 0m)
            {
                return "Free";
            }
            decimal converted = _rates.Convert(offer.Price, offer.CurrencyCode, _selectedCurrency.Code);
            return FormatCurrencyDirect(converted, _selectedCurrency);
        }

        private static string FormatCurrencyDirect(decimal converted, CurrencyOption currency)
        {
            string format = currency.Decimals == 0 ? "#,##0" : "#,##0.00";
            string number = Math.Round(converted, currency.Decimals).ToString(format, CultureInfo.CurrentCulture);
            if (currency.SymbolAfter)
            {
                return number + (currency.Symbol.StartsWith(" ") ? currency.Symbol : " " + currency.Symbol);
            }
            return currency.Symbol + number;
        }
    }
}
