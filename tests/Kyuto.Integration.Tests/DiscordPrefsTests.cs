using Kyuto.App.Services;
using Kyuto.Integration.Tests.Base;

namespace Kyuto.Integration.Tests;

public class DiscordPrefsTests
{
    [Fact]
    public void By_default_it_is_on_and_shows_everything_but_the_paused_card()
    {
        var prefs = new DiscordPrefs(new SafeSettings(null));

        Assert.True(prefs.Enabled);
        Assert.True(prefs.Options.ShowTitle);
        Assert.True(prefs.Options.ShowArtist);
        Assert.True(prefs.Options.ShowAlbum);
        Assert.True(prefs.Options.ShowCover);
        Assert.True(prefs.Options.ShowProgress);
        Assert.True(prefs.Options.ShowButton);
        Assert.False(prefs.Options.KeepWhenPaused);
    }

    [Fact]
    public void Each_choice_is_remembered_and_changes_only_itself()
    {
        using var temp = new TempDb();

        var prefs = new DiscordPrefs(new SafeSettings(temp.Db));
        prefs.SaveEnabled(false);
        prefs.SaveOption("album", false);
        prefs.SaveOption("paused", true);

        var again = new DiscordPrefs(new SafeSettings(temp.Db));
        Assert.False(again.Enabled);
        Assert.False(again.Options.ShowAlbum);
        Assert.True(again.Options.KeepWhenPaused);
        Assert.True(again.Options.ShowTitle);
        Assert.True(again.Options.ShowArtist);
        Assert.True(again.Options.ShowCover);
        Assert.True(again.Options.ShowProgress);
        Assert.True(again.Options.ShowButton);
    }

    [Fact]
    public void An_unknown_option_is_ignored()
    {
        using var temp = new TempDb();
        var settings = new SafeSettings(temp.Db);
        var prefs = new DiscordPrefs(settings);
        var before = prefs.Options;

        prefs.SaveOption("nonsense", false);

        Assert.Equal(before, prefs.Options);
        Assert.Null(settings.Get("discord.nonsense"));
    }

    [Theory]
    [InlineData("123456789012345678", true)]
    [InlineData("12345678901234567", true)]
    [InlineData("12345678901234567890", true)]
    [InlineData("1234567890123456", false)]
    [InlineData("123456789012345678901", false)]
    [InlineData("12345678901234567x", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void An_application_id_is_17_to_20_digits(string? id, bool valid) =>
        Assert.Equal(valid, DiscordPrefs.IsValid(id));

    [Fact]
    public void Only_an_id_that_looks_like_one_is_saved()
    {
        using var temp = new TempDb();
        var settings = new SafeSettings(temp.Db);
        var prefs = new DiscordPrefs(settings);

        Assert.False(prefs.SaveClientId("not an id"));
        Assert.Null(settings.Get("discord.clientId"));

        Assert.True(prefs.SaveClientId("  123456789012345678 "));
        Assert.Equal("123456789012345678", settings.Get("discord.clientId"));
    }
}
