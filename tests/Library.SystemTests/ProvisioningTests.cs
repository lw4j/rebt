namespace Library.SystemTests;

[Collection(SystemCollection.Name)]
[Trait("Category", "System")]
public sealed class ProvisioningTests(LibraryStackFixture stack)
{
    [Fact]
    public async Task Provisioning_ExitsWithFailure_WhenDatabaseIsUnreachable()
    {
        var exitCode = await stack.RunProvisioningAsync("Host=unreachable.invalid;Database=library;Username=library;Password=x");

        Assert.NotEqual(0, exitCode);
    }
}
