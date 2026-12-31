using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace MarkdownRenderX.Wpf.Controls;

/// <summary>
///     轻量通知（对应 Avalonia 的 <c>WindowNotificationManager</c>）。
///     <para>
///         在宿主控件右上角弹出，最多同时 3 条，2.5 秒后自动消失；不依赖窗口生命周期。
///     </para>
/// </summary>
public static class MdNotification
{
    private const int MaxItems = 3;
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(2.5);

    private sealed class Host
    {
        public required Popup Popup;
        public required StackPanel Panel;
        public DispatcherTimer? Timer;
    }

    private static readonly Dictionary<UIElement, Host> Hosts = new();

    /// <summary>在指定控件右上角显示一条成功通知</summary>
    public static void Show(UIElement owner, string title, string message)
    {
        if (owner is null)
        {
            return;
        }

        if (!Hosts.TryGetValue(owner, out var host))
        {
            var panel = new StackPanel { Orientation = Orientation.Vertical };
            var popup = new Popup
            {
                PlacementTarget = owner,
                Placement = PlacementMode.Relative,
                AllowsTransparency = true,
                StaysOpen = true,
                HorizontalOffset = 0,
                VerticalOffset = 0,
                Child = panel
            };

            host = new Host { Popup = popup, Panel = panel };
            Hosts[owner] = host;
        }

        // 右上角：宽度对齐宿主右侧
        host.Popup.HorizontalOffset = Math.Max(0, owner.RenderSize.Width - 260);
        host.Popup.VerticalOffset = 12;

        while (host.Panel.Children.Count >= MaxItems)
        {
            host.Panel.Children.RemoveAt(0);
        }

        var item = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0x1F, 0x8B, 0x4C)),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10, 6, 10, 6),
            Margin = new Thickness(0, 0, 0, 6),
            Child = new TextBlock
            {
                Text = string.IsNullOrEmpty(message) ? title : $"{title}：{message}",
                Foreground = Brushes.White,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 240
            }
        };

        host.Panel.Children.Add(item);
        host.Popup.IsOpen = true;

        var timer = new DispatcherTimer { Interval = Lifetime };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            host.Panel.Children.Remove(item);
            if (host.Panel.Children.Count == 0)
            {
                host.Popup.IsOpen = false;
            }
        };
        timer.Start();
    }
}
