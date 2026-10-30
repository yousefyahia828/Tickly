using FluentValidation;
using Shouldly;
using System.Runtime.CompilerServices;

namespace Tickly.ArchitectureTests;

public sealed class ColocationTests : BaseTest
{
    [Theory]
    [MemberData(nameof(GetHandlerAndRequestPairs))]
    public void CommandsAndQueries_Should_BeColocatedWithTheirHandlers(
        Type commandOrQueryType,
        Type handlerType)
    {
        commandOrQueryType.DeclaringType.ShouldNotBeNull(
            $"{commandOrQueryType.Name} should be nested in a feature class");

        handlerType.DeclaringType.ShouldNotBeNull(
            $"{handlerType.Name} should be nested in a feature class");

        handlerType.DeclaringType.ShouldBe(
            commandOrQueryType.DeclaringType,
            $"{GetTypedName(commandOrQueryType)} should be nested in the same feature class as {GetTypedName(handlerType)}");
    }

    public static TheoryData<Type, Type> GetHandlerAndRequestPairs()
    {
        Type[] interfaces =
        [
            typeof(ICommandHandler<>),
            typeof(ICommandHandler<,>),
            typeof(IQueryHandler<,>)
        ];

        var pairs = new TheoryData<Type, Type>();

        foreach (var handler in GetConcreteClasses())
        {
            foreach (var @interface in handler.GetInterfaces())
            {
                if (!@interface.IsGenericType ||
                    !interfaces.Contains(@interface.GetGenericTypeDefinition()))
                {
                    continue;
                }

                pairs.Add(@interface.GenericTypeArguments[0], handler);
            }
        }

        return pairs;
    }

    [Theory]
    [MemberData(nameof(GetRequestAndValidatorPairs))]
    public void Validators_Should_BeColocatedWithTheirCommands(
        Type commandType,
        Type validatorType)
    {
        commandType.DeclaringType.ShouldNotBeNull(
            $"{commandType.Name} should be nested in a feature class");

        validatorType.DeclaringType.ShouldNotBeNull(
            $"{validatorType.Name} should be nested in a feature class");

        validatorType.DeclaringType.ShouldBe(
            commandType.DeclaringType,
            $"{GetTypedName(commandType)} should be nested in the same feature class as {GetTypedName(validatorType)}");
    }

    public static TheoryData<Type, Type> GetRequestAndValidatorPairs()
    {
        Type[] requestTypes =
        [
            typeof(ICommand),
            typeof(ICommand<>),
            typeof(IQuery<>)
        ];

        var pairs = new TheoryData<Type, Type>();

        foreach (var validator in GetConcreteClasses())
        {
            var validatedRequest = GetVaildatedType(validator);
            if (validatedRequest is not null &&
                validatedRequest.GetInterfaces()
                                .Select(t => t.IsGenericType ? t.GetGenericTypeDefinition() : t)
                                .Any(requestTypes.Contains))
            {
                pairs.Add(validatedRequest, validator);
            }
        }

        return pairs;
    }

    private static Type? GetVaildatedType(Type validator)
    {
        for (var current = validator; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType &&
                current.GetGenericTypeDefinition() == typeof(AbstractValidator<>))
            {
                return current.GenericTypeArguments[0];
            }
        }

        return null;
    }

    private static IEnumerable<Type> GetConcreteClasses()
    {
        return WebApiAssembly
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
            .Where(t => !t.IsDefined(typeof(CompilerGeneratedAttribute), true));
    }

    private static string GetTypedName(Type type) =>
            $"{type.DeclaringType?.Name}.{type.Name}";
}
