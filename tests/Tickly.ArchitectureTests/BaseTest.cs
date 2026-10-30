using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using Assembly = System.Reflection.Assembly;

namespace Tickly.ArchitectureTests;

public abstract class BaseTest
{
    protected static readonly Assembly WebApiAssembly = typeof(Api.DependencyInjection).Assembly;

    protected static readonly Architecture Architecture = new ArchLoader().LoadAssemblies(
        WebApiAssembly)
        .Build();
}
