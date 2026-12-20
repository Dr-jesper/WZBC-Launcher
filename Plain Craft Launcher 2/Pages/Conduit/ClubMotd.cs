using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PCL.Core.Conduit;
using PCL.Core.UI.Theme;

namespace PCL;

/// <summary>
/// 把 <see cref="MotdSpan"/> 列表渲染为 TextBlock.Inlines。颜色按当前深浅主题调整对比度，
/// 未指定颜色的片段沿用 TextBlock 的前景色。
/// </summary>
public static class ClubMotd
{
    public static readonly DependencyProperty SpansProperty = DependencyProperty.RegisterAttached(
        "Spans", typeof(IReadOnlyList<MotdSpan>), typeof(ClubMotd),
        new PropertyMetadata(null, (d, _) => { if (d is TextBlock block) Render(block); }));

    public static IReadOnlyList<MotdSpan>? GetSpans(DependencyObject element)
        => (IReadOnlyList<MotdSpan>?)element.GetValue(SpansProperty);

    public static void SetSpans(DependencyObject element, IReadOnlyList<MotdSpan>? value)
        => element.SetValue(SpansProperty, value);

    public static void Render(TextBlock block)
    {
        block.Inlines.Clear();
        var spans = GetSpans(block);
        if (spans is null) return;
        var dark = ThemeService.IsDarkMode;
        foreach (var span in spans)
        {
            var parts = span.Text.Split('\n');
            for (var i = 0; i < parts.Length; i++)
            {
                if (i > 0) block.Inlines.Add(new LineBreak());
                if (parts[i].Length == 0) continue;
                var run = new Run(parts[i]);
                if (MotdText.AdjustForBackground(span.Color, dark) is { } hex &&
                    ColorConverter.ConvertFromString(hex) is Color color)
                {
                    var brush = new SolidColorBrush(color);
                    brush.Freeze();
                    run.Foreground = brush;
                }
                if (span.Bold) run.FontWeight = FontWeights.SemiBold;
                if (span.Italic) run.FontStyle = FontStyles.Italic;
                if (span.Underline || span.Strikethrough)
                {
                    var decorations = new TextDecorationCollection();
                    if (span.Underline) decorations.Add(TextDecorations.Underline);
                    if (span.Strikethrough) decorations.Add(TextDecorations.Strikethrough);
                    run.TextDecorations = decorations;
                }
                block.Inlines.Add(run);
            }
        }
    }

    /// <summary>在任意线程把已校验的 PNG 解码为冻结的位图；失败返回 null。</summary>
    public static BitmapSource? DecodeIcon(byte[]? png)
    {
        if (png is null) return null;
        try
        {
            using var stream = new MemoryStream(png, writable: false);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            image.DecodePixelWidth = 64;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch
        {
            // 损坏的图标只影响这一张卡片，回退到社团默认图标
            return null;
        }
    }
}
