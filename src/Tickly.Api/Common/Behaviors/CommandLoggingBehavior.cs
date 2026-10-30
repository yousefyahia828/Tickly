namespace Tickly.Api.Common.Behaviors;

internal sealed class CommandLoggingBehavior<TCommand, TResponse>(
    ILogger<CommandLoggingBehavior<TCommand, TResponse>> logger) :
    ICommandPipelineBehavior<TCommand, TResponse>
    where TCommand : IRequest<TResponse>
    where TResponse : Result
{
    public async Task<TResponse> Handle(
        TCommand request,
        RequestHandlerDelegate<TCommand, TResponse> next,
        CancellationToken cancellationToken)
    {
        var commandName = typeof(TCommand).DeclaringType is { } parent
            ? $"{parent.Name}"
            : typeof(TCommand).Name;

        logger.LogInformation("Processing command {Command}", commandName);

        var result = await next(request, cancellationToken);

        if (result.IsSuccess)
        {
            logger.LogInformation("Completed command {Command}", commandName);
        }
        else
        {
            using (logger.BeginScope(new Dictionary<string, object> { ["Errors"] = result.Errors }))
            {
                logger.LogError("Completed command {Command} with errors", commandName);
            }
        }

        return result;
    }
}