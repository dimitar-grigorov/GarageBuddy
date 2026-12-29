using GarageBuddy.Infrastructure.Data;
using GarageBuddy.Infrastructure.Identity.Entities;
using GarageBuddy.IntegrationTests.Support;
using Microsoft.AspNetCore.Identity;

namespace GarageBuddy.IntegrationTests.Infrastructure.Identity;

public sealed class UserServiceTests(DatabaseProvider provider) : ServiceTestBase(provider)
{
    private UserService Users => GetService<UserService>();

    // Whether an administrator is the last one depends on all the others, so each test begins without users.
    [TearDown]
    public Task DeleteUsersAsync() => GetService<GarageDbContext>().Users.ExecuteDeleteAsync();

    [TestCase("lipa reka 7", "eleven characters")]
    [TestCase("password123456", "well known words one after another")]
    [TestCase("1Q2w3e4r5t6y", "one from the list of common passwords")]
    [TestCase("ivan ot sofia", "the name from the address")]
    public async Task CreateAsync_PasswordEasyToGuess_ReturnsErrorForPassword(string password, string reason)
    {
        var result = await Users.CreateAsync(new UserInput { Email = "ivan@example.com", Password = password });

        Assert.That(result.Errors.Select(e => e.Field).Distinct(), Is.EqualTo([nameof(UserInput.Password)]), reason);
    }

    [Test]
    public async Task UpdateAsync_LastActiveAdministrator_CannotLoseTheRoleOrBeDeactivated()
    {
        var last = await CreateUserAsync("last@example.com", Roles.Administrator);
        await EditUserAsync(await CreateUserAsync("former@example.com", Roles.Administrator), input => input.IsDeactivated = true);

        var withoutRole = await EditUserAsync(last, input => input.Roles = [Roles.Mechanic]);
        var deactivated = await EditUserAsync(last, input => input.IsDeactivated = true);
        await CreateUserAsync("other@example.com", Roles.Administrator);
        var besideAnother = await EditUserAsync(last, input => input.Roles = [Roles.Mechanic]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(withoutRole.Errors.Single().Code, Is.EqualTo("last_administrator"));
            Assert.That(deactivated.Errors.Single().Code, Is.EqualTo("last_administrator"));
            Assert.That(besideAnother.Succeeded, Is.True);
        }
    }

    [Test]
    public async Task UpdateAsync_RoleTakenMeanwhile_IsRefusedAndDoesNotGiveItBack()
    {
        var id = await CreateUserAsync("stale@example.com", Roles.Manager);
        var opened = (await Users.GetForEditAsync(id))!;
        opened.Email = "renamed@example.com";

        await EditUserAsync(id, input => input.Roles = [Roles.Mechanic]);
        var refused = await Users.UpdateAsync(id, opened);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(refused.Errors.Single().Code, Is.EqualTo("changed_meanwhile"));
            Assert.That((await Users.GetForEditAsync(id))!.Roles, Is.EqualTo([Roles.Mechanic]));
        }
    }

    [Test]
    public async Task UpdateAsync_NewPasswordForALockedAccount_ReplacesTheOldOneAndUnlocksIt()
    {
        var id = await CreateUserAsync("locked@example.com");
        await GetService<GarageDbContext>().Users.Where(u => u.Id == id)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.LockoutEnd, DateTimeOffset.UtcNow.AddHours(1)));

        await EditUserAsync(id, input => input.Password = NewPassword);

        var userManager = GetService<UserManager<User>>();
        var user = (await userManager.FindByIdAsync(id.ToString()))!;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await userManager.IsLockedOutAsync(user), Is.False);
            Assert.That(await userManager.CheckPasswordAsync(user, NewPassword), Is.True);
            Assert.That(await userManager.CheckPasswordAsync(user, Password), Is.False);
        }
    }
}
