using Microsoft.AspNetCore.Mvc;
using TodoApi.Models;
using TodoApi.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace TodoApi.Controllers
{
    [ApiController]
    [Route("api")]
    public class TodoController : ControllerBase
    {
        private readonly TodoService _todoService;
        private readonly ILogger<TodoController> _logger;

        public TodoController(TodoService todoService, ILogger<TodoController> logger)
        {
            _todoService = todoService;
            _logger = logger ?? NullLogger<TodoController>.Instance;
        }

        [HttpGet("todos")]
        public IActionResult ListTodos()
        {
            try
            {
                _logger.LogInformation("ListTodos called");
                var todos = _todoService.GetAllTodos();
                return Ok(todos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error listing todos");
                return BadRequest(ex.Message);
            }
        }

        // Note: Do not provide a parameterless constructor. Controller is created by DI.

        [HttpPost("createTodo")]
        public IActionResult CreateTodo([FromBody] Todo todo)
        {
            try
            {
                _logger.LogInformation("CreateTodo called with title: {Title}", todo?.Title);
                var result = _todoService.CreateTodo(todo);
                _logger.LogInformation("Todo created with Id: {Id}", result.Id);
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                // Duplicate title
                _logger.LogWarning(ex, "Duplicate todo title");
                return Conflict(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating todo");
                return BadRequest(ex.Message);
            }
        }

        [HttpPost("getTodo")]
        public IActionResult GetTodo([FromBody] GetTodoRequest request)
        {
            try
            {
                _logger.LogInformation("GetTodo called for Id: {Id}", request?.Id);
                if (request.Id.HasValue)
                {
                    var todo = _todoService.GetTodoById(request.Id.Value);
                    if (todo == null)
                    {
                        _logger.LogInformation("Todo not found for Id: {Id}", request.Id.Value);
                        return NotFound();
                    }
                    return Ok(todo);
                }
                else
                {
                    var todos = _todoService.GetAllTodos();
                    return Ok(todos);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting todos");
                return BadRequest(ex.Message);
            }
        }

        [HttpPost("updateTodo")]
        public IActionResult UpdateTodo([FromBody] UpdateTodoRequest request)
        {
            try
            {
                _logger.LogInformation("UpdateTodo called for Id: {Id}", request.Id);
                var existingTodo = _todoService.GetTodoById(request.Id);
                if (existingTodo == null)
                {
                    _logger.LogInformation("Todo not found for update Id: {Id}", request.Id);
                    return NotFound();
                }

                var todo = new Todo
                {
                    Title = request.Title,
                    Description = request.Description,
                    IsCompleted = request.IsCompleted
                };

                var result = _todoService.UpdateTodo(request.Id, todo);
                _logger.LogInformation("Todo updated for Id: {Id}", result.Id);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating todo Id: {Id}", request.Id);
                return BadRequest(ex.Message);
            }
        }

        [HttpPost("deleteTodo")]
        public IActionResult DeleteTodo([FromBody] DeleteTodoRequest request)
        {
            try
            {
                _logger.LogInformation("DeleteTodo called for Id: {Id}", request.Id);
                var result = _todoService.DeleteTodo(request.Id);
                if (result)
                {
                    _logger.LogInformation("Todo deleted for Id: {Id}", request.Id);
                    return Ok(new { message = "Todo deleted successfully" });
                }
                _logger.LogInformation("Todo not found for deletion Id: {Id}", request.Id);
                return NotFound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting todo Id: {Id}", request.Id);
                return BadRequest(ex.Message);
            }
        }
    }

    public class GetTodoRequest
    {
        public int? Id { get; set; }
    }

    public class UpdateTodoRequest
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public bool IsCompleted { get; set; }
    }

    public class DeleteTodoRequest
    {
        public int Id { get; set; }
    }
}
