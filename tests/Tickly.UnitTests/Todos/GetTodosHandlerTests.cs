using Tickly.Api.Common;
using Tickly.Api.Database;
using Tickly.Api.Todos;
using Tickly.Api.Todos.Features;
using Tickly.Api.Users;

namespace Tickly.UnitTests.Todos;

public sealed class GetTodosHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_ReturnAllUserTodos_WhenPageSizeIsLargeEnough()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedTodoAsync(context, userId, "todo-1");
        await SeedTodoAsync(context, userId, "todo-2");

        var query = new Get.Query(
            UserId: userId,
            SearchTerms: null,
            Status: Get.StatusFilter.All,
            Priority: null,
            SortBy: null,
            SortDirection: Get.SortDirection.Asc,
            IsScored: null,
            DueFromUtc: null,
            DueToUtc: null,
            Page: 1,
            PageSize: 10);

        var handler = new Get.Handler(context, Substitute.For<IDateTimeProvider>());

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Handle_Should_NotReturnTodosOfOtherUsers()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "user-a@test.com");
        var otherUserId = await SeedUserAsync(context, "user-b@test.com");
        await SeedTodoAsync(context, userId, "todo-1");
        await SeedTodoAsync(context, otherUserId, "others-todo");

        var query = new Get.Query(
            UserId: userId,
            SearchTerms: null,
            Status: Get.StatusFilter.All,
            Priority: null,
            SortBy: null,
            SortDirection: Get.SortDirection.Asc,
            IsScored: null,
            DueFromUtc: null,
            DueToUtc: null,
            Page: 1,
            PageSize: 10);

        var handler = new Get.Handler(context, Substitute.For<IDateTimeProvider>());

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.ShouldHaveSingleItem();
        result.Value.Items[0].Title.ShouldBe("todo-1");
    }

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenTodoDoesNotBelongToUser()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "user-a@test.com");
        var otherUserId = await SeedUserAsync(context, "user-b@test.com");
        var todo = await SeedTodoAsync(context, otherUserId, "others-todo");

        var query = new GetById.Query(userId, todo.Id);
        var handler = new GetById.Handler(context, Substitute.For<IDateTimeProvider>());

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(TodoItemErrors.NotFound(todo.Id));
    }

    [Fact]
    public async Task Handle_Should_ReturnTodo_WhenItBelongsToTheUser()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var todo = await SeedTodoAsync(context, userId, "todo-1");

        var query = new GetById.Query(userId, todo.Id);
        var handler = new GetById.Handler(context, Substitute.For<IDateTimeProvider>());

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Id.ShouldBe(todo.Id);
        result.Value.Title.ShouldBe("todo-1");
    }

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenTodoDoesNotExist()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var handler = new GetById.Handler(context, Substitute.For<IDateTimeProvider>());
        var missingId = Guid.NewGuid();
        var query = new GetById.Query(userId, missingId);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(TodoItemErrors.NotFound(missingId));
    }

    private static async Task<Guid> SeedUserAsync(ApplicationDbContext context, string email = "test@test.com")
    {
        var user = User.Create("test", "user", email, "hashed-password");
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user.Id;
    }

    private static async Task<TodoItem> SeedTodoAsync(
        ApplicationDbContext context,
        Guid userId,
        string title)
    {
        var now = DateTime.UtcNow;
        var todo = TodoItem.Create(
            userId, title, null, Priority.Medium,
            now, now.AddDays(3), 0.8, isScored: false);

        context.TodoItems.Add(todo);
        await context.SaveChangesAsync();
        return todo;
    }
}
