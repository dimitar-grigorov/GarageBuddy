using GarageBuddy.Infrastructure.Setup;
using GarageBuddy.Infrastructure.Setup.Models;
using GarageBuddy.IntegrationTests.Support;

namespace GarageBuddy.IntegrationTests.Infrastructure.Setup;

public sealed class GarageSetupServiceTests(DatabaseProvider provider) : ServiceTestBase(provider)
{
    [Test]
    public async Task RunAsync_SecondTime_ReturnsAlreadySetUp()
    {
        var input = new SetupInput { GarageName = "Garage", Email = "admin@example.com", Password = Password, LoadCatalogue = false };

        var first = await GetService<GarageSetupService>().RunAsync(input);
        input.Email = "stranger@example.com";
        var second = await GetService<GarageSetupService>().RunAsync(input);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Succeeded, Is.True);
            Assert.That(second.Errors.Single().Code, Is.EqualTo("already_set_up"));
            Assert.That((await GetService<UserService>().ListAsync()).Single().Email, Is.EqualTo("admin@example.com"));
        }
    }
}
