using ArchUnitNET.xUnit;
using Tickly.Api.Common;

namespace Tickly.ArchitectureTests;

public sealed class NamingConventionTests : BaseTest
{
    [Fact]
    public void Commands_Should_HaveNameEndingWithCommand()
    {
        Types()
            .That()
            .ImplementInterface(typeof(ICommand))
            .Or()
            .ImplementInterface(typeof(ICommand<>))
            .Should()
            .HaveNameEndingWith("Command")
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Fact]
    public void Queries_Should_HaveNameEndingWithCommand()
    {
        Types()
            .That()
            .ImplementInterface(typeof(IQuery<>))
            .Should()
            .HaveNameEndingWith("Query")
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Fact]
    public void Handlers_Should_HaveNameEndingWithHandler()
    {
        Types()
            .That()
            .ImplementInterface(typeof(ICommandHandler<>))
            .Or()
            .ImplementInterface(typeof(ICommandHandler<,>))
            .Or()
            .ImplementInterface(typeof(IQueryHandler<,>))
            .Should()
            .HaveNameEndingWith("Handler")
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Fact]
    public void DomainEvents_Should_HaveNameEndingWithDomainEvent()
    {
        Types()
            .That()
            .ImplementInterface(typeof(IDomainEvent))
            .Should()
            .HaveNameEndingWith("DomainEvent")
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Fact]
    public void DomainEventHandler_Should_HaveNameEndingWithDomainEventHandler()
    {
        Types()
            .That()
            .ImplementInterface(typeof(IDomainEventHandler<>))
            .Should()
            .HaveNameEndingWith("DomainEventHandler")
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Fact]
    public void PipelineBehaviors_Should_HaveNameEndingWithBehavior()
    {
        Types()
            .That()
            .ImplementInterface(typeof(IPipelineBehavior<,>))
            .Should()
            .HaveNameMatching(@"Behavior(`\d+)?$")
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }
}