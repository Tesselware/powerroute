using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using PowerRoute.Core.Models;
using PowerRoute.Core.Services;
using PowerRoute.Core.Storage;
using PowerRoute.Platform.Windows;

namespace PowerRoute.App;

public partial class MainWindow : Window
{
    private readonly IPowerStateReader _reader = new WindowsPowerStateReader();
    private readonly IPowerPlanManager _planManager = new WindowsPowerPlanManager();
    private readonly LocalDataStore _store = new();
    private readonly Dictionary<string, UIElement> _panels;
    private readonly Dictionary<string, Button> _navigationButtons;
    private LocalDataState _localState = new();
    private IReadOnlyList<PowerPlanInfo> _plans = [];
    private PowerStateSnapshot? _currentSnapshot;
    private CancellationTokenSource? _refreshCancellation;
    private bool _isBusy;

    public MainWindow()
    {
        InitializeComponent();

        OverviewHistoryItems.ItemTemplate = CreateSnapshotTemplate();
        HistoryItems.ItemTemplate = CreateSnapshotTemplate();
        SwitchHistoryItems.ItemTemplate = CreateSwitchTemplate();
        RuleSourceComboBox.ItemsSource = new[]
        {
            new RuleSourceOption(PowerRuleSource.Ac, "Когда компьютер работает от сети"),
            new RuleSourceOption(PowerRuleSource.Battery, "Когда компьютер работает от батареи")
        };
        RuleSourceComboBox.SelectedIndex = 0;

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
            RenderSettings();
            RenderHistory();
            RenderRules();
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

    private async void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!_localState.Settings.HotkeysEnabled || Keyboard.Modifiers != (ModifierKeys.Control | ModifierKeys.Shift))
        {
            return;
        }

