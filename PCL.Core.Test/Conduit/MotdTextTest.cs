using System;
using System.Linq;
using System.Text.Json.Nodes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PCL.Core.Conduit;

namespace PCL.Core.Test.Conduit;

[TestClass]
public sealed class MotdTextTest
{
    [TestMethod]
    public void LegacyCodesSetColorsAndColorResetsFormatting()
    {
        // Vanilla semantics: a colour code clears earlier formatting, so §l§6 is not bold.
        Assert.IsFalse(MotdText.ParseLegacy("§l§6x")[0].Bold);

        var spans = MotdText.ParseLegacy("§6§lGold§r plain §cRed§obold?");

        Assert.AreEqual("Gold", spans[0].Text);
        Assert.AreEqual("#FFAA00", spans[0].Color);
        Assert.IsTrue(spans[0].Bold);
        Assert.AreEqual(" plain ", spans[1].Text);
        Assert.IsNull(spans[1].Color);
        Assert.IsFalse(spans[1].Bold);
        Assert.AreEqual("Red", spans[2].Text);
        Assert.AreEqual("#FF5555", spans[2].Color);
        Assert.IsFalse(spans[2].Italic);
        Assert.AreEqual("bold?", spans[3].Text);
        Assert.IsTrue(spans[3].Italic);
        Assert.AreEqual("#FF5555", spans[3].Color);
    }

    [TestMethod]
    public void LegacyRgbAndUnknownCodesAreHandled()
    {
        var spans = MotdText.ParseLegacy("§x§1§2§a§b§C§dRGB§kmagic§zZ");

        Assert.AreEqual("RGBmagicZ", MotdText.ToPlainText(spans));
        Assert.AreEqual("#12ABCD", spans[0].Color);
    }

    [TestMethod]
    public void JsonComponentsInheritStyleAndSupportHexAndNamedColors()
    {
        var node = JsonNode.Parse("""
            {"text":"","extra":[
              {"bold":true,"color":"white","text":"","extra":[{"color":"#F5E9FF","text":"A"},{"text":"B"}]},
              {"text":"\n"},
              {"text":"C","color":"dark_gray","italic":true,"extra":[{"text":"D","italic":false}]},
              {"translate":"menu.unknown","fallback":"F"}
            ]}
            """);

        var spans = MotdText.Parse(node);

        Assert.AreEqual("AB\nCDF", MotdText.ToPlainText(spans));
        var a = spans.First(s => s.Text.StartsWith('A'));
        Assert.AreEqual("#F5E9FF", a.Color);
        Assert.IsTrue(a.Bold);
        var b = spans.First(s => s.Text.Contains('B'));
        Assert.AreEqual("#FFFFFF", b.Color);
        Assert.IsTrue(b.Bold);
        var c = spans.First(s => s.Text.Contains('C'));
        Assert.AreEqual("#555555", c.Color);
        Assert.IsTrue(c.Italic);
        var d = spans.First(s => s.Text.Contains('D'));
        Assert.AreEqual("#555555", d.Color);
        Assert.IsFalse(d.Italic);
    }

    [TestMethod]
    public void PlainStringArrayAndLegacyInsideJsonAreParsed()
    {
        Assert.AreEqual("Hello", MotdText.ToPlainText(MotdText.Parse(JsonValue.Create("Hello"))));

        var array = MotdText.Parse(JsonNode.Parse("""[{"text":"P","color":"red"},"Q",{"text":"§aR"}]"""));
        Assert.AreEqual("PQR", MotdText.ToPlainText(array));
        Assert.AreEqual("#FF5555", array.First(s => s.Text.Contains('Q')).Color);
        Assert.AreEqual("#55FF55", array.First(s => s.Text.Contains('R')).Color);
    }

    [TestMethod]
    public void MalformedInputDoesNotThrowAndIsBounded()
    {
        Assert.AreEqual(0, MotdText.Parse(null).Count);
        Assert.AreEqual(0, MotdText.ParseLegacy(null).Count);
        Assert.AreEqual("x", MotdText.ToPlainText(MotdText.ParseLegacy("§")) + "x");
        Assert.AreEqual("A", MotdText.ToPlainText(MotdText.Parse(JsonNode.Parse("""{"text":"A","color":"not-a-color","bold":"yes"}"""))));

        var huge = MotdText.ParseLegacy(new string('a', 5000));
        Assert.AreEqual(MotdText.MaxLength, MotdText.ToPlainText(huge).Length);

        JsonNode deep = new JsonObject { ["text"] = "leaf" };
        for (var i = 0; i < 200; i++) deep = new JsonObject { ["text"] = "", ["extra"] = new JsonArray(deep) };
        var spans = MotdText.Parse(deep);
        Assert.AreEqual("", MotdText.ToPlainText(spans));
    }

    [TestMethod]
    public void SurroundingBlankLinesAreTrimmed()
    {
        var spans = MotdText.ParseLegacy("\n  §aHello\nWorld  \n");
        Assert.AreEqual("Hello\nWorld", MotdText.ToPlainText(spans));
    }

    [TestMethod]
    public void ColorsAreAdjustedForThemeContrast()
    {
        Assert.AreEqual("#FFFFFF", MotdText.AdjustForBackground("#FFFFFF", darkBackground: true));
        var onLight = MotdText.AdjustForBackground("#FFFFFF", darkBackground: false)!;
        Assert.IsTrue(Convert.ToInt32(onLight[1..3], 16) <= 0x6C, onLight);
        var darkOnDark = MotdText.AdjustForBackground("#000000", darkBackground: true)!;
        Assert.IsTrue(Convert.ToInt32(darkOnDark[1..3], 16) >= 0x9D, darkOnDark);
        Assert.AreEqual("#5F1885", MotdText.AdjustForBackground("#5F1885", darkBackground: false));
        Assert.IsNull(MotdText.AdjustForBackground("nope", darkBackground: false));
        Assert.AreEqual("#AA00AA", MotdText.NormalizeColor("DARK_PURPLE"));
        Assert.AreEqual("#ABCDEF", MotdText.NormalizeColor("#abcdef"));
    }

    [TestMethod]
    public void FaviconDecodeAcceptsPngAndRejectsEverythingElse()
    {
        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13 };
        var uri = "data:image/png;base64," + Convert.ToBase64String(png);
        CollectionAssert.AreEqual(png, ServerFavicon.TryDecode(uri));
        // Line breaks inside base64 are tolerated
        CollectionAssert.AreEqual(png, ServerFavicon.TryDecode(uri.Insert(30, "\n")));

        Assert.IsNull(ServerFavicon.TryDecode(null));
        Assert.IsNull(ServerFavicon.TryDecode(""));
        Assert.IsNull(ServerFavicon.TryDecode("data:image/png;base64,***"));
        Assert.IsNull(ServerFavicon.TryDecode("data:image/jpeg;base64," + Convert.ToBase64String(png)));
        Assert.IsNull(ServerFavicon.TryDecode("data:image/png;base64," + Convert.ToBase64String(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 })));
        Assert.IsNull(ServerFavicon.TryDecode("data:image/png;base64," + Convert.ToBase64String(new byte[ServerFavicon.MaxBytes + 10])));
    }
}
