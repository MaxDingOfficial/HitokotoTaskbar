using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using HitokotoTaskbar.Core;
using HitokotoTaskbar.UI;
using Xunit;

namespace HitokotoTaskbar.WindowsTests;

public sealed class SettingsWindowTests
{
    [Fact]
    public Task ThemeIsPreviewedLocallyAndSavedWithoutChangingTaskbarColors() => StaTest.RunAsync(async scope =>
    {
        var original = new AppSettings { TextColor = "#CD9842", ShowOnAllDisplays = true };
        AppSettings? saved = null;
        var window = scope.Own(new SettingsWindow(original, "测试", s => { saved = s; return null; }));
        var picker = Assert.IsType<ComboBox>(window.FindName("ThemePicker"));
        var preview = Assert.IsType<TextBlock>(window.FindName("QuotePreview"));
        var color = Assert.IsType<SolidColorBrush>(preview.Foreground).Color;
        var page = Assert.IsType<Grid>(window.Content);
        window.ShowInTaskbar = false;
        window.Opacity = 0;
        window.Show();
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        Assert.Equal("light", picker.SelectedValue);
        var light = Assert.IsType<SolidColorBrush>(page.Background).Color;
        picker.SelectedValue = "dark";
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        var dark = Assert.IsType<SolidColorBrush>(page.Background).Color;
        Assert.True(light.R > dark.R);
        Assert.Equal(color, Assert.IsType<SolidColorBrush>(preview.Foreground).Color);
        Assert.Equal("light", original.SettingsTheme);
        picker.SelectedValue = "system";
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        Assert.Single(Descendants<Button>(window), b => Equals(b.Content, "保存设置"))
            .RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert.NotNull(saved);
        Assert.Equal("system", saved.SettingsTheme);
        Assert.Equal(original.TextColor, saved.TextColor);
        Assert.True(saved.ShowOnAllDisplays);
        var reopened = scope.Own(new SettingsWindow(saved, "测试", _ => throw new System.InvalidOperationException()));
        var restored = Assert.IsType<ComboBox>(reopened.FindName("ThemePicker"));
        Assert.Equal("system", restored.SelectedValue);
        restored.SelectedValue = "light";
        Assert.Single(Descendants<Button>(reopened), b => Equals(b.Content, "取消"))
            .RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert.Equal("system", saved.SettingsTheme);
    });

    [Fact]
    public Task NavigationKeepsDraftAndInvalidInputReturnsToItsPage() => StaTest.RunAsync(scope =>
    {
        AppSettings? saved = null;
        var original = new AppSettings { ShowOnAllDisplays = true, LastQuote = new() { Text = "月色入窗" } };
        var window = scope.Own(new SettingsWindow(original, "已识别 35 个交互控件", s => { saved = s; return null; }));
        var content = (FrameworkElement)window.Content;
        void Layout()
        {
            var size = new Size(790, 615);
            content.Measure(size);
            content.Arrange(new Rect(size));
            content.UpdateLayout();
        }
        T Control<T>(string name) where T : FrameworkElement => Assert.IsType<T>(window.FindName(name));
        void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Layout();
        var save = Assert.Single(Descendants<Button>(window), b => Equals(b.Content, "保存设置"));
        Click(Control<Button>("AllCategories"));
        Assert.Equal("已选 12 项", Control<TextBlock>("CategorySummary").Text);
        Click(Control<Button>("ClearCategories"));
        Assert.Equal("不限分类", Control<TextBlock>("CategorySummary").Text);
        Control<TextBox>("RefreshIntervalMinutes").Text = "10";
        Control<RadioButton>("AppearanceNav").IsChecked = true;
        Layout();
        Control<Slider>("OpacityControl").Value = 0.65;
        Control<TextBox>("FontSizeField").Text = "18";
        Control<CheckBox>("ShowQuoteIcon").IsChecked = false;
        Control<TextBox>("TextColor").Text = "#AABBCC";
        var preview = Control<TextBlock>("QuotePreview");
        Assert.Equal("月色入窗", preview.Text);
        Assert.Equal(0.65, preview.Opacity);
        Assert.Equal(18, preview.FontSize);
        Assert.Equal(Color.FromRgb(170, 187, 204), Assert.IsType<SolidColorBrush>(preview.Foreground).Color);
        Assert.Equal(1, original.Opacity);
        Assert.True(original.ShowQuoteIcon);
        Control<TextBox>("TextColor").Text = "#xyz";
        Control<RadioButton>("GeneralNav").IsChecked = true;
        Layout();
        Click(save);
        Assert.Null(saved);
        Assert.True(Control<RadioButton>("AppearanceNav").IsChecked);
        Assert.Contains("#F5EAF8", Control<TextBlock>("ErrorText").Text);
        Control<TextBox>("TextColor").Text = "#FADEFE";
        Click(save);
        Assert.NotNull(saved);
        Assert.Equal(10, saved.RefreshIntervalMinutes);
        Assert.Equal("#FADEFE", saved.TextColor);
        Assert.Equal(0.65, saved.Opacity);
        Assert.True(saved.ShowOnAllDisplays);
    });

