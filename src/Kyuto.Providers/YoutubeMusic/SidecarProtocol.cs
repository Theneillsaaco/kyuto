using System.Collections.Concurrent;
using System.Text.Json;
using Kyuto.Core.Contracts;

namespace Kyuto.Providers.YoutubeMusic;

/// <summary>
/// The line protocol of sidecar/ytm/server.py: one JSON object per line each way, replies
/// matched to requests by id. Also where the script is found and the call timeouts live.
/// </summary>
internal static class SidecarProtocol
{
    public static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(25);
    public static readonly TimeSpan ResolveTimeout = TimeSpan.FromSeconds(45); // yt-dlp can be slow
    public static readonly TimeSpan ImportTimeout = TimeSpan.FromSeconds(60); // keyring prompts can be slow
    public static readonly TimeSpan ListTimeout = TimeSpan.FromMinutes(5);    // a big library paginates

    /// <summary>
    /// KYUTO_SIDECAR (the script itself), then KYUTO_SIDECAR_DIR (the folder that holds ytm/server.py, which is
    /// what the Nix package sets), then the sidecar folder of the repository found by walking up from the
    /// executable and from the working directory.
    /// </summary>
    public static string FindScript()
    {
        var env = Environment.GetEnvironmentVariable("KYUTO_SIDECAR");
        if (!string.IsNullOrEmpty(env) && File.Exists(env))
            return env;

        var folder = Environment.GetEnvironmentVariable("KYUTO_SIDECAR_DIR");
        if (!string.IsNullOrEmpty(folder))
        {
            var inFolder = Path.Combine(folder, "ytm", "server.py");
            if (File.Exists(inFolder))
                return inFolder;
        }

        foreach (var start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
            for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
            {
                var candidate = Path.Combine(dir.FullName, "sidecar", "ytm", "server.py");
                if (File.Exists(candidate))
                    return candidate;
            }

        throw new FileNotFoundException("sidecar/ytm/server.py not found; set KYUTO_SIDECAR to its path or KYUTO_SIDECAR_DIR to its folder");
    }

    public static string Request(long id, string method, object args) =>
        JsonSerializer.Serialize(new { id, method, @params = args });

    /// <summary>
    /// Gives a reply line to whoever waits for its id. A line that is not a reply is ignored; a reply that is missing
    /// something fails its request instead of leaving it waiting for the timeout.
    /// </summary>
    public static void Dispatch(string line, ConcurrentDictionary<long, TaskCompletionSource<JsonElement>> pending)
    {
        JsonDocument doc;
        try { doc = JsonDocument.Parse(line); }
        catch (JsonException) { return; } // not ours

        using (doc)
        {
            var root = doc.RootElement;

            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("id", out var id)
                || id.ValueKind != JsonValueKind.Number || !id.TryGetInt64(out var key) || !pending.TryRemove(key, out var waiting))
                return;

            if (JsonRead.IsTrue(root, "ok") && root.TryGetProperty("result", out var result))
            {
                waiting.TrySetResult(result.Clone());
                return;
            }

            var error = JsonRead.Text(root, "error") is { Length: > 0 } text ? text : "error";
            waiting.TrySetException(JsonRead.Text(root, "code") is "auth_expired" or "auth_required"
                ? new AuthExpiredException(error)
                : new InvalidOperationException(error));
        }
    }
}
