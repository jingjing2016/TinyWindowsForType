using System.Windows;
using System.Windows.Input;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace TinyWindowsForType;

public partial class SettingsWindow : Window
{
    private readonly AppConfig _config;

    // For hotkey recording
    private ModifierKeys _recordedHotkeyModifiers = ModifierKeys.None;
    private Key _recordedHotkeyKey = Key.None;

    // For confirm key recording
    private ModifierKeys _recordedConfirmModifiers = ModifierKeys.None;
    private Key _recordedConfirmKey = Key.None;

    public SettingsWindow(AppConfig config)
    {
        InitializeComponent();
        _config = config;
        HotkeyBox.Text = config.ShowWindowHotkey;
        ConfirmKeyBox.Text = config.ConfirmKey;

        // Select current theme mode in ComboBox
        foreach (System.Windows.Controls.ComboBoxItem item in ThemeModeCombo.Items)
        {
            if ((string)item.Tag == config.ThemeMode)
            {
                ThemeModeCombo.SelectedItem = item;
                break;
            }
        }

        // Initialize history limit
        HistoryLimitSlider.Value = config.HistoryLimit;
        HistoryLimitText.Text = config.HistoryLimit.ToString();
    }

    // ===== Hotkey recording =====
    private void HotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        if (IsModifierOnly(key)) return;

        _recordedHotkeyModifiers = Keyboard.Modifiers;
        _recordedHotkeyKey = key;

        if (_recordedHotkeyModifiers == ModifierKeys.None)
        {
            HotkeyBox.Text = "请至少包含一个修饰键 (Ctrl/Alt/Shift)";
            _recordedHotkeyKey = Key.None;
            return;
        }

        HotkeyBox.Text = AppConfig.HotkeyToString(_recordedHotkeyModifiers, _recordedHotkeyKey);
    }

    private void HotkeyBox_GotFocus(object sender, RoutedEventArgs e)
    {
        HotkeyBox.Text = "请按下快捷键...";
        _recordedHotkeyKey = Key.None;
    }

    private void HotkeyBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (_recordedHotkeyKey == Key.None)
            HotkeyBox.Text = _config.ShowWindowHotkey;
    }

    // ===== Confirm key recording =====
    private void ConfirmKeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        if (IsModifierOnly(key)) return;

        _recordedConfirmModifiers = Keyboard.Modifiers;
        _recordedConfirmKey = key;

        var keyName = key == Key.Return ? "Enter" : key.ToString();
        if (_recordedConfirmModifiers != ModifierKeys.None)
        {
            ConfirmKeyBox.Text = AppConfig.HotkeyToString(_recordedConfirmModifiers, _recordedConfirmKey);
        }
        else
        {
            ConfirmKeyBox.Text = keyName;
        }
    }

    private void ConfirmKeyBox_GotFocus(object sender, RoutedEventArgs e)
    {
        ConfirmKeyBox.Text = "请按下按键...";
        _recordedConfirmKey = Key.None;
    }

    private void ConfirmKeyBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (_recordedConfirmKey == Key.None)
            ConfirmKeyBox.Text = _config.ConfirmKey;
    }

    // ===== Buttons =====
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        // Update hotkey if changed
        if (_recordedHotkeyKey != Key.None && _recordedHotkeyModifiers != ModifierKeys.None)
        {
            _config.ShowWindowHotkey = AppConfig.HotkeyToString(_recordedHotkeyModifiers, _recordedHotkeyKey);
        }

        // Update confirm key if changed
        if (_recordedConfirmKey != Key.None)
        {
            if (_recordedConfirmModifiers != ModifierKeys.None)
                _config.ConfirmKey = AppConfig.HotkeyToString(_recordedConfirmModifiers, _recordedConfirmKey);
            else
                _config.ConfirmKey = _recordedConfirmKey == Key.Return ? "Enter" : _recordedConfirmKey.ToString();
        }

        // Update theme mode
        if (ThemeModeCombo.SelectedItem is System.Windows.Controls.ComboBoxItem selectedTheme)
        {
            _config.ThemeMode = (string)selectedTheme.Tag;
        }

        // Update history limit
        _config.HistoryLimit = (int)HistoryLimitSlider.Value;

        _config.Save();
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private static bool IsModifierOnly(Key key)
    {
        return key is Key.LeftCtrl or Key.RightCtrl
            or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift
            or Key.LWin or Key.RWin;
    }

    private void HistoryLimitSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (HistoryLimitText != null)
        {
            HistoryLimitText.Text = ((int)e.NewValue).ToString();
        }
    }
}
