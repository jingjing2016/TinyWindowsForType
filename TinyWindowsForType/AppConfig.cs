using System.IO;
using System.Text.Json;
using System.Windows.Input;

namespace TinyWindowsForType;

public class AppConfig
{
    /// <summary>呼出输入框的全局快捷键</summary>
    public string ShowWindowHotkey { get; set; } = "Ctrl+Alt+Space";

    /// <summary>确认并复制到剪贴板的按键</summary>
    public string ConfirmKey { get; set; } = "Enter";

    /// <summary>主题模式：Light / Dark / System</summary>
    public string ThemeMode { get; set; } = "System";

    /// <summary>窗口位置（-1 表示居中）</summary>
    public double WindowLeft { get; set; } = -1;
    public double WindowTop { get; set; } = -1;

    /// <summary>历史记录最大保存条数 (10-50)</summary>
    public int HistoryLimit { get; set; } = 20;

    /// <summary>输入历史记录</summary>
    public List<string> History { get; set; } = new List<string>();

    private static readonly string ConfigDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "TinyWindowsForType");

    private static readonly string ConfigPath = Path.Combine(ConfigDir, "settings.json");

    public static AppConfig Load()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                var json = File.ReadAllText(ConfigPath);
                return JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();
            }
        }
        catch { }

        var config = new AppConfig();
        config.Save();
        return config;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(ConfigDir);
            var options = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(this, options);
            File.WriteAllText(ConfigPath, json);
        }
        catch { }
    }

    public (uint modifiers, uint vk) ParseHotkey()
    {
        uint modifiers = NativeHelper.MOD_NOREPEAT;
        uint vk = 0;

        var parts = ShowWindowHotkey.Split('+');
        foreach (var part in parts)
        {
            var trimmed = part.Trim();
            switch (trimmed.ToLower())
            {
                case "ctrl":
                case "control":
                    modifiers |= NativeHelper.MOD_CONTROL;
                    break;
                case "alt":
                    modifiers |= NativeHelper.MOD_ALT;
                    break;
                case "shift":
                    modifiers |= NativeHelper.MOD_SHIFT;
                    break;
                case "win":
                case "windows":
                    modifiers |= NativeHelper.MOD_WIN;
                    break;
                default:
                    if (Enum.TryParse<Key>(trimmed, true, out var key))
                    {
                        vk = (uint)KeyInterop.VirtualKeyFromKey(key);
                    }
                    break;
            }
        }

        return (modifiers, vk);
    }

    /// <summary>解析确认键设置，返回 Key 枚举和可能的修饰键</summary>
    public (ModifierKeys modifiers, Key key) ParseConfirmKey()
    {
        var modifiers = ModifierKeys.None;
        var key = Key.Return;

        var parts = ConfirmKey.Split('+');
        foreach (var part in parts)
        {
            var trimmed = part.Trim();
            switch (trimmed.ToLower())
            {
                case "ctrl":
                case "control":
                    modifiers |= ModifierKeys.Control;
                    break;
                case "alt":
                    modifiers |= ModifierKeys.Alt;
                    break;
                case "shift":
                    modifiers |= ModifierKeys.Shift;
                    break;
                default:
                    if (trimmed.ToLower() == "enter" || trimmed.ToLower() == "return")
                        key = Key.Return;
                    else if (Enum.TryParse<Key>(trimmed, true, out var parsedKey))
                        key = parsedKey;
                    break;
            }
        }

        return (modifiers, key);
    }

    public static string HotkeyToString(ModifierKeys modifiers, Key key)
    {
        var parts = new List<string>();
        if (modifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (modifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (modifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        if (modifiers.HasFlag(ModifierKeys.Windows)) parts.Add("Win");
        var keyName = key == Key.Return ? "Enter" : key.ToString();
        parts.Add(keyName);
        return string.Join("+", parts);
    }
}
