using System.Drawing;
using System.Windows;
using System.Windows.Interop;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;

namespace TinyWindowsForType;

public partial class App : Application
{
    private System.Windows.Forms.NotifyIcon? _trayIcon;
    private MainWindow? _mainWindow;
    private AppConfig _config = null!;
    private HwndSource? _hotkeySource;
    private const int HOTKEY_ID = 9001;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _config = AppConfig.Load();

        // Create a hidden message-only window for hotkey listening
        var parameters = new HwndSourceParameters("TinyWindowsForType_HotkeyListener")
        {
            Width = 0,
            Height = 0,
            WindowStyle = 0x800000
        };
        _hotkeySource = new HwndSource(parameters);
        _hotkeySource.AddHook(HwndHook);

        RegisterHotkey();
        SetupTrayIcon();

        // Create main window (hidden) and pass config
        _mainWindow = new MainWindow();
        _mainWindow.UpdateConfig(_config);
    }

    private void SetupTrayIcon()
    {
        // Dispose old tray if rebuilding
        if (_trayIcon != null)
        {
            _trayIcon.Dispose();
        }

        _trayIcon = new System.Windows.Forms.NotifyIcon
        {
            Icon = SystemIcons.Application,
            Visible = true,
            Text = "TinyWindowsForType - 快捷输入"
        };

        var menu = new System.Windows.Forms.ContextMenuStrip();

        // Show input
        menu.Items.Add("显示输入框 (" + _config.ShowWindowHotkey + ")", null, (s, e) => ShowInputWindow());
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());

        // Theme menu
        var themeMenu = new System.Windows.Forms.ToolStripMenuItem("窗口主题");
        
        var themeSystem = new System.Windows.Forms.ToolStripMenuItem("跟随系统");
        var themeLight = new System.Windows.Forms.ToolStripMenuItem("浅色");
        var themeDark = new System.Windows.Forms.ToolStripMenuItem("深色");

        themeSystem.Checked = _config.ThemeMode == "System";
        themeLight.Checked = _config.ThemeMode == "Light";
        themeDark.Checked = _config.ThemeMode == "Dark";

        void SetTheme(string mode)
        {
            _config.ThemeMode = mode;
            _config.Save();
            
            themeSystem.Checked = mode == "System";
            themeLight.Checked = mode == "Light";
            themeDark.Checked = mode == "Dark";
            
            _mainWindow?.UpdateConfig(_config);
        }

        themeSystem.Click += (s, e) => SetTheme("System");
        themeLight.Click += (s, e) => SetTheme("Light");
        themeDark.Click += (s, e) => SetTheme("Dark");

        themeMenu.DropDownItems.Add(themeSystem);
        themeMenu.DropDownItems.Add(themeLight);
        themeMenu.DropDownItems.Add(themeDark);
        menu.Items.Add(themeMenu);
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());

        // Usage instructions
        menu.Items.Add("使用说明", null, (s, e) => ShowUsageGuide());
        menu.Items.Add("设置...", null, (s, e) => ShowSettings());
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        menu.Items.Add("重启程序", null, (s, e) => RestartApp());
        menu.Items.Add("退出", null, (s, e) => ExitApp());

        _trayIcon.ContextMenuStrip = menu;
        _trayIcon.DoubleClick += (s, e) => ShowInputWindow();
    }

    private void ShowUsageGuide()
    {
        var guide = $"""
        ═══════════ TinyWindowsForType 使用说明 ═══════════

        【快捷键】
          呼出输入框：{_config.ShowWindowHotkey}
          确认并复制到剪贴板：{_config.ConfirmKey}
          关闭输入框：Esc
          拖动窗口：鼠标左键拖动边框

        【功能说明】
          1. 按快捷键弹出输入框，使用英文输入法时
             会显示 Windows 系统的文本预测建议
          2. 输入完成后，按确认键将文字复制到剪贴板
          3. 按 Esc 或点击窗口外部可关闭输入框
          4. 窗口颜色自动跟随系统亮/暗主题

        【设置】
          右键托盘图标 → 设置，可自定义快捷键

        【启动程序】
          程序路径：{GetExePath()}
        """;

        MessageBox.Show(guide, "TinyWindowsForType - 使用说明",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private string GetExePath()
    {
        return System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName
            ?? "未知路径";
    }

    private void RegisterHotkey()
    {
        if (_hotkeySource == null) return;

        NativeHelper.UnregisterHotKey(_hotkeySource.Handle, HOTKEY_ID);

        var (modifiers, vk) = _config.ParseHotkey();

        if (vk == 0)
        {
            MessageBox.Show(
                $"快捷键 \"{_config.ShowWindowHotkey}\" 格式无效。\n请右键托盘图标修改快捷键。",
                "TinyWindowsForType", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!NativeHelper.RegisterHotKey(_hotkeySource.Handle, HOTKEY_ID, modifiers, vk))
        {
            MessageBox.Show(
                $"快捷键 {_config.ShowWindowHotkey} 注册失败，可能被其他程序占用。\n请右键托盘图标修改快捷键。",
                "TinyWindowsForType", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeHelper.WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
        {
            ToggleInputWindow();
            handled = true;
        }
        return IntPtr.Zero;
    }

    private void ToggleInputWindow()
    {
        if (_mainWindow == null) return;

        if (_mainWindow.IsVisible)
            _mainWindow.HideWindow();
        else
            ShowInputWindow();
    }

    private void ShowInputWindow()
    {
        _mainWindow?.ShowWindow();
    }

    private void ShowSettings()
    {
        var settingsWindow = new SettingsWindow(_config);
        if (settingsWindow.ShowDialog() == true)
        {
            _config.Save();
            RegisterHotkey();
            _mainWindow?.UpdateConfig(_config);
            SetupTrayIcon();
        }
    }

    private void RestartApp()
    {
        var exePath = GetExePath();
        if (exePath != "未知路径")
        {
            System.Diagnostics.Process.Start(exePath);
            ExitApp();
        }
    }

    private void ExitApp()
    {
        if (_hotkeySource != null)
        {
            NativeHelper.UnregisterHotKey(_hotkeySource.Handle, HOTKEY_ID);
            _hotkeySource.Dispose();
        }

        _trayIcon?.Dispose();
        _mainWindow?.Close();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        _hotkeySource?.Dispose();
        base.OnExit(e);
    }
}
