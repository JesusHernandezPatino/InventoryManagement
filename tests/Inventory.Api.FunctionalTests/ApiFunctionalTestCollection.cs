namespace Inventory.Api.FunctionalTests;

[CollectionDefinition(Name)]
public sealed class ApiFunctionalTestCollection : ICollectionFixture<ApiFunctionalTestFixture>
{
    public const string Name = "Api Functional Tests";
}
