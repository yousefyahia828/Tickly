using ArchUnitNET.Domain.Extensions;
using ArchUnitNET.xUnit;
using Shouldly;

namespace Tickly.ArchitectureTests;

public sealed class ModuleDependencyTests : BaseTest
{
    [Fact]
    public void UsersModule_ShouldNot_HaveDependencyOn_TodosModule()
    {
        Types()
            .That().ResideInNamespace("Tickly.Api.Users")
            .Should()
            .NotDependOnAny(Types()
                .That().ResideInNamespace("Tickly.Api.Todos"))
            .Check(Architecture);
    }

    [Fact]
    public void TodosModule_ShouldNot_HaveDependencyOn_UsersModule()
    {
        Types()
            .That().ResideInNamespace("Tickly.Api.Todos")
            .Should()
            .NotDependOnAny(Types()
                .That().ResideInNamespace("Tickly.Api.Users"))
            .Check(Architecture);
    }

    [Fact]
    public void TodosModule_ShouldNot_HaveDependencyOn_ScoringModule()
    {
        Types()
            .That().ResideInNamespace("Tickly.Api.Todos")
            .Should()
            .NotDependOnAny(Types()
                .That().ResideInNamespace("Tickly.Api.Scoring"))
            .Check(Architecture);
    }

    [Fact]
    public void ScoringModule_Must_HaveDependencyOn_TodosModule()
    {
        // This is invalid test because ArchUnitNet treats it as "All Must Depend"
        // and what we need is "Must but Not All"
        //Types()
        //    .That().ResideInNamespace("Tickly.Api.Scoring")
        //    .Should()
        //    .DependOnAny(Types()
        //        .That().ResideInNamespace("Tickly.Api.Todos"))
        //    .Check(Architecture);

        // Do it manually instead

        var scoringTypes = Architecture
            .Types
            .Where(t => t.Namespace.FullNameStartsWith("Tickly.Api.Scoring"))
            .ToList();

        scoringTypes.ShouldNotBeEmpty();

        var depedsOn = scoringTypes.Any(t =>
            t.Dependencies.Any(
                d => d.Target.Namespace.FullNameStartsWith("Tickly.Api.Todos")));

        depedsOn.ShouldBeTrue(
           "Expected Scoring module to depend on Todos module, but no dependency was found.");
    }
}
