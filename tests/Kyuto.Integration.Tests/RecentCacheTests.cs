using Kyuto.App.Services;

namespace Kyuto.Integration.Tests;

public class RecentCacheTests
{
    [Fact]
    public void The_oldest_entry_goes_out_when_it_is_full()
    {
        var cache = new RecentCache<string, int>(2);
        cache.Set("a", 1);
        cache.Set("b", 2);
        cache.Set("c", 3);

        Assert.False(cache.ContainsKey("a"));
        Assert.True(cache.TryGet("b", out var b));
        Assert.Equal(2, b);
        Assert.True(cache.ContainsKey("c"));
    }

    [Fact]
    public void Writing_an_entry_again_makes_it_the_newest()
    {
        var cache = new RecentCache<string, int>(2);
        cache.Set("a", 1);
        cache.Set("b", 2);
        cache.Set("a", 10);
        cache.Set("c", 3);

        Assert.True(cache.TryGet("a", out var a));
        Assert.Equal(10, a);
        Assert.False(cache.ContainsKey("b"));
    }
}
