using System.IO;
using System.Windows.Media.Imaging;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace PCL.Launcher.Test;

[TestClass]
public sealed class ClubIconTest
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>
    /// The application icon is a rounded square: every Explorer/taskbar size is a
    /// 32-bit PNG frame whose corners are fully transparent while the edge midpoints
    /// stay opaque. Regenerate with scripts/conduit/New-ClubIcon.ps1.
    /// </summary>
    [STATestMethod]
    public void ApplicationIconIsRoundedMultiSizePng()
    {
        var bytes = File.ReadAllBytes(FindRepoFile("Plain Craft Launcher 2", "Images", "Wzbc", "club.ico"));
        Assert.AreEqual(0, BitConverter.ToUInt16(bytes, 0));
        Assert.AreEqual(1, BitConverter.ToUInt16(bytes, 2));
        var count = BitConverter.ToUInt16(bytes, 4);
        var sizes = new List<int>();
        for (var i = 0; i < count; i++)
        {
            var entry = 6 + 16 * i;
            var edge = bytes[entry] == 0 ? 256 : bytes[entry];
            Assert.AreEqual(32, BitConverter.ToUInt16(bytes, entry + 6), $"{edge}px frame must be 32-bit");
            var length = (int)BitConverter.ToUInt32(bytes, entry + 8);
            var offset = (int)BitConverter.ToUInt32(bytes, entry + 12);
            CollectionAssert.AreEqual(PngSignature, bytes.Skip(offset).Take(8).ToArray(), $"{edge}px frame must be PNG");

            var frame = new PngBitmapDecoder(new MemoryStream(bytes, offset, length), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
            var pixels = new FormatConvertedBitmap(frame, System.Windows.Media.PixelFormats.Bgra32, null, 0);
            Assert.AreEqual(edge, pixels.PixelWidth);
            Assert.AreEqual(0, Alpha(pixels, 0, 0), $"{edge}px top-left corner must be transparent");
            Assert.AreEqual(0, Alpha(pixels, edge - 1, edge - 1), $"{edge}px bottom-right corner must be transparent");
            Assert.AreEqual(255, Alpha(pixels, 0, edge / 2), $"{edge}px edge midpoint must be opaque");
            Assert.AreEqual(255, Alpha(pixels, edge / 2, edge - 1), $"{edge}px edge midpoint must be opaque");
            sizes.Add(edge);
        }
        CollectionAssert.AreEquivalent(new[] { 16, 24, 32, 48, 64, 128, 256 }, sizes);
    }

    private static byte Alpha(BitmapSource bitmap, int x, int y)
    {
        var pixel = new byte[4];
        bitmap.CopyPixels(new System.Windows.Int32Rect(x, y, 1, 1), pixel, 4, 0);
        return pixel[3];
    }

    private static string FindRepoFile(params string[] parts)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine([dir.FullName, .. parts]);
            if (File.Exists(candidate)) return candidate;
        }
        throw new FileNotFoundException(Path.Combine(parts));
    }
}
