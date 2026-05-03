using System.Windows.Media;
using Microsoft.Win32;
using Color = System.Windows.Media.Color;
using Colors = System.Windows.Media.Colors;

namespace TinyWindowsForType;

/// <summary>
/// 检测 Windows 系统的亮/暗主题，返回对应颜色方案
/// </summary>
public static class ThemeHelper
{
    public static bool IsLightTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var value = key?.GetValue("AppsUseLightTheme");
            return value is int i && i == 1;
        }
        catch
        {
            return true; // Default to light
        }
    }

    /// <summary>
    /// 根据主题模式返回颜色方案
    /// </summary>
    /// <param name="themeMode">Light / Dark / System</param>
    public static ThemeColors GetColors(string themeMode = "System")
    {
        bool useLight;
        switch (themeMode.ToLower())
        {
            case "light": useLight = true; break;
            case "dark": useLight = false; break;
            default: useLight = IsLightTheme(); break;
        }

        if (useLight)
        {
            return new ThemeColors
            {
                Background = Color.FromRgb(0xF5, 0xF5, 0xF5),
                BackgroundOpacity = 0.98,
                Foreground = Color.FromRgb(0x1A, 0x1A, 0x1A),
                Placeholder = Color.FromArgb(0x80, 0x60, 0x60, 0x60),
                CaretColor = Color.FromRgb(0x00, 0x78, 0xD4), // Windows accent blue
                BorderStart = Color.FromArgb(0x40, 0x00, 0x00, 0x00),
                BorderEnd = Color.FromArgb(0x15, 0x00, 0x00, 0x00),
                StatusDot = Color.FromRgb(0x10, 0xB9, 0x81),
                IconColor = Color.FromArgb(0x70, 0x50, 0x50, 0x50),
                ShadowColor = Colors.Black,
                ShadowOpacity = 0.2,
            };
        }
        else
        {
            return new ThemeColors
            {
                Background = Color.FromRgb(0x2D, 0x2D, 0x30),
                BackgroundOpacity = 0.96,
                Foreground = Color.FromRgb(0xE8, 0xE8, 0xF0),
                Placeholder = Color.FromArgb(0x50, 0xFF, 0xFF, 0xFF),
                CaretColor = Color.FromRgb(0x7C, 0x9A, 0xFF),
                BorderStart = Color.FromArgb(0x40, 0xFF, 0xFF, 0xFF),
                BorderEnd = Color.FromArgb(0x15, 0xFF, 0xFF, 0xFF),
                StatusDot = Color.FromRgb(0x4A, 0xDE, 0x80),
                IconColor = Color.FromArgb(0x50, 0xFF, 0xFF, 0xFF),
                ShadowColor = Colors.Black,
                ShadowOpacity = 0.5,
            };
        }
    }
}

public class ThemeColors
{
    public Color Background { get; set; }
    public double BackgroundOpacity { get; set; }
    public Color Foreground { get; set; }
    public Color Placeholder { get; set; }
    public Color CaretColor { get; set; }
    public Color BorderStart { get; set; }
    public Color BorderEnd { get; set; }
    public Color StatusDot { get; set; }
    public Color IconColor { get; set; }
    public Color ShadowColor { get; set; }
    public double ShadowOpacity { get; set; }
}
