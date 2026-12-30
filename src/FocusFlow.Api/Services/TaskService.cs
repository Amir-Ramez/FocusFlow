using FocusFlow.Api.Data;
using FocusFlow.Api.DTOs.AIDTOs;
using FocusFlow.Api.DTOs.TaskDTOs;
using FocusFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FocusFlow.Api.Services {
    public interface ITaskService {
        Task<List<TaskResponse>> GetTasksAsync(long userId);
        Task<TaskResponse?> GetTaskByIdAsync(long id, long userId);
        Task<TaskResponse?> CreateTaskAsync(CreateTaskDto request, long userId);
        Task<TaskResponse?> UpdateTaskAsync(long id, UpdateTaskDto request, long userId);
        Task<bool> DeleteTaskAsync(long id, long userId);
    }

    public class TaskService : ITaskService {
        private readonly AppDbContext _context;
        private readonly AssistantClientService _assistant;

        public TaskService(
            AppDbContext context,
            AssistantClientService assistant) {
            _context = context;
            _assistant = assistant;
        }

        public async Task<List<TaskResponse>> GetTasksAsync(
            long userId) {
            var tasks = await _context.Tasks
                .AsNoTracking()
                .Include(t => t.Dependencies)
                .Where(t => t.UserId == userId)
                .ToListAsync();

            return tasks
                .Select(TaskMapping.ToResponse)
                .ToList();
        }

        public async Task<TaskResponse?> GetTaskByIdAsync(
            long id,
            long userId) {
            var task = await _context.Tasks
                .AsNoTracking()
                .Include(t => t.Dependencies)
                .FirstOrDefaultAsync(t =>
                    t.Id == id &&
                    t.UserId == userId);

            return task is null ? null : TaskMapping.ToResponse(task);
        }

        public async Task<TaskResponse?> CreateTaskAsync(
            CreateTaskDto request,
            long userId) {
            var userExists = await _context.Users
                .AnyAsync(u => u.Id == userId);

            if (!userExists)
                return null;

            if (request.GoalId.HasValue) {
                var goalExists = await _context.Goals
                    .AnyAsync(g =>
                        g.Id == request.GoalId.Value &&
                        g.UserId == userId);

                if (!goalExists)
                    return null;
            }

            var aiTask = TaskMapping.ToAiTask(request);
            ThrowIfInvalid(aiTask);

            var decidedTask = await MakeSingleTaskDecisionAsync(aiTask);

            var now = DateTimeOffset.UtcNow;
            var task = TaskMapping.ToEntity(decidedTask, userId, now);
            task.GoalId = request.GoalId;
            task.Description = request.Description?.Trim();

            _context.Tasks.Add(task);
            await _context.SaveChangesAsync();

            return await GetTaskByIdAsync(task.Id, userId);
        }

        public async Task<TaskResponse?> UpdateTaskAsync(
            long id,
            UpdateTaskDto request,
            long userId) {
            var task = await _context.Tasks
                .FirstOrDefaultAsync(t =>
                    t.Id == id &&
                    t.UserId == userId);

            if (task is null)
                return null;

            if (request.GoalId.HasValue) {
                var goalExists = await _context.Goals
                    .AnyAsync(g =>
                        g.Id == request.GoalId.Value &&
                        g.UserId == userId);

                if (!goalExists)
                    return null;
            }

            var aiTask = TaskMapping.ToAiTask(request);
            ThrowIfInvalid(aiTask);

            var decidedTask = await MakeSingleTaskDecisionAsync(aiTask);

            TaskMapping.ApplyDecision(task, decidedTask);
            task.GoalId = request.GoalId;
            task.Description = request.Description?.Trim();
            task.Status = request.Status;

            await _context.SaveChangesAsync();

            return await GetTaskByIdAsync(task.Id, userId);
        }

        public async Task<bool> DeleteTaskAsync(
            long id,
            long userId) {
            var task = await _context.Tasks
                .FirstOrDefaultAsync(t =>
                    t.Id == id &&
                    t.UserId == userId);

            if (task is null)
                return false;

            var dependencies = await _context.TaskDependencies
                .Where(d => d.TaskItemId == id || d.DependsOnTaskId == id)
                .ToListAsync();

            _context.TaskDependencies.RemoveRange(dependencies);
            _context.Tasks.Remove(task);

            await _context.SaveChangesAsync();

            return true;
        }

        private async Task<AiTaskDto> MakeSingleTaskDecisionAsync(AiTaskDto task) {
            var response = await _assistant.MakeDecisionAsync(
                new DecisionRequestDto {
                    CurrentSchedule = [],
                    NewExtractedTasks = [task],
                    ProductivityAnalysis = null,
                    UserPreferences = []
                },
                CancellationToken.None);

            var decidedTasks = TaskValidation.ValidateDecisionResult(
                [task],
                response.NewExtractedTasks);

            return decidedTasks[0];
        }

        private static void ThrowIfInvalid(AiTaskDto task) {
            var errors = TaskValidation.ValidateTask(
                task,
                requireEstimatedDuration: true);

            if (errors.Count > 0)
                throw new ArgumentException(string.Join(" ", errors));
        }
    }
}
