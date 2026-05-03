using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using Clipboard = System.Windows.Clipboard;

namespace TinyWindowsForType;

public partial class MainWindow : Window
{
    private AppConfig _config;
    private ModifierKeys _confirmModifiers;
    private Key _confirmKey;
    private int _historyIndex = -1;

    private const double BaseWindowHeight = 80;   // Single-line window height
    private const double LineHeight = 26;          // Height per additional line

    public MainWindow()
    {
        InitializeComponent();

        // Set InputScope to enable Windows text prediction
        var inputScope = new InputScope();
        inputScope.Names.Add(new InputScopeName(InputScopeNameValue.Default));
        InputBox.InputScope = inputScope;

        // Allow dragging from anywhere on the window (including over the TextBox)
        PreviewMouseLeftButtonDown += (s, e) =>
        {
            // Only drag if clicking outside the TextBox, or if TextBox is empty
            // Use a small trick: if the source is the TextBox and it has text, let it handle normally
            if (e.Source == InputBox && InputBox.Text.Length > 0)
                return;

            if (e.ChangedButton == MouseButton.Left)
            {
                DragMove();
                SavePosition();
                // Re-focus the TextBox after drag
                InputBox.Focus();
            }
        };

        Deactivated += MainWindow_Deactivated;

        // Default config
        _config = new AppConfig();
        _confirmKey = Key.Return;
        _confirmModifiers = ModifierKeys.None;

        ApplyTheme();
    }