        switch (e.Key)
        {
            case Key.R:
                e.Handled = true;
                await RefreshAsync();
                break;
            case Key.P:
                e.Handled = true;
                SetActiveSection("Profiles");
                break;
            case Key.H:
                e.Handled = true;
                SetActiveSection("History");
                break;
        }
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        await RefreshAsync();
    }

    private async Task RefreshAsync(bool evaluateAutomaticRules = true)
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
            _plans = await _planManager.GetPlansAsync(_refreshCancellation.Token);

            if (evaluateAutomaticRules && await TryApplyAutomaticRuleAsync(snapshot, _plans, _refreshCancellation.Token))
            {
                snapshot = await _reader.ReadAsync(_refreshCancellation.Token);
                _plans = await _planManager.GetPlansAsync(_refreshCancellation.Token);
            }

            _currentSnapshot = snapshot;
            LocalDataStore.AddSnapshot(_localState, snapshot);
            await _store.SaveAsync(_localState, _refreshCancellation.Token);
            RenderSnapshot(snapshot);
            RenderProfiles();
            RenderRules();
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
            _refreshCancellation?.Dispose();
            _refreshCancellation = null;
        }
    }

    private async Task<bool> TryApplyAutomaticRuleAsync(
        PowerStateSnapshot snapshot,
        IReadOnlyList<PowerPlanInfo> plans,
        CancellationToken cancellationToken)
    {
        if (!_localState.Settings.AutomaticRulesEnabled)
        {
            return false;
        }

        var source = snapshot.PowerSource switch
        {
            PowerSource.Ac => PowerRuleSource.Ac,
            PowerSource.Battery => PowerRuleSource.Battery,
            _ => (PowerRuleSource?)null
        };
        if (source is null)
        {
            return false;
        }

        var rule = _localState.Rules.FirstOrDefault(item => item.IsEnabled && item.Source == source.Value);
        var target = rule is null ? null : plans.FirstOrDefault(plan => plan.Id == rule.TargetPlanId);
        var current = plans.FirstOrDefault(plan => plan.IsActive);
        if (rule is null || target is null || current is null || target.Id == current.Id)
        {
            return false;
        }

        var applied = await ApplyPlanWithBackupAsync(current, target, isUndo: false, "Автоматическое правило", cancellationToken);
        if (applied)
        {
            rule.LastMatchedAt = DateTimeOffset.Now;
            await _store.SaveAsync(_localState, cancellationToken);
        }

        return applied;
    }

    private void RenderSnapshot(PowerStateSnapshot snapshot)
    {
        _currentSnapshot = snapshot;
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
        RenderUndo();
    }

    private void RenderProfiles()
    {
        ProfilesItems.Items.Clear();
        ProfilesStatusText.Text = _plans.Count == 0
            ? "Планы не найдены"
            : $"Доступно планов: {_plans.Count}. Активный план отмечен зелёным статусом.";

        foreach (var plan in _plans)
        {
            ProfilesItems.Items.Add(CreatePowerPlanCard(plan));
        }
    }

    private Border CreatePowerPlanCard(PowerPlanInfo plan)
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
        stack.Children.Add(new TextBlock { Text = plan.Name, Style = (Style)FindResource("SectionTitleTextStyle") });
        stack.Children.Add(new TextBlock
        {
            Text = $"GUID: {plan.Id}",
            Style = (Style)FindResource("MutedTextStyle"),
            Margin = new Thickness(0, 5, 0, 0)
        });
        grid.Children.Add(stack);

        var actionButton = new Button
        {
            Content = plan.IsActive ? "Активен" : "Переключить",
            Tag = plan.Id,
            IsEnabled = !plan.IsActive,
            Style = (Style)FindResource(plan.IsActive ? "SecondaryButtonStyle" : "PrimaryButtonStyle"),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(20, 0, 0, 0)
        };
        actionButton.Click += SwitchPlanButton_Click;
        Grid.SetColumn(actionButton, 1);
        grid.Children.Add(actionButton);
        border.Child = grid;
        return border;
    }

    private async void SwitchPlanButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Guid targetId })
        {
            return;
        }

        var target = _plans.FirstOrDefault(plan => plan.Id == targetId);
        var current = _plans.FirstOrDefault(plan => plan.IsActive);
        if (target is null || current is null || target.Id == current.Id)
        {
            return;
        }

        if (_localState.Settings.ConfirmBeforeSwitching)
        {
            var dialog = new SwitchPreviewWindow(current, target, "Ручное переключение");
            dialog.Owner = this;
            if (dialog.ShowDialog() != true)
            {
                FooterStatusText.Text = "Переключение отменено";
                return;
            }
        }

        var applied = await ApplyPlanWithBackupAsync(current, target, isUndo: false, "Ручное переключение", CancellationToken.None);
        if (applied)
        {
            await RefreshAsync(evaluateAutomaticRules: false);
        }
    }

    private async void UndoButton_Click(object sender, RoutedEventArgs e)
    {
        var backup = _localState.LastSwitchBackup;
        var current = _plans.FirstOrDefault(plan => plan.IsActive);
        if (backup is null || backup.IsReverted || current is null)
        {
            return;
        }

        var target = new PowerPlanInfo
        {
            Id = backup.PreviousPlanId,
            Name = backup.PreviousPlanName,
            IsActive = false
        };

        if (_localState.Settings.ConfirmBeforeSwitching)
        {
            var dialog = new SwitchPreviewWindow(current, target, "Отмена последнего переключения");
            dialog.Owner = this;
            if (dialog.ShowDialog() != true)
            {
                FooterStatusText.Text = "Отмена переключения остановлена";
                return;
            }
        }

        var reverted = await ApplyPlanWithBackupAsync(current, target, isUndo: true, "Отмена переключения", CancellationToken.None);
        if (reverted)
        {
            LocalDataStore.MarkBackupReverted(_localState, DateTimeOffset.Now);
            await _store.SaveAsync(_localState);
            await RefreshAsync(evaluateAutomaticRules: false);
        }
    }

    private async Task<bool> ApplyPlanWithBackupAsync(
        PowerPlanInfo current,
        PowerPlanInfo target,
        bool isUndo,
        string reason,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.Now;
        var record = new PowerPlanSwitchRecord
        {
            OccurredAt = now,
            FromPlanId = current.Id,
            FromPlanName = current.Name,
            ToPlanId = target.Id,
            ToPlanName = target.Name,
            IsUndo = isUndo
        };

        if (!isUndo)
        {
            LocalDataStore.SetBackup(_localState, new PowerPlanBackup
            {
                PreviousPlanId = current.Id,
                PreviousPlanName = current.Name,
                AppliedPlanId = target.Id,
                AppliedPlanName = target.Name,
                CreatedAt = now
            });
        }

        try
        {
            FooterStatusText.Text = $"Применяю план: {target.Name}…";
            await _planManager.ApplyPlanAsync(target.Id, cancellationToken);
            record.Succeeded = true;
            FooterStatusText.Text = isUndo ? "Предыдущий план восстановлен" : $"План применён: {target.Name}";
        }
        catch (OperationCanceledException)
        {
            record.Error = "Операция отменена.";
            FooterStatusText.Text = "Переключение остановлено";
        }
        catch (Exception exception)
        {
            record.Error = exception.Message;
            ShowError("План не применён", "Windows не изменила активный план. " + exception.Message);
            FooterStatusText.Text = "Нужна повторная проверка";
        }

        if (!record.Succeeded && !isUndo)
        {
            _localState.LastSwitchBackup = null;
        }

        LocalDataStore.AddSwitchRecord(_localState, record);
        await _store.SaveAsync(_localState);
        RenderUndo();
        return record.Succeeded;
    }

    private void RenderUndo()
    {
        UndoButton.Visibility = _localState.LastSwitchBackup is { IsReverted: false }
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void RenderHistory()
    {
        var recent = _localState.History.Take(3).ToList();
        OverviewHistoryItems.ItemsSource = recent;
        HistoryItems.ItemsSource = _localState.History;
        SwitchHistoryItems.ItemsSource = _localState.SwitchHistory;
        OverviewHistoryEmpty.Visibility = recent.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        HistoryEmpty.Visibility = _localState.History.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        SwitchHistoryEmpty.Visibility = _localState.SwitchHistory.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RenderRules()
    {
        RuleTargetComboBox.ItemsSource = _plans;
        if (RuleTargetComboBox.SelectedItem is null)
        {
            RuleTargetComboBox.SelectedItem = _plans.FirstOrDefault(plan => plan.IsActive) ?? _plans.FirstOrDefault();
        }

        RulesItems.Items.Clear();
        foreach (var rule in _localState.Rules)
        {
            RulesItems.Items.Add(CreateRuleCard(rule));
        }

        RulesEmpty.Visibility = _localState.Rules.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private Border CreateRuleCard(PowerRouteRule rule)
    {
        var border = new Border
        {
            Style = (Style)FindResource("CardBorderStyle"),
            Margin = new Thickness(0, 0, 0, 14)
        };
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = rule.Summary, Style = (Style)FindResource("BodyTextStyle"), FontWeight = FontWeights.SemiBold });
        stack.Children.Add(new TextBlock { Text = rule.LastMatchedAt is null ? "Ещё не срабатывало" : $"Последнее срабатывание: {rule.LastMatchedAt.Value.LocalDateTime:dd.MM.yyyy HH:mm}", Style = (Style)FindResource("MutedTextStyle"), Margin = new Thickness(0, 5, 0, 0) });
        grid.Children.Add(stack);

        var toggle = new CheckBox
        {
            Content = rule.StateLabel,
            IsChecked = rule.IsEnabled,
            Tag = rule.Id,
            Style = (Style)FindResource("CheckBoxStyle"),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(20, 0, 14, 0)
        };
        toggle.Click += RuleToggle_Click;
        Grid.SetColumn(toggle, 1);
        grid.Children.Add(toggle);

        var delete = new Button
        {
            Content = "Удалить",
            Tag = rule.Id,
            Style = (Style)FindResource("SecondaryButtonStyle"),
            VerticalAlignment = VerticalAlignment.Center
        };
        delete.Click += DeleteRuleButton_Click;
        Grid.SetColumn(delete, 2);
        grid.Children.Add(delete);
        border.Child = grid;
        return border;
    }

    private async void SaveRuleButton_Click(object sender, RoutedEventArgs e)
    {
        if (RuleSourceComboBox.SelectedItem is not RuleSourceOption source || RuleTargetComboBox.SelectedItem is not PowerPlanInfo target)
        {
            ShowError("Правило не сохранено", "Выберите источник питания и план назначения.");
            return;
        }

        var rule = _localState.Rules.FirstOrDefault(item => item.Source == source.Source);
        if (rule is null)
        {
            rule = new PowerRouteRule { Source = source.Source };
            _localState.Rules.Add(rule);
        }

        rule.Name = $"{source.Label} → {target.Name}";
        rule.TargetPlanId = target.Id;
        rule.TargetPlanName = target.Name;
        rule.IsEnabled = RuleEnabledCheckBox.IsChecked == true;
        await _store.SaveAsync(_localState);
        RenderRules();
        FooterStatusText.Text = "Правило сохранено локально";
    }

    private async void RuleToggle_Click(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { Tag: Guid ruleId })
        {
            var rule = _localState.Rules.FirstOrDefault(item => item.Id == ruleId);
            if (rule is not null)
            {
                rule.IsEnabled = sender is CheckBox checkbox && checkbox.IsChecked == true;
                await _store.SaveAsync(_localState);
                RenderRules();
            }
        }
    }

    private async void DeleteRuleButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Guid ruleId })
        {
            return;
        }

        var result = MessageBox.Show(this, "Удалить это правило?", "Удаление правила", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        _localState.Rules.RemoveAll(item => item.Id == ruleId);
        await _store.SaveAsync(_localState);
        RenderRules();
        FooterStatusText.Text = "Правило удалено";
    }

    private void RenderSettings()
    {
        ConfirmSwitchCheckBox.IsChecked = _localState.Settings.ConfirmBeforeSwitching;
        AutomaticRulesCheckBox.IsChecked = _localState.Settings.AutomaticRulesEnabled;
        HotkeysCheckBox.IsChecked = _localState.Settings.HotkeysEnabled;
    }

    private async void SettingsCheckBox_Click(object sender, RoutedEventArgs e)
    {
        _localState.Settings.ConfirmBeforeSwitching = ConfirmSwitchCheckBox.IsChecked == true;
        _localState.Settings.AutomaticRulesEnabled = AutomaticRulesCheckBox.IsChecked == true;
        _localState.Settings.HotkeysEnabled = HotkeysCheckBox.IsChecked == true;
        await _store.SaveAsync(_localState);
        FooterStatusText.Text = "Настройки сохранены";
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
            "Profiles" => ("Профили", "Планы питания Windows и безопасное переключение"),
            "Rules" => ("Правила", "Автоматизация по источнику питания"),
            "History" => ("История", "Снимки состояния и переключения планов"),
            "Settings" => ("Настройки", "Поведение приложения и локальные данные"),
            _ => ("Обзор", "Состояние питания компьютера сейчас")
        };
        PageTitle.Text = title;
        PageSubtitle.Text = subtitle;
    }

    private static string Shorten(string value, int maxLength)
    {
        return value.Length <= maxLength ? value : value[..(maxLength - 1)] + "…";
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

    private static DataTemplate CreateSwitchTemplate()
    {
        var template = new DataTemplate(typeof(PowerPlanSwitchRecord));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.PaddingProperty, new Thickness(0, 10, 0, 10));
        border.SetValue(Border.BorderBrushProperty, new DynamicResourceExtension("DividerBrush"));
        border.SetValue(Border.BorderThicknessProperty, new Thickness(0, 0, 0, 1));
        var dockPanel = new FrameworkElementFactory(typeof(DockPanel));
        border.AppendChild(dockPanel);

        var dateText = new FrameworkElementFactory(typeof(TextBlock));
        dateText.SetBinding(TextBlock.TextProperty, new Binding(nameof(PowerPlanSwitchRecord.OccurredLabel)));
        dateText.SetValue(TextBlock.StyleProperty, Application.Current.FindResource("MutedTextStyle"));
        dateText.SetValue(FrameworkElement.WidthProperty, 170d);
        dateText.SetValue(DockPanel.DockProperty, Dock.Left);
        dockPanel.AppendChild(dateText);

        var resultText = new FrameworkElementFactory(typeof(TextBlock));
        resultText.SetBinding(TextBlock.TextProperty, new Binding(nameof(PowerPlanSwitchRecord.ResultLabel)));
        resultText.SetValue(TextBlock.StyleProperty, Application.Current.FindResource("MutedTextStyle"));
        resultText.SetValue(FrameworkElement.WidthProperty, 90d);
        resultText.SetValue(DockPanel.DockProperty, Dock.Right);
        dockPanel.AppendChild(resultText);

        var planText = new FrameworkElementFactory(typeof(TextBlock));
        planText.SetBinding(TextBlock.TextProperty, new Binding(nameof(PowerPlanSwitchRecord.ToPlanName)));
        planText.SetValue(TextBlock.StyleProperty, Application.Current.FindResource("BodyTextStyle"));
        planText.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
        dockPanel.AppendChild(planText);
        template.VisualTree = border;
        return template;
    }

    private sealed class RuleSourceOption
    {
        public RuleSourceOption(PowerRuleSource source, string label)
        {
            Source = source;
            Label = label;
        }

        public PowerRuleSource Source { get; }
        public string Label { get; }
        public override string ToString() => Label;
    }
}

