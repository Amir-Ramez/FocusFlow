using System.Text.Json.Serialization;

namespace FocusFlow.Api.DTOs.AIDTOs;

public class ExtractTasksRequestDto {
    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;
}
