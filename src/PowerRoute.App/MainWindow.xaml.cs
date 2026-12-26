using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using PowerRoute.Core.Models;
using PowerRoute.Core.Services;
using PowerRoute.Core.Storage;
using PowerRoute.Platform.Windows;

namespace PowerRoute.App;

public partial class MainWindow : Window
{
    private readonly IPowerStateReader _reader = new WindowsPowerStateReader();
    private readonly LocalDataStore _store = new();
    private readonly Dictionary<string, UIElement> _panels;
    private readonly Dictionary<string, Button> _navigationButtons;
    private LocalDataState _localState = new();
    private CancellationTokenSource? _refreshCancellation;
    private bool _isBusy;

    public MainWindow()
    {
        InitializeComponent();

        OverviewHistoryItems.ItemTemplate = CreateSnapshotTemplate();
        HistoryItems.ItemTemplate = CreateSnapshotTemplate();
        _panels = new Dictionary<string, UIElement>(StringComparer.OrdinalIgnoreCase)
        {
            ["Overview"] = OverviewPanel,
            ["Profiles"] = ProfilesPanel,
            ["Rules"] = RulesPanel,
            ["History"] = HistoryPanel,
            ["Settings"] = SettingsPanel
        };
        _navigationButtons = new Dictionary<string, Button>(StringComparer.OrdinalIgnoreCase)
        {
            ["Overview"] = OverviewNavButton,
            ["Profiles"] = ProfilesNavButton,
            ["Rules"] = RulesNavButton,
            ["History"] = HistoryNavButton,
            ["Settings"] = SettingsNavButton
        };

        SetActiveSection("Overview");
        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            _localState = await _store.LoadAsync();
            ApplyTheme(_localState.Settings.Theme);
            DataPathText.Text = $"Файл состояния: {_store.DataFilePath}";
            RenderHistory();
            await RefreshAsync();
        }
        catch (Exception exception)
        {
            _localState = new LocalDataState();
            DataPathText.Text = $"Папка состояния: {_store.RootDirectory}";
            ShowError("Локальные данные недоступны", "PowerRoute продолжит работу без сохранения истории. " + exception.Message);
            await RefreshAsync();
        }
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _refreshCancellation?.Cancel();
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        if (_isBusy)
        {
            return;
        }

        _isBusy = true;
        _refreshCancellation?.Cancel();
        _refreshCancellation = new CancellationTokenSource();
        BusyBar.Visibility = Visibility.Visible;
        RefreshButton.IsEnabled = false;
        FooterStatusText.Text = "Читаю состояние Windows…";
        ErrorBanner.Visibility = Visibility.Collapsed;

