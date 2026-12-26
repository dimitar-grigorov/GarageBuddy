namespace GarageBuddy.Tests.Modules;

public sealed class UserTests(DatabaseProvider provider) : GarageTests(provider)
{
    private const string Password = "lipa kamion reka 7";

    [Test]
    public async Task The_first_administrator_is_made_once_and_the_last_one_stays()
    {
        var first = await UseAsync((AdministratorSetup s) => s.CreateFirstAsync("first@example.com", Password));
        var second = await UseAsync((AdministratorSetup s) => s.CreateFirstAsync("second@example.com", Password));

        Assert.That(first.Succeeded, Is.True);
        Assert.That(second.Errors.Single().Code, Is.EqualTo("already_set_up"));
        Assert.That(await UseAsync((UserService u) => u.AnyAdministratorAsync()), Is.True);

        var users = await UseAsync((UserService u) => u.ListAsync());
        var last = users.Single(u => u.Roles.Contains(Roles.Administrator));

        var refused = await UseAsync((UserService u) => u.UpdateAsync(last.Id, new UserInput { Email = last.Email, Roles = [Roles.Mechanic] }));
        await UseAsync((UserService u) => u.CreateAsync(new UserInput { Email = "other@example.com", Password = Password, Roles = [Roles.Administrator] }));
        var allowed = await UseAsync((UserService u) => u.UpdateAsync(last.Id, new UserInput { Email = last.Email, Roles = [Roles.Mechanic] }));

        Assert.That(refused.Errors.Single().Code, Is.EqualTo("last_administrator"));
        Assert.That(allowed.Succeeded, Is.True);
        Assert.That((await UseAsync((UserService u) => u.FindAsync(last.Id)))!.Roles, Is.EqualTo(new[] { Roles.Mechanic }));
    }

    [TestCase("short", "a short one")]
    [TestCase("password12345", "a well known word with digits")]
    [TestCase("QWERTYqwerty1", "a well known word twice")]
    [TestCase("aaaaaaaaaaaaaaa", "one letter")]
    [TestCase("bojidar-bojidar", "the name from the address")]
    public async Task A_password_that_is_easy_to_guess_is_refused(string password, string why)
    {
        var result = await UseAsync((UserService u) => u.CreateAsync(new UserInput { Email = "bojidar@example.com", Password = password }));

        Assert.That(result.Succeeded, Is.False, why);
        Assert.That(result.Errors.Select(e => e.Field), Is.All.EqualTo(nameof(UserInput.Password)));
    }

    [Test]
    public async Task One_address_is_one_account()
    {
        await UseAsync((UserService u) => u.CreateAsync(new UserInput { Email = "one@example.com", Password = Password }));

        var result = await UseAsync((UserService u) => u.CreateAsync(new UserInput { Email = "ONE@example.com", Password = Password }));

        Assert.That(result.Succeeded, Is.False);
    }

    [Test]
    public async Task An_unknown_role_leaves_no_half_made_user()
    {
        var result = await UseAsync((UserService u) => u.CreateAsync(new UserInput { Email = "half@example.com", Password = Password, Roles = ["King"] }));

        Assert.That(result.Succeeded, Is.False);
        Assert.That((await UseAsync((UserService u) => u.ListAsync())).Select(u => u.Email), Does.Not.Contain("half@example.com"));
    }

    [Test]
    public async Task A_reset_code_works_once()
    {
        const string Email = "forgetful@example.com";
        await UseAsync((UserService u) => u.CreateAsync(new UserInput { Email = Email, Password = Password }));
        var code = await UseAsync((AccountService a) => a.CreatePasswordResetCodeAsync(Email));

        var weak = await UseAsync((AccountService a) => a.ResetPasswordAsync(Email, code!, "short"));
        var reset = await UseAsync((AccountService a) => a.ResetPasswordAsync(Email, code!, "zelena kotva 19 mart"));
        var again = await UseAsync((AccountService a) => a.ResetPasswordAsync(Email, code!, "oshte edna duma 5"));
        var nonsense = await UseAsync((AccountService a) => a.ResetPasswordAsync(Email, "%%%", "oshte edna duma 5"));

        Assert.That(weak.Errors[0].Field, Is.EqualTo("Password"));
        Assert.That(reset.Succeeded, Is.True);
        Assert.That(again.Errors.Single().Code, Is.EqualTo("invalid_reset_link"));
        Assert.That(nonsense.Errors.Single().Code, Is.EqualTo("invalid_reset_link"));
        Assert.That(await UseAsync((AccountService a) => a.CreatePasswordResetCodeAsync("nobody@example.com")), Is.Null);
    }
}
