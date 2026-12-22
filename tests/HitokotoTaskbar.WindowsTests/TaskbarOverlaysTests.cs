using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using HitokotoTaskbar.Core;
using HitokotoTaskbar.Native;
using HitokotoTaskbar.UI;
using Xunit;

namespace HitokotoTaskbar.WindowsTests;

public sealed class TaskbarOverlaysTests
{
    [Fact]
    public Task FullscreenAndDisconnectOnlyAffectTheMatchingOverlay() => StaTest.RunAsync(_ =>
    {
        var first = Snapshot("first", 0, 1);
        var second = Snapshot("second", 3840, 1.5);
        using var overlays = new TaskbarOverlays(_ => { }, _ => { });
        overlays.Apply(new AppSettings(), new Dictionary<string, HitokotoQuote> { ["first"] = new() { Text = "双屏一言" } },
            new Dictionary<string, string>());
        overlays.Place([first, second], _ => false);
        var original = overlays.Inspect();
        Assert.True(original["first"].IsVisible);
        Assert.True(original["second"].IsVisible);
        Assert.NotEqual(original["first"].Handle, original["second"].Handle);
        Assert.True(original["first"].Bounds.Right <= first.SafeRegion.Right);
        Assert.True(original["second"].Bounds.Left >= second.SafeRegion.Left);

        // A previously safe snapshot must also hide if the corresponding screen goes
        // fullscreen just before placement, without affecting the other screen.
        overlays.Place([first, second], bounds => bounds == second.Monitor.Bounds);
        Assert.True(overlays.Inspect()["first"].IsVisible);
        Assert.False(overlays.Inspect()["second"].IsVisible);
        overlays.Place([first, second], _ => false);
        Assert.True(overlays.Inspect()["second"].IsVisible);

        overlays.Place([first], _ => false);
        Assert.Equal(original["first"].Handle, Assert.Single(overlays.Inspect()).Value.Handle);
        Assert.False(NativeWindow.Inspect((nint)original["second"].Handle).Exists);
    });

    [Fact]
    public Task TwoTaskbarsRenderDifferentTextAndReportTheClickedDisplay() => StaTest.RunAsync(_ =>
    {
        var first = Snapshot("first", 0, 1);
        var second = Snapshot("second", 3840, 1.5);
        string? refreshed = null, menuFor = null;
        using var overlays = new TaskbarOverlays(device => refreshed = device, device => menuFor = device);
        var settings = new AppSettings { ShowQuoteIcon = false };
        var quotes = new Dictionary<string, HitokotoQuote>
        {
            ["first"] = new() { Text = "主屏内容" }, ["second"] = new() { Text = "副屏内容" }
        };
        overlays.Apply(settings, quotes, new Dictionary<string, string>());
        overlays.Place([first, second], _ => false);
        var windows = overlays.Inspect();
        FrameworkElement View(string device) => Assert.IsAssignableFrom<FrameworkElement>(
            HwndSource.FromHwnd((nint)windows[device].Handle).RootVisual);
        Assert.Equal("主屏内容", Assert.IsType<TextBlock>(View("first").FindName("QuoteText")).Text);
        Assert.Equal("副屏内容", Assert.IsType<TextBlock>(View("second").FindName("QuoteText")).Text);
        var surface = Assert.IsType<Border>(View("second").FindName("HitSurface"));
        Assert.Equal(1, Assert.IsType<SolidColorBrush>(surface.Background).Color.A);
        surface.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
        Assert.Equal("second", refreshed);
        surface.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Right) { RoutedEvent = UIElement.MouseRightButtonUpEvent });
        Assert.Equal("second", menuFor);

        quotes["second"] = new() { Text = "副屏已换句" };
        overlays.Apply(settings, quotes, new Dictionary<string, string>());
        Assert.Equal("主屏内容", Assert.IsType<TextBlock>(View("first").FindName("QuoteText")).Text);
        Assert.Equal("副屏已换句", Assert.IsType<TextBlock>(View("second").FindName("QuoteText")).Text);
    });

    private static TaskbarSnapshot Snapshot(string device, int left, double scale)
    {
        var bar = new PixelRect(left, 2088, left + 3840, 2160);
        var monitor = new MonitorDescriptor(device, device, left == 0,
            new PixelRect(left, 0, left + 3840, 2160), new PixelRect(left, 0, left + 3840, bar.Top), scale);
        return new TaskbarSnapshot(monitor, 0, bar, new PixelRect(left, bar.Top, left + 1200, bar.Bottom), true, false, "fixture");
    }
}
