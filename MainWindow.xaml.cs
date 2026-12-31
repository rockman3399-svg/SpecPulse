using System.Windows;
using System.Windows.Controls;
using SpecPulse.Models;
using SpecPulse.ViewModels;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace SpecPulse;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly Forms.NotifyIcon _trayIcon;
    private readonly Dictionary<HardwareCategory, double> _scrollOffsets = new();
    private bool _isExplicitExit;

    public MainWindow()
    {
        InitializeComponent();
        _vm = new MainViewModel();
        DataContext = _vm;
        SourceInitialized += (_, _) => Services.ThemeService.ApplyWindowTitleBar(this, Services.ThemeService.CurrentIsDark);

        if (_vm.IsAdministrator)
        {
            AdminBanner.Visibility = Visibility.Collapsed;
            ElevateButton.Visibility = Visibility.Collapsed;
        }

        _trayIcon = CreateTrayIcon();
        _vm.TrayTooltipChanged += (_, text) =>
        {
            if (_trayIcon is not null)
                _trayIcon.Text = text;
        };

        Closing += (_, _) => { };
        Closed += (_, _) =>
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _vm.Dispose();
        };
    }

    private Forms.NotifyIcon CreateTrayIcon()
    {
        var menu = new Forms.ContextMenuStrip();
        var showItem = new Forms.ToolStripMenuItem(_vm.Loc.Get("Tray_Show"));
        showItem.Click += (_, _) => RestoreFromTray();

        var themeItem = new Forms.ToolStripMenuItem(_vm.ThemeToggleLabel);
        themeItem.Click += (_, _) =>
        {
            Dispatcher.Invoke(() =>
            {
                _vm.ToggleTheme();
                themeItem.Text = _vm.ThemeToggleLabel;
            });
        };

        var exitItem = new Forms.ToolStripMenuItem(_vm.Loc.Get("Tray_Exit"));
        exitItem.Click += (_, _) =>
        {
            _isExplicitExit = true;
            Close();
        };

        menu.Items.Add(showItem);
        menu.Items.Add(themeItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(exitItem);

        var icon = new Forms.NotifyIcon
        {
            Icon = Drawing.SystemIcons.Information,
            Text = "SpecPulse",
            ContextMenuStrip = menu,
            Visible = true
        };
        icon.DoubleClick += (_, _) => RestoreFromTray();
        return icon;
    }

    private void HideToTray() => Hide();

    public void RestoreFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_isExplicitExit)
        {
            e.Cancel = true;
            HideToTray();
        }
    }

    private void SwitchCategory(HardwareCategory category)
    {
        if (_vm.SelectedCategory == category)
            return;

        _scrollOffsets[_vm.SelectedCategory] = MainScrollViewer.VerticalOffset;
        _vm.SelectedCategory = category;

        var targetOffset = _scrollOffsets.TryGetValue(category, out var saved) ? saved : 0;
        Dispatcher.BeginInvoke(() => MainScrollViewer.ScrollToVerticalOffset(targetOffset),
            System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private void NavItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: HardwareCategory category })
            SwitchCategory(category);
    }

    private void SummaryCard_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: HardwareCategory category })
            SwitchCategory(category);
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e) => await _vm.RefreshAllAsync();
    private void ExportButton_Click(object sender, RoutedEventArgs e) => _vm.ExportReport();
    private void ThemeButton_Click(object sender, RoutedEventArgs e) => _vm.ToggleTheme();
    private void TrayButton_Click(object sender, RoutedEventArgs e) => HideToTray();

    private void OpenSettings_Click(object sender, RoutedEventArgs e)
    {
        var win = new SettingsWindow(_vm) { Owner = this };
        win.ShowDialog();
    }

    private void OpenAbout_Click(object sender, RoutedEventArgs e)
    {
        var win = new AboutWindow(_vm) { Owner = this };
        win.ShowDialog();
    }

    private void ToggleBottomDrawer_Click(object sender, RoutedEventArgs e)
    {
        bool isOpen = BottomChartDrawer.Visibility == Visibility.Visible;
        BottomChartDrawer.Visibility = isOpen ? Visibility.Collapsed : Visibility.Visible;
        DrawerToggleBtn.Content = isOpen ? "▲" : "▼";
    }

    private void ExitMenuItem_Click(object sender, RoutedEventArgs e)
    {
        _isExplicitExit = true;
        Close();
    }

    private void LanguageMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: string code })
        {
            var opt = _vm.LanguageOptions.FirstOrDefault(l => l.Code == code);
            if (opt is not null) _vm.SelectedLanguageOption = opt;
        }
    }

    private void UnitMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: string code })
        {
            var opt = _vm.UnitOptions.FirstOrDefault(u => u.Code == code);
            if (opt is not null) _vm.SelectedUnitOption = opt;
        }
    }

    private void RefreshMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: string tag })
        {
            int? sec = int.TryParse(tag, out var s) ? s : null;
            var opt = _vm.RefreshOptions.FirstOrDefault(r => r.Seconds == sec);
            if (opt is not null) _vm.SelectedRefreshOption = opt;
        }
    }

    private async void RescanDevices_Click(object sender, RoutedEventArgs e) => await _vm.RefreshDevicesAsync();

    private async void EnableDevice_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: PnpDeviceItem dev })
            await _vm.ToggleDeviceAsync(dev, true);
    }

    private async void DisableDevice_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: PnpDeviceItem dev })
            await _vm.ToggleDeviceAsync(dev, false);
    }

    private const double DesignWidth = 960;
    private const double DesignHeight = 640;

    private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        double scaleX = ActualWidth / DesignWidth;
        double scaleY = ActualHeight / DesignHeight;
        double scale = Math.Clamp(Math.Min(scaleX, scaleY), 0.7, 1.25);
        RootScaleTransform.ScaleX = scale;
        RootScaleTransform.ScaleY = scale;
    }

    private void ElevateButton_Click(object sender, RoutedEventArgs e)
    {
        _isExplicitExit = true;
        _vm.RelaunchAsAdministrator();
    }
}
