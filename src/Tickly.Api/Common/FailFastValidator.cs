using FluentValidation;

namespace Tickly.Api.Common;

public class FailFastValidator<TCommand> : AbstractValidator<TCommand>
{
    public FailFastValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
    }
}
