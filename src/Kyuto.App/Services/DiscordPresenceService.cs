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

    private bool _enabled;
    private string _clientId = "";
    private string _rejectedId = "";             // the Application ID Discord refused, not tried again until it changes
    private PresenceActivity? _want;             // what should be on Discord
    private PresenceActivity? _sent;             // what is on Discord (or on its way); null: nothing
    private volatile bool _connected;
    private int _state = (int)DiscordState.Off;
    private volatile string _user = "";

    public DiscordPresenceService() => _loop = Task.Run(() => RunAsync(_stop.Token));

    public DiscordState State => (DiscordState)Volatile.Read(ref _state);

    /// <summary>The Discord user the card belongs to while <see cref="DiscordState.Connected"/>.</summary>
    public string User => _user;

    /// <summary>Turns the service on or off and sets the Application ID it connects with.</summary>
    public void Configure(bool enabled, string clientId)
    {
        lock (_gate)
        {
            _enabled = enabled;
            if (clientId != _clientId)
            {
                _clientId = clientId;
                _rejectedId = "";
            }
        }

        Wake();
    }

    /// <summary>The card that should be shown from now on, null for none.</summary>
    public void Show(PresenceActivity? activity)
    {
        lock (_gate)
        {
            _want = activity;

            var onDiscord = activity is null ? _sent is null : _sent is not null && Presence.similar(activity, _sent);
            if (onDiscord || !_connected)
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

    private void Wake()
    {
        try { _wake.Release(); }
        catch (SemaphoreFullException) { /* already told */ }
        catch (ObjectDisposedException) { /* shutting down */ }
    }

    private void SetState(DiscordState state) => Volatile.Write(ref _state, (int)state);

    private async Task RunAsync(CancellationToken ct)
    {
        DiscordIpc? ipc = null;
        var nextTry = DateTime.MinValue;
        var lastSend = DateTime.MinValue;

        void Drop()
        {
            ipc?.Dispose();
            ipc = null;
            _connected = false;
            lock (_gate)
                _sent = null; // a new connection starts with no card
        }

        try
        {
            while (!ct.IsCancellationRequested)
            {
                bool enabled;
                string clientId;
                string rejected;
                PresenceActivity? want;
                lock (_gate)
                {
                    (enabled, clientId, rejected, want) = (_enabled, _clientId, _rejectedId, _want);
                }

                var delay = Timeout.InfiniteTimeSpan;
                var sentNow = false;
                var now = DateTime.UtcNow;

                if (!enabled || clientId.Length == 0 || clientId == rejected)
                {
                    Drop();
                    SetState(!enabled ? DiscordState.Off : clientId.Length == 0 ? DiscordState.NoClientId : DiscordState.InvalidId);
                }
                else
                {
                    if (ipc is { Closed: true })
                    {
                        Log.Info("discord", "connection ended");
                        Drop();
                        nextTry = now; // Discord may just have restarted
                    }

                    if (ipc is null && now >= nextTry)
                    {
                        try
                        {
                            ipc = await DiscordIpc.ConnectAsync(clientId, ct);
                        }
                        catch (DiscordRejectedException ex) when (!ct.IsCancellationRequested)
                        {
                            Log.Warn("discord", "Application ID refused: " + ex.Message);
                            lock (_gate)
                                _rejectedId = clientId;
                            continue;
                        }

                        if (ipc is null)
                        {
                            nextTry = DateTime.UtcNow + RetryEvery;
                        }
                        else
                        {
                            Log.Info("discord", "connected as " + ipc.User);
                            _user = ipc.User;
                            ipc.Lost += Wake;
                            _connected = true;
                            lock (_gate)
                                _sent = null;
                        }
                    }

                    if (ipc is null)
                    {
                        SetState(DiscordState.Waiting);
                        delay = nextTry > DateTime.UtcNow ? nextTry - DateTime.UtcNow : TimeSpan.Zero;
                    }
                    else
                    {
                        SetState(DiscordState.Connected);

                        PresenceActivity? sent;
                        lock (_gate)
                            sent = _sent;

                        var differs = want is null ? sent is not null : sent is null || !Presence.similar(want, sent);
                        if (differs)
                        {
                            var wait = lastSend + MinGap - now;
                            if (wait > TimeSpan.Zero)
                            {
                                delay = wait;
                            }
                            else
                            {
                                try
                                {
                                    await ipc.SetActivityAsync(want, ct);
                                    lock (_gate)
                                        _sent = want;
                                    lastSend = DateTime.UtcNow;
                                    sentNow = true;
                                }
                                catch (Exception ex) when (!ct.IsCancellationRequested)
                                {
                                    Log.Warn("discord", "could not set the activity", ex);
                                    Drop();
                                    nextTry = DateTime.UtcNow + RetryEvery;
                                }
                            }
                        }
                    }
                }

                if (sentNow)
                    continue; // the card may have changed again while it was being sent

                await _wake.WaitAsync(delay, ct);
            }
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
            ipc?.Dispose(); // closing the connection also takes the card off Discord
        }
    }
}
