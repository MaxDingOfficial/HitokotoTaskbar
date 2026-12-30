using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HitokotoTaskbar.Core;
using HitokotoTaskbar.Native;

namespace HitokotoTaskbar.UI;

public sealed partial class SettingsWindow : Window
{
    private const string AllDisplays = "*";
    private static readonly (char Code, string Label)[] Categories =
    [
        ('a', "动画"), ('b', "漫画"), ('c', "游戏"), ('d', "文学"),
        ('e', "原创"), ('f', "网络"), ('g', "其他"), ('h', "影视"),
        ('i', "诗词"), ('j', "网易云"), ('k', "哲学"), ('l', "抖机灵")
    ];

    private readonly AppSettings _original;
    private readonly Func<AppSettings, string?> _save;
    private readonly List<(char Code, CheckBox Check)> _categories = [];
    private readonly (RadioButton Nav, StackPanel Page)[] _pages;

    public SettingsWindow(AppSettings settings, string status, Func<AppSettings, string?> save)
    {
        InitializeComponent();
        _original = settings.Validated();
        _save = save;
        ThemePicker.SelectedValue = _original.SettingsTheme;
        ThemePicker.SelectionChanged += (_, _) => ApplyTheme();
        ApplyTheme();
        BuildLabel.Text = $"v{App.DisplayVersion}";
        Height = Math.Clamp(SystemParameters.WorkArea.Height - 24, MinHeight, Height);
        Width = Math.Clamp(SystemParameters.WorkArea.Width - 24, MinWidth, Width);
        _pages = [(ContentNav, ContentPage), (DisplayNav, DisplayPage),
            (AppearanceNav, AppearancePage), (GeneralNav, GeneralPage)];
        foreach (var (nav, _) in _pages)
            nav.Checked += (_, _) => ShowPage(nav);
        ContentNav.IsChecked = true;
        UpdateStatus(status);

        foreach (var (code, label) in Categories)
        {
            var check = new CheckBox { Content = label, IsChecked = _original.Categories.Contains(code),
                MinHeight = 34, HorizontalAlignment = HorizontalAlignment.Left };
            check.Checked += (_, _) => UpdateCategorySummary();
            check.Unchecked += (_, _) => UpdateCategorySummary();
            CategoryGrid.Children.Add(check);
            _categories.Add((code, check));
        }
        UpdateCategorySummary();
        MinimumSentenceLength.Text = Format(_original.MinimumSentenceLength);
        MaximumSentenceLength.Text = Format(_original.MaximumSentenceLength);
        RefreshIntervalMinutes.Text = Format(_original.RefreshIntervalMinutes);
        ApiUrl.Text = _original.ApiUrl;
        var options = new List<MonitorOption> { new("", "跟随主显示器"), new(AllDisplays, "所有显示器（同时显示）") };
        foreach (var monitor in TaskbarProbe.EnumerateMonitors())
        {
            var label = monitor.DeviceName.Replace(@"\\.\DISPLAY", "显示器 ", StringComparison.OrdinalIgnoreCase);
            options.Add(new(monitor.DeviceName, $"{label}   ·   {monitor.Bounds.Width} × {monitor.Bounds.Height}   ·   {monitor.Scale:P0}"
                + (monitor.IsPrimary ? "   ·   主屏" : "")));
        }
        if (!_original.ShowOnAllDisplays && !options.Any(x => x.Device == _original.MonitorDeviceName))
            options.Add(new(_original.MonitorDeviceName, _original.MonitorDeviceName + "（未连接，暂用主屏）"));
        MonitorPicker.ItemsSource = options;
        MonitorPicker.SelectedValue = _original.ShowOnAllDisplays ? AllDisplays : _original.MonitorDeviceName;
        HorizontalOffset.Text = Format(_original.HorizontalOffset);
        VerticalOffset.Text = Format(_original.VerticalOffset);
        MaxWidthField.Text = Format(_original.MaxWidth);
        TypefaceName.Text = _original.FontFamily;
        FontSizeField.Text = Format(_original.FontSize);
        TextColor.Text = _original.TextColor;
        OpacityControl.Value = _original.Opacity;
        ShowQuoteIcon.IsChecked = _original.ShowQuoteIcon;
        EnableTransitions.IsChecked = _original.EnableTransitions;
        ShowTrayIcon.IsChecked = _original.ShowTrayIcon;
        AutoStart.IsChecked = _original.AutoStart;
        AutomaticallyCheckForUpdates.IsChecked = _original.AutomaticallyCheckForUpdates;
        foreach (var input in new[] { TypefaceName, FontSizeField, TextColor, MaxWidthField })
            input.TextChanged += (_, _) => UpdatePreview();
        ShowQuoteIcon.Checked += (_, _) => UpdatePreview();
        ShowQuoteIcon.Unchecked += (_, _) => UpdatePreview();
        OpacityControl.ValueChanged += (_, _) => UpdatePreview();
        UpdatePreview();
    }

