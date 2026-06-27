namespace ScreenMarker.App.Lifecycle;

public interface ISingleInstanceService : IDisposable
{
    event EventHandler? ActivationRequested;

    bool TryAcquire();

    void StartListening();

    Task<bool> SignalExistingInstanceAsync(CancellationToken cancellationToken = default);
}
