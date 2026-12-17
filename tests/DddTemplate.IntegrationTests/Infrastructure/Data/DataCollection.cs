using Xunit;

namespace DddTemplate.IntegrationTests.Infrastructure.Data;

[CollectionDefinition(Name)]
public sealed class DataCollection : ICollectionFixture<DataFixture>
{
    public const string Name = "Data";
}
