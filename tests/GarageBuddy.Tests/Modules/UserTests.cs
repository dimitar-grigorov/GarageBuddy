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

        var version = (await UseAsync((UserService u) => u.FindAsync(last.Id)))!.Version;
        var refused = await UseAsync((UserService u) => u.UpdateAsync(last.Id, new UserInput { Email = last.Email, Roles = [Roles.Mechanic], Version = version }));
        var closed = await UseAsync((UserService u) => u.UpdateAsync(last.Id, new UserInput { Email = last.Email, Roles = [Roles.Administrator], IsDeactivated = true, Version = version }));

        // A deactivated administrator does not count.
        await UseAsync((UserService u) => u.CreateAsync(new UserInput { Email = "gone@example.com", Password = Password, Roles = [Roles.Administrator], IsDeactivated = true }));
        var alone = await UseAsync((UserService u) => u.UpdateAsync(last.Id, new UserInput { Email = last.Email, Roles = [Roles.Mechanic], Version = version }));
        await UseAsync((UserService u) => u.CreateAsync(new UserInput { Email = "other@example.com", Password = Password, Roles = [Roles.Administrator] }));
        var allowed = await UseAsync((UserService u) => u.UpdateAsync(last.Id, new UserInput { Email = last.Email, Roles = [Roles.Mechanic], Version = version }));

        Assert.That(new[] { refused, closed, alone }.Select(r => r.Errors.Single().Code), Is.All.EqualTo("last_administrator"));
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
    public async Task An_unknown_role_is_refused()
    {
        var result = await UseAsync((UserService u) => u.CreateAsync(new UserInput { Email = "king@example.com", Password = Password, Roles = ["King"] }));

        Assert.That(result.Errors.Single().Field, Is.EqualTo(nameof(UserInput.Roles)));
    }

    [Test]
    public async Task A_failure_in_the_middle_leaves_no_half_made_user()
    {
        await UseAsync((DbContext db) => db.Set<Role>().Where(r => r.Name == Roles.Manager).ExecuteDeleteAsync());
        try
        {
            Assert.That(
                () => UseAsync((UserService u) => u.CreateAsync(new UserInput { Email = "half@example.com", Password = Password, Roles = [Roles.Manager] })),
                Throws.InvalidOperationException);
            Assert.That((await UseAsync((UserService u) => u.ListAsync())).Select(u => u.Email), Does.Not.Contain("half@example.com"));
        }
        finally
        {
            await UseAsync((AdministratorSetup s) => s.CreateRolesAsync());
        }
    }

    [Test]
    public async Task An_old_page_cannot_give_back_a_right_that_was_taken()
    {
        var id = await NewUserAsync("stale@example.com", Roles.Manager);
        var old = (await UseAsync((UserService u) => u.FindAsync(id)))!;
        var other = (await UseAsync((UserService u) => u.FindAsync(id)))!;
        other.Roles = [Roles.Mechanic];
        old.Email = "renamed@example.com";

        Assert.That((await UseAsync((UserService u) => u.UpdateAsync(id, other))).Succeeded, Is.True);
        Assert.That((await UseAsync((UserService u) => u.UpdateAsync(id, old))).Errors.Single().Code, Is.EqualTo("changed_meanwhile"));
        Assert.That((await UseAsync((UserService u) => u.FindAsync(id)))!.Roles, Is.EqualTo(new[] { Roles.Mechanic }));
    }

    [Test]
    public async Task A_new_password_from_the_administrator_opens_a_locked_account()
    {
        var id = await NewUserAsync("locked@example.com");
        await UseAsync((DbContext db) => db.Set<User>().Where(u => u.Id == id)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.LockoutEnd, DateTimeOffset.UtcNow.AddHours(1))));

        var input = (await UseAsync((UserService u) => u.FindAsync(id)))!;
        input.Password = "zelena kotva 19 mart";
        await UseAsync((UserService u) => u.UpdateAsync(id, input));

        Assert.That(await UseAsync((DbContext db) => db.Set<User>().Where(u => u.Id == id).Select(u => u.LockoutEnd).SingleAsync()), Is.Null);
    }

    [Test]
    public async Task A_deactivated_account_opens_neither_with_its_password_nor_with_a_link()
    {
        const string Email = "left@example.com";
        var id = await NewUserAsync(Email, Roles.User);
        var link = await UseAsync((AccountService a) => a.CreatePasswordResetAsync(Email));

        var input = (await UseAsync((UserService u) => u.FindAsync(id)))!;
        input.IsDeactivated = true;
        Assert.That((await UseAsync((UserService u) => u.UpdateAsync(id, input))).Succeeded, Is.True);

        var closed = (await UseAsync((UserService u) => u.FindAsync(id)))!;
        Assert.That(closed.IsDeactivated, Is.True);
        Assert.That(closed.Version, Is.Not.EqualTo(input.Version), "open sessions end only when this changes");
        Assert.That((await UseAsync((UserService u) => u.ListAsync())).Single(u => u.Id == id).IsActive, Is.False);
        Assert.That((await UseAsync((UserService u) => u.CustomerOptionsAsync())).Select(o => o.Id), Does.Not.Contain(id));
        Assert.That((await UseAsync((UserService u) => u.CustomerOptionsAsync(id))).Select(o => o.Id), Does.Contain(id), "already chosen");
        Assert.That(await UseAsync((AccountService a) => a.SignInAsync(Email, Password, remember: false)), Is.False);
        Assert.That(await UseAsync((AccountService a) => a.CreatePasswordResetAsync(Email)), Is.Null);
        Assert.That((await UseAsync((AccountService a) => a.ResetPasswordAsync(Email, link!.Code, "zelena kotva 19 mart"))).Errors.Single().Code, Is.EqualTo("invalid_reset_link"));
        Assert.That((await UseAsync((AccountService a) => a.ChangePasswordAsync(id, Password, "zelena kotva 19 mart"))).Succeeded, Is.False, "it would renew an open session");
    }

    [Test]
    public async Task Only_accounts_of_customers_are_offered_for_a_customer()
    {
        var customer = await NewUserAsync("customer@example.com", Roles.User);
        var mechanic = await NewUserAsync("worker@example.com", Roles.Mechanic);

        Assert.That((await UseAsync((UserService u) => u.CustomerOptionsAsync())).Select(o => o.Id), Does.Contain(customer).And.Not.Contain(mechanic));
        Assert.That((await UseAsync((UserService u) => u.CustomerOptionsAsync(mechanic))).Select(o => o.Id), Does.Contain(mechanic), "already chosen");
    }

    [Test]
    public async Task An_unusual_but_valid_address_is_accepted() =>
        Assert.That(await NewUserAsync("o'brien+garage@example.com"), Is.Not.EqualTo(Guid.Empty));

    [Test]
    public async Task A_reset_code_works_once()
    {
        const string Email = "forgetful@example.com";
        await UseAsync((UserService u) => u.CreateAsync(new UserInput { Email = Email, Password = Password }));
        var reset = await UseAsync((AccountService a) => a.CreatePasswordResetAsync("FORGETFUL@example.com"));
        var code = reset!.Code;
        Assert.That(reset.Email, Is.EqualTo(Email), "the mail goes to the address of the account, not to the typed one");

        var weak = await UseAsync((AccountService a) => a.ResetPasswordAsync(Email, code!, "short"));
        var changed = await UseAsync((AccountService a) => a.ResetPasswordAsync(Email, code, "zelena kotva 19 mart"));
        var again = await UseAsync((AccountService a) => a.ResetPasswordAsync(Email, code!, "oshte edna duma 5"));
        var nonsense = await UseAsync((AccountService a) => a.ResetPasswordAsync(Email, "%%%", "oshte edna duma 5"));

        Assert.That(weak.Errors[0].Field, Is.EqualTo("Password"));
        Assert.That(changed.Succeeded, Is.True);
        Assert.That(again.Errors.Single().Code, Is.EqualTo("invalid_reset_link"));
        Assert.That(nonsense.Errors.Single().Code, Is.EqualTo("invalid_reset_link"));
        Assert.That(await UseAsync((AccountService a) => a.CreatePasswordResetAsync("nobody@example.com")), Is.Null);
    }

    private async Task<Guid> NewUserAsync(string email, params string[] roles) =>
        (await UseAsync((UserService u) => u.CreateAsync(new UserInput { Email = email, Password = Password, Roles = [.. roles] }))).Value;
}
