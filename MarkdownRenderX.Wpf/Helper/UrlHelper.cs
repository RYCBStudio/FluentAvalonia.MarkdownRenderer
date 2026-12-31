using System.Diagnostics;

namespace MarkdownRenderX.Wpf.Helper;

public static class UrlHelper
{
    /// <summary>
    ///     使用默认浏览器打开指定链接
    /// </summary>
    public static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }

    /// <summary>
    ///     打开指定 Url
    /// </summary>
    public static void OpenUrlWithBrowser(Uri uri) => OpenUrl(uri.AbsoluteUri);
}
