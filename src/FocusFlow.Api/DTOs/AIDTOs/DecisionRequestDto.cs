using System.Text.Json.Serialization;

namespace FocusFlow.Api.DTOs.AIDTOs;

public class DecisionRequestDto {
    [JsonPropertyName("current_schedule")]
    public List<AiTaskDto> CurrentSchedule { get; set; } = [];

    [JsonPropertyName("new_extracted_tasks")]
    public List<AiTaskDto> NewExtractedTasks { get; set; } = [];

    [JsonPropertyName("productivity_analysis")]
    public string? ProductivityAnalysis { get; set; }

    [JsonPropertyName("user_preferences")]
    public List<string> UserPreferences { get; set; } = [];
}
