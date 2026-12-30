using FocusFlow.Api.DTOs.AIDTOs;

namespace FocusFlow.Api.Services;

public sealed record TaskValidationFailure(string? Title, List<string> Errors);

public sealed class TaskBatchValidationResult {
    public List<AiTaskDto> ValidTasks { get; } = [];
    public List<TaskValidationFailure> RejectedTasks { get; } = [];
}

public static class TaskValidation {
    private static readonly HashSet<string> AllowedCategories = new(
        StringComparer.OrdinalIgnoreCase) {
        "work",
        "study",
        "personal",
        "health",
        "household",
        "social",
        "admin"
    };

    private static readonly HashSet<string> AllowedUrgencies = new(
        StringComparer.OrdinalIgnoreCase) {
        "low",
        "medium",
        "high",
        "critical"
    };

    public static List<string> ValidateTask(
        AiTaskDto task,
        bool requireEstimatedDuration,
        DateTimeOffset? now = null) {
        var errors = new List<string>();
        var currentTime = now ?? DateTimeOffset.UtcNow;

        if (string.IsNullOrWhiteSpace(task.Title))
            errors.Add("Title is required.");
        else if (task.Title.Trim().Length > 200)
            errors.Add("Title is too long.");

        if (task.Category is not null) {
            var category = task.Category.Trim();
            if (category.Length > 0 && !AllowedCategories.Contains(category))
                errors.Add("Category is not valid.");
        }

        if (task.Urgency is not null) {
            var urgency = task.Urgency.Trim();
            if (urgency.Length > 0 && !AllowedUrgencies.Contains(urgency))
                errors.Add("Urgency is not valid.");
        }

        if (task.DurationText?.Length > 200)
            errors.Add("Duration text is too long.");

        if (task.EnergyRequired is { } energy && (energy < 1 || energy > 5))
            errors.Add("Energy required must be between 1 and 5.");

        if (task.EstimatedDurationMinutes is { } duration && (duration <= 0 || duration > 10080))
            errors.Add("Duration is out of range.");

        if (requireEstimatedDuration && task.EstimatedDurationMinutes is null)
            errors.Add("Estimated duration is required.");

        if (task.DeadlineAt is { } deadline && deadline < currentTime)
            errors.Add("Deadline is in the past.");

        if (task.StartAt is { } start && start < currentTime)
            errors.Add("Start time is in the past.");

        if (task.StartAt is { } startAt
            && task.DeadlineAt is { } deadlineAt
            && startAt > deadlineAt) {
            errors.Add("Start time cannot be after the deadline.");
        }

        var hasRecurrenceText = !string.IsNullOrWhiteSpace(task.RecurrenceText);
        if (task.IsRecurring && !hasRecurrenceText)
            errors.Add("Recurrence text is required when the task is recurring.");
        if (!task.IsRecurring && hasRecurrenceText)
            errors.Add("Recurrence text requires is_recurring to be true.");
        if (task.RecurrenceText?.Length > 500)
            errors.Add("Recurrence text is too long.");

        return errors;
    }

    public static List<AiTaskDto> ValidateDecisionResult(
        IReadOnlyList<AiTaskDto> expectedTasks,
        List<AiTaskDto>? returnedTasks) {
        if (returnedTasks is null)
            throw new AssistantServiceException("Decision service returned no tasks.");

        if (returnedTasks.Count != expectedTasks.Count)
            throw new AssistantServiceException(
                "Decision service returned an unexpected number of tasks.");

        var validation = ValidateBatch(returnedTasks, requireEstimatedDuration: true);
        if (validation.RejectedTasks.Count > 0) {
            var details = string.Join(
                "; ",
                validation.RejectedTasks.SelectMany(task => task.Errors));

            throw new AssistantServiceException(
                $"Decision service returned invalid tasks: {details}");
        }

        return validation.ValidTasks;
    }

    public static TaskBatchValidationResult ValidateBatch(
        IReadOnlyList<AiTaskDto> tasks,
        bool requireEstimatedDuration,
        DateTimeOffset? now = null) {
        var count = tasks.Count;
        var normalized = tasks
            .Select(task => task?.Clone() ?? new AiTaskDto())
            .ToList();
        normalized.ForEach(task => task.DependsOn ??= []);

        var errors = normalized
            .Select(task => ValidateTask(task, requireEstimatedDuration, now))
            .ToList();

        for (var i = 0; i < count; i++) {
            var dependencies = normalized[i].DependsOn;

            if (dependencies.Count != dependencies.Distinct().Count())
                errors[i].Add("Duplicate dependency indices are not allowed.");

            foreach (var dependency in dependencies) {
                if (dependency < 0 || dependency >= count)
                    errors[i].Add($"Dependency index {dependency} is out of range.");
                else if (dependency == i)
                    errors[i].Add("A task cannot depend on itself.");
            }
        }

        RejectDependentsOfRejectedTasks(normalized, errors);
        RejectCycleMembers(normalized, errors);
        RejectDependentsOfRejectedTasks(normalized, errors);

        var result = new TaskBatchValidationResult();
        var originalToNewIndex = new Dictionary<int, int>();
        var validCount = 0;

        for (var i = 0; i < count; i++) {
            if (errors[i].Count > 0) {
                result.RejectedTasks.Add(new TaskValidationFailure(normalized[i].Title, errors[i]));
                continue;
            }

            originalToNewIndex[i] = validCount++;
        }

        for (var i = 0; i < count; i++) {
            if (!originalToNewIndex.ContainsKey(i))
                continue;

            var task = normalized[i];
            task.DependsOn = task.DependsOn
                .Select(dependency => originalToNewIndex[dependency])
                .ToList();

            result.ValidTasks.Add(task);
        }

        return result;
    }

    private static void RejectDependentsOfRejectedTasks(
        List<AiTaskDto> tasks,
        List<List<string>> errors) {
        var rejected = errors
            .Select((taskErrors, index) => (taskErrors, index))
            .Where(item => item.taskErrors.Count > 0)
            .Select(item => item.index)
            .ToHashSet();

        var changed = true;
        while (changed) {
            changed = false;

            for (var i = 0; i < tasks.Count; i++) {
                if (errors[i].Count > 0)
                    continue;

                if (tasks[i].DependsOn.Any(rejected.Contains)) {
                    errors[i].Add("Task depends on a rejected task.");
                    rejected.Add(i);
                    changed = true;
                }
            }
        }
    }

    private static void RejectCycleMembers(
        List<AiTaskDto> tasks,
        List<List<string>> errors) {
        var count = tasks.Count;
        var state = new int[count];
        var stack = new List<int>();
        var cycleNodes = new HashSet<int>();

        void Visit(int node) {
            state[node] = 1;
            stack.Add(node);

            foreach (var dependency in tasks[node].DependsOn) {
                if (dependency < 0 || dependency >= count || errors[dependency].Count > 0)
                    continue;

                if (state[dependency] == 0) {
                    Visit(dependency);
                }
                else if (state[dependency] == 1) {
                    var cycleStart = stack.LastIndexOf(dependency);
                    for (var i = cycleStart; i < stack.Count; i++)
                        cycleNodes.Add(stack[i]);
                }
            }

            stack.RemoveAt(stack.Count - 1);
            state[node] = 2;
        }

        for (var i = 0; i < count; i++) {
            if (errors[i].Count == 0 && state[i] == 0)
                Visit(i);
        }

        foreach (var node in cycleNodes)
            errors[node].Add("Dependency cycle detected.");
    }
}
