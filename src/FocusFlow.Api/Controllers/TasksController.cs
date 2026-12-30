using FocusFlow.Api.DTOs.TaskDTOs;
using FocusFlow.Api.Extensions;
using FocusFlow.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FocusFlow.Api.Controllers {
    [Route("[controller]")]
    [ApiController]
    [Authorize]
    public class TasksController : ControllerBase {
        private readonly ITaskService _taskService;
        private readonly TaskExtractionService _extractionService;

        public TasksController(
            ITaskService taskService,
            TaskExtractionService extractionService) {
            _taskService = taskService;
            _extractionService = extractionService;
        }

        [HttpPost("parse")]
        public async Task<IActionResult> ParseTasks(
            [FromBody] ParseTaskRequestDto request,
            CancellationToken ct) {
            try {
                var result = await _extractionService.ParseAsync(
                    request.Text,
                    User.GetUserId(),
                    ct);

                return Ok(result);
            }
            catch (ArgumentException ex) {
                return BadRequest(new { message = ex.Message });
            }
            catch (AssistantServiceException ex) {
                return StatusCode(502, new {
                    message = ex.Message
                });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetTasks() {
            var tasks = await _taskService.GetTasksAsync(User.GetUserId());

            return Ok(tasks);
        }

        [HttpGet("{id:long}")]
        public async Task<IActionResult> GetTask(long id) {
            var task = await _taskService.GetTaskByIdAsync(
                id,
                User.GetUserId());

            if (task is null)
                return NotFound(new { message = "Task not found." });

            return Ok(task);
        }

        [HttpPost]
        public async Task<IActionResult> CreateTask(
            [FromBody] CreateTaskDto request) {
            try {
                var task = await _taskService.CreateTaskAsync(
                    request,
                    User.GetUserId());

                if (task is null)
                    return BadRequest(new {
                        message = "User or goal not found."
                    });

                return CreatedAtAction(
                    nameof(GetTask),
                    new { id = task.Id },
                    task
                );
            }
            catch (ArgumentException ex) {
                return BadRequest(new { message = ex.Message });
            }
            catch (AssistantServiceException ex) {
                return StatusCode(502, new {
                    message = ex.Message
                });
            }
        }

        [HttpPut("{id:long}")]
        public async Task<IActionResult> UpdateTask(
            long id,
            [FromBody] UpdateTaskDto request) {
            try {
                var task = await _taskService.UpdateTaskAsync(
                    id,
                    request,
                    User.GetUserId());

                if (task is null)
                    return NotFound(new {
                        message = "Task or goal not found."
                    });

                return Ok(task);
            }
            catch (ArgumentException ex) {
                return BadRequest(new { message = ex.Message });
            }
            catch (AssistantServiceException ex) {
                return StatusCode(502, new {
                    message = ex.Message
                });
            }
        }

        [HttpDelete("{id:long}")]
        public async Task<IActionResult> DeleteTask(long id) {
            var deleted = await _taskService.DeleteTaskAsync(
                id,
                User.GetUserId());

            if (!deleted)
                return NotFound(new { message = "Task not found." });

            return NoContent();
        }
    }
}
