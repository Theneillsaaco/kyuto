using Kyuto.Providers.YoutubeMusic;

namespace Kyuto.Integration.Tests;

/// <summary>Against a small shell script that speaks the protocol, so no Python or network is needed.</summary>
public sealed class SidecarProcessTests : IDisposable
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    private readonly string _dir = Directory.CreateTempSubdirectory("player-sidecar-").FullName;

    /// <summary>Answers every request with its own process id; "die" ends it instead. The first argument is "-u".</summary>
    private string Shell()
    {
        var script = Path.Combine(_dir, "fake.sh");
        File.WriteAllText(script, """
            while read -r line; do
                case "$line" in *'"die"'*) exit 1 ;; esac
                id=${line#*:}; id=${id%%,*}
                echo "{\"id\":$id,\"ok\":true,\"result\":$$}"
            done
            """);
        return script;
    }

    [Fact]
    public async Task Calls_share_one_process()
    {
        using var process = new SidecarProcess("sh", Shell());

        var first = (await process.CallAsync("ping", new { }, Limit)).GetInt32();
        var second = (await process.CallAsync("ping", new { }, Limit)).GetInt32();

        Assert.Equal(first, second);
    }

    [Fact]
    public async Task The_call_after_a_crash_gets_a_new_process()
    {
        using var process = new SidecarProcess("sh", Shell());

        var before = (await process.CallAsync("ping", new { }, Limit)).GetInt32();
        await Assert.ThrowsAsync<IOException>(() => process.CallAsync("die", new { }, Limit));
        var after = (await process.CallAsync("ping", new { }, Limit)).GetInt32();

        Assert.NotEqual(before, after);
    }

    public void Dispose() => Directory.Delete(_dir, true);
}
