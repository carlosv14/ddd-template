#if (IsBlazorHost)
using System.Reflection;
using DddTemplate.Application.DependencyInjection;
using DddTemplate.Domain.Primitives;
using DddTemplate.Domain.Shared.Common;
using DddTemplate.EntityFrameworkCore;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace DddTemplate.IntegrationTests.Architecture;

/// <summary>
/// Enforces that Blazor components reach data only through typed API clients rather than injecting
/// application services, query interfaces, domain types, or EF Core directly into a long-lived circuit scope.
/// </summary>
public sealed class WebLayeringTests
{
    private static readonly Assembly DomainAssembly = typeof(Entity<>).Assembly;
    private static readonly Assembly ApplicationContractsAssembly =
        Assembly.Load($"{GetSolutionPrefix()}.Application.Contracts");
    private static readonly Assembly ApplicationAssembly =
        typeof(ApplicationServiceCollectionExtensions).Assembly;
    private static readonly Assembly EfCoreAssembly = typeof(AppDbContext).Assembly;

    [Fact]
    public void ComponentsReachDataOnlyThroughApiClients()
    {
        var webAssembly = typeof(DddTemplate.Web.Program).Assembly;

        var offenders = webAssembly.GetTypes()
            .Where(type => typeof(ComponentBase).IsAssignableFrom(type))
            .SelectMany(component => ComponentDependencies(component)
                .SelectMany(EnumerateReferencedTypes)
                .Where(IsForbiddenComponentDependency)
                .Select(dependency => $"{component.FullName} -> {dependency.FullName}"))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        Assert.True(
            offenders.Count == 0,
            "Components reach data only through API clients that call /api; application services, query interfaces, " +
            "domain types, and persistence belong to the endpoints in Api/, which get a per-request scope. " +
            $"Offenders: {string.Join(", ", offenders)}");
    }

    private static string GetSolutionPrefix()
    {
        var name = typeof(OperationResult).Assembly.GetName().Name
            ?? throw new InvalidOperationException("Could not determine Domain.Shared assembly name.");
        const string suffix = ".Domain.Shared";

        return name.EndsWith(suffix, StringComparison.Ordinal)
            ? name[..^suffix.Length]
            : throw new InvalidOperationException($"Unexpected Domain.Shared assembly name '{name}'.");
    }

    private static IEnumerable<Type> ComponentDependencies(Type component)
    {
        for (var current = component; current is not null; current = current.BaseType)
        {
            var injectedProperties = current
                .GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(property => property.IsDefined(typeof(InjectAttribute), inherit: true));

            foreach (var property in injectedProperties)
            {
                yield return property.PropertyType;
            }
        }

        var constructorParameters = component
            .GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .SelectMany(constructor => constructor.GetParameters());

        foreach (var parameter in constructorParameters)
        {
            yield return parameter.ParameterType;
        }
    }

    private static IEnumerable<Type> EnumerateReferencedTypes(Type type)
    {
        if (type.HasElementType)
        {
            foreach (var inner in EnumerateReferencedTypes(type.GetElementType()!))
            {
                yield return inner;
            }

            yield break;
        }

        yield return type;

        if (type.IsGenericType)
        {
            foreach (var argument in type.GetGenericArguments())
            {
                foreach (var inner in EnumerateReferencedTypes(argument))
                {
                    yield return inner;
                }
            }
        }
    }

    private static bool IsForbiddenComponentDependency(Type type)
    {
        var assembly = type.Assembly;
        var assemblyName = assembly.GetName().Name ?? string.Empty;

        return assembly == ApplicationAssembly ||
               assembly == DomainAssembly ||
               assembly == EfCoreAssembly ||
               assemblyName.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) ||
               (type.IsInterface && assembly == ApplicationContractsAssembly);
    }
}
#endif
