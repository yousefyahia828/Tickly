using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using NpgsqlTypes;
using System.Linq.Expressions;
using System.Text.Json.Serialization;

namespace Tickly.Api.Todos.Features;

public static class Get
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum StatusFilter { All, Active, Pending, DueSoon, Overdue, Completed }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SortBy { DueDate, Priority, CreatedOn, Relevance }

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
        DateTime? CompletedOnUtc);

    internal sealed record Query(
        Guid UserId,
        string? SearchTerms,
        StatusFilter Status,
        Priority? Priority,
        SortBy? SortBy,
        SortDirection SortDirection,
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
            RuleFor(q => q.SortBy)
                .NotEqual(SortBy.Relevance)
                .When(q => string.IsNullOrWhiteSpace(q.SearchTerms))
                .WithMessage("Relevance sorting needs search terms.");
        }
    }

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider) : IQueryHandler<Query, PagedResult<Response>>
    {
        private static readonly Expression<Func<TodoItem, int>> PriorityRank = t =>
            t.Priority == Priority.High ? 2 :
            t.Priority == Priority.Medium ? 1 : 0;

        public async Task<Result<PagedResult<Response>>> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var now = dateTimeProvider.UtcNow;
            var hasSearch = !string.IsNullOrWhiteSpace(query.SearchTerms);

            var todos = dbContext.TodoItems
                .AsNoTracking()
                .Where(t => t.UserId == query.UserId);

            if (hasSearch)
            {
                todos = todos.Where(t =>
                    EF.Property<NpgsqlTsVector>(t, "SearchVector")
                        .Matches(EF.Functions.WebSearchToTsQuery(query.SearchTerms!)));
            }

            todos = query.Status switch
            {
                StatusFilter.Active => todos.Where(t => !t.IsCompleted),
                StatusFilter.Completed => todos.Where(t => t.IsCompleted),
                StatusFilter.Pending => todos.Where(t => !t.IsCompleted && t.ReminderOnUtc > now),
                StatusFilter.DueSoon => todos.Where(t => !t.IsCompleted && now >= t.ReminderOnUtc && t.DueOnUtc > now),
                StatusFilter.Overdue => todos.Where(t => !t.IsCompleted && t.DueOnUtc <= now),
                _ => todos
            };

            if (query.Priority is { } priority)
            {
                todos = todos.Where(t => t.Priority == priority);
            }

            var sortBy = query.SortBy ?? (hasSearch ? SortBy.Relevance : SortBy.DueDate);
            var desc = query.SortDirection == SortDirection.Desc;

            IOrderedQueryable<TodoItem> ordered = (sortBy, desc) switch
            {
                (SortBy.Relevance, _) => todos.OrderByDescending(t =>
                    EF.Property<NpgsqlTsVector>(t, "SearchVector")
                        .Rank(EF.Functions.WebSearchToTsQuery(query.SearchTerms!))),
                (SortBy.Priority, true) => todos.OrderByDescending(PriorityRank),
                (SortBy.Priority, false) => todos.OrderBy(PriorityRank),
                (SortBy.CreatedOn, true) => todos.OrderByDescending(t => t.CreatedOnUtc),
                (SortBy.CreatedOn, false) => todos.OrderBy(t => t.CreatedOnUtc),
                (_, true) => todos.OrderByDescending(t => t.DueOnUtc),
                _ => todos.OrderBy(t => t.DueOnUtc)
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
                t.CompletedOnUtc));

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