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
        private const string FilterAll = "ALL";
        private const string FilterOnSale = "SALE";
        private const string FilterBudget = "BUDGET";
        private const string FilterTopRated = "RATED";

        private TextBox _favSearchBox;
        private Button _favSearchButton;
        private StackPanel _favSearchResultsPanel;
        private Border _favSearchResultsBorder;
        private TextBlock _favHeaderText;
        private Button _favClearButton;
        private StackPanel _favListPanel;
        private WrapPanel _tasteTagsPanel;
        private TextBlock _tasteEmptyText;

        private Button _findRecsButton;
        private TextBlock _recSubtitleText;
        private StackPanel _recFilterPanel;
        private TextBlock _recEmptyText;
        private StackPanel _recListPanel;

        private RecommendationResult _lastRecResult;
        private string _activeRecFilter = FilterAll;
        private bool _isRecommending;

        private readonly string[] _starterFavorites = new string[]
        {
            "Hollow Knight",
            "ELDEN RING",
            "Baldur's Gate 3",
            "Stardew Valley",
            "Hades",
            "Cyberpunk 2077"
        };

        private Border CreateNavTab(string label, out TextBlock textBlock)
        {
            Border tab = new Border();
            tab.Padding = new Thickness(14, 11, 14, 9);
            tab.BorderThickness = new Thickness(0, 0, 0, 2);
            tab.BorderBrush = Brushes.Transparent;
            tab.Background = Brushes.Transparent;
            tab.Cursor = Cursors.Hand;

            textBlock = new TextBlock();
            textBlock.Text = label;
            textBlock.FontSize = 13;
            textBlock.FontWeight = FontWeights.SemiBold;
            textBlock.Foreground = TextSecondary;
            tab.Child = textBlock;
            return tab;
        }

        private void SwitchToCompareTab()
        {
            _showingRecommendations = false;
            _compareViewGrid.Visibility = Visibility.Visible;
            _recommendationsViewGrid.Visibility = Visibility.Collapsed;
            UpdateTabVisuals();
        }

        private void SwitchToRecommendationsTab()
        {
            _showingRecommendations = true;
            _compareViewGrid.Visibility = Visibility.Collapsed;
            _recommendationsViewGrid.Visibility = Visibility.Visible;
            UpdateTabVisuals();
            RenderFavoritesList();
            RenderRecommendationsList();
        }

        private void UpdateTabVisuals()
        {
            if (_tabCompareBorder == null || _tabRecommendBorder == null)
            {
                return;
            }
            if (_showingRecommendations)
            {
                _tabCompareBorder.BorderBrush = Brushes.Transparent;
                _tabCompareText.Foreground = TextSecondary;
                _tabRecommendBorder.BorderBrush = AccentBlue;
                _tabRecommendText.Foreground = TextPrimary;
            }
            else
            {
                _tabCompareBorder.BorderBrush = AccentBlue;
                _tabCompareText.Foreground = TextPrimary;
                _tabRecommendBorder.BorderBrush = Brushes.Transparent;
                _tabRecommendText.Foreground = TextSecondary;
            }
        }

        private void UpdateFavoriteTabCount()
        {
            if (_tabRecommendText != null)
            {
                int count = _favorites.Count;
                _tabRecommendText.Text = count > 0
                    ? ("★ Recommendations (" + count.ToString(CultureInfo.CurrentCulture) + ")")
                    : "★ Recommendations";
            }
            if (_favHeaderText != null)
            {
                _favHeaderText.Text = string.Format(
                    CultureInfo.CurrentCulture,
                    "MY FAVORITES ({0})",
                    _favorites.Count);
            }
            if (_favClearButton != null)
            {
                _favClearButton.Visibility = _favorites.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void ToggleFavorite(string gameId, string steamAppId, string title, string thumbUrl)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return;
            }
            if (_favorites.Contains(gameId, steamAppId, title))
            {
                _favorites.Remove(gameId, steamAppId, title);
                SetStatus("Removed \"" + title + "\" from favorites.", false);
            }
            else
            {
                FavoriteGame fav = new FavoriteGame();
                fav.GameId = gameId;
                fav.SteamAppId = steamAppId;
                fav.Title = title;
                fav.ThumbUrl = thumbUrl;
                _favorites.Add(fav);
                SetStatus("Added \"" + title + "\" to favorites!", false);
            }
            UpdateFavoriteTabCount();
            RenderFavoritesList();
            RenderRecommendationsList();
        }

        private Grid BuildRecommendationsView()
        {
            Grid recGrid = new Grid();
            recGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(365) });
            recGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // ===== LEFT COLUMN: FAVORITES & TASTE PROFILE =====
            Border leftPanel = new Border();
            leftPanel.Background = BgSurface;
            leftPanel.BorderBrush = BorderSubtle;
            leftPanel.BorderThickness = new Thickness(0, 0, 1, 0);

            Grid leftGrid = new Grid();
            leftGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Header
            leftGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Add favorite search
            leftGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Favorites list
            leftGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Taste profile

            // Header
            Border headerBorder = new Border();
            headerBorder.Padding = new Thickness(16, 12, 16, 10);
            headerBorder.BorderBrush = BorderSubtle;
            headerBorder.BorderThickness = new Thickness(0, 0, 0, 1);

            Grid headerRow = new Grid();
            headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _favHeaderText = new TextBlock();
            _favHeaderText.Text = "MY FAVORITES (0)";
            _favHeaderText.FontSize = 11;
            _favHeaderText.FontWeight = FontWeights.Bold;
            _favHeaderText.Foreground = TextSecondary;
            _favHeaderText.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(_favHeaderText, 0);
            headerRow.Children.Add(_favHeaderText);

            _favClearButton = new Button();
            _favClearButton.Content = "Clear All";
            _favClearButton.Style = (Style)Resources["GhostButton"];
            _favClearButton.FontSize = 11;
            _favClearButton.Padding = new Thickness(8, 3, 8, 3);
            _favClearButton.Visibility = Visibility.Collapsed;
            _favClearButton.Click += delegate(object s, RoutedEventArgs args)
            {
                _favorites.Clear();
                _lastRecResult = null;
                UpdateFavoriteTabCount();
                RenderFavoritesList();
                RenderTasteProfile();
                RenderRecommendationsList();
                SetStatus("Cleared all favorites.", false);
            };
            Grid.SetColumn(_favClearButton, 1);
            headerRow.Children.Add(_favClearButton);

            headerBorder.Child = headerRow;
            Grid.SetRow(headerBorder, 0);
            leftGrid.Children.Add(headerBorder);

            // Add favorite search box + inline dropdown results
            StackPanel addBoxStack = new StackPanel();
            addBoxStack.Margin = new Thickness(12, 12, 12, 6);

            Grid addRow = new Grid();
            addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border favInputBorder = new Border();
            favInputBorder.Background = BgInput;
            favInputBorder.BorderBrush = BorderSubtle;
            favInputBorder.BorderThickness = new Thickness(1);
            favInputBorder.CornerRadius = new CornerRadius(6);
            favInputBorder.Margin = new Thickness(0, 0, 6, 0);

            _favSearchBox = new TextBox();
            _favSearchBox.Background = Brushes.Transparent;
            _favSearchBox.Foreground = TextPrimary;
            _favSearchBox.CaretBrush = AccentBlue;
            _favSearchBox.BorderThickness = new Thickness(0);
            _favSearchBox.FontSize = 13;
            _favSearchBox.Padding = new Thickness(10, 7, 10, 7);
            _favSearchBox.ToolTip = "Search a game you love to add it to Favorites";
            _favSearchBox.KeyDown += FavSearchBox_KeyDown;
            favInputBorder.Child = _favSearchBox;
            Grid.SetColumn(favInputBorder, 0);
            addRow.Children.Add(favInputBorder);

            _favSearchButton = new Button();
            _favSearchButton.Content = "+ Find";
            _favSearchButton.Style = (Style)Resources["PrimaryButton"];
            _favSearchButton.Padding = new Thickness(12, 7, 12, 7);
            _favSearchButton.FontSize = 12;
            _favSearchButton.Click += FavSearchButton_Click;
            Grid.SetColumn(_favSearchButton, 1);
            addRow.Children.Add(_favSearchButton);

            addBoxStack.Children.Add(addRow);

            TextBlock addHint = new TextBlock();
            addHint.Text = "Type a game you love and click + Find";
            addHint.Foreground = TextMuted;
            addHint.FontSize = 11;
            addHint.Margin = new Thickness(2, 4, 2, 0);
            addBoxStack.Children.Add(addHint);

            _favSearchResultsBorder = new Border();
            _favSearchResultsBorder.Background = BgCard;
            _favSearchResultsBorder.BorderBrush = BorderHighlight;
            _favSearchResultsBorder.BorderThickness = new Thickness(1);
            _favSearchResultsBorder.CornerRadius = new CornerRadius(6);
            _favSearchResultsBorder.Padding = new Thickness(6);
            _favSearchResultsBorder.Margin = new Thickness(0, 8, 0, 0);
            _favSearchResultsBorder.Visibility = Visibility.Collapsed;

            _favSearchResultsPanel = new StackPanel();
            _favSearchResultsBorder.Child = _favSearchResultsPanel;
            addBoxStack.Children.Add(_favSearchResultsBorder);

            Grid.SetRow(addBoxStack, 1);
            leftGrid.Children.Add(addBoxStack);

            // Saved favorites list
            ScrollViewer favScroll = new ScrollViewer();
            favScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            favScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            favScroll.Padding = new Thickness(10, 6, 10, 10);

            _favListPanel = new StackPanel();
            favScroll.Content = _favListPanel;
            Grid.SetRow(favScroll, 2);
            leftGrid.Children.Add(favScroll);

            // Taste Profile footer card
            Border tasteCard = new Border();
            tasteCard.Background = BgInput;
            tasteCard.BorderBrush = BorderSubtle;
            tasteCard.BorderThickness = new Thickness(0, 1, 0, 0);
            tasteCard.Padding = new Thickness(14, 10, 14, 12);

            StackPanel tasteStack = new StackPanel();
            TextBlock tasteTitle = new TextBlock();
            tasteTitle.Text = "YOUR TASTE PROFILE";
            tasteTitle.FontSize = 10;
            tasteTitle.FontWeight = FontWeights.Bold;
            tasteTitle.Foreground = TextMuted;
            tasteTitle.Margin = new Thickness(0, 0, 0, 6);
            tasteStack.Children.Add(tasteTitle);

            _tasteEmptyText = new TextBlock();
            _tasteEmptyText.Text = "Click \"Find Recommendations\" to analyze your favorite tags & genres.";
            _tasteEmptyText.FontSize = 11;
            _tasteEmptyText.Foreground = TextSecondary;
            _tasteEmptyText.TextWrapping = TextWrapping.Wrap;
            tasteStack.Children.Add(_tasteEmptyText);

            _tasteTagsPanel = new WrapPanel();
            _tasteTagsPanel.Visibility = Visibility.Collapsed;
            tasteStack.Children.Add(_tasteTagsPanel);

            tasteCard.Child = tasteStack;
            Grid.SetRow(tasteCard, 3);
            leftGrid.Children.Add(tasteCard);

            leftPanel.Child = leftGrid;
            Grid.SetColumn(leftPanel, 0);
            recGrid.Children.Add(leftPanel);

            // ===== RIGHT COLUMN: RECOMMENDATIONS =====
            ScrollViewer rightScroll = new ScrollViewer();
            rightScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            rightScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            rightScroll.Padding = new Thickness(24, 20, 24, 24);

            StackPanel rightStack = new StackPanel();

            // Hero banner
            Border hero = new Border();
            hero.Background = BgCard;
            hero.BorderBrush = BorderSubtle;
            hero.BorderThickness = new Thickness(1);
            hero.CornerRadius = new CornerRadius(10);
            hero.Padding = new Thickness(20, 16, 20, 16);
            hero.Margin = new Thickness(0, 0, 0, 16);

            Grid heroGrid = new Grid();
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel heroText = new StackPanel();
            heroText.VerticalAlignment = VerticalAlignment.Center;
            heroText.Margin = new Thickness(0, 0, 16, 0);

            TextBlock heroTitle = new TextBlock();
            heroTitle.Text = "Recommended For You";
            heroTitle.FontSize = 21;
            heroTitle.FontWeight = FontWeights.Bold;
            heroTitle.Foreground = TextPrimary;
            heroText.Children.Add(heroTitle);

            _recSubtitleText = new TextBlock();
            _recSubtitleText.Text = "Add games you love on the left (or star them in Price Compare), then generate tailored picks based on tags, genres, developers & player reviews.";
            _recSubtitleText.FontSize = 12;
            _recSubtitleText.Foreground = TextSecondary;
            _recSubtitleText.TextWrapping = TextWrapping.Wrap;
            _recSubtitleText.Margin = new Thickness(0, 4, 0, 0);
            heroText.Children.Add(_recSubtitleText);

            Grid.SetColumn(heroText, 0);
            heroGrid.Children.Add(heroText);

            _findRecsButton = new Button();
            _findRecsButton.Content = "Find Recommendations";
            _findRecsButton.Style = (Style)Resources["DealButton"];
            _findRecsButton.Padding = new Thickness(18, 10, 18, 10);
            _findRecsButton.FontSize = 13;
            _findRecsButton.VerticalAlignment = VerticalAlignment.Center;
            _findRecsButton.Click += FindRecsButton_Click;
            Grid.SetColumn(_findRecsButton, 1);
            heroGrid.Children.Add(_findRecsButton);

            hero.Child = heroGrid;
            rightStack.Children.Add(hero);

            // Filter bar
            _recFilterPanel = new StackPanel();
            _recFilterPanel.Orientation = Orientation.Horizontal;
            _recFilterPanel.Margin = new Thickness(0, 0, 0, 14);
            _recFilterPanel.Visibility = Visibility.Collapsed;
            BuildRecFilterButtons();
            rightStack.Children.Add(_recFilterPanel);

            // Empty / status message
            _recEmptyText = new TextBlock();
            _recEmptyText.Foreground = TextSecondary;
            _recEmptyText.FontSize = 14;
            _recEmptyText.TextAlignment = TextAlignment.Center;
            _recEmptyText.HorizontalAlignment = HorizontalAlignment.Center;
            _recEmptyText.Margin = new Thickness(24, 50, 24, 24);
            _recEmptyText.TextWrapping = TextWrapping.Wrap;
            _recEmptyText.Text = "Your personalized game recommendations will appear here.\n\nStart by adding 1–3 favorite games on the left and clicking \"Find Recommendations\".";
            rightStack.Children.Add(_recEmptyText);

            // Results list
            _recListPanel = new StackPanel();
            rightStack.Children.Add(_recListPanel);

            rightScroll.Content = rightStack;
            Grid.SetColumn(rightScroll, 1);
            recGrid.Children.Add(rightScroll);

            RenderFavoritesList();
            return recGrid;
        }

        private void BuildRecFilterButtons()
        {
            _recFilterPanel.Children.Clear();
            AddRecFilterButton("All Picks", FilterAll);
            AddRecFilterButton("On Sale", FilterOnSale);
            AddRecFilterButton("Budget (< $20)", FilterBudget);
            AddRecFilterButton("90%+ Positive", FilterTopRated);
        }

        private void AddRecFilterButton(string label, string key)
        {
            bool active = _activeRecFilter == key;
            Button btn = new Button();
            btn.Content = label;
            btn.Style = (Style)Resources["GhostButton"];
            btn.Margin = new Thickness(0, 0, 8, 0);
            btn.Padding = new Thickness(12, 6, 12, 6);
            btn.FontSize = 12;
            btn.BorderBrush = active ? AccentBlue : BorderSubtle;
            btn.Background = active ? CreateBrush("#1A2F42") : BgCard;
            btn.Foreground = active ? TextPrimary : TextSecondary;
            btn.Click += delegate(object s, RoutedEventArgs args)
            {
                _activeRecFilter = key;
                BuildRecFilterButtons();
                RenderRecommendationsList();
            };
            _recFilterPanel.Children.Add(btn);
        }

        private async void FavSearchButton_Click(object sender, RoutedEventArgs e)
        {
            await SearchGamesToFavoriteAsync(_favSearchBox.Text);
        }

        private async void FavSearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                await SearchGamesToFavoriteAsync(_favSearchBox.Text);
            }
        }

        private async Task SearchGamesToFavoriteAsync(string rawQuery)
        {
            string query = (rawQuery ?? string.Empty).Trim();
            if (query.Length < 2)
            {
                SetStatus("Enter at least 2 characters to search for a favorite game.", true);
                return;
            }
            _favSearchButton.IsEnabled = false;
            SetStatus("Searching favorites candidate \"" + query + "\"...", false);

            try
            {
                List<GameSearchItem> found = await _api.SearchGamesAsync(query, 6);
                _favSearchResultsPanel.Children.Clear();

                if (found == null || found.Count == 0)
                {
                    _favSearchResultsBorder.Visibility = Visibility.Visible;
                    _favSearchResultsPanel.Children.Add(new TextBlock
                    {
                        Text = "No matches found for \"" + query + "\".",
                        Foreground = TextMuted,
                        FontSize = 12,
                        Margin = new Thickness(4)
                    });
                    return;
                }

                _favSearchResultsBorder.Visibility = Visibility.Visible;

                // Small header with close button
                Grid resHeader = new Grid();
                resHeader.Margin = new Thickness(4, 0, 2, 4);
                resHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                resHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                TextBlock rhLabel = new TextBlock();
                rhLabel.Text = "Click a game to add:";
                rhLabel.FontSize = 10;
                rhLabel.Foreground = TextMuted;
                rhLabel.VerticalAlignment = VerticalAlignment.Center;
                resHeader.Children.Add(rhLabel);

                Button closeBtn = new Button();
                closeBtn.Content = "✕";
                closeBtn.Background = Brushes.Transparent;
                closeBtn.Foreground = TextMuted;
                closeBtn.BorderThickness = new Thickness(0);
                closeBtn.Cursor = Cursors.Hand;
                closeBtn.FontSize = 11;
                closeBtn.Padding = new Thickness(4, 0, 4, 0);
                closeBtn.Click += delegate(object s, RoutedEventArgs args)
                {
                    _favSearchResultsBorder.Visibility = Visibility.Collapsed;
                };
                Grid.SetColumn(closeBtn, 1);
                resHeader.Children.Add(closeBtn);
                _favSearchResultsPanel.Children.Add(resHeader);

                foreach (GameSearchItem g in found)
                {
                    GameSearchItem captured = g;
                    bool already = _favorites.Contains(g.GameId, g.SteamAppId, g.Title);

                    Button rowBtn = new Button();
                    rowBtn.Style = (Style)Resources["GhostButton"];
                    rowBtn.HorizontalContentAlignment = HorizontalAlignment.Left;
                    rowBtn.Padding = new Thickness(8, 6, 8, 6);
                    rowBtn.Margin = new Thickness(0, 0, 0, 4);
                    rowBtn.Content = (already ? "★ " : "+ ") + g.Title;
                    rowBtn.Foreground = already ? BadgeAmber : TextPrimary;
                    rowBtn.Click += delegate(object s, RoutedEventArgs args)
                    {
                        if (!_favorites.Contains(captured.GameId, captured.SteamAppId, captured.Title))
                        {
                            FavoriteGame fav = new FavoriteGame();
                            fav.GameId = captured.GameId;
                            fav.SteamAppId = captured.SteamAppId;
                            fav.Title = captured.Title;
                            fav.ThumbUrl = captured.ThumbUrl;
                            _favorites.Add(fav);
                            UpdateFavoriteTabCount();
                            RenderFavoritesList();
                            SetStatus("Added \"" + captured.Title + "\" to favorites!", false);
                        }
                        _favSearchResultsBorder.Visibility = Visibility.Collapsed;
                        _favSearchBox.Text = string.Empty;
                    };
                    _favSearchResultsPanel.Children.Add(rowBtn);
                }

                SetStatus("Pick a game from the quick list to add it to Favorites.", false);
            }
            catch (Exception ex)
            {
                SetStatus("Favorite search failed: " + ex.Message, true);
            }
            finally
            {
                _favSearchButton.IsEnabled = true;
            }
        }

        private void RenderFavoritesList()
        {
            if (_favListPanel == null)
            {
                return;
            }
            _favListPanel.Children.Clear();
            List<FavoriteGame> favs = _favorites.GetAll();
            UpdateFavoriteTabCount();

            if (favs.Count == 0)
            {
                TextBlock emptyHint = new TextBlock();
                emptyHint.Text = "No favorites yet! Search above or quick-add a popular game:";
                emptyHint.Foreground = TextMuted;
                emptyHint.FontSize = 12;
                emptyHint.TextWrapping = TextWrapping.Wrap;
                emptyHint.Margin = new Thickness(4, 6, 4, 10);
                _favListPanel.Children.Add(emptyHint);

                List<GameProfile> catalog = RecommendationEngine.BuildFallbackCatalog();
                foreach (string title in _starterFavorites)
                {
                    string capturedTitle = title;
                    GameProfile match = catalog.Find(delegate(GameProfile p)
                    {
                        return string.Equals(p.Title, capturedTitle, StringComparison.OrdinalIgnoreCase);
                    });
                    Button quickBtn = new Button();
                    quickBtn.Content = "+ " + title;
                    quickBtn.Style = (Style)Resources["GhostButton"];
                    quickBtn.HorizontalContentAlignment = HorizontalAlignment.Left;
                    quickBtn.Padding = new Thickness(12, 9, 12, 9);
                    quickBtn.Margin = new Thickness(2, 0, 2, 7);
                    quickBtn.FontSize = 12;
                    quickBtn.Click += delegate(object s, RoutedEventArgs args)
                    {
                        FavoriteGame fav = new FavoriteGame();
                        fav.GameId = string.Empty;
                        fav.SteamAppId = match != null ? match.SteamAppId : string.Empty;
                        fav.Title = match != null ? match.Title : capturedTitle;
                        fav.ThumbUrl = match != null ? match.ThumbUrl : string.Empty;
                        _favorites.Add(fav);
                        UpdateFavoriteTabCount();
                        RenderFavoritesList();
                        SetStatus("Added \"" + fav.Title + "\" to favorites!", false);
                    };
                    _favListPanel.Children.Add(quickBtn);
                }
                return;
            }

            foreach (FavoriteGame fav in favs)
            {
                FavoriteGame captured = fav;

                Border card = new Border();
                card.Background = BgCard;
                card.BorderBrush = BorderSubtle;
                card.BorderThickness = new Thickness(1);
                card.CornerRadius = new CornerRadius(8);
                card.Padding = new Thickness(8);
                card.Margin = new Thickness(0, 0, 0, 7);

                Grid row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(68) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                Border imgFrame = new Border();
                imgFrame.Width = 62;
                imgFrame.Height = 32;
                imgFrame.CornerRadius = new CornerRadius(4);
                imgFrame.Background = BgInput;
                imgFrame.ClipToBounds = true;
                imgFrame.HorizontalAlignment = HorizontalAlignment.Left;
                imgFrame.VerticalAlignment = VerticalAlignment.Center;

                Image img = new Image();
                img.Stretch = Stretch.UniformToFill;
                imgFrame.Child = img;
                string thumbUrl = !string.IsNullOrWhiteSpace(fav.ThumbUrl)
                    ? fav.ThumbUrl
                    : (!string.IsNullOrWhiteSpace(fav.SteamAppId)
                        ? "https://cdn.cloudflare.steamstatic.com/steam/apps/" + fav.SteamAppId + "/header.jpg"
                        : string.Empty);
                LoadImageAsync(img, thumbUrl);
                Grid.SetColumn(imgFrame, 0);
                row.Children.Add(imgFrame);

                TextBlock titleText = new TextBlock();
                titleText.Text = fav.Title;
                titleText.Foreground = TextPrimary;
                titleText.FontWeight = FontWeights.SemiBold;
                titleText.FontSize = 12;
                titleText.VerticalAlignment = VerticalAlignment.Center;
                titleText.TextTrimming = TextTrimming.CharacterEllipsis;
                titleText.Margin = new Thickness(4, 0, 6, 0);
                Grid.SetColumn(titleText, 1);
                row.Children.Add(titleText);

                StackPanel btnStack = new StackPanel();
                btnStack.Orientation = Orientation.Horizontal;
                btnStack.VerticalAlignment = VerticalAlignment.Center;

                Button priceBtn = new Button();
                priceBtn.Content = "$";
                priceBtn.ToolTip = "Compare store prices";
                priceBtn.Style = (Style)Resources["GhostButton"];
                priceBtn.Padding = new Thickness(8, 3, 8, 3);
                priceBtn.Margin = new Thickness(0, 0, 4, 0);
                priceBtn.FontSize = 11;
                priceBtn.Click += async delegate(object s, RoutedEventArgs args)
                {
                    await CompareGameByTitleAsync(captured.Title);
                };
                btnStack.Children.Add(priceBtn);

                Button removeBtn = new Button();
                removeBtn.Content = "✕";
                removeBtn.ToolTip = "Remove from favorites";
                removeBtn.Style = (Style)Resources["GhostButton"];
                removeBtn.Padding = new Thickness(7, 3, 7, 3);
                removeBtn.FontSize = 11;
                removeBtn.Foreground = TextMuted;
                removeBtn.Click += delegate(object s, RoutedEventArgs args)
                {
                    _favorites.Remove(captured.GameId, captured.SteamAppId, captured.Title);
                    UpdateFavoriteTabCount();
                    RenderFavoritesList();
                    RenderRecommendationsList();
                    SetStatus("Removed \"" + captured.Title + "\" from favorites.", false);
                };
                btnStack.Children.Add(removeBtn);

                Grid.SetColumn(btnStack, 2);
                row.Children.Add(btnStack);

                card.Child = row;
                _favListPanel.Children.Add(card);
            }
        }

        private async void FindRecsButton_Click(object sender, RoutedEventArgs e)
        {
            await GenerateRecommendationsAsync();
        }

        private async Task GenerateRecommendationsAsync()
        {
            if (_isRecommending)
            {
                return;
            }
            List<FavoriteGame> favs = _favorites.GetAll();
            if (favs.Count == 0)
            {
                SetStatus("Add at least one favorite game first!", true);
                _recEmptyText.Visibility = Visibility.Visible;
                _recEmptyText.Text = "Add at least one favorite game on the left (or star one in Price Compare), then click \"Find Recommendations\".";
                return;
            }

            _isRecommending = true;
            _findRecsButton.IsEnabled = false;
            _findRecsButton.Content = "Analyzing...";
            _recListPanel.Children.Clear();
            _recFilterPanel.Visibility = Visibility.Collapsed;
            _recEmptyText.Visibility = Visibility.Visible;
            _recEmptyText.Text = "Analyzing your favorites and finding games you might love...";

            try
            {
                RecommendationResult result = await _recommender.GenerateRecommendationsAsync(
                    favs,
                    delegate(string msg)
                    {
                        Dispatcher.BeginInvoke(new Action(delegate
                        {
                            _recEmptyText.Text = msg;
                            SetStatus(msg, false);
                        }));
                    });

                _lastRecResult = result;
                _recSubtitleText.Text = result.UsedFallbackCatalog
                    ? "Using built-in curated catalog (live SteamSpy tags unavailable right now)."
                    : "Powered by SteamSpy tags, genres, developers & community review scores.";

                RenderTasteProfile();
                RenderRecommendationsList();
                SetStatus(result.StatusMessage, false);
            }
            catch (Exception ex)
            {
                _recEmptyText.Visibility = Visibility.Visible;
                _recEmptyText.Text = "Could not generate recommendations right now.\n\nDetails: " + ex.Message;
                SetStatus("Recommendation error: " + ex.Message, true);
            }
            finally
            {
                _isRecommending = false;
                _findRecsButton.IsEnabled = true;
                _findRecsButton.Content = "Find Recommendations";
            }
        }

        private void RenderTasteProfile()
        {
            if (_tasteTagsPanel == null || _tasteEmptyText == null)
            {
                return;
            }
            _tasteTagsPanel.Children.Clear();
            if (_lastRecResult == null || _lastRecResult.TopProfileTags == null || _lastRecResult.TopProfileTags.Count == 0)
            {
                _tasteTagsPanel.Visibility = Visibility.Collapsed;
                _tasteEmptyText.Visibility = Visibility.Visible;
                return;
            }

            _tasteEmptyText.Visibility = Visibility.Collapsed;
            _tasteTagsPanel.Visibility = Visibility.Visible;

            int take = Math.Min(_lastRecResult.TopProfileTags.Count, 8);
            for (int i = 0; i < take; i++)
            {
                string tag = _lastRecResult.TopProfileTags[i];
                Border chip = new Border();
                chip.Background = CreateBrush("#1A2F42");
                chip.BorderBrush = AccentBlue;
                chip.BorderThickness = new Thickness(1);
                chip.CornerRadius = new CornerRadius(10);
                chip.Padding = new Thickness(8, 3, 8, 3);
                chip.Margin = new Thickness(0, 0, 6, 6);
                chip.Child = new TextBlock
                {
                    Text = tag,
                    Foreground = TextPrimary,
                    FontSize = 11
                };
                _tasteTagsPanel.Children.Add(chip);
            }
        }

        private void RenderRecommendationsList()
        {
            if (_recListPanel == null)
            {
                return;
            }
            _recListPanel.Children.Clear();

            if (_lastRecResult == null || _lastRecResult.Items == null || _lastRecResult.Items.Count == 0)
            {
                _recFilterPanel.Visibility = Visibility.Collapsed;
                _recEmptyText.Visibility = Visibility.Visible;
                return;
            }

            _recFilterPanel.Visibility = Visibility.Visible;

            List<RecommendationItem> filtered = new List<RecommendationItem>();
            foreach (RecommendationItem item in _lastRecResult.Items)
            {
                if (_activeRecFilter == FilterOnSale && item.DiscountPercent <= 0)
                {
                    continue;
                }
                if (_activeRecFilter == FilterBudget && item.PriceUsd > 20.00m)
                {
                    continue;
                }
                if (_activeRecFilter == FilterTopRated && item.PositivePercent < 90)
                {
                    continue;
                }
                filtered.Add(item);
            }

            if (filtered.Count == 0)
            {
                _recEmptyText.Visibility = Visibility.Visible;
                _recEmptyText.Text = "No recommendations match this filter. Try selecting \"All Picks\".";
                return;
            }

            _recEmptyText.Visibility = Visibility.Collapsed;
            decimal rate = _rates.GetRate(_selectedCurrency.Code);

            foreach (RecommendationItem item in filtered)
            {
                RecommendationItem captured = item;
                bool isFav = _favorites.Contains(string.Empty, item.SteamAppId, item.Title);

                Border card = new Border();
                card.Background = BgCard;
                card.BorderBrush = item.MatchPercent >= 90 ? AccentBlue : BorderSubtle;
                card.BorderThickness = new Thickness(1);
                card.CornerRadius = new CornerRadius(10);
                card.Padding = new Thickness(14);
                card.Margin = new Thickness(0, 0, 0, 10);

                Grid row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(168) }); // Cover
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Info
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) }); // Price
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // Actions

                // Cover image
                Border imgFrame = new Border();
                imgFrame.Width = 154;
                imgFrame.Height = 72;
                imgFrame.CornerRadius = new CornerRadius(6);
                imgFrame.Background = BgInput;
                imgFrame.ClipToBounds = true;
                imgFrame.HorizontalAlignment = HorizontalAlignment.Left;
                imgFrame.VerticalAlignment = VerticalAlignment.Center;

                Image cover = new Image();
                cover.Stretch = Stretch.UniformToFill;
                imgFrame.Child = cover;
                LoadImageAsync(cover, item.ThumbUrl);
                Grid.SetColumn(imgFrame, 0);
                row.Children.Add(imgFrame);

                // Info stack
                StackPanel info = new StackPanel();
                info.VerticalAlignment = VerticalAlignment.Center;
                info.Margin = new Thickness(2, 0, 14, 0);

                WrapPanel titleRow = new WrapPanel();
                TextBlock titleText = new TextBlock();
                titleText.Text = item.Title;
                titleText.FontSize = 16;
                titleText.FontWeight = FontWeights.Bold;
                titleText.Foreground = TextPrimary;
                titleText.VerticalAlignment = VerticalAlignment.Center;
                titleRow.Children.Add(titleText);

                Brush matchColor = item.MatchPercent >= 88 ? DealGreen : AccentBlue;
                string matchBg = item.MatchPercent >= 88 ? "#0B2416" : "#10283A";
                titleRow.Children.Add(CreatePill(item.MatchPercent.ToString(CultureInfo.CurrentCulture) + "% MATCH", matchColor, matchBg));
                info.Children.Add(titleRow);

                if (!string.IsNullOrWhiteSpace(item.Developer))
                {
                    TextBlock devText = new TextBlock();
                    devText.Text = "by " + item.Developer;
                    devText.FontSize = 11;
                    devText.Foreground = TextMuted;
                    devText.Margin = new Thickness(0, 2, 0, 0);
                    info.Children.Add(devText);
                }

                if (!string.IsNullOrWhiteSpace(item.ReasonText))
                {
                    TextBlock reasonText = new TextBlock();
                    reasonText.Text = item.ReasonText;
                    reasonText.FontSize = 12;
                    reasonText.Foreground = TextSecondary;
                    reasonText.TextWrapping = TextWrapping.Wrap;
                    reasonText.Margin = new Thickness(0, 5, 0, 0);
                    info.Children.Add(reasonText);
                }

                Grid.SetColumn(info, 1);
                row.Children.Add(info);

                // Price column
                StackPanel priceStack = new StackPanel();
                priceStack.VerticalAlignment = VerticalAlignment.Center;
                priceStack.HorizontalAlignment = HorizontalAlignment.Right;
                priceStack.Margin = new Thickness(0, 0, 14, 0);

                TextBlock priceText = new TextBlock();
                priceText.Text = item.PriceUsd <= 0m
                    ? "Free"
                    : CurrencyOption.FormatMoney(item.PriceUsd, _selectedCurrency, rate);
                priceText.FontSize = 15;
                priceText.FontWeight = FontWeights.Bold;
                priceText.Foreground = item.PriceUsd <= 0m || item.DiscountPercent > 0 ? DealGreen : TextPrimary;
                priceText.HorizontalAlignment = HorizontalAlignment.Right;
                priceStack.Children.Add(priceText);

                if (item.DiscountPercent > 0)
                {
                    Border discBadge = new Border();
                    discBadge.Background = DealGreen;
                    discBadge.CornerRadius = new CornerRadius(4);
                    discBadge.Padding = new Thickness(6, 1, 6, 1);
                    discBadge.HorizontalAlignment = HorizontalAlignment.Right;
                    discBadge.Margin = new Thickness(0, 3, 0, 0);
                    discBadge.Child = new TextBlock
                    {
                        Text = "-" + item.DiscountPercent.ToString(CultureInfo.CurrentCulture) + "%",
                        Foreground = CreateBrush("#052E16"),
                        FontWeight = FontWeights.Bold,
                        FontSize = 10
                    };
                    priceStack.Children.Add(discBadge);
                }
                else
                {
                    TextBlock steamNote = new TextBlock();
                    steamNote.Text = "Steam ref.";
                    steamNote.FontSize = 10;
                    steamNote.Foreground = TextMuted;
                    steamNote.HorizontalAlignment = HorizontalAlignment.Right;
                    priceStack.Children.Add(steamNote);
                }

                Grid.SetColumn(priceStack, 2);
                row.Children.Add(priceStack);

                // Action buttons
                StackPanel actions = new StackPanel();
                actions.VerticalAlignment = VerticalAlignment.Center;

                Button compareBtn = new Button();
                compareBtn.Content = "Compare Prices →";
                compareBtn.Style = (Style)Resources["PrimaryButton"];
                compareBtn.Padding = new Thickness(12, 7, 12, 7);
                compareBtn.FontSize = 12;
                compareBtn.Click += async delegate(object s, RoutedEventArgs args)
                {
                    await CompareGameByTitleAsync(captured.Title);
                };
                actions.Children.Add(compareBtn);

                Button favBtn = new Button();
                favBtn.Content = isFav ? "★ Favorited" : "☆ Favorite";
                favBtn.Style = (Style)Resources["GhostButton"];
                favBtn.Margin = new Thickness(0, 6, 0, 0);
                favBtn.Padding = new Thickness(10, 5, 10, 5);
                favBtn.FontSize = 11;
                favBtn.Foreground = isFav ? BadgeAmber : TextSecondary;
                favBtn.BorderBrush = isFav ? BadgeAmber : BorderSubtle;
                favBtn.Click += delegate(object s, RoutedEventArgs args)
                {
                    ToggleFavorite(string.Empty, captured.SteamAppId, captured.Title, captured.ThumbUrl);
                };
                actions.Children.Add(favBtn);

                Grid.SetColumn(actions, 3);
                row.Children.Add(actions);

                card.Child = row;
                _recListPanel.Children.Add(card);
            }
        }

        private async Task CompareGameByTitleAsync(string title)
        {
            SwitchToCompareTab();
            _searchBox.Text = title;
            await RunActiveSearchAsync(title);
        }
    }
}
