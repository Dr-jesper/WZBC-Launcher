using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace PCL.Core.Link.McPing.Model;

public record McPingResult(
    [property: JsonPropertyName("version")] McPingVersionResult Version,
    [property: JsonPropertyName("players")] McPingPlayerResult Players,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("favicon")] string? Favicon,
    [property: JsonPropertyName("latency")] long Latency,
    [property: JsonPropertyName("modinfo")] McPingModInfoResult? ModInfo,
    [property: JsonPropertyName("preventsChatReports")] bool? PreventsChatReports)
{
    /// <summary>未经转换的 description 组件树；仅在本地探测时填充，不参与序列化。</summary>
    [JsonIgnore]
    public JsonNode? RawDescription { get; init; }
}