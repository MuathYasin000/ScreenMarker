using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ScreenMarker.Core.Drawing;
using ScreenMarker.Core.Hotkeys;
using WpfButton = System.Windows.Controls.Button;
using WpfKeyEventArgs = System.Windows.Input.KeyEventArgs;
using WpfTextBox = System.Windows.Controls.TextBox;

namespace ScreenMarker.App.Settings;

public partial class SettingsPanel : System.Windows.Controls.UserControl
{
    public SettingsPanel()
    {
        InitializeComponent();
    }

    private void OnShortcutGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is WpfTextBox { DataContext: ShortcutSettingViewModel row })
        {
            row.SetPending(row.Gesture);
        }
    }

    private void OnShortcutPreviewKeyDown(object sender, WpfKeyEventArgs e)
    {
        if (sender is not WpfTextBox { DataContext: ShortcutSettingViewModel row })
        {
            return;
        }

        if (TryCreateGesture(e, out var gesture))
        {
            if (gesture.IsRetired)
            {
                (DataContext as SettingsViewModel)?.ReportRetiredShortcut();
            }
            else
            {
                row.SetPending(gesture);
            }

            e.Handled = true;
        }
    }

    private void OnColorSwatchClick(object sender, RoutedEventArgs e)
    {
        if (sender is WpfButton { Tag: string colorHex }
            && DataContext is SettingsViewModel viewModel
            && ColorRgba.TryParseHex(colorHex, out var color))
        {
            viewModel.SetPenColor(color);
        }
    }

    private static bool TryCreateGesture(WpfKeyEventArgs e, out HotkeyGesture gesture)
    {
        gesture = HotkeyGesture.None;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.ImeProcessed)
        {
            key = e.ImeProcessedKey;
        }

        if (!TryMapKey(key, out var hotkeyKey))
        {
            return false;
        }

        var modifiers = HotkeyModifiers.None;
        var keyboardModifiers = Keyboard.Modifiers;
        if (keyboardModifiers.HasFlag(ModifierKeys.Control))
        {
            modifiers |= HotkeyModifiers.Control;
        }

        if (keyboardModifiers.HasFlag(ModifierKeys.Alt))
        {
            modifiers |= HotkeyModifiers.Alt;
        }

        if (keyboardModifiers.HasFlag(ModifierKeys.Shift))
        {
            modifiers |= HotkeyModifiers.Shift;
        }

        if (keyboardModifiers.HasFlag(ModifierKeys.Windows))
        {
            modifiers |= HotkeyModifiers.Windows;
        }

        gesture = new HotkeyGesture(hotkeyKey, modifiers);
        return true;
    }

    private static bool TryMapKey(Key key, out HotkeyKey hotkeyKey)
    {
        hotkeyKey = key switch
        {
            Key.A => HotkeyKey.A,
            Key.B => HotkeyKey.B,
            Key.C => HotkeyKey.C,
            Key.D => HotkeyKey.D,
            Key.E => HotkeyKey.E,
            Key.F => HotkeyKey.F,
            Key.G => HotkeyKey.G,
            Key.H => HotkeyKey.H,
            Key.I => HotkeyKey.I,
            Key.J => HotkeyKey.J,
            Key.K => HotkeyKey.K,
            Key.L => HotkeyKey.L,
            Key.M => HotkeyKey.M,
            Key.N => HotkeyKey.N,
            Key.O => HotkeyKey.O,
            Key.P => HotkeyKey.P,
            Key.Q => HotkeyKey.Q,
            Key.R => HotkeyKey.R,
            Key.S => HotkeyKey.S,
            Key.T => HotkeyKey.T,
            Key.U => HotkeyKey.U,
            Key.V => HotkeyKey.V,
            Key.W => HotkeyKey.W,
            Key.X => HotkeyKey.X,
            Key.Y => HotkeyKey.Y,
            Key.Z => HotkeyKey.Z,
            Key.D0 => HotkeyKey.D0,
            Key.D1 => HotkeyKey.D1,
            Key.D2 => HotkeyKey.D2,
            Key.D3 => HotkeyKey.D3,
            Key.D4 => HotkeyKey.D4,
            Key.D5 => HotkeyKey.D5,
            Key.D6 => HotkeyKey.D6,
            Key.D7 => HotkeyKey.D7,
            Key.D8 => HotkeyKey.D8,
            Key.D9 => HotkeyKey.D9,
            Key.NumPad0 => HotkeyKey.NumPad0,
            Key.NumPad1 => HotkeyKey.NumPad1,
            Key.NumPad2 => HotkeyKey.NumPad2,
            Key.NumPad3 => HotkeyKey.NumPad3,
            Key.NumPad4 => HotkeyKey.NumPad4,
            Key.NumPad5 => HotkeyKey.NumPad5,
            Key.NumPad6 => HotkeyKey.NumPad6,
            Key.NumPad7 => HotkeyKey.NumPad7,
            Key.NumPad8 => HotkeyKey.NumPad8,
            Key.NumPad9 => HotkeyKey.NumPad9,
            Key.F1 => HotkeyKey.F1,
            Key.F2 => HotkeyKey.F2,
            Key.F3 => HotkeyKey.F3,
            Key.F4 => HotkeyKey.F4,
            Key.F5 => HotkeyKey.F5,
            Key.F6 => HotkeyKey.F6,
            Key.F7 => HotkeyKey.F7,
            Key.F8 => HotkeyKey.F8,
            Key.F9 => HotkeyKey.F9,
            Key.F10 => HotkeyKey.F10,
            Key.F11 => HotkeyKey.F11,
            Key.F12 => HotkeyKey.F12,
            Key.Escape => HotkeyKey.Escape,
            _ => HotkeyKey.None,
        };

        return hotkeyKey != HotkeyKey.None;
    }
}
