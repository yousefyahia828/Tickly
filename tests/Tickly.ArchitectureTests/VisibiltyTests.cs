using ArchUnitNET.xUnit;
using Tickly.Api.Common;

namespace Tickly.ArchitectureTests;

public sealed class VisibiltyTests : BaseTest
{
    [Fact]
    public void CommandOrQueryHandlers_Should_BeInternal()
    {
        Classes()
            .That()
            .ImplementInterface(typeof(ICommandHandler<>))
            .Or()
            .ImplementInterface(typeof(ICommandHandler<,>))
            .Or()
            .ImplementInterface(typeof(IQueryHandler<,>))
            .Should()
            .BeInternal()
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Fact]
    public void DomainEventHandlers_Should_BeInternal()
    {
        Classes()
            .That()
            .ImplementInterface(typeof(IDomainEventHandler<>))
            .Should()
            .BeInternal()
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }
}
