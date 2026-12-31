using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using MarkdownRenderX.Wpf.Controls.MarkdownRender;

namespace MarkdownRenderX.Wpf.Demo;

public partial class MainWindow : Window
{
    private readonly string _samplePath = Path.Combine(AppContext.BaseDirectory, "Sample.md");
    private string _markdown = string.Empty;
    private bool _ready;

    public MainWindow()
    {
        InitializeComponent();

        StyleBox.ItemsSource = MarkdownClass.Themes;
        StyleBox.SelectedIndex = 0;

        var dark = MdTheme.IsDark;
        MdTheme.Mode = dark ? MdTheme.Variant.Dark : MdTheme.Variant.Light;
        UpdateThemeButton();

        LoadSample();
        _ready = true;
    }

    private void LoadSample()
    {
        try
        {
            _markdown = File.Exists(_samplePath)
                ? File.ReadAllText(_samplePath)
                : "# MarkdownRenderX.Wpf\n\nSample.md 未找到。";
        }
        catch (IOException ex)
        {
            _markdown = $"# 读取 Sample.md 失败\n\n{ex.Message}";
        }

        Viewer.Value = _markdown;
    }

    private void UpdateThemeButton()
    {
        DarkButton.Content = MdTheme.IsDark ? "切到浅色" : "切到深色";
    }

    private void OnReloadClick(object sender, RoutedEventArgs e)
    {
        LoadSample();
    }

    private void OnStyleChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready)
        {
            return;
        }

        if (StyleBox.SelectedItem is MarkdownTheme theme)
        {
            MarkdownClass.ChangeTheme(theme.Key);
            // 样式切换后重建一次，确保所有内联元素套用新样式
            Viewer.Value = _markdown;
        }
    }

    private void OnToggleThemeClick(object sender, RoutedEventArgs e)
    {
        MdTheme.Mode = MdTheme.IsDark ? MdTheme.Variant.Light : MdTheme.Variant.Dark;
        UpdateThemeButton();
    }
}
