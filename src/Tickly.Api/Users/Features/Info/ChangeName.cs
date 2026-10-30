using Microsoft.AspNetCore.Mvc;
using Tickly.Api.Common.Extensions;

namespace Tickly.Api.Users.Features.Info;

public static class ChangeName
{
    public sealed record Request(string FirstName, string LastName);

    internal sealed record Command(Guid UserId, string FirstName, string LastName) : ICommand;

    internal sealed class Validator : FailFastValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.FirstName).FirstName();
            RuleFor(x => x.LastName).LastName();
        }
    }

    internal sealed class Handler(
        ApplicationDbContext dbContext) : ICommandHandler<Command>
    {
        public async Task<Result> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var user = await dbContext.Users.FirstOrDefaultAsync(
                u => u.Id == command.UserId,
                cancellationToken);

            if (user is null)
            {
                return UserErrors.NotFound(command.UserId);
            }

            if (user.FirstName == command.FirstName && user.LastName == command.LastName)
            {
                return UserErrors.SameUsername;
            }

            user.FirstName = command.FirstName;
            user.LastName = command.LastName;

            await dbContext.SaveChangesAsync(cancellationToken);

            return Unit.Value;
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPut("users/change-username", async (
                [FromBody] Request request,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(userContext.UserId, request.FirstName, request.LastName);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(Results.NoContent, CustomResults.Problem);

            })
            .WithTags(Tags.Users)
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}