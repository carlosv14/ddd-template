using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using DddTemplate.Application.Contracts.Common;
using DddTemplate.Application.DependencyInjection;
using DddTemplate.Domain.Primitives;
using DddTemplate.Domain.Shared.Common;
using Xunit;

namespace DddTemplate.UnitTests.Architecture;

/// <summary>
/// Locks the DDD dependency direction and rich-aggregate rules so a stray project reference, a forbidden
/// framework dependency inside Domain or Application, or an anemic mapping mutation cannot pass the build unnoticed.
/// </summary>
public sealed class LayeringTests
{
    private static readonly string SolutionPrefix = GetSolutionPrefix();
    private static readonly string RepoRoot = FindRepoRoot();

    private static readonly Assembly DomainAssembly = typeof(Entity).Assembly;
    private static readonly Assembly ApplicationContractsAssembly =
        Assembly.Load($"{SolutionPrefix}.Application.Contracts");
    private static readonly Assembly ApplicationAssembly =
        typeof(ApplicationServiceCollectionExtensions).Assembly;

    [Fact]
    public void DomainSharedDependsOnNoSolutionProject()
    {
        Assert.Empty(ProjectReferences($"{SolutionPrefix}.Domain.Shared"));
    }

    [Fact]
    public void DomainDependsOnlyOnDomainShared()
    {
        Assert.Equal(
            [$"{SolutionPrefix}.Domain.Shared"],
            ProjectReferences($"{SolutionPrefix}.Domain"));
    }

    [Fact]
    public void ApplicationContractsDependsOnlyOnDomainShared()
    {
        Assert.Equal(
            [$"{SolutionPrefix}.Domain.Shared"],
            ProjectReferences($"{SolutionPrefix}.Application.Contracts"));
    }

    [Fact]
    public void ApplicationDependsOnContractsDomainAndDomainShared()
    {
        Assert.Equal(
            [
                $"{SolutionPrefix}.Application.Contracts",
                $"{SolutionPrefix}.Domain",
                $"{SolutionPrefix}.Domain.Shared"
            ],
            ProjectReferences($"{SolutionPrefix}.Application"));
    }

    [Fact]
    public void EntityFrameworkCoreDependsOnlyOnApplicationContractsDomainAndDomainShared()
    {
        Assert.Equal(
            [
                $"{SolutionPrefix}.Application.Contracts",
                $"{SolutionPrefix}.Domain",
                $"{SolutionPrefix}.Domain.Shared"
            ],
            ProjectReferences($"{SolutionPrefix}.EntityFrameworkCore"));
    }

    [Fact]
    public void ServiceDefaultsDependsOnNoSolutionProject()
    {
        Assert.Empty(ProjectReferences($"{SolutionPrefix}.ServiceDefaults"));
    }

    [Fact]
    public void AppHostDependsOnNoSolutionProject()
    {
        // The AppHost registers the host by path (AddDotnetProject), so it never compiles against a layer.
        Assert.Empty(ProjectReferences($"{SolutionPrefix}.AppHost"));
    }

    [Fact]
    public void AspNetCoreDependsOnDomainEntityFrameworkCoreAndServiceDefaults()
    {
        Assert.Equal(
            [
                $"{SolutionPrefix}.Domain",
                $"{SolutionPrefix}.Domain.Shared",
                $"{SolutionPrefix}.EntityFrameworkCore",
                $"{SolutionPrefix}.ServiceDefaults"
            ],
            ProjectReferences($"{SolutionPrefix}.AspNetCore"));
    }

    [Fact]
    public void HostDependsOnEveryLayerBeneathIt()
    {
#if (IsBlazorHost)
        var references = ProjectReferences($"{SolutionPrefix}.Web");
#else
        var references = ProjectReferences($"{SolutionPrefix}.Api");
#endif

        Assert.Contains($"{SolutionPrefix}.Domain.Shared", references);
        Assert.Contains($"{SolutionPrefix}.Domain", references);
        Assert.Contains($"{SolutionPrefix}.Application.Contracts", references);
        Assert.Contains($"{SolutionPrefix}.Application", references);
        Assert.Contains($"{SolutionPrefix}.EntityFrameworkCore", references);
        Assert.Contains($"{SolutionPrefix}.AspNetCore", references);
        Assert.Contains($"{SolutionPrefix}.ServiceDefaults", references);
    }