    private void ApplyTheme()
    {
        // Scope Fluent to the settings window. The transparent overlay keeps its own colors.
#pragma warning disable WPF0001 // Window.ThemeMode is marked experimental in .NET 10.
        ThemeMode = (ThemePicker.SelectedValue as string) switch
        {
            "dark" => System.Windows.ThemeMode.Dark,
            "system" => System.Windows.ThemeMode.System,
            _ => System.Windows.ThemeMode.Light
        };
#pragma warning restore WPF0001
    }

    public void UpdateStatus(string status)
    {
        if (Equals(DiagnosticStatus.ToolTip, status)) return;
        DiagnosticStatus.ToolTip = status;
        DiagnosticStatus.Text = string.Join("\n", status.Split('\n').Select(line =>
        {
            int index = line.IndexOf("已识别 ", StringComparison.Ordinal);
            var prefix = index < 0 ? line : line[..index] + "任务栏有可用空间";
            return prefix.Replace(@"\\.\DISPLAY", "显示器 ", StringComparison.OrdinalIgnoreCase);
        }));
    }

    private void ShowPage(RadioButton selected)
    {
        foreach (var (nav, page) in _pages)
            page.Visibility = selected == nav ? Visibility.Visible : Visibility.Collapsed;
        SetError("");
        Scroller.ScrollToTop();
    }

