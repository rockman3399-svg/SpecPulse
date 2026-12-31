using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using SpecPulse.ViewModels;

namespace SpecPulse;

public partial class AboutWindow : Window
{
    public AboutWindow(MainViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        SourceInitialized += (_, _) => Services.ThemeService.ApplyWindowTitleBar(this, Services.ThemeService.CurrentIsDark);

        var version = Assembly.GetExecutingAssembly().GetName().Version;
        var arch = Environment.Is64BitProcess ? "64-bit" : "32-bit";
        VersionText.Text = $"v{version?.ToString(3) ?? "1.0.0"} ({arch})";
        RuntimeText.Text = $"{vm.Loc.Get("About_Runtime")}: {RuntimeInformation.FrameworkDescription}";
    }
}
