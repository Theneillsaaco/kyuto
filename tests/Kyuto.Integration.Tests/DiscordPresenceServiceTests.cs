using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Kyuto.App.Services;
using Kyuto.Core.Discord;
using Kyuto.Integration.Tests.Base;

namespace Kyuto.Integration.Tests;

/// <summary>Against a socket that answers like Discord.</summary>
public sealed class DiscordPresenceServiceTests : IDisposable
{
    private const string Id = "123456789012345678";
    private const string Ready = """{"evt":"READY","data":{"user":{"username":"me"}}}""";

    private readonly string _dir = Directory.CreateTempSubdirectory("player-discord-").FullName;
    private readonly string? _before = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR");
    private readonly Socket _listener = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);

    public DiscordPresenceServiceTests()
    {
        Environment.SetEnvironmentVariable("XDG_RUNTIME_DIR", _dir);
        _listener.Bind(new UnixDomainSocketEndPoint(Path.Combine(_dir, "discord-ipc-0")));
        _listener.Listen();
    }

    private static PresenceActivity Card(string title) => new(title, "", "kyuto", "", 0, 0, "", "");

    private static async Task<JsonElement> Read(Stream stream)
    {
        var header = new byte[8];
        await stream.ReadExactlyAsync(header);
        var body = new byte[BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(4))];
        await stream.ReadExactlyAsync(body);
        return JsonDocument.Parse(body).RootElement;
    }

    private static async Task Write(Stream stream, int op, string json)
    {
        var body = Encoding.UTF8.GetBytes(json);
        var frame = new byte[8 + body.Length];
        BinaryPrimitives.WriteInt32LittleEndian(frame, op);
        BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(4), body.Length);
        body.CopyTo(frame, 8);
        await stream.WriteAsync(frame);
    }

    private async Task<NetworkStream> Accept(int op, string answer)
    {
        var stream = new NetworkStream(await _listener.AcceptAsync(), ownsSocket: true);
        var hello = await Read(stream);
        Assert.Equal(Id, hello.GetProperty("client_id").GetString());
        await Write(stream, op, answer);
        return stream;
    }

    [Fact]
    public async Task The_wanted_card_reaches_Discord()
    {
        using var service = new DiscordPresenceService();
        service.Show(Card("Song"));
        service.Configure(true, Id);

        await using var discord = await Accept(1, Ready);
        var command = await Read(discord);

        Assert.Equal("SET_ACTIVITY", command.GetProperty("cmd").GetString());
        Assert.Equal("Song", command.GetProperty("args").GetProperty("activity").GetProperty("details").GetString());
        await Wait.Until(() => service.State == DiscordState.Connected);
        Assert.Equal("me", service.User);
    }

    [Fact]
    public async Task It_connects_again_when_Discord_goes_away_right_after_the_handshake()
    {
        using var service = new DiscordPresenceService();
        service.Configure(true, Id); // no card: nothing is written, so only the reader can notice

        await (await Accept(1, Ready)).DisposeAsync();
        await using var again = await Accept(1, Ready);

        await Wait.Until(() => service.State == DiscordState.Connected);
    }

    [Fact]
    public async Task A_refused_id_is_reported_and_a_new_one_is_tried()
    {
        using var service = new DiscordPresenceService();
        service.Configure(true, Id);

        await using (await Accept(2, """{"code":4000,"message":"Invalid Client ID"}"""))
            await Wait.Until(() => service.State == DiscordState.InvalidId);

        service.Configure(false, Id);
        await Wait.Until(() => service.State == DiscordState.Off);
    }

    public void Dispose()
    {
        _listener.Dispose();
        Environment.SetEnvironmentVariable("XDG_RUNTIME_DIR", _before);
        Directory.Delete(_dir, true);
    }
}
