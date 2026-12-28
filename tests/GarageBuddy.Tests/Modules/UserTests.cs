using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Tests.Support;
using Microsoft.AspNetCore.Identity;

namespace GarageBuddy.Tests.Modules;

public sealed class UserTests(DatabaseProvider provider) : GarageTestBase(provider)
{
    private const string Password = "lipa kamion reka 7";

    // Length is enough, no digits, capitals or signs are asked for.
    private const string Another = "zelenakotvamart";

    private UserService Users => Service<UserService>();

    private AccountService Accounts => Service<AccountService>();

    [Test]
    public async Task The_first_administrator_is_made_once_and_the_last_active_one_stays()
    {
        var boss = (await Service<AdministratorSetup>().CreateFirstAsync("boss@example.com", Password)).Value;
        var again = await Service<AdministratorSetup>().CreateFirstAsync("stranger@example.com", Password);

        var demoted = await ChangeAsync(boss, input => input.Roles = [Roles.Mechanic]);
        var deactivated = await ChangeAsync(boss, input => input.IsDeactivated = true);
        await ChangeAsync(await CreateUserAsync("gone@example.com", Roles.Administrator), input => input.IsDeactivated = true);
        var alone = await ChangeAsync(boss, input => input.Roles = [Roles.Mechanic]);
        var other = await CreateUserAsync("other@example.com", Roles.Administrator);
        var allowed = await ChangeAsync(boss, input => input.Roles = [Roles.Mechanic]);

        Assert.That(again.Errors.Single().Code, Is.EqualTo("already_set_up"));
        Assert.That(demoted.Errors.Single().Code, Is.EqualTo("last_administrator"));
        Assert.That(deactivated.Errors.Single().Code, Is.EqualTo("last_administrator"));
        Assert.That(alone.Errors.Single().Code, Is.EqualTo("last_administrator"), "a deactivated administrator does not count");
        Assert.That(allowed.Succeeded, Is.True);
        Assert.That((await Users.FindAsync(boss))!.Roles, Is.EqualTo([Roles.Mechanic]));

        // Two who deactivate each other at the same moment: one of them has to stay.
        await ChangeAsync(boss, input => input.Roles = [Roles.Administrator]);
        for (var round = 0; round < 3; round++)
        {
            var results = await Task.WhenAll(new[] { boss, other }.Select(id => ChangeAsync(id, input => input.IsDeactivated = true)));

            Assert.That(results.Where(r => !r.Succeeded).Select(r => r.Errors.Single().Code), Is.EqualTo(["last_administrator"]));
            await Task.WhenAll(new[] { boss, other }.Select(id => ChangeAsync(id, input => input.IsDeactivated = false)));
        }
    }

    [TestCase("lipa reka 7", "eleven signs")]
    [TestCase("password123456", "well known words one after another")]
    [TestCase("QWERTYqwerty1", "a well known word twice")]
    [TestCase("1Q2w3e4r5t6y", "one from the list of common passwords")]
    [TestCase("aaaaaaaaaaaaaaa", "one letter")]
    [TestCase("ivan ot sofia", "the name from the address")]
    public async Task A_password_that_is_easy_to_guess_is_refused(string password, string why)
    {
        var result = await Users.CreateAsync(new UserInput { Email = "ivan@example.com", Password = password });

        Assert.That(result.Errors.Select(e => e.Field).Distinct(), Is.EqualTo([nameof(UserInput.Password)]), why);
    }

    [Test]
    public async Task One_address_is_one_account()
    {
        var first = await Users.CreateAsync(new UserInput { Email = "o'brien+garage@example.com", Password = Password });
        var second = await Users.CreateAsync(new UserInput { Email = "O'Brien+Garage@example.com", Password = Password });

        Assert.That(first.Succeeded, Is.True, "an unusual but valid address");
        Assert.That(second.Errors.Single().Field, Is.EqualTo(nameof(UserInput.Email)), "said once, although it is also the user name");
    }

    [Test]
    public async Task An_unknown_role_is_refused()
    {
        var result = await Users.CreateAsync(new UserInput { Email = "king@example.com", Password = Password, Roles = ["King"] });

        Assert.That(result.Errors.Single().Field, Is.EqualTo(nameof(UserInput.Roles)));
    }

    [Test]
    public async Task A_failure_in_the_middle_leaves_no_half_made_user()
    {
        await Service<DbContext>().Set<Role>().Where(r => r.Name == Roles.Manager).ExecuteDeleteAsync();
        try
        {
            Assert.That(() => CreateUserAsync("half@example.com", Roles.Manager), Throws.InvalidOperationException);
            Assert.That((await Users.ListAsync()).Select(u => u.Email), Does.Not.Contain("half@example.com"));
        }
        finally
        {
            await Service<AdministratorSetup>().CreateRolesAsync();
        }
    }

