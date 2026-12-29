using GarageBuddy.IntegrationTests.Support;

namespace GarageBuddy.IntegrationTests.Application.Garages;

public sealed class GarageServiceTests(DatabaseProvider provider) : ServiceTestBase(provider)
{
    [Test]
    public async Task CreateAsync_EveryFieldFilledIn_SavesAllOfThem()
    {
        await GetService<GarageService>().CreateAsync(Samples.Garage);

        AssertAllFieldsSaved(await GetService<GarageService>().GetForEditAsync(), Samples.Garage);
    }
}
