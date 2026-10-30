using ArchUnitNET.Domain.Extensions;
using ArchUnitNET.xUnit;
using Shouldly;
using System.Runtime.CompilerServices;
using Tickly.Api.Common;
using Tickly.Api.Common.Endpoints;

namespace Tickly.ArchitectureTests;

public class DesignTests : BaseTest
{
    [Theory]
    [MemberData(nameof(GetCommandsOrQueries))]
    public void FeatureClasses_Should_BeStatic(Type commandOrQueryType)
    {
        commandOrQueryType.DeclaringType.ShouldNotBeNull(
            $"{commandOrQueryType.Name} should be nested in a feature class");

        IsStatic(commandOrQueryType.DeclaringType).ShouldBeTrue(
            $"{commandOrQueryType.DeclaringType} feature class should be static");
    }

    private static bool IsStatic(Type type) => type.IsAbstract && type.IsSealed;

    public static TheoryData<Type> GetCommandsOrQueries()
    {
        Type[] interfaces =
        [
            typeof(ICommand),
            typeof(ICommand<>),
            typeof(IQuery<>)
        ];

        var commandOrQueryTypes = new TheoryData<Type>();

        WebApiAssembly
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
            .Where(t => !t.IsDefined(typeof(CompilerGeneratedAttribute), false))
            .Where(t => t.GetInterfaces()
                         .Select(t => t.IsGenericType ? t.GetGenericTypeDefinition() : t)
                         .Any(interfaces.Contains))
            .ForEach(t => commandOrQueryTypes.Add(t));

        return commandOrQueryTypes;
    }

    [Fact]
    public void CommandAndQueryHandlers_Should_BeSealed()
    {
        Classes()
            .That()
            .ImplementAnyInterfaces(
                typeof(ICommandHandler<>),
                typeof(ICommandHandler<,>),
                typeof(IQueryHandler<,>))
            .Should()
            .BeSealed()
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Fact]
    public void Endpoints_Should_BeSealed()
    {
        Classes()
            .That().ImplementInterface(typeof(IEndpoint))
            .Should()
            .BeSealed()
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Fact]
    public void DomainEvents_Should_BeSealed()
    {
        Classes()
            .That().ImplementInterface(typeof(IDomainEvent))
            .Should()
            .BeSealed()
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Fact]
    public void DomainEventHandlers_Should_BeSealed()
    {
        Classes()
            .That().ImplementInterface(typeof(IDomainEventHandler<>))
            .Should()
            .BeSealed()
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Fact]
    public void Entities_Should_BeSealed()
    {
        Classes()
            .That()
            .AreAssignableTo(typeof(Entity))
            .And()
            .AreNotAbstract()
            .Should()
            .BeSealed()
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }
}