    [Fact]
    public void DomainCarriesNoNuGetPackages()
    {
        Assert.Empty(PackageReferences($"{SolutionPrefix}.Domain"));
    }

    [Fact]
    public void DomainAssemblyReferencesNeitherEfCoreNorDatabaseProviders()
    {
        AssertDoesNotReference(
            DomainAssembly,
            "Microsoft.EntityFrameworkCore",
            "Npgsql",
            "Microsoft.Data.Sqlite");
    }

    [Fact]
    public void ApplicationAssemblyReferencesNeitherEfCoreNorDatabaseProviders()
    {
        AssertDoesNotReference(
            ApplicationAssembly,
            "Microsoft.EntityFrameworkCore",
            "Npgsql",
            "Microsoft.Data.Sqlite");
    }

    [Fact]
    public void DomainAndApplicationAssembliesReferenceNeitherAspNetCoreNorOpenTelemetry()
    {
        foreach (var assembly in new[] { DomainAssembly, ApplicationAssembly })
        {
            AssertDoesNotReference(assembly, "Microsoft.AspNetCore", "OpenTelemetry");
        }
    }

    [Fact]
    public void DomainAndApplicationProjectsTakeNoAspNetCoreFrameworkReference()
    {
        foreach (var project in new[] { $"{SolutionPrefix}.Domain", $"{SolutionPrefix}.Application" })
        {
            Assert.DoesNotContain(
                ReadProject(project).Descendants(),
                element => element.Name.LocalName == "FrameworkReference");
        }
    }

