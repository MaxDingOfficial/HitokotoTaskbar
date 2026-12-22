using HitokotoTaskbar.Core;

namespace HitokotoTaskbar.Tests;

public sealed class DisplayQuoteCacheTests
{
    [Fact]
    public void LegacyQuoteSeedsOnlyTheFirstDisplay()
    {
        var legacy = new HitokotoQuote { Text = "旧版缓存" };
        var settings = new AppSettings { LastQuote = legacy }.Validated();
        var visible = DisplayQuoteCache.Select(settings, ["display1", "display2"]);
        Assert.Equal(legacy, visible["display1"]);
        Assert.False(visible.ContainsKey("display2"));
    }

    [Fact]
    public void CacheIsCaseInsensitiveAndNeverShowsTheSameSentenceTwice()
    {
        var settings = new AppSettings
        {
            LastQuotesByDisplay = new()
            {
                ["DISPLAY1"] = new() { Text = "同一 句话", Uuid = "one" },
                ["DISPLAY2"] = new() { Text = "同一句话", Uuid = "two" }
            }
        }.Validated();
        Assert.Single(DisplayQuoteCache.Select(settings, ["display1", "display2"]));
        settings.LastQuotesByDisplay["display2"] = new() { Text = "另一句话", Uuid = "three" };
        var visible = DisplayQuoteCache.Select(settings, ["display1", "display2"]);
        Assert.Equal("同一 句话", visible["display1"].Text);
        Assert.Equal("另一句话", visible["display2"].Text);
    }
}
