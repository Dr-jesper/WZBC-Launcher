using System;
using System.Linq;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PCL.Core.Conduit;

namespace PCL.Launcher.Test;

[TestClass]
public sealed class ClubMotdTest
{
    [STATestMethod]
    public void SpansRenderAsStyledRunsWithLineBreaks()
    {
        var spans = MotdText.Parse(JsonNode.Parse("""
            {"text":"","extra":[{"text":"Top","color":"#FFFFFF","bold":true},{"text":"\nBottom","italic":true,"underlined":true}]}
            """));
        var block = new TextBlock();

        ClubMotd.SetSpans(block, spans);

        var inlines = block.Inlines.ToArray();
        Assert.AreEqual(3, inlines.Length);
        var top = (Run)inlines[0];
        Assert.AreEqual("Top", top.Text);
        Assert.AreEqual(FontWeights.SemiBold, top.FontWeight);
        // White MOTD text is darkened for the light theme instead of disappearing on the card.
        var color = ((SolidColorBrush)top.Foreground).Color;
        Assert.IsTrue(color.R < 0x80, color.ToString());
        Assert.IsInstanceOfType<LineBreak>(inlines[1]);
        var bottom = (Run)inlines[2];
        Assert.AreEqual(FontStyles.Italic, bottom.FontStyle);
        Assert.IsTrue(bottom.TextDecorations.Contains(TextDecorations.Underline[0]));

        ClubMotd.SetSpans(block, Array.Empty<MotdSpan>());
        Assert.AreEqual(0, block.Inlines.Count);
    }

    [STATestMethod]
    public void IconDecodeFallsBackToNullForMissingOrCorruptData()
    {
        Assert.IsNull(ClubMotd.DecodeIcon(null));
        // Passes the PNG signature check but is not a decodable image.
        Assert.IsNull(ClubMotd.DecodeIcon(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3 }));

        var bitmap = new System.Windows.Media.Imaging.WriteableBitmap(2, 2, 96, 96, PixelFormats.Bgra32, null);
        var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using var stream = new System.IO.MemoryStream();
        encoder.Save(stream);
        var icon = ClubMotd.DecodeIcon(stream.ToArray());
        Assert.IsNotNull(icon);
        Assert.IsTrue(icon!.IsFrozen);
    }
}
