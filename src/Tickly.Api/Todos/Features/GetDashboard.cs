using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using System.Linq.Expressions;

namespace Tickly.Api.Todos.Features;

public static class GetDashboard
{
    public sealed record TodoPreview(Guid Id, string Title, string Priority, string Status, DateTime DueOnUtc, bool IsScored);
    public sealed record Section(int Total, IReadOnlyList<TodoPreview> Items);
    public sealed record Response(Section Overdue, Section DueSoon, Section Pending);

    internal sealed record Query(Guid UserId, int PreviewSize) : IQuery<Response>;

    internal sealed class Validator : AbstractValidator<Query>
    {
        public Validator() => RuleFor(q => q.PreviewSize).InclusiveBetween(1, 20);
    }

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider) : IQueryHandler<Query, Response>
    {
        public async Task<Result<Response>> Handle(Query query, CancellationToken cancellationToken)
        {
            var now = dateTimeProvider.UtcNow;
            var todos = dbContext.TodoItems.AsNoTracking().Where(t => t.UserId == query.UserId);

            var overdue = await LoadSection(todos, TodoItemFilters.Overdue(now),
                nameof(TodoStatus.Overdue), query.PreviewSize, cancellationToken);

            var dueSoon = await LoadSection(todos, TodoItemFilters.DueSoon(now),
                nameof(TodoStatus.DueSoon), query.PreviewSize, cancellationToken);

            var pending = await LoadSection(todos, TodoItemFilters.Pending(now),
                nameof(TodoStatus.Pending), query.PreviewSize, cancellationToken);

            return new Response(overdue, dueSoon, pending);
        }

        private static async Task<Section> LoadSection(
            IQueryable<TodoItem> todos,
            Expression<Func<TodoItem, bool>> filter,
            string status,
            int size,
            CancellationToken cancellationToken)
        {
            var filtered = todos.Where(filter);

            var total = await filtered.CountAsync(cancellationToken);
            var items = await filtered
                .OrderBy(t => t.DueOnUtc).ThenBy(t => t.Id)
                .Take(size)
                .Select(t => new TodoPreview(t.Id, t.Title, t.Priority.ToString(), status, t.DueOnUtc, t.IsScored))
                .ToListAsync(cancellationToken);

            return new Section(total, items);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("todos/dashboard", async (
                [FromQuery] int? previewSize,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var query = new Query(userContext.UserId, previewSize ?? 5);

                var result = await sender.Send(query, cancellationToken);

                return result.Value;
            })
            .WithTags(Tags.Todos)
            .RequireAuthorization(Policies.EmailVerified)
            .Produces<Response>();
        }
    }
}