using Kyuto.App.Services;

namespace Kyuto.Integration.Tests;

public class TrackSourceTests
{
    [Theory]
    [InlineData("dQw4w9WgXcQ", true)]
    [InlineData("/music/a.mp", false)] // eleven characters, but a path
    [InlineData("https://a.b", false)] // eleven characters, but a link
    [InlineData("LM", false)]
    [InlineData("", false)]
    public void Only_a_YouTube_id_is_a_video_id(string id, bool expected) =>
        Assert.Equal(expected, TrackSource.IsVideoId(id));
}
