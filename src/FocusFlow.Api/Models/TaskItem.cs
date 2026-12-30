namespace FocusFlow.Api.Models {

    public enum TaskItemPriority {
        Low,
        Normal,
        High,
        Urgent
    }

    public enum TaskItemStatus {
        Planned,
        Completed
    }

    public class TaskItem {
        public long Id { get; set; }
        public long UserId { get; set; }
        public long? GoalId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DurationMinutes { get; set; }
        public string? DurationText { get; set; }
        public TaskItemPriority Priority { get; set; } = TaskItemPriority.Normal;
        public TaskItemStatus Status { get; set; } = TaskItemStatus.Planned;
        public string? Category { get; set; }
        public DateTimeOffset? StartAt { get; set; }
        public DateTimeOffset? Deadline { get; set; }
        public int? EnergyRequired { get; set; }
        public bool IsRecurring { get; set; }
        public string? RecurrenceText { get; set; }
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
        public User User { get; set; } = null!;
        public Goal? Goal { get; set; }
        public ICollection<TaskDependency> Dependencies { get; set; } = new List<TaskDependency>();
        public ICollection<TaskDependency> Dependents { get; set; } = new List<TaskDependency>();
    }

    public class TaskDependency {
        public long TaskItemId { get; set; }
        public long DependsOnTaskId { get; set; }
        public TaskItem TaskItem { get; set; } = null!;
        public TaskItem DependsOnTask { get; set; } = null!;
    }
}
