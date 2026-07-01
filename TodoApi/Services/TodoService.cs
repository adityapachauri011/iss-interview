using Microsoft.Data.Sqlite;
using TodoApi.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace TodoApi.Services
{
    public class TodoService
    {
        private readonly string _connectionString;
        private readonly ILogger<TodoService> _logger;

        public TodoService(string? connectionString = null, ILogger<TodoService>? logger = null)
        {
            _connectionString = connectionString ?? "Data Source=todos.db";
            _logger = logger ?? NullLogger<TodoService>.Instance;
            EnsureDatabase();
        }

        public Todo CreateTodo(Todo todo)
        {
            if (string.IsNullOrWhiteSpace(todo?.Title))
                throw new ArgumentException("Title is required", nameof(todo.Title));

            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            // Check for duplicate title (case-insensitive)
            if (TitleExists(todo.Title, connection))
            {
                throw new InvalidOperationException("A todo with the same title already exists.");
            }

            using var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO Todos (Title, Description, IsCompleted, CreatedAt)
                VALUES ($title, $description, $isCompleted, $createdAt);
                SELECT last_insert_rowid();
            ";
            command.Parameters.AddWithValue("$title", todo.Title.Trim());
            command.Parameters.AddWithValue("$description", todo.Description ?? string.Empty);
            command.Parameters.AddWithValue("$isCompleted", todo.IsCompleted ? 1 : 0);
            command.Parameters.AddWithValue("$createdAt", DateTime.UtcNow.ToString("o"));

            var idObj = command.ExecuteScalar();
            var id = Convert.ToInt32(idObj);
            todo.Id = id;
            todo.CreatedAt = DateTime.UtcNow;
            _logger.LogInformation("Created todo with Id {Id} and Title {Title}", id, todo.Title);
            return todo;
        }

        private bool TitleExists(string title, SqliteConnection? connection = null)
        {
            var ownConnection = connection == null;
            using var conn = ownConnection ? new SqliteConnection(_connectionString) : null;
            if (ownConnection)
            {
                conn!.Open();
                connection = conn!;
            }

            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(1) FROM Todos WHERE lower(Title) = lower($title)";
            command.Parameters.AddWithValue("$title", title.Trim());

            var countObj = command.ExecuteScalar();
            var count = Convert.ToInt32(countObj);
            return count > 0;
        }

        public List<Todo> GetAllTodos()
        {
            var todos = new List<Todo>();
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = "SELECT Id, Title, Description, IsCompleted, CreatedAt FROM Todos";

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var description = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
                var createdAtStr = reader.IsDBNull(4) ? null : reader.GetString(4);
                DateTime createdAt = createdAtStr is null ? DateTime.MinValue : DateTime.Parse(createdAtStr);

                todos.Add(new Todo
                {
                    Id = reader.GetInt32(0),
                    Title = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                    Description = description,
                    IsCompleted = reader.GetInt32(3) == 1,
                    CreatedAt = createdAt
                });
            }

            _logger.LogInformation("Retrieved {Count} todos", todos.Count);

            return todos;
        }

        public Todo GetTodoById(int id)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = "SELECT Id, Title, Description, IsCompleted, CreatedAt FROM Todos WHERE Id = $id";
            command.Parameters.AddWithValue("$id", id);

            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                var description = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
                var createdAtStr = reader.IsDBNull(4) ? null : reader.GetString(4);
                DateTime createdAt = createdAtStr is null ? DateTime.MinValue : DateTime.Parse(createdAtStr);

                var found = new Todo
                {
                    Id = reader.GetInt32(0),
                    Title = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                    Description = description,
                    IsCompleted = reader.GetInt32(3) == 1,
                    CreatedAt = createdAt
                };

                _logger.LogInformation("Found todo with Id {Id}", id);
                return found;
            }
            _logger.LogInformation("Todo not found with Id {Id}", id);
            return null;
        }

        public Todo UpdateTodo(int id, Todo todo)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = @"
                UPDATE Todos
                SET Title = $title, Description = $description, IsCompleted = $isCompleted
                WHERE Id = $id
            ";
            command.Parameters.AddWithValue("$title", todo.Title ?? string.Empty);
            command.Parameters.AddWithValue("$description", todo.Description ?? string.Empty);
            command.Parameters.AddWithValue("$isCompleted", todo.IsCompleted ? 1 : 0);
            command.Parameters.AddWithValue("$id", id);

            var rowsAffected = command.ExecuteNonQuery();
            _logger.LogInformation("Updated todo Id {Id}, RowsAffected={Rows}", id, rowsAffected);

            todo.Id = id;
            return todo;
        }

        public bool DeleteTodo(int id)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM Todos WHERE Id = $id";
            command.Parameters.AddWithValue("$id", id);

            var rowsAffected = command.ExecuteNonQuery();
            _logger.LogInformation("Deleted todo Id {Id}, RowsAffected={Rows}", id, rowsAffected);
            return rowsAffected > 0;
        }

        private void EnsureDatabase()
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = @"
                CREATE TABLE IF NOT EXISTS Todos (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Title TEXT NOT NULL,
                    Description TEXT,
                    IsCompleted INTEGER NOT NULL DEFAULT 0,
                    CreatedAt TEXT NOT NULL
                )
            ";
            command.ExecuteNonQuery();
            _logger.LogInformation("Ensured Todos table exists (connection: {Conn})", _connectionString);
        }
    }
}