        try
        {
            var snapshot = await _reader.ReadAsync(_refreshCancellation.Token);
            LocalDataStore.AddSnapshot(_localState, snapshot);
            await _store.SaveAsync(_localState, _refreshCancellation.Token);
            RenderSnapshot(snapshot);
            RenderHistory();
            FooterStatusText.Text = "Состояние обновлено безопасно";
        }
        catch (OperationCanceledException)
        {
            FooterStatusText.Text = "Проверка остановлена";
        }
        catch (Exception exception)
        {
            ShowError("Не удалось прочитать состояние", "Системные настройки не менялись. " + exception.Message);
            FooterStatusText.Text = "Нужна повторная проверка";
        }
        finally
        {
            _isBusy = false;
            BusyBar.Visibility = Visibility.Collapsed;
            RefreshButton.IsEnabled = true;
            _refreshCancellation.Dispose();
            _refreshCancellation = null;
        }
    }

    private void RenderSnapshot(PowerStateSnapshot snapshot)
    {
        ActivePlanText.Text = snapshot.ActivePlanName;
        SourceText.Text = snapshot.SourceLabel;
        BatteryText.Text = snapshot.BatteryLabel;
        RemainingText.Text = snapshot.EstimatedRemaining is null
            ? "Остаток времени недоступен"
            : $"До разряда примерно {snapshot.RemainingLabel}";
        SnapshotTimeText.Text = snapshot.CapturedLabel;
        ReadMethodText.Text = snapshot.ReadMethod;
        RouteSourceNode.Text = snapshot.SourceLabel;
        RoutePlanNode.Text = Shorten(snapshot.ActivePlanName, 18);
        RouteDetailText.Text = snapshot.Warning is null
            ? $"{snapshot.SourceLabel} → PowerRoute → {snapshot.ActivePlanName}"
            : $"{snapshot.SourceLabel} → PowerRoute → {snapshot.ActivePlanName}. {snapshot.Warning}";
        RouteSummaryText.Text = snapshot.PowerSource == PowerSource.Battery
            ? "Компьютер работает от батареи. PowerRoute показывает активный план и сохраняет локальный снимок."
            : "Компьютер подключён к сети. PowerRoute показывает активный план и сохраняет локальный снимок.";
        LastUpdatedText.Text = $"Проверено {snapshot.CapturedAt.LocalDateTime.ToString("HH:mm", CultureInfo.InvariantCulture)}";
        PlanStatusText.Text = snapshot.Warning is null ? "Активный план" : "Есть предупреждение";
        PlanStatusText.Foreground = (Brush)FindResource(snapshot.Warning is null ? "SuccessBrush" : "WarningBrush");
        BuildProfiles(snapshot);
    }

    private void RenderHistory()
    {
        var recent = _localState.History.Take(3).ToList();
        OverviewHistoryItems.ItemsSource = recent;
        HistoryItems.ItemsSource = _localState.History;
        OverviewHistoryEmpty.Visibility = recent.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        HistoryEmpty.Visibility = _localState.History.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void BuildProfiles(PowerStateSnapshot snapshot)
    {
        ProfilesItems.Items.Clear();
        ProfilesItems.Items.Add(CreateProfileCard(
            snapshot.ActivePlanName,
            "Активный план, который вернула Windows.",
            "Сейчас активен"));
        ProfilesItems.Items.Add(CreateProfileCard(
            "Доступ к профилям",
            "В этом релизе PowerRoute читает активный план и не изменяет системные настройки.",
            "Только чтение"));
    }

    private Border CreateProfileCard(string title, string description, string badge)
    {
        var border = new Border
        {
            Style = (Style)FindResource("CardBorderStyle"),
            Margin = new Thickness(0, 0, 0, 14)
        };
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = title, Style = (Style)FindResource("SectionTitleTextStyle") });
        stack.Children.Add(new TextBlock
        {
            Text = description,
            Style = (Style)FindResource("MutedTextStyle"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 5, 0, 0)
        });
        grid.Children.Add(stack);
        var badgeBorder = new Border
        {
            Background = (Brush)FindResource("AccentSoftBrush"),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(10, 5, 10, 5),
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(20, 0, 0, 0)
        };
        badgeBorder.Child = new TextBlock
        {
            Text = badge,
            Style = (Style)FindResource("MutedTextStyle"),
            FontSize = 12
        };
        Grid.SetColumn(badgeBorder, 1);
        grid.Children.Add(badgeBorder);
        border.Child = grid;
        return border;
    }

    private static string Shorten(string value, int maxLength)
    {
        return value.Length <= maxLength ? value : value[..(maxLength - 1)] + "…";
    }

    private void ShowError(string title, string message)
    {
        ErrorTitle.Text = title;
        ErrorMessage.Text = message;
        ErrorBanner.Visibility = Visibility.Visible;
    }

    private void NavigationButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string section)
        {
            SetActiveSection(section);
        }
    }

    private void SetActiveSection(string section)
    {
        foreach (var panel in _panels.Values)
        {
            panel.Visibility = Visibility.Collapsed;
        }

        if (_panels.TryGetValue(section, out var activePanel))
        {
            activePanel.Visibility = Visibility.Visible;
        }

        foreach (var entry in _navigationButtons)
        {
            entry.Value.Background = string.Equals(entry.Key, section, StringComparison.OrdinalIgnoreCase)
                ? (Brush)FindResource("AccentSoftBrush")
                : Brushes.Transparent;
        }

        var (title, subtitle) = section switch
        {
            "Profiles" => ("Профили", "Планы питания, которые сообщает Windows"),
            "Rules" => ("Правила", "Объяснения автоматического выбора профиля"),
            "History" => ("История", "Локальные снимки состояния PowerRoute"),
            "Settings" => ("Настройки", "Поведение приложения и локальные данные"),
            _ => ("Обзор", "Состояние питания компьютера сейчас")
        };
        PageTitle.Text = title;
        PageSubtitle.Text = subtitle;
    }

    private async void LightThemeButton_Click(object sender, RoutedEventArgs e)
    {
        await SetThemeAsync("Light");
    }

    private async void DarkThemeButton_Click(object sender, RoutedEventArgs e)
    {
        await SetThemeAsync("Dark");
    }

    private async Task SetThemeAsync(string theme)
    {
        _localState.Settings.Theme = theme;
        ApplyTheme(theme);
        try
        {
            await _store.SaveAsync(_localState);
            FooterStatusText.Text = theme == "Dark" ? "Тёмная тема сохранена" : "Светлая тема сохранена";
        }
        catch (Exception exception)
        {
            ShowError("Тему не удалось сохранить", exception.Message);
        }
    }

    private void ApplyTheme(string theme)
    {
        ((App)Application.Current).ApplyTheme(theme);
        DataPathText.Text = $"Файл состояния: {_store.DataFilePath}";
    }

    private static DataTemplate CreateSnapshotTemplate()
    {
        var template = new DataTemplate(typeof(PowerStateSnapshot));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.PaddingProperty, new Thickness(0, 10, 0, 10));
        border.SetValue(Border.BorderBrushProperty, new DynamicResourceExtension("DividerBrush"));
        border.SetValue(Border.BorderThicknessProperty, new Thickness(0, 0, 0, 1));

        var dockPanel = new FrameworkElementFactory(typeof(DockPanel));
        border.AppendChild(dockPanel);

        var dateText = new FrameworkElementFactory(typeof(TextBlock));
        dateText.SetBinding(TextBlock.TextProperty, new Binding(nameof(PowerStateSnapshot.CapturedLabel)));
        dateText.SetValue(TextBlock.StyleProperty, Application.Current.FindResource("MutedTextStyle"));
        dateText.SetValue(FrameworkElement.WidthProperty, 170d);
        dateText.SetValue(DockPanel.DockProperty, Dock.Left);
        dockPanel.AppendChild(dateText);

        var sourceText = new FrameworkElementFactory(typeof(TextBlock));
        sourceText.SetBinding(TextBlock.TextProperty, new Binding(nameof(PowerStateSnapshot.SourceLabel)));
        sourceText.SetValue(TextBlock.StyleProperty, Application.Current.FindResource("MutedTextStyle"));
        sourceText.SetValue(FrameworkElement.WidthProperty, 110d);
        sourceText.SetValue(DockPanel.DockProperty, Dock.Right);
        dockPanel.AppendChild(sourceText);

        var planText = new FrameworkElementFactory(typeof(TextBlock));
        planText.SetBinding(TextBlock.TextProperty, new Binding(nameof(PowerStateSnapshot.ActivePlanName)));
        planText.SetValue(TextBlock.StyleProperty, Application.Current.FindResource("BodyTextStyle"));
        planText.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
        dockPanel.AppendChild(planText);

        template.VisualTree = border;
        return template;
    }
}




