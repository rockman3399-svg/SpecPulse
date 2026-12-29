using System.Windows;
using System.Windows.Media;

namespace SpecPulse.Services;

public static class ThemeService
{
    public static void ApplyTheme(bool isDark)
    {
        var res = System.Windows.Application.Current.Resources;

        if (isDark)
        {
            SetBrush(res, "BgPrimary", "#12151B");
            SetBrush(res, "BgSidebar", "#171B23");
            SetBrush(res, "BgCard", "#1D232E");
            SetBrush(res, "BgCardHover", "#242C3A");
            SetBrush(res, "BgChart", "#11151C");
            SetBrush(res, "BgNavSelected", "#1E2A38");
            SetBrush(res, "BgNavHover", "#1F2735");
            SetBrush(res, "BgBadge", "#1E293B");
            SetBrush(res, "BgBadgeGood", "#143025");
            SetBrush(res, "BgBadgeWarn", "#3B2B12");
            SetBrush(res, "BgBadgeCrit", "#3B1618");
            SetBrush(res, "BgAdminBanner", "#2B2111");
            SetBrush(res, "BorderAdminBanner", "#92400E");
            SetBrush(res, "TextAdminBanner", "#FCD34D");
            SetBrush(res, "BorderBrushSubtle", "#2C3546");
            SetBrush(res, "RowDivider", "#262F3F");
            SetBrush(res, "ChartGrid", "#232B38");
            SetBrush(res, "AccentBrush", "#22C55E");
            SetBrush(res, "AccentBlueBrush", "#38BDF8");
            SetBrush(res, "WarnBrush", "#F59E0B");
            SetBrush(res, "DangerBrush", "#EF4444");
            SetBrush(res, "TextPrimary", "#F1F5F9");
            SetBrush(res, "TextSecondary", "#94A3B8");
            SetBrush(res, "TextMuted", "#64748B");
        }
        else
        {
            SetBrush(res, "BgPrimary", "#F8FAFC");
            SetBrush(res, "BgSidebar", "#FFFFFF");
            SetBrush(res, "BgCard", "#FFFFFF");
            SetBrush(res, "BgCardHover", "#F1F5F9");
            SetBrush(res, "BgChart", "#F1F5F9");
            SetBrush(res, "BgNavSelected", "#E2E8F0");
            SetBrush(res, "BgNavHover", "#F1F5F9");
            SetBrush(res, "BgBadge", "#E2E8F0");
            SetBrush(res, "BgBadgeGood", "#DCFCE7");
            SetBrush(res, "BgBadgeWarn", "#FEF3C7");
            SetBrush(res, "BgBadgeCrit", "#FEE2E2");
            SetBrush(res, "BgAdminBanner", "#FEF3C7");
            SetBrush(res, "BorderAdminBanner", "#F59E0B");
            SetBrush(res, "TextAdminBanner", "#92400E");
            SetBrush(res, "BorderBrushSubtle", "#CBD5E1");
            SetBrush(res, "RowDivider", "#E2E8F0");
            SetBrush(res, "ChartGrid", "#CBD5E1");
            SetBrush(res, "AccentBrush", "#16A34A");
            SetBrush(res, "AccentBlueBrush", "#0284C7");
            SetBrush(res, "WarnBrush", "#D97706");
            SetBrush(res, "DangerBrush", "#DC2626");
            SetBrush(res, "TextPrimary", "#0F172A");
            SetBrush(res, "TextSecondary", "#475569");
            SetBrush(res, "TextMuted", "#64748B");
        }
    }

    private static void SetBrush(ResourceDictionary res, string key, string hex)
    {
        var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex);
        res[key] = new SolidColorBrush(color);
    }
}
