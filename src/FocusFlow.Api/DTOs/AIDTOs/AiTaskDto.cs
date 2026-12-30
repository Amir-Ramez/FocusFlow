using System.Text.Json.Serialization;

namespace FocusFlow.Api.DTOs.AIDTOs;

public class AiTaskDto {
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("category")]
    public string? Category { get; set; }

    [JsonPropertyName("urgency")]
    public string? Urgency { get; set; }

    [JsonPropertyName("duration_text")]
    public string? DurationText { get; set; }

    [JsonPropertyName("energy_required")]
    public int? EnergyRequired { get; set; }

    [JsonPropertyName("recurrence_text")]
    public string? RecurrenceText { get; set; }

    [JsonPropertyName("depends_on")]
    public List<int> DependsOn { get; set; } = [];

    [JsonPropertyName("deadline_at")]
    public DateTimeOffset? DeadlineAt { get; set; }

    [JsonPropertyName("start_at")]
    public DateTimeOffset? StartAt { get; set; }

    [JsonPropertyName("estimated_duration_minutes")]
    public int? EstimatedDurationMinutes { get; set; }

    [JsonPropertyName("is_recurring")]
    public bool IsRecurring { get; set; }

    public AiTaskDto Clone() => new() {
        Title = Title,
        Category = Category,
        Urgency = Urgency,
        DurationText = DurationText,
        EnergyRequired = EnergyRequired,
        RecurrenceText = RecurrenceText,
        DependsOn = DependsOn is null ? [] : [.. DependsOn],
        DeadlineAt = DeadlineAt,
        StartAt = StartAt,
        EstimatedDurationMinutes = EstimatedDurationMinutes,
        IsRecurring = IsRecurring
    };
}