    /// <summary>更新配置（由 App 调用）</summary>
    public void UpdateConfig(AppConfig config)
    {
        _config = config;
        var (mod, key) = config.ParseConfirmKey();
        _confirmModifiers = mod;
        _confirmKey = key;
        UpdatePlaceholder();
        ApplyTheme();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var source = System.Windows.Interop.HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(this).Handle);
        source?.AddHook(WndProc);
    }

    private const int WM_INPUTLANGCHANGE = 0x0051;
    private const int WM_IME_NOTIFY = 0x0282;
    private const int IMN_SETCONVERSIONMODE = 0x0006;
    private const int IMN_SETOPENSTATUS = 0x0008;

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_INPUTLANGCHANGE)
        {
            UpdateImeStatus();
        }
        else if (msg == WM_IME_NOTIFY)
        {
            if (wParam.ToInt32() == IMN_SETCONVERSIONMODE || wParam.ToInt32() == IMN_SETOPENSTATUS)
            {
                UpdateImeStatus();
            }
        }
        return IntPtr.Zero;
    }

    private void SetImeIndicator(string text)
    {
        IconText.Text = text;
        if (text == "中")
        {
            // Use a highly visible, pleasant green for Chinese mode
            IconText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(39, 174, 96));
        }
        else
        {
            // Revert to the default theme color for English mode
            var colors = ThemeHelper.GetColors(_config.ThemeMode);
            IconText.Foreground = new SolidColorBrush(colors.IconColor);
        }
    }

    private void UpdateImeStatus()
    {
        var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero) return;
        
        // 1. Check Keyboard Layout (Language)
        var threadId = NativeHelper.GetWindowThreadProcessId(handle, IntPtr.Zero);
        var hkl = NativeHelper.GetKeyboardLayout(threadId);
        int langId = (int)hkl & 0xFFFF;

        if (langId != 0x0804) // Not Chinese Simplified
        {
            SetImeIndicator("英");
            return;
        }

        // 2. Check IME Mode
        IntPtr hImeWnd = NativeHelper.ImmGetDefaultIMEWnd(handle);
        if (hImeWnd != IntPtr.Zero)
        {
            IntPtr status = NativeHelper.SendMessage(hImeWnd, NativeHelper.WM_IME_CONTROL, (IntPtr)NativeHelper.IMC_GETOPENSTATUS, IntPtr.Zero);
            if (status.ToInt32() == 0)
            {
                SetImeIndicator("英");
                return;
            }

            IntPtr convMode = NativeHelper.SendMessage(hImeWnd, NativeHelper.WM_IME_CONTROL, (IntPtr)NativeHelper.IMC_GETCONVERSIONMODE, IntPtr.Zero);
            if ((convMode.ToInt32() & 1) == 1 || convMode.ToInt32() == 1025) // Mode 1 or 1025 is Native (Chinese)
            {
                SetImeIndicator("中");
            }
            else
            {
                SetImeIndicator("英");
            }
        }
        else
        {
            SetImeIndicator("英");
        }
    }

    private void ApplyTheme()
    {
        var colors = ThemeHelper.GetColors(_config.ThemeMode);

        // Background
        MainBorder.Background = new SolidColorBrush(colors.Background) { Opacity = colors.BackgroundOpacity };

        // Border gradient
        MainBorder.BorderBrush = new LinearGradientBrush(
            colors.BorderStart, colors.BorderEnd,
            new System.Windows.Point(0, 0), new System.Windows.Point(1, 1));

        // Shadow
        Shadow.Color = colors.ShadowColor;
        Shadow.Opacity = colors.ShadowOpacity;

        // TextBox
        InputBox.Foreground = new SolidColorBrush(colors.Foreground);
        InputBox.CaretBrush = new SolidColorBrush(colors.CaretColor);

        // Placeholder
        PlaceholderText.Foreground = new SolidColorBrush(colors.Placeholder);

        // Icon
        IconText.Foreground = new SolidColorBrush(colors.IconColor);

        // Status dot
        StatusDot.Background = new SolidColorBrush(colors.StatusDot);

        // History Popup
        if (PopupBorder != null)
        {
            PopupBorder.Background = new SolidColorBrush(colors.Background) { Opacity = colors.BackgroundOpacity };
            PopupBorder.BorderBrush = new LinearGradientBrush(
                colors.BorderStart, colors.BorderEnd,
                new System.Windows.Point(0, 0), new System.Windows.Point(1, 1));
            PopupShadow.Color = colors.ShadowColor;
            PopupShadow.Opacity = colors.ShadowOpacity;
        }

        if (HistoryListBox != null)
        {
            HistoryListBox.Foreground = new SolidColorBrush(colors.Foreground);
        }
    }

    public void ShowWindow()
    {
        ApplyTheme(); // Re-detect theme each time

        // Use saved position if available, otherwise center on screen
        if (_config.WindowLeft >= 0 && _config.WindowTop >= 0)
        {
            Left = _config.WindowLeft;
            Top = _config.WindowTop;
        }
        else
        {
            var screen = System.Windows.Forms.Screen.FromPoint(
                System.Windows.Forms.Cursor.Position);
            var workArea = screen.WorkingArea;
            Left = workArea.Left + (workArea.Width - Width) / 2;
            Top = workArea.Top + (workArea.Height - Height) / 2 - 100;
        }

        InputBox.Clear();
        _historyIndex = -1;
        Height = BaseWindowHeight; // Reset to single line
        UpdatePlaceholder();

        Visibility = Visibility.Visible;
        Activate();
        InputBox.Focus();
        UpdateImeStatus();
    }

    public void HideWindow()
    {
        if (Visibility != Visibility.Visible) return;
        SaveHistory();
        Visibility = Visibility.Hidden;
    }

    private void SaveHistory()
    {
        var text = InputBox.Text.Trim();
        if (string.IsNullOrEmpty(text)) return;

        // Don't save if it's the exact same as the last item
        if (_config.History.Count == 0 || _config.History[^1] != text)
        {
            _config.History.Add(text);
            
            // Apply limit
            while (_config.History.Count > _config.HistoryLimit)
            {
                _config.History.RemoveAt(0);
            }
            _config.Save();
        }
    }

    private void SavePosition()
    {
        _config.WindowLeft = Left;
        _config.WindowTop = Top;
        _config.Save();
    }

    private void MainWindow_Deactivated(object? sender, EventArgs e)
    {
        if (Visibility == Visibility.Visible)
        {
            HideWindow();
        }
    }

    private void InputBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        if (key == Key.Escape)
        {
            HideWindow();
            e.Handled = true;
            return;
        }

        // History Navigation
        if (key == Key.Up)
        {
            var lineIndex = InputBox.GetLineIndexFromCharacterIndex(InputBox.CaretIndex);
            if (lineIndex == 0)
            {
                NavigateHistory(-1);
                e.Handled = true;
                return;
            }
        }
        if (key == Key.Down)
        {
            var lineIndex = InputBox.GetLineIndexFromCharacterIndex(InputBox.CaretIndex);
            if (lineIndex == InputBox.LineCount - 1)
            {
                ShowHistoryDropdown();
                e.Handled = true;
                return;
            }
        }

        // Shift+Enter = insert new line
        if (key == Key.Return && Keyboard.Modifiers == ModifierKeys.Shift)
        {
            var caretIndex = InputBox.CaretIndex;
            InputBox.Text = InputBox.Text.Insert(caretIndex, Environment.NewLine);
            InputBox.CaretIndex = caretIndex + Environment.NewLine.Length;
            e.Handled = true;
            return;
        }

        // Check if pressed key matches configured confirm key
        if (key == _confirmKey && Keyboard.Modifiers == _confirmModifiers)
        {
            CopyToClipboard(autoPaste: false);
            e.Handled = true;
        }
    }

    private void InputBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        UpdatePlaceholder();
        AdjustWindowHeight();
    }

    /// <summary>根据文本行数动态调整窗口高度</summary>
    private void AdjustWindowHeight()
    {
        var lineCount = InputBox.LineCount;
        if (lineCount < 1) lineCount = 1;

        var targetHeight = BaseWindowHeight + (lineCount - 1) * LineHeight;
        if (Math.Abs(Height - targetHeight) > 1)
        {
            Height = targetHeight;
        }
    }

    private void UpdatePlaceholder()
    {
        if (PlaceholderText != null)
        {
            PlaceholderText.Text = $"输入文字... (Esc 关闭, {_config.ConfirmKey} 复制)";
            PlaceholderText.Visibility = string.IsNullOrEmpty(InputBox.Text)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
    }

    private void CopyToClipboard(bool autoPaste = false)
    {
        var text = InputBox.Text;
        
        // Hide window immediately to prevent UI stutter and return focus to previous window
        HideWindow();

        if (!string.IsNullOrWhiteSpace(text))
        {
            // Defer the clipboard operation to run after the UI has been updated (window hidden)
            System.Windows.Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                try
                {
                    Clipboard.SetText(text);
                    
                    if (autoPaste)
                    {
                        // Wait a bit to ensure the previous window has fully regained focus
                        await System.Threading.Tasks.Task.Delay(100);
                        System.Windows.Forms.SendKeys.SendWait("^v");
                    }
                }
                catch { }
            }, System.Windows.Threading.DispatcherPriority.Background);
        }
    }

    private void NavigateHistory(int direction)
    {
        if (_config.History.Count == 0) return;
        var limitIndex = Math.Max(0, _config.History.Count - 5);

        if (_historyIndex == -1)
        {
            if (direction == -1) // Up
                _historyIndex = _config.History.Count - 1;
            else
                return;
        }
        else
        {
            _historyIndex += direction;
        }

        if (_historyIndex < limitIndex)
        {
            _historyIndex = -1;
            InputBox.Clear();
            return;
        }
        
        if (_historyIndex >= _config.History.Count)
        {
            _historyIndex = _config.History.Count - 1;
        }

        InputBox.Text = _config.History[_historyIndex];
        InputBox.CaretIndex = InputBox.Text.Length;
    }

    private void ShowHistoryDropdown()
    {
        if (_config.History.Count == 0) return;

        // Populate items in reverse order (newest first)
        HistoryListBox.ItemsSource = System.Linq.Enumerable.Reverse(_config.History).ToList();
        HistoryPopup.IsOpen = true;
        
        // Focus the ListBox to allow immediate keyboard navigation
        HistoryListBox.Focus();
        if (HistoryListBox.Items.Count > 0)
        {
            HistoryListBox.SelectedIndex = 0;
            // Delaying the item focus slightly ensures the container is generated
            System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
            {
                var item = (System.Windows.Controls.ListBoxItem)HistoryListBox.ItemContainerGenerator.ContainerFromIndex(0);
                item?.Focus();
            }, System.Windows.Threading.DispatcherPriority.Input);
        }
    }

    private void HistoryListBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            HistoryPopup.IsOpen = false;
            InputBox.Focus();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Up)
        {
            if (HistoryListBox.SelectedIndex == 0)
            {
                HistoryPopup.IsOpen = false;
                InputBox.Focus();
                e.Handled = true;
                return;
            }
        }

        if (e.Key == Key.Right)
        {
            if (HistoryListBox.SelectedItem is string selected)
            {
                InputBox.Text = selected;
                InputBox.CaretIndex = InputBox.Text.Length;
                HistoryPopup.IsOpen = false;
                InputBox.Focus();
                e.Handled = true;
            }
            return;
        }

        if (e.Key == Key.C && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            if (HistoryListBox.SelectedItem is string selected)
            {
                InputBox.Text = selected;
                HistoryPopup.IsOpen = false;
                CopyToClipboard(autoPaste: false);
                e.Handled = true;
            }
            return;
        }

        if (e.Key == Key.Back || e.Key == Key.Delete)
        {
            if (HistoryListBox.SelectedItem is string selected)
            {
                int index = HistoryListBox.SelectedIndex;
                _config.History.Remove(selected);
                _config.Save();

                if (_config.History.Count == 0)
                {
                    HistoryPopup.IsOpen = false;
                    InputBox.Focus();
                }
                else
                {
                    HistoryListBox.ItemsSource = System.Linq.Enumerable.Reverse(_config.History).ToList();
                    int nextIndex = Math.Min(index, HistoryListBox.Items.Count - 1);
                    HistoryListBox.SelectedIndex = nextIndex;
                    System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                    {
                        var item = (System.Windows.Controls.ListBoxItem)HistoryListBox.ItemContainerGenerator.ContainerFromIndex(nextIndex);
                        item?.Focus();
                    }, System.Windows.Threading.DispatcherPriority.Input);
                }
                e.Handled = true;
            }
            return;
        }

        if (e.Key == Key.Enter)
        {
            if (HistoryListBox.SelectedItem is string selected)
            {
                InputBox.Text = selected;
                HistoryPopup.IsOpen = false;
                CopyToClipboard(autoPaste: true);
                e.Handled = true;
            }
            return;
        }
    }
}