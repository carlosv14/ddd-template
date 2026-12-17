using Xunit;

namespace DddTemplate.IntegrationTests.Infrastructure.Api;

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<HostFactory>
{
    public const string Name = "Api";
}
