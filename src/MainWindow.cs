using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GamePriceCompare
{
    public partial class MainWindow : Window
    {
        // Color palette (modern dark gaming storefront theme)
        private static readonly Brush BgWindow = CreateBrush("#0D1117");
        private static readonly Brush BgSurface = CreateBrush("#161B22");
        private static readonly Brush BgCard = CreateBrush("#1C232D");
        private static readonly Brush BgCardHover = CreateBrush("#232C39");
        private static readonly Brush BgInput = CreateBrush("#0F141B");
        private static readonly Brush BorderSubtle = CreateBrush("#2D3748");
        private static readonly Brush BorderHighlight = CreateBrush("#38BDF8");
        private static readonly Brush TextPrimary = CreateBrush("#F1F5F9");
        private static readonly Brush TextSecondary = CreateBrush("#94A3B8");
        private static readonly Brush TextMuted = CreateBrush("#64748B");
        private static readonly Brush AccentBlue = CreateBrush("#38BDF8");
        private static readonly Brush AccentBlueDark = CreateBrush("#0284C7");
        private static readonly Brush DealGreen = CreateBrush("#22C55E");
        private static readonly Brush DealGreenBg = CreateBrush("#132F20");
        private static readonly Brush BadgeAmber = CreateBrush("#F59E0B");
        private static readonly Brush BadgeAmberBg = CreateBrush("#33260D");
        private static readonly Brush DangerRed = CreateBrush("#F87171");

        private readonly CheapSharkApiClient _api;
        private readonly ExchangeRateClient _rateClient;
        private readonly MultiPlatformAggregator _platformAggregator;
        private readonly FavoritesStore _favorites;
        private readonly RecommendationEngine _recommender;
        private readonly Dictionary<string, BitmapImage> _imageCache;

        private Dictionary<string, StoreInfo> _stores;
        private ExchangeRatesSnapshot _rates;
        private List<CurrencyOption> _currencies;
        private CurrencyOption _selectedCurrency;
        private List<GameSearchItem> _currentResults;
        private GameSearchItem _selectedGame;
        private GameDetailResult _currentDetail;
        private int _searchRequestSeq;
        private int _detailRequestSeq;
        private bool _showingRecommendations;

        // UI controls
        private TextBox _searchBox;
        private Button _searchButton;
        private Button _topDealsButton;
        private ComboBox _currencyCombo;
        private Button _refreshRatesButton;
        private Border _tabCompareBorder;
        private Border _tabRecommendBorder;
        private TextBlock _tabCompareText;
        private TextBlock _tabRecommendText;
        private Grid _compareViewGrid;
        private Grid _recommendationsViewGrid;
        private TextBlock _resultsHeader;
        private StackPanel _resultsPanel;
        private TextBlock _detailEmptyText;
        private StackPanel _detailContent;
        private TextBlock _statusText;
        private TextBlock _rateStatusText;
        private TextBlock _storeCountText;

        private readonly string[] _quickQueries = new string[]
        {
            "Hollow Knight",
            "Elden Ring",
            "The Witcher 3",
            "Red Dead Redemption 2",
            "Cyberpunk 2077",
            "Baldur's Gate 3"
        };

        public MainWindow()
        {
            _api = new CheapSharkApiClient();
            _rateClient = new ExchangeRateClient();
            _platformAggregator = new MultiPlatformAggregator(_api);
            _favorites = new FavoritesStore();
            _recommender = new RecommendationEngine(_api);
            _imageCache = new Dictionary<string, BitmapImage>(StringComparer.OrdinalIgnoreCase);
            _stores = new Dictionary<string, StoreInfo>(StringComparer.OrdinalIgnoreCase);
            _rates = ExchangeRatesSnapshot.CreateFallback();
            _currencies = CurrencyOption.GetSupportedCurrencies();
            _selectedCurrency = _currencies[0];
            _currentResults = new List<GameSearchItem>();

            Title = "Game Price Compare";
            Width = 1120;
            Height = 740;
            MinWidth = 880;
            MinHeight = 560;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = BgWindow;
            Foreground = TextPrimary;
            FontFamily = new FontFamily("Segoe UI");

            ApplyWindowStyles();
            BuildLayout();

            Loaded += MainWindow_Loaded;
        }

        private void ApplyWindowStyles()
        {
            string xaml =
                "<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>" +
                "<Style x:Key='PrimaryButton' TargetType='Button'>" +
                "  <Setter Property='Background' Value='#0284C7'/>" +
                "  <Setter Property='Foreground' Value='#FFFFFF'/>" +
                "  <Setter Property='FontWeight' Value='SemiBold'/>" +
                "  <Setter Property='FontSize' Value='13'/>" +
                "  <Setter Property='Padding' Value='16,8'/>" +
                "  <Setter Property='BorderThickness' Value='0'/>" +
                "  <Setter Property='Cursor' Value='Hand'/>" +
                "  <Setter Property='Template'>" +
                "    <Setter.Value>" +
                "      <ControlTemplate TargetType='Button'>" +
                "        <Border x:Name='Bd' Background='{TemplateBinding Background}' CornerRadius='6' Padding='{TemplateBinding Padding}'>" +
                "          <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>" +
                "        </Border>" +
                "        <ControlTemplate.Triggers>" +
                "          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Bd' Property='Background' Value='#0EA5E9'/></Trigger>" +
                "          <Trigger Property='IsPressed' Value='True'><Setter TargetName='Bd' Property='Background' Value='#0369A1'/></Trigger>" +
                "          <Trigger Property='IsEnabled' Value='False'><Setter TargetName='Bd' Property='Background' Value='#334155'/><Setter Property='Foreground' Value='#94A3B8'/></Trigger>" +
                "        </ControlTemplate.Triggers>" +
                "      </ControlTemplate>" +
                "    </Setter.Value>" +
                "  </Setter>" +
                "</Style>" +
                "<Style x:Key='DealButton' TargetType='Button'>" +
                "  <Setter Property='Background' Value='#16A34A'/>" +
                "  <Setter Property='Foreground' Value='#FFFFFF'/>" +
                "  <Setter Property='FontWeight' Value='SemiBold'/>" +
                "  <Setter Property='FontSize' Value='13'/>" +
                "  <Setter Property='Padding' Value='14,7'/>" +
                "  <Setter Property='BorderThickness' Value='0'/>" +
                "  <Setter Property='Cursor' Value='Hand'/>" +
                "  <Setter Property='Template'>" +
                "    <Setter.Value>" +
                "      <ControlTemplate TargetType='Button'>" +
                "        <Border x:Name='Bd' Background='{TemplateBinding Background}' CornerRadius='6' Padding='{TemplateBinding Padding}'>" +
                "          <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>" +
                "        </Border>" +
                "        <ControlTemplate.Triggers>" +
                "          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Bd' Property='Background' Value='#22C55E'/></Trigger>" +
                "          <Trigger Property='IsPressed' Value='True'><Setter TargetName='Bd' Property='Background' Value='#15803D'/></Trigger>" +
                "        </ControlTemplate.Triggers>" +
                "      </ControlTemplate>" +
                "    </Setter.Value>" +
                "  </Setter>" +
                "</Style>" +
                "<Style x:Key='GhostButton' TargetType='Button'>" +
                "  <Setter Property='Background' Value='#1C232D'/>" +
                "  <Setter Property='Foreground' Value='#E2E8F0'/>" +
                "  <Setter Property='FontSize' Value='12'/>" +
                "  <Setter Property='Padding' Value='11,6'/>" +
                "  <Setter Property='BorderBrush' Value='#2D3748'/>" +
                "  <Setter Property='BorderThickness' Value='1'/>" +
                "  <Setter Property='Cursor' Value='Hand'/>" +
                "  <Setter Property='Template'>" +
                "    <Setter.Value>" +
                "      <ControlTemplate TargetType='Button'>" +
                "        <Border x:Name='Bd' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='6' Padding='{TemplateBinding Padding}'>" +
                "          <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>" +
                "        </Border>" +
                "        <ControlTemplate.Triggers>" +
                "          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Bd' Property='Background' Value='#263040'/><Setter TargetName='Bd' Property='BorderBrush' Value='#38BDF8'/></Trigger>" +
                "          <Trigger Property='IsPressed' Value='True'><Setter TargetName='Bd' Property='Background' Value='#1E293B'/></Trigger>" +
                "        </ControlTemplate.Triggers>" +
                "      </ControlTemplate>" +
                "    </Setter.Value>" +
                "  </Setter>" +
                "</Style>" +
                "<Style TargetType='ScrollBar'>" +
                "  <Setter Property='Background' Value='#0D1117'/>" +
                "  <Setter Property='Width' Value='10'/>" +
                "</Style>" +
                "</ResourceDictionary>";

            ResourceDictionary dict = (ResourceDictionary)XamlReader.Parse(xaml);
            Resources.MergedDictionaries.Add(dict);
        }

        private void BuildLayout()
        {
            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Header
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Sub-app tabs
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Body
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Footer

            // ===== HEADER BAR =====
            Border headerBorder = new Border();
            headerBorder.Background = BgSurface;
            headerBorder.BorderBrush = BorderSubtle;
            headerBorder.BorderThickness = new Thickness(0, 0, 0, 1);
            headerBorder.Padding = new Thickness(20, 14, 20, 14);

            Grid headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Brand
            StackPanel brandPanel = new StackPanel();
            brandPanel.VerticalAlignment = VerticalAlignment.Center;
            brandPanel.Margin = new Thickness(0, 0, 22, 0);

            TextBlock titleText = new TextBlock();
            titleText.Text = "GAME PRICE COMPARE";
            titleText.FontSize = 17;
            titleText.FontWeight = FontWeights.Bold;
            titleText.Foreground = AccentBlue;
            brandPanel.Children.Add(titleText);

            TextBlock subtitleText = new TextBlock();
            subtitleText.Text = "PC • Switch • Xbox • PlayStation • iOS • Android";
            subtitleText.FontSize = 11;
            subtitleText.Foreground = TextMuted;
            brandPanel.Children.Add(subtitleText);

            Grid.SetColumn(brandPanel, 0);
            headerGrid.Children.Add(brandPanel);

            // Search bar
            Grid searchGrid = new Grid();
            searchGrid.VerticalAlignment = VerticalAlignment.Center;
            searchGrid.Margin = new Thickness(0, 0, 16, 0);
            searchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            searchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            searchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border searchBoxBorder = new Border();
            searchBoxBorder.Background = BgInput;
            searchBoxBorder.BorderBrush = BorderSubtle;
            searchBoxBorder.BorderThickness = new Thickness(1);
            searchBoxBorder.CornerRadius = new CornerRadius(6);
            searchBoxBorder.Margin = new Thickness(0, 0, 8, 0);

            _searchBox = new TextBox();
            _searchBox.Background = Brushes.Transparent;
            _searchBox.Foreground = TextPrimary;
            _searchBox.CaretBrush = AccentBlue;
            _searchBox.BorderThickness = new Thickness(0);
            _searchBox.FontSize = 14;
            _searchBox.Padding = new Thickness(12, 8, 12, 8);
            _searchBox.VerticalContentAlignment = VerticalAlignment.Center;
            _searchBox.KeyDown += SearchBox_KeyDown;
            _searchBox.ToolTip = "Enter a video game title and press Enter";
            searchBoxBorder.Child = _searchBox;
            Grid.SetColumn(searchBoxBorder, 0);
            searchGrid.Children.Add(searchBoxBorder);

            _searchButton = new Button();
            _searchButton.Content = "Search";
            _searchButton.Style = (Style)Resources["PrimaryButton"];
            _searchButton.Margin = new Thickness(0, 0, 8, 0);
            _searchButton.Click += SearchButton_Click;
            Grid.SetColumn(_searchButton, 1);
            searchGrid.Children.Add(_searchButton);

            _topDealsButton = new Button();
            _topDealsButton.Content = "Top Deals";
            _topDealsButton.Style = (Style)Resources["GhostButton"];
            _topDealsButton.Padding = new Thickness(12, 8, 12, 8);
            _topDealsButton.Click += TopDealsButton_Click;
            Grid.SetColumn(_topDealsButton, 2);
            searchGrid.Children.Add(_topDealsButton);

            Grid.SetColumn(searchGrid, 1);
            headerGrid.Children.Add(searchGrid);

            // Currency selector
            StackPanel currencyPanel = new StackPanel();
            currencyPanel.Orientation = Orientation.Horizontal;
            currencyPanel.VerticalAlignment = VerticalAlignment.Center;

            TextBlock currencyLabel = new TextBlock();
            currencyLabel.Text = "Currency";
            currencyLabel.Foreground = TextSecondary;
            currencyLabel.FontSize = 12;
            currencyLabel.VerticalAlignment = VerticalAlignment.Center;
            currencyLabel.Margin = new Thickness(0, 0, 8, 0);
            currencyPanel.Children.Add(currencyLabel);

            _currencyCombo = new ComboBox();
            _currencyCombo.Width = 104;
            _currencyCombo.Height = 32;
            _currencyCombo.FontSize = 12;
            _currencyCombo.Foreground = Brushes.Black;
            _currencyCombo.VerticalContentAlignment = VerticalAlignment.Center;
            foreach (CurrencyOption option in _currencies)
            {
                _currencyCombo.Items.Add(option);
            }
            _currencyCombo.SelectedIndex = 0;
            _currencyCombo.SelectionChanged += CurrencyCombo_SelectionChanged;
            currencyPanel.Children.Add(_currencyCombo);

            _refreshRatesButton = new Button();
            _refreshRatesButton.Content = "↻";
            _refreshRatesButton.Style = (Style)Resources["GhostButton"];
            _refreshRatesButton.FontSize = 14;
            _refreshRatesButton.Padding = new Thickness(9, 4, 9, 5);
            _refreshRatesButton.Margin = new Thickness(6, 0, 0, 0);
            _refreshRatesButton.ToolTip = "Refresh exchange rates";
            _refreshRatesButton.Click += RefreshRatesButton_Click;
            currencyPanel.Children.Add(_refreshRatesButton);

            Grid.SetColumn(currencyPanel, 2);
            headerGrid.Children.Add(currencyPanel);

            headerBorder.Child = headerGrid;
            Grid.SetRow(headerBorder, 0);
            root.Children.Add(headerBorder);

            // ===== SUB-APP NAVIGATION TABS =====
            Border navBar = new Border();
            navBar.Background = BgSurface;
            navBar.BorderBrush = BorderSubtle;
            navBar.BorderThickness = new Thickness(0, 0, 0, 1);
            navBar.Padding = new Thickness(20, 0, 20, 0);

            StackPanel navStack = new StackPanel();
            navStack.Orientation = Orientation.Horizontal;

            _tabCompareBorder = CreateNavTab("Price Compare", out _tabCompareText);
            _tabCompareBorder.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs args)
            {
                SwitchToCompareTab();
            };
            navStack.Children.Add(_tabCompareBorder);

            _tabRecommendBorder = CreateNavTab("Recommendations", out _tabRecommendText);
            _tabRecommendBorder.Margin = new Thickness(8, 0, 0, 0);
            _tabRecommendBorder.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs args)
            {
                SwitchToRecommendationsTab();
            };
            navStack.Children.Add(_tabRecommendBorder);

            navBar.Child = navStack;
            Grid.SetRow(navBar, 1);
            root.Children.Add(navBar);

            // ===== MAIN SUB-APP HOST =====
            Grid viewHost = new Grid();

            // --- Price Compare View (Platform bar + 2-column comparison) ---
            Grid compareShell = new Grid();
            _compareViewGrid = compareShell;
            compareShell.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            compareShell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Border platformBar = BuildPlatformBar();
            Grid.SetRow(platformBar, 0);
            compareShell.Children.Add(platformBar);

            Grid bodyGrid = new Grid();
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(345) });
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left column: Search results
            Border leftPanel = new Border();
            leftPanel.Background = BgSurface;
            leftPanel.BorderBrush = BorderSubtle;
            leftPanel.BorderThickness = new Thickness(0, 0, 1, 0);

            Grid leftGrid = new Grid();
            leftGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            leftGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Border resultsHeaderBorder = new Border();
            resultsHeaderBorder.Padding = new Thickness(16, 12, 16, 10);
            resultsHeaderBorder.BorderBrush = BorderSubtle;
            resultsHeaderBorder.BorderThickness = new Thickness(0, 0, 0, 1);

            _resultsHeader = new TextBlock();
            _resultsHeader.Text = "GAMES";
            _resultsHeader.FontSize = 11;
            _resultsHeader.FontWeight = FontWeights.Bold;
            _resultsHeader.Foreground = TextSecondary;
            resultsHeaderBorder.Child = _resultsHeader;
            Grid.SetRow(resultsHeaderBorder, 0);
            leftGrid.Children.Add(resultsHeaderBorder);

            ScrollViewer leftScroll = new ScrollViewer();
            leftScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            leftScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            leftScroll.Padding = new Thickness(10);

            _resultsPanel = new StackPanel();
            leftScroll.Content = _resultsPanel;
            Grid.SetRow(leftScroll, 1);
            leftGrid.Children.Add(leftScroll);

            leftPanel.Child = leftGrid;
            Grid.SetColumn(leftPanel, 0);
            bodyGrid.Children.Add(leftPanel);

            // Right column: Comparison detail
            ScrollViewer rightScroll = new ScrollViewer();
            rightScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            rightScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            rightScroll.Padding = new Thickness(24, 20, 24, 24);

            Grid rightContainer = new Grid();
            _detailEmptyText = new TextBlock();
            _detailEmptyText.Foreground = TextSecondary;
            _detailEmptyText.FontSize = 15;
            _detailEmptyText.TextAlignment = TextAlignment.Center;
            _detailEmptyText.HorizontalAlignment = HorizontalAlignment.Center;
            _detailEmptyText.VerticalAlignment = VerticalAlignment.Center;
            _detailEmptyText.Margin = new Thickness(24, 60, 24, 24);
            _detailEmptyText.Text = "Search for a game above or click a popular title on the left to compare prices across stores.";
            rightContainer.Children.Add(_detailEmptyText);

            _detailContent = new StackPanel();
            _detailContent.Visibility = Visibility.Collapsed;
            rightContainer.Children.Add(_detailContent);

            rightScroll.Content = rightContainer;
            Grid.SetColumn(rightScroll, 1);
            bodyGrid.Children.Add(rightScroll);

            Grid.SetRow(bodyGrid, 1);
            compareShell.Children.Add(bodyGrid);

            viewHost.Children.Add(compareShell);

            // --- Recommendations Sub-App View ---
            _recommendationsViewGrid = BuildRecommendationsView();
            _recommendationsViewGrid.Visibility = Visibility.Collapsed;
            viewHost.Children.Add(_recommendationsViewGrid);

            Grid.SetRow(viewHost, 2);
            root.Children.Add(viewHost);

            // ===== FOOTER STATUS BAR =====
            Border footerBorder = new Border();
            footerBorder.Background = BgSurface;
            footerBorder.BorderBrush = BorderSubtle;
            footerBorder.BorderThickness = new Thickness(0, 1, 0, 0);
            footerBorder.Padding = new Thickness(20, 8, 20, 8);

            Grid footerGrid = new Grid();
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _statusText = new TextBlock();
            _statusText.Text = "Ready.";
            _statusText.FontSize = 12;
            _statusText.Foreground = TextSecondary;
            Grid.SetColumn(_statusText, 0);
            footerGrid.Children.Add(_statusText);

            _rateStatusText = new TextBlock();
            _rateStatusText.Text = "Loading exchange rates...";
            _rateStatusText.FontSize = 12;
            _rateStatusText.Foreground = TextMuted;
            _rateStatusText.Margin = new Thickness(18, 0, 18, 0);
            Grid.SetColumn(_rateStatusText, 1);
            footerGrid.Children.Add(_rateStatusText);

            _storeCountText = new TextBlock();
            _storeCountText.Text = "Stores: ...";
            _storeCountText.FontSize = 12;
            _storeCountText.Foreground = TextMuted;
            Grid.SetColumn(_storeCountText, 2);
            footerGrid.Children.Add(_storeCountText);

            footerBorder.Child = footerGrid;
            Grid.SetRow(footerBorder, 3);
            root.Children.Add(footerBorder);

            Content = root;

            UpdateTabVisuals();
            UpdateFavoriteTabCount();
            RenderQuickStartSuggestions();
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            _searchBox.Focus();
            await Task.WhenAll(LoadStoresAsync(), LoadExchangeRatesAsync());
        }

        private async Task LoadStoresAsync()
        {
            try
            {
                Dictionary<string, StoreInfo> stores = await _api.GetStoresAsync();
                if (stores != null && stores.Count > 0)
                {
                    _stores = stores;
                    int activeCount = 0;
                    foreach (StoreInfo s in _stores.Values)
                    {
                        if (s.IsActive)
                        {
                            activeCount++;
                        }
                    }
                    _storeCountText.Text = string.Format(
                        CultureInfo.CurrentCulture,
                        "Stores: {0} active",
                        activeCount);
                }
            }
            catch (Exception ex)
            {
                _storeCountText.Text = "Stores: unavailable";
                SetStatus("Could not load store catalog: " + ex.Message, true);
            }
        }

        private async Task LoadExchangeRatesAsync()
        {
            _refreshRatesButton.IsEnabled = false;
            try
            {
                _rates = await _rateClient.GetRatesAsync();
                UpdateRateStatusLabel();
                RenderActivePlatformSidebar();
                if (_showingPcDetailOverride || _selectedPlatform == GamePlatform.PC)
                {
                    RenderGameDetail();
                }
                else
                {
                    RenderPlatformOffersView();
                }
                RenderRecommendationsList();
            }
            finally
            {
                _refreshRatesButton.IsEnabled = true;
            }
        }

        private void UpdateRateStatusLabel()
        {
            if (_selectedCurrency.Code == "USD")
            {
                _rateStatusText.Text = _rates.IsLive
                    ? "Prices native in USD (live FX ready)"
                    : "Prices native in USD (offline FX fallback)";
                return;
            }
            decimal rate = _rates.GetRate(_selectedCurrency.Code);
            string tag = _rates.IsLive ? "live" : "approx. offline";
            _rateStatusText.Text = string.Format(
                CultureInfo.CurrentCulture,
                "1 USD = {0:0.####} {1} ({2})",
                rate,
                _selectedCurrency.Code,
                tag);
        }

        private async void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            SwitchToCompareTab();
            await RunActiveSearchAsync(_searchBox.Text);
        }

        private async void SearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                SwitchToCompareTab();
                await RunActiveSearchAsync(_searchBox.Text);
            }
        }

        private async void TopDealsButton_Click(object sender, RoutedEventArgs e)
        {
            SwitchToCompareTab();
            _selectedPlatform = GamePlatform.PC;
            _showingPcDetailOverride = false;
            RenderPlatformButtons();
            await LoadTopDealsAsync();
        }

        private async void RefreshRatesButton_Click(object sender, RoutedEventArgs e)
        {
            SetStatus("Refreshing exchange rates...", false);
            await LoadExchangeRatesAsync();
            SetStatus(_rates.IsLive ? "Exchange rates updated." : "Using offline approximate exchange rates.", !_rates.IsLive);
        }

        private void CurrencyCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            CurrencyOption option = _currencyCombo.SelectedItem as CurrencyOption;
            if (option == null)
            {
                return;
            }
            _selectedCurrency = option;
            UpdateRateStatusLabel();
            RenderActivePlatformSidebar();
            if (_showingPcDetailOverride || _selectedPlatform == GamePlatform.PC)
            {
                RenderGameDetail();
            }
            else
            {
                RenderPlatformOffersView();
            }
            RenderRecommendationsList();
        }

        private async Task RunSearchAsync(string rawQuery)
        {
            string query = (rawQuery ?? string.Empty).Trim();
            if (query.Length < 2)
            {
                SetStatus("Please enter at least 2 characters to search.", true);
                return;
            }

            int reqId = ++_searchRequestSeq;
            SetSearchBusy(true);
            SetStatus("Searching CheapShark for \"" + query + "\"...", false);
            _resultsHeader.Text = "SEARCHING...";

            try
            {
                List<GameSearchItem> results = await _api.SearchGamesAsync(query, 25);
                if (reqId != _searchRequestSeq)
                {
                    return;
                }

                _currentResults = SearchRanking.RankPcGamesByRelevance(results ?? new List<GameSearchItem>(), query);
                _resultsHeader.Text = string.Format(
                    CultureInfo.CurrentCulture,
                    "GAMES — MOST RELEVANT ({0})",
                    _currentResults.Count);

                if (_currentResults.Count == 0)
                {
                    _selectedGame = null;
                    _currentDetail = null;
                    RenderSearchResults();
                    ShowDetailEmpty("No games found for \"" + query + "\". Try a shorter or different title.");
                    SetStatus("No matches found for \"" + query + "\".", false);
                    return;
                }

                _selectedGame = _currentResults[0];
                RenderSearchResults();
                SetStatus(
                    string.Format(
                        CultureInfo.CurrentCulture,
                        "Found {0} game(s) for \"{1}\". Loading price comparison...",
                        _currentResults.Count,
                        query),
                    false);
                await LoadGameDetailsAsync(_selectedGame);
            }
            catch (Exception ex)
            {
                if (reqId != _searchRequestSeq)
                {
                    return;
                }
                _resultsHeader.Text = "SEARCH ERROR";
                SetStatus("Search failed: " + ex.Message, true);
                ShowDetailEmpty("Unable to reach CheapShark API.\nCheck your internet connection and try again.\n\nDetails: " + ex.Message);
            }
            finally
            {
                if (reqId == _searchRequestSeq)
                {
                    SetSearchBusy(false);
                }
            }
        }

        private async Task LoadTopDealsAsync()
        {
            int reqId = ++_searchRequestSeq;
            SetSearchBusy(true);
            SetStatus("Loading top deals right now...", false);
            _resultsHeader.Text = "LOADING TOP DEALS...";

            try
            {
                List<GameSearchItem> results = await _api.GetTopDealsAsGamesAsync(25);
                if (reqId != _searchRequestSeq)
                {
                    return;
                }
                _currentResults = results ?? new List<GameSearchItem>();
                _resultsHeader.Text = string.Format(
                    CultureInfo.CurrentCulture,
                    "TOP DEALS ({0})",
                    _currentResults.Count);

                if (_currentResults.Count > 0)
                {
                    _selectedGame = _currentResults[0];
                    RenderSearchResults();
                    await LoadGameDetailsAsync(_selectedGame);
                }
                else
                {
                    RenderSearchResults();
                    ShowDetailEmpty("No top deals returned right now.");
                    SetStatus("No deals returned.", false);
                }
            }
            catch (Exception ex)
            {
                if (reqId != _searchRequestSeq)
                {
                    return;
                }
                _resultsHeader.Text = "ERROR";
                SetStatus("Failed to load top deals: " + ex.Message, true);
            }
            finally
            {
                if (reqId == _searchRequestSeq)
                {
                    SetSearchBusy(false);
                }
            }
        }

        private async Task LoadGameDetailsAsync(GameSearchItem game)
        {
            if (game == null)
            {
                return;
            }
            int reqId = ++_detailRequestSeq;
            ShowDetailEmpty("Comparing store prices for \"" + game.Title + "\"...");

            try
            {
                if (_stores.Count == 0)
                {
                    await LoadStoresAsync();
                }

                GameDetailResult detail = await _api.GetGameDetailsAsync(game.GameId, _stores);
                if (reqId != _detailRequestSeq)
                {
                    return;
                }

                _currentDetail = detail;
                RenderGameDetail();
                SetStatus(
                    string.Format(
                        CultureInfo.CurrentCulture,
                        "Showing {0} store offer(s) for \"{1}\" sorted lowest to highest.",
                        detail.Offers.Count,
                        detail.Title),
                    false);
            }
            catch (Exception ex)
            {
                if (reqId != _detailRequestSeq)
                {
                    return;
                }
                ShowDetailEmpty("Could not load store offers for \"" + game.Title + "\".\n\nDetails: " + ex.Message);
                SetStatus("Price lookup failed: " + ex.Message, true);
            }
        }

        private void RenderQuickStartSuggestions()
        {
            _resultsPanel.Children.Clear();
            _resultsHeader.Text = "POPULAR ON " + PlatformHelper.GetDisplayName(_selectedPlatform).ToUpperInvariant();

            TextBlock hint = new TextBlock();
            hint.Text = "Pick a title to compare instantly:";
            hint.Foreground = TextMuted;
            hint.FontSize = 12;
            hint.Margin = new Thickness(6, 4, 6, 10);
            _resultsPanel.Children.Add(hint);

            string[] list = GetQuickQueriesForPlatform(_selectedPlatform);
            foreach (string title in list)
            {
                string captured = title;
                Button btn = new Button();
                btn.Content = title;
                btn.Style = (Style)Resources["GhostButton"];
                btn.HorizontalContentAlignment = HorizontalAlignment.Left;
                btn.Padding = new Thickness(12, 10, 12, 10);
                btn.Margin = new Thickness(2, 0, 2, 8);
                btn.FontSize = 13;
                btn.Click += async delegate(object s, RoutedEventArgs args)
                {
                    _searchBox.Text = captured;
                    await RunActiveSearchAsync(captured);
                };
                _resultsPanel.Children.Add(btn);
            }
        }

        private void RenderSearchResults()
        {
            if (_currentResults == null || _currentResults.Count == 0)
            {
                return;
            }

            _resultsPanel.Children.Clear();
            decimal rate = _rates.GetRate(_selectedCurrency.Code);

            foreach (GameSearchItem game in _currentResults)
            {
                GameSearchItem captured = game;
                bool isSelected = _selectedGame != null && _selectedGame.GameId == game.GameId;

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
                priceText.Text = "from " + CurrencyOption.FormatMoney(game.CheapestUsd, _selectedCurrency, rate);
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
                    RenderSearchResults();
                    await LoadGameDetailsAsync(captured);
                };

                _resultsPanel.Children.Add(card);
            }
        }

        private void ShowDetailEmpty(string message)
        {
            _detailContent.Visibility = Visibility.Collapsed;
            _detailEmptyText.Visibility = Visibility.Visible;
            _detailEmptyText.Text = message;
        }

        private void RenderGameDetail()
        {
            if (_currentDetail == null)
            {
                return;
            }

            _detailEmptyText.Visibility = Visibility.Collapsed;
            _detailContent.Visibility = Visibility.Visible;
            _detailContent.Children.Clear();

            decimal rate = _rates.GetRate(_selectedCurrency.Code);
            PriceOffer bestOffer = _currentDetail.Offers.Count > 0 ? _currentDetail.Offers[0] : null;

            // ===== HERO CARD =====
            Border heroCard = new Border();
            heroCard.Background = BgCard;
            heroCard.BorderBrush = BorderSubtle;
            heroCard.BorderThickness = new Thickness(1);
            heroCard.CornerRadius = new CornerRadius(10);
            heroCard.Padding = new Thickness(18);
            heroCard.Margin = new Thickness(0, 0, 0, 18);

            Grid heroGrid = new Grid();
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border heroImgFrame = new Border();
            heroImgFrame.Width = 204;
            heroImgFrame.Height = 96;
            heroImgFrame.CornerRadius = new CornerRadius(6);
            heroImgFrame.Background = BgInput;
            heroImgFrame.ClipToBounds = true;
            heroImgFrame.HorizontalAlignment = HorizontalAlignment.Left;
            heroImgFrame.VerticalAlignment = VerticalAlignment.Center;

            Image heroImg = new Image();
            heroImg.Stretch = Stretch.UniformToFill;
            heroImgFrame.Child = heroImg;
            LoadImageAsync(heroImg, _currentDetail.ThumbUrl);
            Grid.SetColumn(heroImgFrame, 0);
            heroGrid.Children.Add(heroImgFrame);

            StackPanel heroInfo = new StackPanel();
            heroInfo.VerticalAlignment = VerticalAlignment.Center;
            heroInfo.Margin = new Thickness(4, 0, 14, 0);

            TextBlock gameTitle = new TextBlock();
            gameTitle.Text = _currentDetail.Title;
            gameTitle.FontSize = 22;
            gameTitle.FontWeight = FontWeights.Bold;
            gameTitle.Foreground = TextPrimary;
            gameTitle.TextWrapping = TextWrapping.Wrap;
            heroInfo.Children.Add(gameTitle);

            WrapPanel statsRow = new WrapPanel();
            statsRow.Margin = new Thickness(0, 10, 0, 0);

            if (bestOffer != null)
            {
                statsRow.Children.Add(CreateStatBlock(
                    "BEST PRICE",
                    CurrencyOption.FormatMoney(bestOffer.PriceUsd, _selectedCurrency, rate),
                    bestOffer.StoreName,
                    DealGreen));
            }

            if (_currentDetail.HasCheapestEver)
            {
                string dateLabel = _currentDetail.CheapestEverDate.HasValue
                    ? _currentDetail.CheapestEverDate.Value.ToString("MMM yyyy", CultureInfo.CurrentCulture)
                    : "tracked history";
                statsRow.Children.Add(CreateStatBlock(
                    "HISTORICAL LOW",
                    CurrencyOption.FormatMoney(_currentDetail.CheapestEverUsd, _selectedCurrency, rate),
                    dateLabel,
                    BadgeAmber));
            }

            statsRow.Children.Add(CreateStatBlock(
                "STORES",
                _currentDetail.Offers.Count.ToString(CultureInfo.CurrentCulture),
                "offers compared",
                AccentBlue));

            heroInfo.Children.Add(statsRow);
            Grid.SetColumn(heroInfo, 1);
            heroGrid.Children.Add(heroInfo);

            StackPanel actionStack = new StackPanel();
            actionStack.VerticalAlignment = VerticalAlignment.Center;

            if (bestOffer != null)
            {
                Button openBestBtn = new Button();
                openBestBtn.Content = "Open Best Deal ↗";
                openBestBtn.Style = (Style)Resources["DealButton"];
                openBestBtn.Padding = new Thickness(18, 10, 18, 10);
                openBestBtn.FontSize = 13;
                string bestUrl = bestOffer.RedirectUrl;
                openBestBtn.Click += delegate(object s, RoutedEventArgs args)
                {
                    OpenDealUrl(bestUrl);
                };
                actionStack.Children.Add(openBestBtn);
            }

            bool isFavorited = _favorites.Contains(
                _currentDetail.GameId,
                _currentDetail.SteamAppId,
                _currentDetail.Title);
            Button favToggleBtn = new Button();
            favToggleBtn.Content = isFavorited ? "★ In Favorites" : "☆ Add Favorite";
            favToggleBtn.Style = (Style)Resources["GhostButton"];
            favToggleBtn.Margin = new Thickness(0, 8, 0, 0);
            favToggleBtn.Padding = new Thickness(14, 7, 14, 7);
            favToggleBtn.Foreground = isFavorited ? BadgeAmber : TextPrimary;
            favToggleBtn.BorderBrush = isFavorited ? BadgeAmber : BorderSubtle;
            favToggleBtn.Click += delegate(object s, RoutedEventArgs args)
            {
                ToggleFavorite(
                    _currentDetail.GameId,
                    _currentDetail.SteamAppId,
                    _currentDetail.Title,
                    _currentDetail.ThumbUrl);
                RenderGameDetail();
                RenderSearchResults();
            };
            actionStack.Children.Add(favToggleBtn);

            if (bestOffer != null && _selectedCurrency.Code != "USD")
            {
                TextBlock usdHint = new TextBlock();
                usdHint.Text = "≈ " + CurrencyOption.FormatMoney(bestOffer.PriceUsd, _currencies[0], 1m) + " USD";
                usdHint.FontSize = 11;
                usdHint.Foreground = TextMuted;
                usdHint.HorizontalAlignment = HorizontalAlignment.Center;
                usdHint.Margin = new Thickness(0, 6, 0, 0);
                actionStack.Children.Add(usdHint);
            }

            Grid.SetColumn(actionStack, 2);
            heroGrid.Children.Add(actionStack);

            heroCard.Child = heroGrid;
            _detailContent.Children.Add(heroCard);

            // ===== OFFERS SECTION HEADER =====
            Grid listHeaderGrid = new Grid();
            listHeaderGrid.Margin = new Thickness(4, 0, 4, 8);
            listHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            listHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock sectionTitle = new TextBlock();
            sectionTitle.Text = "STORE PRICE COMPARISON (LOWEST → HIGHEST)";
            sectionTitle.FontSize = 11;
            sectionTitle.FontWeight = FontWeights.Bold;
            sectionTitle.Foreground = TextSecondary;
            Grid.SetColumn(sectionTitle, 0);
            listHeaderGrid.Children.Add(sectionTitle);

            TextBlock fxDisclaimer = new TextBlock();
            fxDisclaimer.Text = _selectedCurrency.Code == "USD"
                ? "Prices in USD"
                : "Converted from USD • Final store checkout may vary by region/tax";
            fxDisclaimer.FontSize = 11;
            fxDisclaimer.Foreground = TextMuted;
            Grid.SetColumn(fxDisclaimer, 1);
            listHeaderGrid.Children.Add(fxDisclaimer);

            _detailContent.Children.Add(listHeaderGrid);

            if (_currentDetail.Offers.Count == 0)
            {
                Border emptyOffers = new Border();
                emptyOffers.Background = BgCard;
                emptyOffers.BorderBrush = BorderSubtle;
                emptyOffers.BorderThickness = new Thickness(1);
                emptyOffers.CornerRadius = new CornerRadius(8);
                emptyOffers.Padding = new Thickness(20);
                emptyOffers.Child = new TextBlock
                {
                    Text = "No active store listings found for this game right now.",
                    Foreground = TextSecondary,
                    FontSize = 13
                };
                _detailContent.Children.Add(emptyOffers);
                return;
            }

            // ===== OFFERS ROWS =====
            foreach (PriceOffer offer in _currentDetail.Offers)
            {
                PriceOffer captured = offer;

                Border row = new Border();
                row.Background = offer.IsCheapest ? DealGreenBg : BgCard;
                row.BorderBrush = offer.IsCheapest ? DealGreen : BorderSubtle;
                row.BorderThickness = new Thickness(1);
                row.CornerRadius = new CornerRadius(8);
                row.Padding = new Thickness(14, 12, 14, 12);
                row.Margin = new Thickness(0, 0, 0, 8);

                Grid rowGrid = new Grid();
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) }); // Rank
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Store
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) }); // Discount
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) }); // Price
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // Action

                // Rank badge
                TextBlock rankText = new TextBlock();
                rankText.Text = "#" + offer.Rank.ToString(CultureInfo.CurrentCulture);
                rankText.FontWeight = FontWeights.Bold;
                rankText.FontSize = 14;
                rankText.Foreground = offer.IsCheapest ? DealGreen : TextMuted;
                rankText.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(rankText, 0);
                rowGrid.Children.Add(rankText);

                // Store icon + name + badges
                StackPanel storePanel = new StackPanel();
                storePanel.Orientation = Orientation.Horizontal;
                storePanel.VerticalAlignment = VerticalAlignment.Center;

                Image storeIcon = new Image();
                storeIcon.Width = 18;
                storeIcon.Height = 18;
                storeIcon.Margin = new Thickness(0, 0, 10, 0);
                storeIcon.VerticalAlignment = VerticalAlignment.Center;
                LoadImageAsync(storeIcon, offer.StoreIconUrl);
                storePanel.Children.Add(storeIcon);

                TextBlock storeName = new TextBlock();
                storeName.Text = offer.StoreName;
                storeName.FontSize = 14;
                storeName.FontWeight = FontWeights.SemiBold;
                storeName.Foreground = TextPrimary;
                storeName.VerticalAlignment = VerticalAlignment.Center;
                storePanel.Children.Add(storeName);

                if (offer.IsCheapest)
                {
                    storePanel.Children.Add(CreatePill("BEST", DealGreen, "#0B2416"));
                }
                if (offer.IsAllTimeLow)
                {
                    storePanel.Children.Add(CreatePill("LOW", BadgeAmber, "#2B1E05"));
                }

                Grid.SetColumn(storePanel, 1);
                rowGrid.Children.Add(storePanel);

                // Discount pill
                StackPanel discountPanel = new StackPanel();
                discountPanel.VerticalAlignment = VerticalAlignment.Center;
                discountPanel.HorizontalAlignment = HorizontalAlignment.Right;
                discountPanel.Margin = new Thickness(0, 0, 16, 0);
                if (offer.SavingsPercent >= 1m)
                {
                    Border discBadge = new Border();
                    discBadge.Background = DealGreen;
                    discBadge.CornerRadius = new CornerRadius(4);
                    discBadge.Padding = new Thickness(8, 3, 8, 3);
                    discBadge.Child = new TextBlock
                    {
                        Text = "-" + offer.SavingsPercent.ToString("0", CultureInfo.CurrentCulture) + "%",
                        Foreground = CreateBrush("#052E16"),
                        FontWeight = FontWeights.Bold,
                        FontSize = 12
                    };
                    discountPanel.Children.Add(discBadge);
                }
                else
                {
                    TextBlock fullPrice = new TextBlock();
                    fullPrice.Text = "Regular";
                    fullPrice.FontSize = 11;
                    fullPrice.Foreground = TextMuted;
                    discountPanel.Children.Add(fullPrice);
                }
                Grid.SetColumn(discountPanel, 2);
                rowGrid.Children.Add(discountPanel);

                // Price stack
                StackPanel priceStack = new StackPanel();
                priceStack.VerticalAlignment = VerticalAlignment.Center;
                priceStack.HorizontalAlignment = HorizontalAlignment.Right;
                priceStack.Margin = new Thickness(0, 0, 18, 0);

                TextBlock salePriceText = new TextBlock();
                salePriceText.Text = CurrencyOption.FormatMoney(offer.PriceUsd, _selectedCurrency, rate);
                salePriceText.FontSize = 16;
                salePriceText.FontWeight = FontWeights.Bold;
                salePriceText.Foreground = offer.IsCheapest ? DealGreen : TextPrimary;
                salePriceText.HorizontalAlignment = HorizontalAlignment.Right;
                priceStack.Children.Add(salePriceText);

                if (offer.RetailPriceUsd > offer.PriceUsd + 0.009m)
                {
                    TextBlock retailText = new TextBlock();
                    retailText.FontSize = 11;
                    retailText.Foreground = TextMuted;
                    retailText.HorizontalAlignment = HorizontalAlignment.Right;
                    Run strike = new Run(CurrencyOption.FormatMoney(offer.RetailPriceUsd, _selectedCurrency, rate));
                    retailText.Inlines.Add(strike);
                    retailText.TextDecorations = TextDecorations.Strikethrough;
                    priceStack.Children.Add(retailText);
                }
                else if (_selectedCurrency.Code != "USD")
                {
                    TextBlock usdSub = new TextBlock();
                    usdSub.Text = CurrencyOption.FormatMoney(offer.PriceUsd, _currencies[0], 1m) + " USD";
                    usdSub.FontSize = 11;
                    usdSub.Foreground = TextMuted;
                    usdSub.HorizontalAlignment = HorizontalAlignment.Right;
                    priceStack.Children.Add(usdSub);
                }

                Grid.SetColumn(priceStack, 3);
                rowGrid.Children.Add(priceStack);

                // Open button
                Button openBtn = new Button();
                openBtn.Content = "Open Store ↗";
                openBtn.Style = offer.IsCheapest
                    ? (Style)Resources["DealButton"]
                    : (Style)Resources["GhostButton"];
                openBtn.MinWidth = 108;
                openBtn.Click += delegate(object s, RoutedEventArgs args)
                {
                    OpenDealUrl(captured.RedirectUrl);
                };
                Grid.SetColumn(openBtn, 4);
                rowGrid.Children.Add(openBtn);

                row.Child = rowGrid;
                _detailContent.Children.Add(row);
            }
        }

        private StackPanel CreateStatBlock(string label, string value, string subtext, Brush valueBrush)
        {
            StackPanel stack = new StackPanel();
            stack.Margin = new Thickness(0, 0, 24, 6);

            TextBlock lbl = new TextBlock();
            lbl.Text = label;
            lbl.FontSize = 10;
            lbl.FontWeight = FontWeights.Bold;
            lbl.Foreground = TextMuted;
            stack.Children.Add(lbl);

            TextBlock val = new TextBlock();
            val.Text = value;
            val.FontSize = 17;
            val.FontWeight = FontWeights.Bold;
            val.Foreground = valueBrush;
            stack.Children.Add(val);

            TextBlock sub = new TextBlock();
            sub.Text = subtext;
            sub.FontSize = 11;
            sub.Foreground = TextSecondary;
            stack.Children.Add(sub);

            return stack;
        }

        private Border CreatePill(string text, Brush fg, string bgHex)
        {
            Border pill = new Border();
            pill.Background = CreateBrush(bgHex);
            pill.BorderBrush = fg;
            pill.BorderThickness = new Thickness(1);
            pill.CornerRadius = new CornerRadius(4);
            pill.Padding = new Thickness(5, 1, 5, 1);
            pill.Margin = new Thickness(8, 0, 0, 0);
            pill.VerticalAlignment = VerticalAlignment.Center;
            pill.Child = new TextBlock
            {
                Text = text,
                Foreground = fg,
                FontSize = 10,
                FontWeight = FontWeights.Bold
            };
            return pill;
        }

        private async void LoadImageAsync(Image target, string url)
        {
            if (target == null || string.IsNullOrWhiteSpace(url))
            {
                return;
            }
            BitmapImage cached;
            if (_imageCache.TryGetValue(url, out cached))
            {
                target.Source = cached;
                return;
            }
            try
            {
                byte[] bytes = await HttpHelper.GetBytesAsync(url);
                BitmapImage bmp = HttpHelper.DecodeFrozenBitmap(bytes);
                if (bmp != null)
                {
                    _imageCache[url] = bmp;
                    target.Source = bmp;
                }
            }
            catch
            {
                // Ignore thumbnail/icon failures gracefully.
            }
        }

        private void OpenDealUrl(string url)
        {
            if (!PlatformHelper.IsAllowedStoreUrl(url))
            {
                SetStatus("Blocked unsupported or invalid store URL.", true);
                return;
            }
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                SetStatus("Opened store link in your default browser.", false);
            }
            catch (Exception ex)
            {
                SetStatus("Could not open browser: " + ex.Message, true);
            }
        }

        private void SetSearchBusy(bool busy)
        {
            _searchButton.IsEnabled = !busy;
            _topDealsButton.IsEnabled = !busy;
        }

        private void SetStatus(string message, bool isError)
        {
            _statusText.Text = message;
            _statusText.Foreground = isError ? DangerRed : TextSecondary;
        }

        private static Brush CreateBrush(string hex)
        {
            SolidColorBrush brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
            brush.Freeze();
            return brush;
        }
    }
}
