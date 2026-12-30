using FocusFlow.Api.DTOs.AIDTOs;
using FocusFlow.Api.DTOs.TaskDTOs;
using FocusFlow.Api.Models;

namespace FocusFlow.Api.Services;

public static class TaskMapping {
    public static AiTaskDto ToAiTask(CreateTaskDto request) => new() {
        Title = request.Title,
        Category = request.Category,
        Urgency = ToUrgency(request.Priority),
        DurationText = request.DurationText,
        EnergyRequired = request.EnergyRequired,
        RecurrenceText = request.RecurrenceText,
        DependsOn = [],
        DeadlineAt = request.Deadline,
        StartAt = request.StartAt,
        EstimatedDurationMinutes = request.DurationMinutes,
        IsRecurring = request.IsRecurring
    };

    public static AiTaskDto ToAiTask(UpdateTaskDto request) => new() {
        Title = request.Title,
        Category = request.Category,
        Urgency = ToUrgency(request.Priority),
        DurationText = request.DurationText,
        EnergyRequired = request.EnergyRequired,
        RecurrenceText = request.RecurrenceText,
        DependsOn = [],
        DeadlineAt = request.Deadline,
        StartAt = request.StartAt,
        EstimatedDurationMinutes = request.DurationMinutes,
        IsRecurring = request.IsRecurring
    };

    public static TaskItem ToEntity(AiTaskDto task, long userId, DateTimeOffset? now = null) {
        var timestamp = now ?? DateTimeOffset.UtcNow;

        return new TaskItem {
            UserId = userId,
            Title = task.Title!.Trim(),
            Category = NormalizeCategory(task.Category),
            DurationMinutes = task.EstimatedDurationMinutes!.Value,
            DurationText = NormalizeText(task.DurationText),
            Priority = ToPriority(task.Urgency),
            Status = TaskItemStatus.Planned,
            StartAt = task.StartAt,
            Deadline = task.DeadlineAt,
            EnergyRequired = task.EnergyRequired,
            IsRecurring = task.IsRecurring,
            RecurrenceText = task.IsRecurring ? NormalizeText(task.RecurrenceText) : null,
            CreatedAt = timestamp,
            UpdatedAt = timestamp
        };
    }

    public static void ApplyDecision(TaskItem entity, AiTaskDto task, DateTimeOffset? now = null) {
        entity.Title = task.Title!.Trim();
        entity.Category = NormalizeCategory(task.Category);
        entity.DurationMinutes = task.EstimatedDurationMinutes!.Value;
        entity.DurationText = NormalizeText(task.DurationText);
        entity.Priority = ToPriority(task.Urgency);
        entity.StartAt = task.StartAt;
        entity.Deadline = task.DeadlineAt;
        entity.EnergyRequired = task.EnergyRequired;
        entity.IsRecurring = task.IsRecurring;
        entity.RecurrenceText = task.IsRecurring ? NormalizeText(task.RecurrenceText) : null;
        entity.UpdatedAt = now ?? DateTimeOffset.UtcNow;
    }

    public static TaskResponse ToResponse(TaskItem task) => new() {
        Id = task.Id,
        UserId = task.UserId,
        GoalId = task.GoalId,
        Title = task.Title,
        Description = task.Description,
        DurationMinutes = task.DurationMinutes,
        DurationText = task.DurationText,
        Priority = task.Priority,
        Status = task.Status,
        Category = task.Category,
        StartAt = task.StartAt,
        Deadline = task.Deadline,
        EnergyRequired = task.EnergyRequired,
        IsRecurring = task.IsRecurring,
        RecurrenceText = task.RecurrenceText,
        DependsOnTaskIds = task.Dependencies
            .Select(dependency => dependency.DependsOnTaskId)
            .OrderBy(id => id)
            .ToList(),
        CreatedAt = task.CreatedAt,
        UpdatedAt = task.UpdatedAt
    };

    public static TaskItemPriority ToPriority(string? urgency) =>
        urgency?.Trim().ToLowerInvariant() switch {
            "low" => TaskItemPriority.Low,
            "high" => TaskItemPriority.High,
            "critical" => TaskItemPriority.Urgent,
            _ => TaskItemPriority.Normal
        };

    public static string ToUrgency(TaskItemPriority priority) =>
        priority switch {
            TaskItemPriority.Low => "low",
            TaskItemPriority.High => "high",
            TaskItemPriority.Urgent => "critical",
            _ => "medium"
        };

    private static string? NormalizeCategory(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToLowerInvariant();

    private static string? NormalizeText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
