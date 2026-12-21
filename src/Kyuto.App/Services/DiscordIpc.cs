using System.Buffers.Binary;
using System.IO.Pipes;
using System.Net.Sockets;
using System.Text.Json;
using Kyuto.Core;
using Kyuto.Core.Discord;

namespace Kyuto.App.Services;

/// <summary>Discord answered the handshake by closing: it does not know the Application ID.</summary>
internal sealed class DiscordRejectedException(string message) : IOException(message);

/// <summary>
/// One connection to the Discord client on this computer (its local "IPC": a Unix socket on Linux and macOS, a named
/// pipe on Windows). Each message is a frame: an int32 opcode, an int32 length and that many bytes of JSON.
/// The first one says which application we are (the handshake), then <see cref="SetActivityAsync"/> sets or clears the
/// card. A reader task answers Discord's pings and notices when the connection goes away (<see cref="Lost"/>).
/// </summary>
internal sealed class DiscordIpc : IDisposable
{
    private enum Op { Handshake = 0, Frame = 1, Close = 2, Ping = 3, Pong = 4 }

    private const int MaxFrame = 1 << 20;
    private const int InvalidClientId = 4000; // the close code of an unknown Application ID
    private static readonly TimeSpan HandshakeTimeout = TimeSpan.FromSeconds(5);

    private readonly Stream _stream;
    private readonly SemaphoreSlim _write = new(1, 1);
    private readonly CancellationTokenSource _stop = new();
    private int _closed;

    private DiscordIpc(Stream stream) => _stream = stream;

    /// <summary>The Discord user the connection belongs to (the name shown in settings).</summary>
    public string User { get; private set; } = "";

    public bool Closed => Volatile.Read(ref _closed) == 1;

    /// <summary>The connection ended (Discord closed, quit or crashed). Raised on a pool thread, once.</summary>
    public event Action? Lost;

    /// <summary>
    /// Connects to the first Discord that answers, null when none is running.
    /// Throws <see cref="DiscordRejectedException"/> when Discord does not accept the Application ID.
    /// </summary>
    public static async Task<DiscordIpc?> ConnectAsync(string clientId, CancellationToken ct)
    {
        foreach (var endpoint in Endpoints())
        {
            Stream? stream = null;
            try
            {
                stream = await OpenAsync(endpoint, ct);
                if (stream is null)
                    continue;

                var ipc = new DiscordIpc(stream);
                await ipc.HandshakeAsync(clientId, ct);
                ipc.StartReading();
                return ipc;
            }
            catch (Exception ex) when (ex is DiscordRejectedException || ct.IsCancellationRequested)
            {
                stream?.Dispose();
                throw;
            }
            catch (Exception ex)
            {
                stream?.Dispose();
                Log.Debug("discord", endpoint + ": " + ex.Message);
            }
        }

        return null;
    }

    /// <summary>Shows the card, or clears it with null.</summary>
    public Task SetActivityAsync(PresenceActivity? activity, CancellationToken ct) =>
        WriteAsync(Op.Frame, ActivityCommand(activity), ct);

    public void Dispose()
    {
        MarkClosed(raise: false);
        _stop.Cancel();
        _stream.Dispose();
    }

    #region Finding Discord

    /// <summary>
    /// Where Discord listens, in the order to try. The same socket name sits in a different folder when Discord is a
    /// Flatpak or a Snap. A sandboxed Kyuto only sees them if its permissions allow it (see the Flatpak manifest).
    /// </summary>
    private static IEnumerable<string> Endpoints()
    {
        if (OperatingSystem.IsWindows())
        {
            for (var i = 0; i < 10; i++)
                yield return $"discord-ipc-{i}"; // the pipe name, under \\.\pipe\

            yield break;
        }

        var roots = new[]
            {
                Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR"),
                Environment.GetEnvironmentVariable("TMPDIR"),
                Environment.GetEnvironmentVariable("TMP"),
                Environment.GetEnvironmentVariable("TEMP"),
                "/tmp"
            }
            .Where(root => !string.IsNullOrEmpty(root))
            .Distinct()
            .ToArray();

        string[] folders = ["", "app/com.discordapp.Discord", "app/com.discordapp.DiscordCanary", "snap.discord", "snap.discord-canary"];

        for (var i = 0; i < 10; i++)
            foreach (var root in roots)
                foreach (var folder in folders)
                    yield return Path.Combine(root!, folder, $"discord-ipc-{i}");
    }

    private static async Task<Stream?> OpenAsync(string endpoint, CancellationToken ct)
    {
        if (OperatingSystem.IsWindows())
        {
            var pipe = new NamedPipeClientStream(".", endpoint, PipeDirection.InOut, PipeOptions.Asynchronous);
            try
            {
                await pipe.ConnectAsync(250, ct);
                return pipe;
            }
            catch (TimeoutException)
            {
                pipe.Dispose();
                return null; // no Discord on this pipe
            }
            catch
            {
                pipe.Dispose();
                throw;
            }
        }

        if (!Path.Exists(endpoint))
            return null;

        var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            await socket.ConnectAsync(new UnixDomainSocketEndPoint(endpoint), ct);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    #endregion

    #region The conversation

    private async Task HandshakeAsync(string clientId, CancellationToken ct)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(HandshakeTimeout);

        await WriteAsync(Op.Handshake, Json(w =>
        {
            w.WriteNumber("v", 1);
            w.WriteString("client_id", clientId);
        }), limit.Token);

        while (true)
        {
            var (op, body) = await ReadFrameAsync(limit.Token);

            if (op == Op.Close)
            {
                var (code, message) = DescribeClose(body);
                throw code == InvalidClientId
                    ? new DiscordRejectedException(message)
                    : new IOException("Discord closed the connection: " + message);
            }

            if (op != Op.Frame)
                continue;

            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            var evt = root.TryGetProperty("evt", out var e) && e.ValueKind == JsonValueKind.String ? e.GetString() : null;

            if (evt == "ERROR")
                throw new DiscordRejectedException(MessageOf(root));

            if (evt != "READY")
                continue;

            User = root.TryGetProperty("data", out var data)
                   && data.TryGetProperty("user", out var user)
                   && user.TryGetProperty("username", out var name)
                ? name.GetString() ?? ""
                : "";
            return;
        }
    }

