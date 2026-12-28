using Kyuto.Core;
using Kyuto.Core.Discord;

namespace Kyuto.App.Services;

/// <summary>Where the connection to Discord stands, as settings shows it.</summary>
internal enum DiscordState
{
    /// <summary>Turned off in settings.</summary>
    Off,
    /// <summary>On, but there is no Application ID to connect with.</summary>
    NoClientId,
    /// <summary>Discord did not accept the Application ID.</summary>
    InvalidId,
    /// <summary>On, but Discord is not running (or not ready): it is looked for again every few seconds.</summary>
    Waiting,
    Connected
}

/// <summary>
/// Keeps the card on Discord equal to what <see cref="Show"/> was last given. Everything slow (finding Discord,
/// connecting, writing) happens on its own task, so the player never waits for Discord. Callers may use it from any
/// thread. Discord limits how often a card may change, so a change that comes too soon waits and only the latest one
/// is sent.
/// </summary>
internal sealed class DiscordPresenceService : IDisposable
{
    private static readonly TimeSpan RetryEvery = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan MinGap = TimeSpan.FromSeconds(3);

    private readonly Lock _gate = new();
    private readonly SemaphoreSlim _wake = new(0, 1);
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _loop;

    // Shared with the callers, under the lock.
    private bool _enabled;
    private string _clientId = "";
    private string _rejectedId = ""; // the Application ID Discord refused, not tried again until it changes
    private PresenceActivity? _want; // what should be on Discord
    private PresenceActivity? _sent; // what is on Discord (or on its way); null: nothing

    private volatile bool _connected;
    private volatile DiscordState _state = DiscordState.Off;
    private volatile string _user = "";

    // Only touched by the loop.
    private DiscordIpc? _ipc;
    private DateTime _nextTry = DateTime.MinValue;
    private DateTime _lastSend = DateTime.MinValue;

    public DiscordPresenceService() => _loop = Task.Run(() => RunAsync(_stop.Token));

    public DiscordState State => _state;

    /// <summary>The Discord user the card belongs to while <see cref="DiscordState.Connected"/>.</summary>
    public string User => _user;

    /// <summary>Turns the service on or off and sets the Application ID it connects with.</summary>
    public void Configure(bool enabled, string clientId)
    {
        lock (_gate)
        {
            _enabled = enabled;
            if (clientId != _clientId)
                (_clientId, _rejectedId) = (clientId, "");
        }

        Wake();
    }

    /// <summary>The card that should be shown from now on, null for none.</summary>
    public void Show(PresenceActivity? activity)
    {
        lock (_gate)
        {
            _want = activity;

            if (!_connected || Same(activity, _sent))
                return; // nothing to send, or the loop is waiting to find Discord and will send it when it does
        }

        Wake();
    }

    public void Dispose()
    {
        _stop.Cancel();

        try { _loop.Wait(TimeSpan.FromSeconds(1.5)); }
        catch (Exception ex) { Log.Debug("discord", "stop: " + ex.Message); }
    }

    private static bool Same(PresenceActivity? a, PresenceActivity? b) =>
        a is null || b is null ? ReferenceEquals(a, b) : Presence.similar(a, b);

    private void Wake()
    {
        try { _wake.Release(); }
        catch (SemaphoreFullException) { /* already told */ }
    }

    private async Task RunAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
                await _wake.WaitAsync(await StepAsync(ct), ct);
        }
        catch (OperationCanceledException)
        {
            // shutting down
        }
        catch (Exception ex)
        {
            Log.Error("discord", "presence loop stopped", ex);
        }
        finally
        {
            Drop(); // closing the connection also takes the card off Discord
        }
    }

    /// <summary>Does what is due now (connect, send, disconnect) and says how long to sleep unless something changes.</summary>
    private async Task<TimeSpan> StepAsync(CancellationToken ct)
    {
        bool enabled;
        string clientId, rejected;

        lock (_gate)
            (enabled, clientId, rejected) = (_enabled, _clientId, _rejectedId);

        if (!enabled || clientId.Length == 0 || clientId == rejected)
        {
            Drop();
            _state = !enabled ? DiscordState.Off : clientId.Length == 0 ? DiscordState.NoClientId : DiscordState.InvalidId;
            return Timeout.InfiniteTimeSpan;
        }

        if (_ipc is { Closed: true })
        {
            Log.Info("discord", "connection ended");
            Drop();
            _nextTry = DateTime.MinValue; // Discord may just have restarted
        }

        if (_ipc is null && DateTime.UtcNow >= _nextTry)
            await ConnectAsync(clientId, ct);

        if (_ipc is null)
        {
            lock (_gate)
                if (_rejectedId == clientId)
                    return TimeSpan.Zero; // refused: the next step shows it

            _state = DiscordState.Waiting;
            return Until(_nextTry);
        }

        _state = DiscordState.Connected;
        return await SendAsync(_ipc, ct);
    }

    private async Task ConnectAsync(string clientId, CancellationToken ct)
    {
        try
        {
            _ipc = await DiscordIpc.ConnectAsync(clientId, ct);
        }
        catch (DiscordRejectedException ex) when (!ct.IsCancellationRequested)
        {
            Log.Warn("discord", "Application ID refused: " + ex.Message);
            lock (_gate)
                _rejectedId = clientId;
            return;
        }

        if (_ipc is not { } ipc)
        {
            _nextTry = DateTime.UtcNow + RetryEvery;
            return;
        }

        Log.Info("discord", "connected as " + ipc.User);
        _user = ipc.User;
        _connected = true;

        ipc.Lost += Wake;
        if (ipc.Closed) // it went away before anyone listened: nothing else would tell
            Wake();
    }

    /// <summary>Sends the wanted card when it differs from the one on Discord, never two within <see cref="MinGap"/>.</summary>
    private async Task<TimeSpan> SendAsync(DiscordIpc ipc, CancellationToken ct)
    {
        PresenceActivity? want;

        lock (_gate)
        {
            want = _want;
            if (Same(want, _sent))
                return Timeout.InfiniteTimeSpan;
        }

        if (Until(_lastSend + MinGap) is var wait && wait > TimeSpan.Zero)
            return wait;

        try
        {
            await ipc.SetActivityAsync(want, ct);
            lock (_gate)
                _sent = want;
            _lastSend = DateTime.UtcNow;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            Log.Warn("discord", "could not set the activity", ex);
            Drop();
            _nextTry = DateTime.UtcNow + RetryEvery;
        }

        return TimeSpan.Zero; // look again: the card may have changed while it was being sent
    }

    private void Drop()
    {
        _ipc?.Dispose();
        _ipc = null;
        _connected = false;

        lock (_gate)
            _sent = null; // a new connection starts with no card
    }

    /// <summary>How long from now until a moment, zero when it has passed.</summary>
    private static TimeSpan Until(DateTime moment)
    {
        var now = DateTime.UtcNow;
        return moment > now ? moment - now : TimeSpan.Zero;
    }
}
