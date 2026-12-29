using GarageBuddy.IntegrationTests.Support;

namespace GarageBuddy.IntegrationTests.Application.Customers;

public sealed class CustomerServiceTests(DatabaseProvider provider) : ServiceTestBase(provider)
{
    [Test]
    public async Task CreateAsync_EveryFieldFilledIn_SavesAllOfThem()
    {
        var samples = await Samples.SaveAsync(GetService<IServiceProvider>());

        AssertAllFieldsSaved(await GetService<CustomerService>().GetForEditAsync(samples.CustomerId), samples.Customer);
    }
}
