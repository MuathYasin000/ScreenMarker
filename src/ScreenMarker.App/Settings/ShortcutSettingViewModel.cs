using System.ComponentModel;
using ScreenMarker.App.ViewModels;
using ScreenMarker.Core.Hotkeys;

namespace ScreenMarker.App.Settings;

public sealed class ShortcutSettingViewModel : INotifyPropertyChanged
{
    private readonly Action _onChanged;
    private HotkeyGesture _gesture;
    private HotkeyGesture? _pendingGesture;

    public ShortcutSettingViewModel(
        string actionId,
        string displayName,
        HotkeyGesture gesture,
        HotkeyGesture defaultGesture,
        Action onChanged)
    {
        ActionId = actionId;
        DisplayName = displayName;
        _gesture = gesture;
        DefaultGesture = defaultGesture;
        _onChanged = onChanged;
        ConfirmCommand = new RelayCommand(ConfirmPending);
        CancelCommand = new RelayCommand(CancelPending);
        RestoreDefaultCommand = new RelayCommand(RestoreDefault);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string ActionId { get; }

    public string DisplayName { get; }

    public HotkeyGesture Gesture
    {
        get => _gesture;
        private set
        {
            if (_gesture == value)
            {
                return;
            }

            _gesture = value;
            OnPropertyChanged(nameof(Gesture));
            OnPropertyChanged(nameof(DisplayGesture));
        }
    }

    public HotkeyGesture DefaultGesture { get; }

    public HotkeyGesture? PendingGesture
    {
        get => _pendingGesture;
        private set
        {
            if (_pendingGesture == value)
            {
                return;
            }

            _pendingGesture = value;
            OnPropertyChanged(nameof(PendingGesture));
            OnPropertyChanged(nameof(DisplayGesture));
            OnPropertyChanged(nameof(HasPendingGesture));
        }
    }

    public bool HasPendingGesture => PendingGesture is not null;

    public string DisplayGesture => PendingGesture?.ToString() ?? Gesture.ToString();

    public RelayCommand ConfirmCommand { get; }

    public RelayCommand CancelCommand { get; }

    public RelayCommand RestoreDefaultCommand { get; }

    public void SetPending(HotkeyGesture gesture)
    {
        PendingGesture = gesture;
    }

    public void SetGesture(HotkeyGesture gesture)
    {
        PendingGesture = null;
        Gesture = gesture;
    }

    private void ConfirmPending()
    {
        if (PendingGesture is not { } gesture)
        {
            return;
        }

        PendingGesture = null;
        Gesture = gesture;
        _onChanged();
    }

    private void CancelPending()
    {
        PendingGesture = null;
    }

    private void RestoreDefault()
    {
        SetGesture(DefaultGesture);
        _onChanged();
    }

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
