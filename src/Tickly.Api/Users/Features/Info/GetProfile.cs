namespace Tickly.Api.Users.Features.Info;

public static class GetProfile
{
    public sealed record Response(
        string FirstName,
        string LastName,
        string FullName,
        string Email,
        string? PendingEmail,
        bool EmailVerified);

    internal sealed record Query(Guid UserId) : IQuery<Response>;

    internal sealed record Handler(
        ApplicationDbContext dbContext) : IQueryHandler<Query, Response>
    {
        public async Task<Result<Response>> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var userResponse = await dbContext.Users
                .AsNoTracking()
                .Where(u => u.Id == query.UserId)
                .Select(u => new Response(
                    u.FirstName,
                    u.LastName,
                    $"{u.FirstName} {u.LastName}",
                    u.Email,
                    u.PendingEmail,
                    u.EmailVerified))
                .FirstOrDefaultAsync(cancellationToken);

            return userResponse is null ?
                UserErrors.NotFound(query.UserId) : Result.Success(userResponse);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("users/me", async (
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var query = new Query(userContext.UserId);

                var result = await sender.Send(query, cancellationToken);

                return result.Match(Results.Ok, CustomResults.Problem);
            })
            .WithTags(Tags.Users)
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces<Response>();
        }
    }
}
