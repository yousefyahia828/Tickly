using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using System.Linq.Expressions;
using System.Text.Json.Serialization;

namespace Tickly.Api.Todos.Features;

public static class Get
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum StatusFilter { All, Active, Pending, DueSoon, Overdue, Completed }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SortBy { DueDate, Priority, CreatedOn }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SortDirection { Asc, Desc }

    public sealed record Response(
        Guid Id,
        string Title,
        string? Description,
        string Priority,
        string Status,
        DateTime CreatedOnUtc,
        DateTime DueOnUtc,
        bool IsCompleted,
        DateTime? CompletedOnUtc,
        bool IsScored);

    internal sealed record Query(
        Guid UserId,
        string? SearchTerms,
        StatusFilter Status,
        Priority? Priority,
        SortBy? SortBy,
        SortDirection SortDirection,
        bool? IsScored,
        DateTime? DueFromUtc,
        DateTime? DueToUtc,
        int Page,
        int PageSize) : IQuery<PagedResult<Response>>;

    internal sealed class Validator : AbstractValidator<Query>
    {
        public const int MaxPageSize = 100;

        public Validator()
        {
            RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
            RuleFor(q => q.PageSize).InclusiveBetween(1, MaxPageSize);
            RuleFor(q => q.Status).IsInEnum();
            RuleFor(q => q.Priority).IsInEnum().When(q => q.Priority.HasValue);
            RuleFor(q => q.SortBy).IsInEnum().When(q => q.SortBy.HasValue);
            RuleFor(q => q.SortDirection).IsInEnum();
            RuleFor(x => x.DueFromUtc).LessThan(x => x.DueToUtc)
                .When(x => x.DueFromUtc.HasValue && x.DueToUtc.HasValue);
        }
    }

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider)
        : IQueryHandler<Query, PagedResult<Response>>
    {
        private static readonly Expression<Func<TodoItem, int>> PriorityRank = t =>
            t.Priority == Priority.High ? 2 :
            t.Priority == Priority.Medium ? 1 : 0;

        public async Task<Result<PagedResult<Response>>> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var now = dateTimeProvider.UtcNow;

            var todos = dbContext.TodoItems
                .AsNoTracking()
                .Where(t => t.UserId == query.UserId);

            if (!string.IsNullOrWhiteSpace(query.SearchTerms))
            {
                todos = todos.Where(t =>
                    EF.Functions.ILike(t.Title, $"%{query.SearchTerms}%") ||
                    EF.Functions.ILike(t.Description!, $"%{query.SearchTerms}%"));
            }

            if (query.IsScored is { } isScored)
            {
                todos = todos.Where(t => t.IsScored == isScored);
            }

            if (query.DueFromUtc is { } dueFromUtc)
            {
                todos = todos.Where(t => t.DueOnUtc >= dueFromUtc);
            }

            if (query.DueToUtc is { } dueToUtc)
            {
                todos = todos.Where(t => t.DueOnUtc < dueToUtc);
            }

            todos = query.Status switch
            {
                StatusFilter.Active => todos.Where(t => !t.IsCompleted),
                StatusFilter.Completed => todos.Where(t => t.IsCompleted),
                StatusFilter.Pending => todos.Where(TodoItemFilters.Pending(now)),
                StatusFilter.DueSoon => todos.Where(TodoItemFilters.DueSoon(now)),
                StatusFilter.Overdue => todos.Where(TodoItemFilters.Overdue(now)),
                _ => todos
            };

            if (query.Priority is { } priority)
            {
                todos = todos.Where(t => t.Priority == priority);
            }

            // Active todos always come before completed ones, whatever the sort.
            var ordered = todos.OrderBy(t => t.IsCompleted);

            var desc = query.SortDirection == SortDirection.Desc;

            ordered = (query.SortBy, desc) switch
            {
                // Default order: active by due date (overdue first), completed by most recently completed.
                // The direction is ignored here.
                (null, _) => ordered
                    .ThenBy(t => t.IsCompleted ? null : (DateTime?)t.DueOnUtc)
                    .ThenByDescending(t => t.CompletedOnUtc),

                // An explicit sort applies inside each group
                (SortBy.Priority, true) => ordered.ThenByDescending(PriorityRank),
                (SortBy.Priority, false) => ordered.ThenBy(PriorityRank),
                (SortBy.CreatedOn, true) => ordered.ThenByDescending(t => t.CreatedOnUtc),
                (SortBy.CreatedOn, false) => ordered.ThenBy(t => t.CreatedOnUtc),
                (SortBy.DueDate, true) => ordered.ThenByDescending(t => t.DueOnUtc),
                _ => ordered.ThenBy(t => t.DueOnUtc)
            };

            // Stable tie-breaker so pages never overlap or skip rows
            ordered = ordered.ThenBy(t => t.Id);

            var responses = ordered.Select(t => new Response(
                t.Id,
                t.Title,
                t.Description,
                t.Priority.ToString(),
                t.IsCompleted ? nameof(TodoStatus.Completed)
                    : t.DueOnUtc <= now ? nameof(TodoStatus.Overdue)
                    : t.ReminderOnUtc <= now ? nameof(TodoStatus.DueSoon)
                    : nameof(TodoStatus.Pending),
                t.CreatedOnUtc,
                t.DueOnUtc,
                t.IsCompleted,
                t.CompletedOnUtc,
                t.IsScored));

            return await PagedResult<Response>.CreateAsync(
                responses, query.Page, query.PageSize, cancellationToken);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("todos", async (
                [FromQuery] string? searchTerms,
                [FromQuery] StatusFilter? status,
                [FromQuery] Priority? priority,
                [FromQuery] SortBy? sortBy,
                [FromQuery] SortDirection? sortDirection,
                [FromQuery] bool? isScored,
                [FromQuery] DateTime? dueFromUtc,
                [FromQuery] DateTime? dueToUtc,
                [FromQuery] int? page,
                [FromQuery] int? pageSize,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var query = new Query(
                    userContext.UserId,
                    searchTerms,
                    status ?? StatusFilter.All,
                    priority,
                    sortBy,
                    sortDirection ?? SortDirection.Asc,
                    isScored,
                    dueFromUtc?.ToUniversalTime(),
                    dueToUtc?.ToUniversalTime(),
                    page ?? 1,
                    pageSize ?? 10);

                var result = await sender.Send(query, cancellationToken);

                return result.Value;
            })
            .WithTags(Tags.Todos)
            .RequireAuthorization(Policies.EmailVerified)
            .Produces<PagedResult<Response>>();
        }
    }
}