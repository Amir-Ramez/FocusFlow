using System.Text.Json.Serialization;

namespace FocusFlow.Api.DTOs.AIDTOs;

public class DecisionResponseDto {
    [JsonPropertyName("new_extracted_tasks")]
    public List<AiTaskDto>? NewExtractedTasks { get; set; }
}