    [Fact]
    public void DomainEntitiesDoNotExposePublicPropertySetters()
    {
        var entityTypes = DomainAssembly.GetTypes()
            .Where(type => type != typeof(Entity) && type != typeof(AggregateRoot) && IsEntityType(type));

        var violations = new List<string>();

        foreach (var entityType in entityTypes)
        {
            var properties = entityType.GetProperties(
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            foreach (var property in properties)
            {
                if (property.SetMethod is { IsPublic: true } setter && !IsInitOnly(setter))
                {
                    violations.Add(
                        $"{entityType.FullName}.{property.Name} exposes a public setter; mutate state via aggregate methods.");
                }
            }
        }

        Assert.Empty(violations);
    }

    [Fact]
    public void ApplicationExtensionMethodsOnDomainEntitiesOnlyProjectToDtos()
    {
        var offenders = ApplicationAssembly.GetTypes()
            .SelectMany(type => type.GetMethods(
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(method => method.IsDefined(typeof(ExtensionAttribute), inherit: false))
            .Where(method =>
            {
                var parameters = method.GetParameters();
                return parameters.Length > 0 && parameters[0].ParameterType.Assembly == DomainAssembly;
            })
            .Where(method => UnwrapProjectionReturnType(method.ReturnType).Assembly != ApplicationContractsAssembly)
            .Select(method => $"{method.DeclaringType!.FullName}.{method.Name}")
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        Assert.True(
            offenders.Count == 0,
            "Application-layer extension methods on domain entities must only project onto " +
            $"Application.Contracts DTOs, never mutate the entity. Offenders: {string.Join(", ", offenders)}");
    }

    [Fact]
    public void DomainRepositoriesOnlyReferenceAggregateRoots()
    {
        var repositoryInterfaces = DomainAssembly.GetTypes()
            .Where(type => type.IsInterface && type.Name.EndsWith("Repository", StringComparison.Ordinal));

        var offenders = new List<string>();

        foreach (var repository in repositoryInterfaces)
        {
            var methods = repository.GetMethods(
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            foreach (var method in methods)
            {
                var signatureTypes = new List<Type> { method.ReturnType };
                signatureTypes.AddRange(method.GetParameters().Select(parameter => parameter.ParameterType));

                foreach (var referenced in signatureTypes.SelectMany(EnumerateReferencedTypes))
                {
                    if (referenced == typeof(Entity) || referenced == typeof(AggregateRoot))
                    {
                        continue;
                    }

                    if (IsEntityType(referenced) && !IsAggregateRootType(referenced))
                    {
                        offenders.Add($"{repository.FullName}.{method.Name} -> {referenced.Name}");
                    }
                }
            }
        }

        Assert.True(
            offenders.Count == 0,
            "Domain repositories must only reference AggregateRoot types, never child Entity types. " +
            $"Offenders: {string.Join(", ", offenders)}");
    }

    [Fact]
    public void DomainRepositoriesDoNotExposeQueryExpressions()
    {
        var repositoryInterfaces = DomainAssembly.GetTypes()
            .Where(type => type.IsInterface && type.Name.EndsWith("Repository", StringComparison.Ordinal));

        var offenders = new List<string>();

        foreach (var repository in repositoryInterfaces)
        {
            var methods = repository.GetMethods(
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            foreach (var method in methods)
            {
                var signatureTypes = new List<Type> { method.ReturnType };
                signatureTypes.AddRange(method.GetParameters().Select(parameter => parameter.ParameterType));

                foreach (var referenced in signatureTypes.SelectMany(EnumerateReferencedTypes))
                {
                    if (IsForbiddenRepositoryType(referenced))
                    {
                        offenders.Add($"{repository.FullName}.{method.Name} -> {referenced.Name}");
                    }
                }
            }
        }

        Assert.True(
            offenders.Count == 0,
            "Domain repositories must stay free of EF Core query expressions and IQueryable leaks; " +
            "use I*Queries in Application.Contracts for projected reads. " +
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

    private static List<string> ProjectReferences(string projectName) =>
        ReadProject(projectName)
            .Descendants()
            .Where(element => element.Name.LocalName == "ProjectReference")
            .Select(element => (string?)element.Attribute("Include"))
            .Where(path => path is not null)
            .Select(path => Path.GetFileNameWithoutExtension(path!.Replace('\\', Path.DirectorySeparatorChar)))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

    private static List<string> PackageReferences(string projectName) =>
        ReadProject(projectName)
            .Descendants()
            .Where(element => element.Name.LocalName == "PackageReference")
            .Select(element => (string?)element.Attribute("Include"))
            .Where(name => name is not null)
            .Select(name => name!)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

    private static XDocument ReadProject(string projectName) =>
        XDocument.Load(Path.Combine(RepoRoot, "src", projectName, $"{projectName}.csproj"));

    private static void AssertDoesNotReference(Assembly assembly, params string[] forbiddenPrefixes)
    {
        var referenced = assembly.GetReferencedAssemblies()
            .Select(name => name.Name ?? string.Empty)
            .ToList();

        var offenders = referenced
            .Where(name => forbiddenPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)))
            .ToList();

        Assert.True(
            offenders.Count == 0,
            $"{assembly.GetName().Name} references forbidden assemblies: {string.Join(", ", offenders)}");
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "DddTemplate.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate the repository root (DddTemplate.slnx).");
    }

    private static bool IsEntityType(Type type) => typeof(Entity).IsAssignableFrom(type);

    private static bool IsAggregateRootType(Type type) => typeof(AggregateRoot).IsAssignableFrom(type);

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

    private static bool IsInitOnly(MethodInfo setter) =>
        setter.ReturnParameter
            .GetRequiredCustomModifiers()
            .Contains(typeof(IsExternalInit));

    // Paging types live in Application.Contracts, which Domain cannot reference (DomainDependsOnlyOnDomainShared),
    // so a repository signature cannot name them and this check needs no paging clause.
    private static bool IsForbiddenRepositoryType(Type type) =>
        type == typeof(IQueryable) ||
        typeof(System.Linq.Expressions.Expression).IsAssignableFrom(type) ||
        (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IQueryable<>));

    private static Type UnwrapProjectionReturnType(Type type)
    {
        var current = type;
        while (true)
        {
            if (current.IsArray)
            {
                current = current.GetElementType()!;
                continue;
            }

            if (current.IsGenericType)
            {
                var genericDefinition = current.GetGenericTypeDefinition();
                if (genericDefinition == typeof(Task<>) ||
                    genericDefinition == typeof(ValueTask<>) ||
                    genericDefinition == typeof(IEnumerable<>) ||
                    genericDefinition == typeof(IReadOnlyList<>) ||
                    genericDefinition == typeof(IReadOnlyCollection<>) ||
                    genericDefinition == typeof(IList<>) ||
                    genericDefinition == typeof(ICollection<>) ||
                    genericDefinition == typeof(List<>) ||
                    genericDefinition == typeof(PagedResult<>) ||
                    genericDefinition == typeof(OperationResult<>))
                {
                    current = current.GetGenericArguments()[0];
                    continue;
                }
            }

            return current;
        }
    }
}