    private void StartReading() => _ = Task.Run(async () =>
    {
        try
        {
            while (true)
            {
                var (op, body) = await ReadFrameAsync(_stop.Token);

                switch (op)
                {
                    case Op.Ping:
                        await WriteAsync(Op.Pong, body, _stop.Token);
                        break;
                    case Op.Close:
                        throw new IOException("Discord closed the connection: " + DescribeClose(body).Message);
                    case Op.Frame:
                        LogError(body);
                        break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // disposed
        }
        catch (Exception ex)
        {
            if (!Closed)
                Log.Info("discord", "connection lost: " + ex.Message);
        }
        finally
        {
            MarkClosed(raise: true);
        }
    });

    private static void LogError(byte[] body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("evt", out var evt) && evt.GetString() == "ERROR")
                Log.Warn("discord", "refused the activity: " + MessageOf(doc.RootElement));
        }
        catch (JsonException)
        {
            // not JSON: nothing to report
        }
    }

    private static string MessageOf(JsonElement root) =>
        root.TryGetProperty("data", out var data) && data.TryGetProperty("message", out var message)
            ? message.GetString() ?? "error"
            : "error";

    private static (int Code, string Message) DescribeClose(byte[] body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            return (
                root.TryGetProperty("code", out var code) && code.TryGetInt32(out var number) ? number : 0,
                root.TryGetProperty("message", out var message) ? message.GetString() ?? "closed" : "closed");
        }
        catch (JsonException)
        {
            return (0, "closed");
        }
    }

    private void MarkClosed(bool raise)
    {
        if (Interlocked.Exchange(ref _closed, 1) == 0 && raise)
            Lost?.Invoke();
    }

    #endregion

    #region Frames

    private async Task WriteAsync(Op op, byte[] json, CancellationToken ct)
    {
        var frame = new byte[8 + json.Length];
        BinaryPrimitives.WriteInt32LittleEndian(frame, (int)op);
        BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(4), json.Length);
        json.CopyTo(frame, 8);

        await _write.WaitAsync(ct);
        try
        {
            await _stream.WriteAsync(frame, ct);
            await _stream.FlushAsync(ct);
        }
        finally
        {
            _write.Release();
        }
    }

    private async Task<(Op Op, byte[] Body)> ReadFrameAsync(CancellationToken ct)
    {
        var header = new byte[8];
        await _stream.ReadExactlyAsync(header, ct);

        var op = (Op)BinaryPrimitives.ReadInt32LittleEndian(header);
        var length = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(4));
        if (length is < 0 or > MaxFrame)
            throw new InvalidDataException("Discord sent a frame of " + length + " bytes");

        var body = new byte[length];
        await _stream.ReadExactlyAsync(body, ct);
        return (op, body);
    }

    #endregion

    #region JSON

    private static byte[] ActivityCommand(PresenceActivity? activity) => Json(w =>
    {
        w.WriteString("cmd", "SET_ACTIVITY");

        w.WriteStartObject("args");
        w.WriteNumber("pid", Environment.ProcessId);
        if (activity is null)
        {
            w.WriteNull("activity"); // clears the card
        }
        else
        {
            w.WritePropertyName("activity");
            WriteActivity(w, activity);
        }
        w.WriteEndObject();

        w.WriteString("nonce", Guid.NewGuid().ToString());
    });

    private static void WriteActivity(Utf8JsonWriter w, PresenceActivity a)
    {
        w.WriteStartObject();
        w.WriteNumber("type", 2); // "Listening to ...": the card gets a time bar instead of an elapsed clock

        if (a.Details.Length > 0)
            w.WriteString("details", a.Details);
        if (a.State.Length > 0)
            w.WriteString("state", a.State);

        if (a.StartedAt > 0)
        {
            w.WriteStartObject("timestamps");
            w.WriteNumber("start", a.StartedAt);
            if (a.EndsAt > 0)
                w.WriteNumber("end", a.EndsAt);
            w.WriteEndObject();
        }

        w.WriteStartObject("assets");
        w.WriteString("large_image", a.LargeImage);
        if (a.LargeText.Length > 0)
            w.WriteString("large_text", a.LargeText);
        w.WriteEndObject();

        if (a.ButtonUrl.Length > 0)
        {
            w.WriteStartArray("buttons");
            w.WriteStartObject();
            w.WriteString("label", a.ButtonLabel);
            w.WriteString("url", a.ButtonUrl);
            w.WriteEndObject();
            w.WriteEndArray();
        }

        w.WriteEndObject();
    }

    /// <summary>A JSON object whose members are written by <paramref name="members"/>.</summary>
    private static byte[] Json(Action<Utf8JsonWriter> members)
    {
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            members(writer);
            writer.WriteEndObject();
        }

        return buffer.ToArray();
    }

    #endregion
}
