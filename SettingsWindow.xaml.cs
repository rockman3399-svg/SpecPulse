using System.Windows;
using SpecPulse.ViewModels;

namespace SpecPulse;

public partial class SettingsWindow : Window
{
    private readonly MainViewModel _vm;

    public SettingsWindow(MainViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        DataContext = _vm;
        SourceInitialized += (_, _) => Services.ThemeService.ApplyWindowTitleBar(this, Services.ThemeService.CurrentIsDark);

        LanguageCombo.ItemsSource = _vm.LanguageOptions;
        LanguageCombo.SelectedItem = _vm.SelectedLanguageOption;

        RefreshCombo.ItemsSource = _vm.RefreshOptions;
        RefreshCombo.SelectedItem = _vm.SelectedRefreshOption;

        if (_vm.IsDarkTheme)
            DarkRadio.IsChecked = true;
        else
            LightRadio.IsChecked = true;

        if (_vm.SelectedUnitOption.Code == "F")
            FahrenheitRadio.IsChecked = true;
        else
            CelsiusRadio.IsChecked = true;

        CpuTempBox.Text = _vm.Settings.CpuTempWarnC.ToString("0");
        GpuTempBox.Text = _vm.Settings.GpuTempWarnC.ToString("0");
        DiskTempBox.Text = _vm.Settings.DiskTempWarnC.ToString("0");
        CpuUsageBox.Text = _vm.Settings.CpuUsageWarnPct.ToString("0");
        RamUsageBox.Text = _vm.Settings.RamUsageWarnPct.ToString("0");
        DiskHealthBox.Text = _vm.Settings.DiskHealthLowPct.ToString("0");
    }

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        if (LanguageCombo.SelectedItem is LanguageOption lang)
            _vm.SelectedLanguageOption = lang;

        if (RefreshCombo.SelectedItem is RefreshOption refresh)
            _vm.SelectedRefreshOption = refresh;

        bool wantDark = DarkRadio.IsChecked == true;
        if (wantDark != _vm.IsDarkTheme)
            _vm.ToggleTheme();

        var wantUnit = FahrenheitRadio.IsChecked == true ? "F" : "C";
        var unitOpt = _vm.UnitOptions.FirstOrDefault(u => u.Code == wantUnit);
        if (unitOpt is not null)
            _vm.SelectedUnitOption = unitOpt;

        if (double.TryParse(CpuTempBox.Text, out var ct) && ct >= 0) _vm.Settings.CpuTempWarnC = ct;
        if (double.TryParse(GpuTempBox.Text, out var gt) && gt >= 0) _vm.Settings.GpuTempWarnC = gt;
        if (double.TryParse(DiskTempBox.Text, out var dt) && dt >= 0) _vm.Settings.DiskTempWarnC = dt;
        if (double.TryParse(CpuUsageBox.Text, out var cu) && cu >= 0) _vm.Settings.CpuUsageWarnPct = cu;
        if (double.TryParse(RamUsageBox.Text, out var ru) && ru >= 0) _vm.Settings.RamUsageWarnPct = ru;
        if (double.TryParse(DiskHealthBox.Text, out var dh) && dh >= 0) _vm.Settings.DiskHealthLowPct = dh;
        _vm.SaveSettings();

        DialogResult = true;
        Close();
    }
}