    [Test]
    public async Task An_old_page_cannot_give_back_a_right_that_was_taken()
    {
        var id = await CreateUserAsync("stale@example.com", Roles.Manager);
        var old = (await Users.FindAsync(id))!;
        old.Email = "renamed@example.com";

        var taken = await ChangeAsync(id, input => input.Roles = [Roles.Mechanic]);
        var stale = await Users.UpdateAsync(id, old);

        Assert.That(taken.Succeeded, Is.True);
        Assert.That(stale.Errors.Single().Code, Is.EqualTo("changed_meanwhile"));
        Assert.That((await Users.FindAsync(id))!.Roles, Is.EqualTo([Roles.Mechanic]));
    }

    [Test]
    public async Task A_new_password_from_the_administrator_opens_a_locked_account()
    {
        var id = await CreateUserAsync("locked@example.com");
        await Service<DbContext>().Set<User>().Where(u => u.Id == id)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.LockoutEnd, DateTimeOffset.UtcNow.AddHours(1)));

        await ChangeAsync(id, input => input.Password = Another);

        var accounts = Service<UserManager<User>>();
        var user = (await accounts.FindByIdAsync(id.ToString()))!;
        Assert.That(user.LockoutEnd, Is.Null);
        Assert.That(await accounts.CheckPasswordAsync(user, Another), Is.True);
        Assert.That(await accounts.CheckPasswordAsync(user, Password), Is.False);
    }

    [Test]
    public async Task A_deactivated_account_opens_neither_with_its_password_nor_with_a_link()
    {
        const string Email = "left@example.com";
        var id = await CreateUserAsync(Email, Roles.User);
        var before = (await Users.FindAsync(id))!;
        var link = (await Accounts.CreatePasswordResetAsync(Email))!;

        Assert.That((await ChangeAsync(id, input => input.IsDeactivated = true)).Succeeded, Is.True);

        var after = (await Users.FindAsync(id))!;
        Assert.That(after.IsDeactivated, Is.True);
        Assert.That(after.Version, Is.Not.EqualTo(before.Version), "open sessions end only when this changes");
        var row = (await Users.ListAsync()).Single(u => u.Id == id);
        Assert.That(row.IsActive, Is.False);
        Assert.That(row.Roles, Is.EqualTo([Roles.User]));
        Assert.That(await Accounts.SignInAsync(Email, Password, remember: false), Is.False);
        Assert.That(await Accounts.CreatePasswordResetAsync(Email), Is.Null);
        Assert.That((await Accounts.ResetPasswordAsync(Email, link.Code, Another)).Errors.Single().Code, Is.EqualTo("invalid_reset_link"));
        Assert.That((await Accounts.ChangePasswordAsync(id, Password, Another)).Succeeded, Is.False, "it would renew an open session");
    }

    [Test]
    public async Task Only_active_accounts_of_customers_are_offered_for_a_customer()
    {
        var customer = await CreateUserAsync("customer@example.com", Roles.User);
        var mechanic = await CreateUserAsync("worker@example.com", Roles.Mechanic);
        var gone = (await Users.CreateAsync(new UserInput { Email = "former@example.com", Password = Password, Roles = [Roles.User], IsDeactivated = true })).Value;

        var offered = (await Users.GetCustomerOptionsAsync()).Select(o => o.Id).ToList();
        var offeredWithChosen = (await Users.GetCustomerOptionsAsync(chosen: gone)).Select(o => o.Id).ToList();

        Assert.That(offered, Does.Contain(customer).And.Not.Contain(mechanic).And.Not.Contain(gone));
        Assert.That(offeredWithChosen, Does.Contain(customer).And.Contain(gone).And.Not.Contain(mechanic));
    }

    [Test]
    public async Task A_reset_code_works_once()
    {
        const string Email = "forgetful@example.com";
        await CreateUserAsync(Email);
        var reset = (await Accounts.CreatePasswordResetAsync("FORGETFUL@example.com"))!;

        var weak = await Accounts.ResetPasswordAsync(Email, reset.Code, "short");
        var changed = await Accounts.ResetPasswordAsync(Email, reset.Code, Another);
        var again = await Accounts.ResetPasswordAsync(Email, reset.Code, "oshte edna duma 5");
        var nonsense = await Accounts.ResetPasswordAsync(Email, "%%%", "oshte edna duma 5");

        Assert.That(reset.Email, Is.EqualTo(Email), "the mail goes to the address of the account, not to the typed one");
        Assert.That(weak.Errors[0].Field, Is.EqualTo("Password"));
        Assert.That(changed.Succeeded, Is.True);
        Assert.That(again.Errors.Single().Code, Is.EqualTo("invalid_reset_link"));
        Assert.That(nonsense.Errors.Single().Code, Is.EqualTo("invalid_reset_link"));
        Assert.That(await Accounts.CreatePasswordResetAsync("nobody@example.com"), Is.Null);
    }

    private async Task<Guid> CreateUserAsync(string email, params string[] roles) =>
        (await Users.CreateAsync(new UserInput { Email = email, Password = Password, Roles = [.. roles] })).Value;

    /// <summary>Opens the user, changes something and saves, like the page does.</summary>
    private async Task<Result> ChangeAsync(Guid id, Action<UserInput> change)
    {
        var input = (await Users.FindAsync(id))!;
        change(input);
        return await Users.UpdateAsync(id, input);
    }
}
