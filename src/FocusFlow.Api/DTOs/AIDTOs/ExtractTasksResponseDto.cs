using System.Text.Json.Serialization;

namespace FocusFlow.Api.DTOs.AIDTOs;

public class ExtractTasksResponseDto {
    [JsonPropertyName("tasks")]
    public List<AiTaskDto>? Tasks { get; set; }

    [JsonPropertyName("clarification_question")]
    public string? ClarificationQuestion { get; set; }

    [JsonPropertyName("clarification_needed")]
    public bool ClarificationNeeded { get; set; }

    [JsonPropertyName("clarification_questions")]
    public List<string>? ClarificationQuestions { get; set; }
}
