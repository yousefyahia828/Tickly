using ArchUnitNET.Domain.Extensions;
using ArchUnitNET.xUnit;
using Shouldly;

namespace Tickly.ArchitectureTests;

public sealed class ModuleDependencyTests : BaseTest
{
    private const string UsersModuleNamespace = "Tickly.Api.Users";
    private const string TodosModuleNamespace = "Tickly.Api.Todos";
    private const string ScoringModuleNamespace = "Tickly.Api.Scoring";
    private const string NotificationsModuleNamespace = "Tickly.Api.Notifications";


    [Fact]
    public void UsersModule_ShouldNot_HaveDependencyOn_TodosModule()
    {
        Types()
            .That().ResideInNamespace(UsersModuleNamespace)
            .Should()
            .NotDependOnAny(Types()
                .That().ResideInNamespace(TodosModuleNamespace))
            .Check(Architecture);
    }

    [Fact]
    public void TodosModule_ShouldNot_HaveDependencyOn_UsersModule()
    {
        Types()
            .That().ResideInNamespace(TodosModuleNamespace)
            .Should()
            .NotDependOnAny(Types()
                .That().ResideInNamespace(UsersModuleNamespace))
            .Check(Architecture);
    }

    [Fact]
    public void TodosModule_ShouldNot_HaveDependencyOn_ScoringModule()
    {
        Types()
            .That().ResideInNamespace(TodosModuleNamespace)
            .Should()
            .NotDependOnAny(Types()
                .That().ResideInNamespace(ScoringModuleNamespace))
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
            .Where(t => t.Namespace.FullNameStartsWith(ScoringModuleNamespace))
            .ToList();

        scoringTypes.ShouldNotBeEmpty();

        var depedsOn = scoringTypes.Any(t =>
            t.Dependencies.Any(
                d => d.Target.Namespace.FullNameStartsWith(TodosModuleNamespace)));

        depedsOn.ShouldBeTrue(
           "Expected Scoring module to depend on Todos module, but no dependency was found.");
    }

    [Fact]
    public void NotificationsModule_ShouldNot_HaveDependencyOn_AnyOtherModule()
    {
        Types()
            .That()
            .ResideInNamespace(NotificationsModuleNamespace)
            .Should()
            .NotDependOnAny(
                Types().That().ResideInNamespace(UsersModuleNamespace))
            .AndShould()
            .NotDependOnAny(
                Types().That().ResideInNamespace(TodosModuleNamespace))
            .AndShould()
            .NotDependOnAny(
                Types().That().ResideInNamespace(ScoringModuleNamespace));
    }
}
