using Xunit;

namespace DddTemplate.IntegrationTests.Infrastructure.Application;

[CollectionDefinition(Name)]
public sealed class ApplicationCollection : ICollectionFixture<ApplicationFixture>
{
    public const string Name = "Application";
}
