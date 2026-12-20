using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PCL.Core.Conduit;

/// <summary>一段样式相同的 MOTD 文本。<see cref="Color"/> 为 <c>#RRGGBB</c>，null 表示使用界面默认前景色。
/// 文本中的 '\n' 表示换行。</summary>
public sealed record MotdSpan(string Text, string? Color, bool Bold, bool Italic, bool Underline, bool Strikethrough);

/// <summary>
/// 将 Minecraft 服务器状态中的 description 解析为扁平的样式片段。支持纯字符串、
/// JSON 组件（text / extra / translate 回退）、组件数组、样式继承、§ 格式码与 RGB 颜色。
/// 纯逻辑实现，不依赖 WPF，便于测试；渲染端只需把片段映射为 Run。
/// </summary>
public static class MotdText
{
    /// <summary>单个 MOTD 的最大字符数；超出部分截断，防止异常服务器撑爆界面。</summary>
    public const int MaxLength = 400;
    private const int MaxDepth = 32;

    private static readonly Dictionary<string, string> _NamedColors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["black"] = "#000000", ["dark_blue"] = "#0000AA", ["dark_green"] = "#00AA00", ["dark_aqua"] = "#00AAAA",
        ["dark_red"] = "#AA0000", ["dark_purple"] = "#AA00AA", ["gold"] = "#FFAA00", ["gray"] = "#AAAAAA",
        ["dark_gray"] = "#555555", ["blue"] = "#5555FF", ["green"] = "#55FF55", ["aqua"] = "#55FFFF",
        ["red"] = "#FF5555", ["light_purple"] = "#FF55FF", ["yellow"] = "#FFFF55", ["white"] = "#FFFFFF"
    };

    private static readonly string[] _LegacyColors =
    [
        "#000000", "#0000AA", "#00AA00", "#00AAAA", "#AA0000", "#AA00AA", "#FFAA00", "#AAAAAA",
        "#555555", "#5555FF", "#55FF55", "#55FFFF", "#FF5555", "#FF55FF", "#FFFF55", "#FFFFFF"
    ];

    private readonly record struct Style(string? Color, bool Bold, bool Italic, bool Underline, bool Strikethrough)
    {
        public static readonly Style Plain = new(null, false, false, false, false);
    }

    /// <summary>解析 description 节点（字符串、组件对象或组件数组）。</summary>
    public static IReadOnlyList<MotdSpan> Parse(JsonNode? description)
    {
        var builder = new SpanBuilder();
        _Walk(description, Style.Plain, builder, 0);
        return builder.Build();
    }

    /// <summary>解析带 § 格式码的纯文本。</summary>
    public static IReadOnlyList<MotdSpan> ParseLegacy(string? text)
    {
        var builder = new SpanBuilder();
        _AppendLegacy(text ?? string.Empty, Style.Plain, builder);
        return builder.Build();
    }

    /// <summary>去掉样式后的纯文本，用于提示框与无障碍名称。</summary>
    public static string ToPlainText(IEnumerable<MotdSpan> spans)
    {
        var sb = new StringBuilder();
        foreach (var span in spans) sb.Append(span.Text);
        return sb.ToString().Trim();
    }

    /// <summary>
    /// 调整颜色以保证在当前主题背景上可读：浅色背景上压暗过亮的颜色，深色背景上提亮过暗的颜色。
    /// 色相保持不变，只限制 HSL 亮度。无法解析时返回 null（使用默认前景色）。
    /// </summary>
    public static string? AdjustForBackground(string? hex, bool darkBackground)
    {
        if (!_TryParseHex(hex, out var r, out var g, out var b)) return null;
        _RgbToHsl(r, g, b, out var h, out var s, out var l);
        var adjusted = darkBackground ? Math.Max(l, 0.62) : Math.Min(l, 0.42);
        if (Math.Abs(adjusted - l) < 1e-6) return _FormatHex(r, g, b);
        _HslToRgb(h, s, adjusted, out r, out g, out b);
        return _FormatHex(r, g, b);
    }

    /// <summary>把颜色名或 #RRGGBB 规范化为大写 #RRGGBB；无效时返回 null。</summary>
    public static string? NormalizeColor(string? color)
    {
        if (string.IsNullOrWhiteSpace(color)) return null;
        color = color.Trim();
        if (_NamedColors.TryGetValue(color, out var named)) return named;
        return _TryParseHex(color, out var r, out var g, out var b) ? _FormatHex(r, g, b) : null;
    }

    private static void _Walk(JsonNode? node, Style inherited, SpanBuilder builder, int depth)
    {
        if (node is null || depth > MaxDepth || builder.IsFull) return;
        switch (node)
        {
            case JsonValue value:
                if (value.TryGetValue<string>(out var text)) _AppendLegacy(text, inherited, builder);
                else if (value.GetValueKind() is JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False)
                    _AppendLegacy(value.ToJsonString(), inherited, builder);
                break;
            case JsonArray array:
                // 数组中第一个元素的样式作为后续元素的父样式（与原版聊天组件一致）
                var style = inherited;
                for (var i = 0; i < array.Count; i++)
                {
                    if (i == 1 && array[0] is JsonObject first) style = _ApplyStyle(first, inherited);
                    _Walk(array[i], i == 0 ? inherited : style, builder, depth + 1);
                }
                break;
            case JsonObject obj:
                var own = _ApplyStyle(obj, inherited);
                if (obj["text"] is JsonValue textValue && textValue.TryGetValue<string>(out var ownText))
                    _AppendLegacy(ownText, own, builder);
                else if (obj["translate"] is JsonValue translate && translate.TryGetValue<string>(out var key))
                    _AppendLegacy(obj["fallback"] is JsonValue fb && fb.TryGetValue<string>(out var fallback) ? fallback : key, own, builder);
                if (obj["extra"] is JsonArray extra)
                    foreach (var child in extra) _Walk(child, own, builder, depth + 1);
                break;
        }
    }

    private static Style _ApplyStyle(JsonObject obj, Style parent)
    {
        var style = parent;
        if (obj["color"] is JsonValue c && c.TryGetValue<string>(out var color))
            style = style with { Color = NormalizeColor(color) ?? style.Color };
        style = style with
        {
            Bold = _Flag(obj, "bold") ?? style.Bold,
            Italic = _Flag(obj, "italic") ?? style.Italic,
            Underline = _Flag(obj, "underlined") ?? style.Underline,
            Strikethrough = _Flag(obj, "strikethrough") ?? style.Strikethrough
        };
        return style;
    }

    private static bool? _Flag(JsonObject obj, string name)
    {
        if (obj[name] is not JsonValue value) return null;
        if (value.TryGetValue<bool>(out var flag)) return flag;
        if (value.TryGetValue<string>(out var text) && bool.TryParse(text, out flag)) return flag;
        return null;
    }

    /// <summary>处理文本中的 § 格式码；颜色码会重置粗体等格式，§r 回到组件自身样式。</summary>
    private static void _AppendLegacy(string text, Style baseStyle, SpanBuilder builder)
    {
        var style = baseStyle;
        var sb = new StringBuilder();
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (ch == '\r') continue;
            if (ch != '§')
            {
                sb.Append(ch);
                continue;
            }
            if (i + 1 >= text.Length) break; // 末尾孤立的 § 不显示

            var code = char.ToLowerInvariant(text[i + 1]);
            // §x§R§R§G§G§B§B（Bungee/Spigot RGB 写法）
            if (code == 'x' && _TryReadLegacyHex(text, i + 2, out var rgb))
            {
                builder.Add(sb, style);
                style = new Style(rgb, false, false, false, false);
                i += 13;
                continue;
            }

            builder.Add(sb, style);
            var index = "0123456789abcdef".IndexOf(code);
            if (index >= 0) style = new Style(_LegacyColors[index], false, false, false, false);
            else if (code == 'l') style = style with { Bold = true };
            else if (code == 'o') style = style with { Italic = true };
            else if (code == 'n') style = style with { Underline = true };
            else if (code == 'm') style = style with { Strikethrough = true };
            else if (code == 'r') style = baseStyle;
            // §k（乱码）与未知代码：只移除代码本身
            i++;
        }
        builder.Add(sb, style);
    }

    private static bool _TryReadLegacyHex(string text, int start, out string? color)
    {
        color = null;
        if (start + 12 > text.Length) return false;
        var hex = new StringBuilder("#", 7);
        for (var k = 0; k < 6; k++)
        {
            var pos = start + k * 2;
            if (text[pos] != '§' || !Uri.IsHexDigit(text[pos + 1])) return false;
            hex.Append(char.ToUpperInvariant(text[pos + 1]));
        }
        color = hex.ToString();
        return true;
    }

    private static bool _TryParseHex(string? hex, out int r, out int g, out int b)
    {
        r = g = b = 0;
        if (hex is null || hex.Length != 7 || hex[0] != '#') return false;
        return int.TryParse(hex.AsSpan(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out r)
               && int.TryParse(hex.AsSpan(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out g)
               && int.TryParse(hex.AsSpan(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out b);
    }

    private static string _FormatHex(int r, int g, int b) => $"#{r:X2}{g:X2}{b:X2}";

    private static void _RgbToHsl(int r8, int g8, int b8, out double h, out double s, out double l)
    {
        double r = r8 / 255.0, g = g8 / 255.0, b = b8 / 255.0;
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        l = (max + min) / 2;
        if (Math.Abs(max - min) < 1e-9) { h = s = 0; return; }
        var d = max - min;
        s = l > 0.5 ? d / (2 - max - min) : d / (max + min);
        if (max == r) h = (g - b) / d + (g < b ? 6 : 0);
        else if (max == g) h = (b - r) / d + 2;
        else h = (r - g) / d + 4;
        h /= 6;
    }

    private static void _HslToRgb(double h, double s, double l, out int r, out int g, out int b)
    {
        if (s < 1e-9)
        {
            r = g = b = (int)Math.Round(l * 255);
            return;
        }
        var q = l < 0.5 ? l * (1 + s) : l + s - l * s;
        var p = 2 * l - q;
        r = (int)Math.Round(_Hue(p, q, h + 1.0 / 3) * 255);
        g = (int)Math.Round(_Hue(p, q, h) * 255);
        b = (int)Math.Round(_Hue(p, q, h - 1.0 / 3) * 255);
    }

    private static double _Hue(double p, double q, double t)
    {
        if (t < 0) t += 1;
        if (t > 1) t -= 1;
        if (t < 1.0 / 6) return p + (q - p) * 6 * t;
        if (t < 0.5) return q;
        if (t < 2.0 / 3) return p + (q - p) * (2.0 / 3 - t) * 6;
        return p;
    }

    private sealed class SpanBuilder
    {
        private readonly List<MotdSpan> _spans = [];
        private int _length;

        public bool IsFull => _length >= MaxLength;

        public void Add(StringBuilder text, Style style)
        {
            if (text.Length == 0) return;
            var value = text.ToString();
            text.Clear();
            if (IsFull) return;
            if (_length + value.Length > MaxLength) value = value[..(MaxLength - _length)];
            _length += value.Length;
            if (_spans.Count > 0)
            {
                var last = _spans[^1];
                if (last.Color == style.Color && last.Bold == style.Bold && last.Italic == style.Italic &&
                    last.Underline == style.Underline && last.Strikethrough == style.Strikethrough)
                {
                    _spans[^1] = last with { Text = last.Text + value };
                    return;
                }
            }
            _spans.Add(new MotdSpan(value, style.Color, style.Bold, style.Italic, style.Underline, style.Strikethrough));
        }

        public IReadOnlyList<MotdSpan> Build()
        {
            // 去掉首尾空白行，避免居中排版的 MOTD 在卡片里留出空行
            while (_spans.Count > 0 && string.IsNullOrWhiteSpace(_spans[0].Text)) _spans.RemoveAt(0);
            while (_spans.Count > 0 && string.IsNullOrWhiteSpace(_spans[^1].Text)) _spans.RemoveAt(_spans.Count - 1);
            if (_spans.Count > 0) _spans[0] = _spans[0] with { Text = _spans[0].Text.TrimStart(' ', '\n') };
            if (_spans.Count > 0) _spans[^1] = _spans[^1] with { Text = _spans[^1].Text.TrimEnd(' ', '\n') };
            return _spans.ToArray();
        }
    }
}

/// <summary>服务器图标（favicon）数据 URI 的安全解码。</summary>
public static class ServerFavicon
{
    private const string Prefix = "data:image/png;base64,";
    /// <summary>原版图标为 64×64 PNG，通常不足 20 KB；放宽到 256 KB 以兼容高压缩比较差的图标。</summary>
    public const int MaxBytes = 256 * 1024;
    private static readonly byte[] _PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>解码 favicon；格式错误、过大或不是 PNG 时返回 null，由调用方回退到默认图标。</summary>
    public static byte[]? TryDecode(string? dataUri)
    {
        if (string.IsNullOrWhiteSpace(dataUri) || !dataUri.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            return null;
        var payload = dataUri.AsSpan(Prefix.Length);
        if (payload.Length > (MaxBytes + 2) / 3 * 4 + 64) return null;
        var buffer = new byte[payload.Length * 3 / 4 + 3];
        // 部分服务端会在 base64 中插入换行，先剔除空白
        Span<char> cleaned = payload.Length <= 4096 ? stackalloc char[payload.Length] : new char[payload.Length];
        var count = 0;
        foreach (var ch in payload)
            if (!char.IsWhiteSpace(ch)) cleaned[count++] = ch;
        if (!Convert.TryFromBase64Chars(cleaned[..count], buffer, out var written)) return null;
        if (written < _PngSignature.Length || written > MaxBytes) return null;
        if (!buffer.AsSpan(0, _PngSignature.Length).SequenceEqual(_PngSignature)) return null;
        return buffer[..written];
    }
}
