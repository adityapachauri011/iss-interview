using System.IO;
using System;
using Xunit;
using TodoApi.Services;
using Microsoft.Extensions.Logging.Abstractions;
using TodoApi.Models;
using TodoApi.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace TodoApi.Tests;

public class UnitTest1
{
    private readonly string TestDb;

    public UnitTest1()
    {
        // Use a unique test database per test instance to avoid cross-test interference
        TestDb = $"todos.test.{Guid.NewGuid()}.db";
    }
    [Fact]
    public void Test1()
    {
        var service = new TodoService($"Data Source={TestDb}");
        Assert.True(true);
    }

    [Fact]
    public void TestCreateTodo()
    {
        var service = new TodoService($"Data Source={TestDb}");
        var todo = new Todo
        {
            Title = "Test",
            Description = "Test Description",
            IsCompleted = false
        };

        var result = service.CreateTodo(todo);

        Assert.NotNull(result);
        Assert.True(result.Id > 0);
    }

    [Fact]
    public void TestGetTodo()
    {
        var service = new TodoService($"Data Source={TestDb}");
        // ensure at least one todo exists
        service.CreateTodo(new Todo { Title = "G1", Description = "D1" });
        var todos = service.GetAllTodos();

        Assert.True(todos.Count > 0);
    }

    [Fact]
    public void UpdateTest()
    {
        var service = new TodoService($"Data Source={TestDb}");
        var todo = new Todo
        {
            Title = "Updated",
            Description = "Updated Description",
            IsCompleted = true
        };

        var result = service.UpdateTodo(1, todo);
        Assert.NotNull(result);
    }

    [Fact]
    public void DeleteWorks()
    {
        var service = new TodoService($"Data Source={TestDb}");
        var result = service.DeleteTodo(999);

        Assert.False(result);
    }

    [Fact]
    public void ControllerTest()
    {
        var controller = new TodoController(new TodoService($"Data Source={TestDb}"), NullLogger<TodoController>.Instance);
        var todo = new Todo { Title = "Test", Description = "Desc" };

        var result = controller.CreateTodo(todo);

        Assert.NotNull(result);
    }

    [Fact]
    public void TestEverything()
    {
        var service = new TodoService($"Data Source={TestDb}");

        var todo1 = service.CreateTodo(new Todo { Title = "1", Description = "D1" });
        var todo2 = service.CreateTodo(new Todo { Title = "2", Description = "D2" });

        var all = service.GetAllTodos();

        service.UpdateTodo(todo1.Id, new Todo { Title = "Updated", Description = "D1" });

        service.DeleteTodo(todo2.Id);

        Assert.True(all.Count >= 2);
    }

    [Fact]
    public void TestDuplicateTitle()
    {
        var service = new TodoService($"Data Source={TestDb}");

        var todo = new Todo { Title = "Dup", Description = "D" };
        var created = service.CreateTodo(todo);

        var todo2 = new Todo { Title = "Dup", Description = "D2" };

        Assert.Throws<InvalidOperationException>(() => service.CreateTodo(todo2));
    }

    [Fact]
    public void TestCreateTodo_EmptyTitle_Throws()
    {
        var service = new TodoService($"Data Source={TestDb}");
        var todo = new Todo { Title = "  ", Description = "D" };
        Assert.Throws<ArgumentException>(() => service.CreateTodo(todo));
    }

    [Fact]
    public void Controller_ListTodos_ReturnsAll()
    {
        var service = new TodoService($"Data Source={TestDb}");
        service.CreateTodo(new Todo { Title = "L1", Description = "D1" });
        service.CreateTodo(new Todo { Title = "L2", Description = "D2" });

        var controller = new TodoController(service, NullLogger<TodoController>.Instance);
        var result = controller.ListTodos();

        var ok = Assert.IsType<OkObjectResult>(result);
        var list = Assert.IsAssignableFrom<System.Collections.Generic.List<Todo>>(ok.Value);
        Assert.Equal(2, list.Count);
    }

    [Fact]
    public void Controller_CreateTodo_Duplicate_ReturnsConflict()
    {
        var service = new TodoService($"Data Source={TestDb}");
        var controller = new TodoController(service, NullLogger<TodoController>.Instance);

        var todo = new Todo { Title = "C1", Description = "D" };
        var r1 = controller.CreateTodo(todo);
        Assert.IsType<OkObjectResult>(r1);

        var r2 = controller.CreateTodo(new Todo { Title = "C1", Description = "D2" });
        var conflict = Assert.IsType<ConflictObjectResult>(r2);
        Assert.Equal(409, conflict.StatusCode);
    }
}