    private void SetError(string message)
    {
        ErrorText.Text = message;
        BuildLabel.Visibility = message.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateCategorySummary()
    {
        var count = _categories.Count(item => item.Check.IsChecked == true);
        CategorySummary.Text = count == 0 ? "不限分类" : $"已选 {count} 项";
        ClearCategories.IsEnabled = count != 0;
        AllCategories.IsEnabled = count != Categories.Length;
    }

    private void OnClearCategories(object sender, RoutedEventArgs e) => SetCategories(false);
    private void OnAllCategories(object sender, RoutedEventArgs e) => SetCategories(true);
    private void SetCategories(bool selected)
    {
        foreach (var (_, check) in _categories) check.IsChecked = selected;
    }

    private void UpdatePreview()
    {
        var sentence = _original.LastQuote?.Text ?? "生活明朗，万物可爱。";
        QuotePreview.Text = (ShowQuoteIcon.IsChecked == true ? "❝  " : "") + sentence.ReplaceLineEndings(" ").Replace('\t', ' ');
        QuotePreview.Opacity = OpacityControl.Value;
        OpacityPercent.Text = $"{OpacityControl.Value * 100:0}%";
        if (TryNumber(FontSizeField, 8, 48, out var size)) QuotePreview.FontSize = size;
        if (TryNumber(MaxWidthField, 80, 2000, out var width)) QuotePreview.MaxWidth = width;
        if (TryColor(TextColor.Text.Trim(), out var color))
            ColorSwatch.Background = QuotePreview.Foreground = new SolidColorBrush(color);
        var family = TypefaceName.Text.Trim();
        if (family.Length is > 0 and <= 256 && QuotePreview.FontFamily.Source != family)
            QuotePreview.FontFamily = new FontFamily(family);
    }

    private void OnPickColor(object sender, RoutedEventArgs e)
    {
        var color = ((SolidColorBrush)ColorSwatch.Background).Color;
        using var dialog = new System.Windows.Forms.ColorDialog
        {
            Color = System.Drawing.Color.FromArgb(color.R, color.G, color.B),
            FullOpen = true
        };
        if (dialog.ShowDialog(new DialogOwner(new System.Windows.Interop.WindowInteropHelper(this).Handle))
            == System.Windows.Forms.DialogResult.OK)
            TextColor.Text = $"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}";
    }

    private static bool TryColor(string value, out Color color)
    {
        color = default;
        if (value.Length != 7 || value[0] != '#' || !value[1..].All(Uri.IsHexDigit)) return false;
        color = (Color)ColorConverter.ConvertFromString(value);
        return true;
    }

    private void OnRestoreApi(object sender, RoutedEventArgs e) => ApiUrl.Text = AppSettings.DefaultApiUrl;
    private void OnCancel(object sender, RoutedEventArgs e) => Close();
    private static string Format(object? value) => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static bool TryNumber(TextBox field, double min, double max, out double value) =>
        double.TryParse(field.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
        && double.IsFinite(value) && value >= min && value <= max;

    private static double Number(TextBox field, double min, double max, string name)
    {
        if (!TryNumber(field, min, max, out var value))
            throw new InvalidFieldException(field, $"{name}应为 {min} 到 {max} 之间的数字。");
        return value;
    }

    private static int SentenceLength(TextBox field, int minimum, string label)
    {
        if (!int.TryParse(field.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            || value < minimum || value > AppSettings.SentenceLengthLimit)
            throw new InvalidFieldException(field, $"{label}应为 {minimum} 到 {AppSettings.SentenceLengthLimit} 之间的整数。");
        return value;
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        try
        {
            var s = _original.Copy();
            s.SettingsTheme = ThemePicker.SelectedValue as string ?? "light";
            s.Categories = new string(_categories.Where(item => item.Check.IsChecked == true).Select(item => item.Code).ToArray());
            s.MinimumSentenceLength = SentenceLength(MinimumSentenceLength, 0, "最短字数");
            s.MaximumSentenceLength = SentenceLength(MaximumSentenceLength, 1, "最长字数");
            if (s.MinimumSentenceLength > s.MaximumSentenceLength)
                throw new InvalidFieldException(MinimumSentenceLength, "最短字数不能大于最长字数。");
            s.RefreshIntervalMinutes = Number(RefreshIntervalMinutes, 1, 1440, "刷新间隔");
            var choice = MonitorPicker.SelectedValue as string ?? "";
            s.ShowOnAllDisplays = choice == AllDisplays;
            if (!s.ShowOnAllDisplays) s.MonitorDeviceName = choice;
            s.HorizontalOffset = Number(HorizontalOffset, 0, 2000, "左边距");
            s.VerticalOffset = Number(VerticalOffset, -100, 100, "垂直偏移");
            s.MaxWidth = Number(MaxWidthField, 80, 2000, "最大宽度");
            s.FontSize = Number(FontSizeField, 8, 48, "字号");
            s.Opacity = OpacityControl.Value;
            s.FontFamily = TypefaceName.Text.Trim();
            if (s.FontFamily.Length is 0 or > 256)
                throw new InvalidFieldException(TypefaceName, "请填写字体名称，最多 256 个字符。");
            s.TextColor = TextColor.Text.Trim();
            if (!TryColor(s.TextColor, out _))
                throw new InvalidFieldException(TextColor, "请使用六位十六进制颜色，例如 #F5EAF8。");
            s.ShowQuoteIcon = ShowQuoteIcon.IsChecked == true;
            s.EnableTransitions = EnableTransitions.IsChecked == true;
            s.ShowTrayIcon = ShowTrayIcon.IsChecked == true;
            s.AutoStart = AutoStart.IsChecked == true;
            s.AutomaticallyCheckForUpdates = AutomaticallyCheckForUpdates.IsChecked == true;
            s.ApiUrl = ApiUrl.Text.Trim();
            if (!AppSettings.IsSupportedApiUrl(s.ApiUrl) ||
                (!s.ApiUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && s.ApiUrl != _original.ApiUrl))
                throw new InvalidFieldException(ApiUrl, "请使用有效的 HTTPS 地址，且不要包含账号密码。");
            var error = _save(s);
            if (error is not null) { SetError(error); return; }
            Close();
        }
        catch (InvalidFieldException problem)
        {
            var (nav, _) = _pages.First(pair => pair.Page.IsAncestorOf(problem.Field));
            nav.IsChecked = true;
            SetError(problem.Message);
            problem.Field.BringIntoView();
            problem.Field.Focus();
            problem.Field.SelectAll();
        }
    }

    private sealed record MonitorOption(string Device, string Label)
    {
        public override string ToString() => Label;
    }
    private sealed record DialogOwner(nint Handle) : System.Windows.Forms.IWin32Window;
    private sealed class InvalidFieldException(TextBox field, string message) : Exception(message)
    {
        public TextBox Field { get; } = field;
    }
}