    [Fact]
    public Task DisplayDropdownRendersReadableNamesAndCancelLeavesSettingsUnchanged() => StaTest.RunAsync(async scope =>
    {
        var original = new AppSettings { MonitorDeviceName = "Disconnected test monitor", AutoStart = false };
        bool saved = false;
        var window = scope.Own(new SettingsWindow(original, "测试", _ => { saved = true; return null; }));
        window.Show();
        Assert.IsType<RadioButton>(window.FindName("DisplayNav")).IsChecked = true;
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        var picker = Assert.IsType<ComboBox>(window.FindName("MonitorPicker"));
        Assert.Contains("未连接", picker.SelectedItem.ToString());
        picker.IsDropDownOpen = true;
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        Assert.True(picker.IsDropDownOpen);
        var popup = Assert.IsType<Popup>(picker.Template.FindName("PART_Popup", picker));
        Assert.True(popup.IsOpen);
        Assert.True(popup.Child.RenderSize.Width >= picker.ActualWidth - 1);
        picker.SelectedValue = "*";
        picker.IsDropDownOpen = false;
        Assert.Equal("所有显示器（同时显示）", picker.SelectedItem.ToString());
        Assert.IsType<CheckBox>(window.FindName("AutoStart")).IsChecked = true;
        Assert.Single(Descendants<Button>(window), b => Equals(b.Content, "取消"))
            .RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert.False(saved);
        Assert.False(original.AutoStart);
        Assert.Equal("Disconnected test monitor", original.MonitorDeviceName);
    });

    [Fact]
    public Task CanChangeChineseCategorySelectionAndLengthWithoutEditingTheUrl() => StaTest.RunAsync(scope =>
    {
        var original = new AppSettings { Categories = "ai", ApiUrl = "https://v1.hitokoto.cn/?max_length=24" };
        AppSettings? saved = null;
        var window = scope.Own(new SettingsWindow(original, "测试", settings => { saved = settings; return null; }));
        var checks = Assert.Single(Descendants<UniformGrid>(window)).Children.OfType<CheckBox>().ToArray();
        Assert.Equal(12, checks.Length);
        Assert.True(FindCategory("动画").IsChecked);
        Assert.True(FindCategory("诗词").IsChecked);
        Assert.False(FindCategory("文学").IsChecked);
        FindCategory("动画").IsChecked = false;
        FindCategory("文学").IsChecked = true;

        var shortest = FindField("最短字数");
        var longest = FindField("最长字数");
        Assert.Equal("0", shortest.Text);
        Assert.Equal("24", longest.Text);
        shortest.Text = "18";
        longest.Text = "8";
        var save = Assert.Single(Descendants<Button>(window), button => Equals(button.Content, "保存设置"));
        save.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert.Null(saved);
        Assert.Contains(Descendants<TextBlock>(window), text => text.Text == "最短字数不能大于最长字数。");

        shortest.Text = "8";
        longest.Text = "18";
        Assert.IsType<ComboBox>(window.FindName("MonitorPicker")).SelectedValue = "*";
        save.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert.NotNull(saved);
        Assert.Equal(original.ApiUrl, saved.ApiUrl);
        Assert.Equal("di", saved.Categories);
        Assert.True(saved.ShowOnAllDisplays);
        Assert.Equal("?encode=json&min_length=8&max_length=18&c=d&c=i", HitokotoService.BuildRequestUri(saved).Query);

        CheckBox FindCategory(string name) => Assert.Single(checks, check => Equals(check.Content, name));
        TextBox FindField(string name) => Assert.Single(Descendants<TextBox>(window), text => AutomationProperties.GetName(text) == name);
    });

    private static IEnumerable<T> Descendants<T>(DependencyObject parent) where T : DependencyObject
    {
        foreach (var child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>())
        {
            if (child is T matching) yield return matching;
            foreach (var nested in Descendants<T>(child)) yield return nested;
        }
    }
}
