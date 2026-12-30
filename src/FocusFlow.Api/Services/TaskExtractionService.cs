using FocusFlow.Api.Data;
using FocusFlow.Api.DTOs.AIDTOs;
using FocusFlow.Api.Models;

namespace FocusFlow.Api.Services;

public class TaskExtractionService(
    AssistantClientService assistant,
    AppDbContext db) {
    public async Task<ExtractTasksResponseDto> ParseAsync(
        string text,
        long userId,
        CancellationToken ct) {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Text is required.");

        var ai = await assistant.ExtractTasksAsync(text.Trim(), ct);

        if (ai.ClarificationNeeded)
            return ai;

        var extractedTasks = ai.Tasks ?? [];
        if (extractedTasks.Count == 0)
            return ai;

        var extractedValidation = TaskValidation.ValidateBatch(
            extractedTasks,
            requireEstimatedDuration: false);

        if (extractedValidation.ValidTasks.Count == 0)
            return ai;

        var decisionResponse = await assistant.MakeDecisionAsync(
            new DecisionRequestDto {
                CurrentSchedule = [],
                NewExtractedTasks = extractedValidation.ValidTasks,
                ProductivityAnalysis = null,
                UserPreferences = []
            },
            ct);

        var decidedTasks = TaskValidation.ValidateDecisionResult(
            extractedValidation.ValidTasks,
            decisionResponse.NewExtractedTasks);

        var entities = decidedTasks
            .Select(task => TaskMapping.ToEntity(task, userId))
            .ToList();

        for (var i = 0; i < decidedTasks.Count; i++) {
            foreach (var dependencyIndex in decidedTasks[i].DependsOn) {
                entities[i].Dependencies.Add(new TaskDependency {
                    TaskItem = entities[i],
                    DependsOnTask = entities[dependencyIndex]
                });
            }
        }

        db.Tasks.AddRange(entities);
        await db.SaveChangesAsync(ct);

        return ai;
    }
}
