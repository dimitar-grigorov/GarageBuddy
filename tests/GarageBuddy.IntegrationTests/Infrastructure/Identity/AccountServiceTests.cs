using GarageBuddy.IntegrationTests.Support;

namespace GarageBuddy.IntegrationTests.Infrastructure.Identity;

/// <summary>What a person does with their own account. The login with its cookie is in Web/LoginTests.</summary>
public sealed class AccountServiceTests(DatabaseProvider provider) : ServiceTestBase(provider)
{
    private AccountService Accounts => GetService<AccountService>();

    [Test]
    public async Task ResetPasswordAsync_DamagedOrUsedCode_IsRefused()
    {
        const string Email = "forgetful@example.com";
        await CreateUserAsync(Email);
        var code = (await Accounts.CreatePasswordResetAsync(Email))!.Code;

        var damaged = await Accounts.ResetPasswordAsync(Email, "%%%", NewPassword);
        var changed = await Accounts.ResetPasswordAsync(Email, code, NewPassword);
        var again = await Accounts.ResetPasswordAsync(Email, code, Password);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(damaged.Errors.Single().Code, Is.EqualTo("invalid_reset_link"));
            Assert.That(changed.Succeeded, Is.True);
            Assert.That(again.Errors.Single().Code, Is.EqualTo("invalid_reset_link"));
        }
    }

    [Test]
    public async Task EveryMethod_DeactivatedAccount_IsRefused()
    {
        const string Email = "left@example.com";
        var id = await CreateUserAsync(Email);
        var link = (await Accounts.CreatePasswordResetAsync(Email))!;
        await EditUserAsync(id, input => input.IsDeactivated = true);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await Accounts.SignInAsync(Email, Password, remember: false), Is.False);
            Assert.That(await Accounts.CreatePasswordResetAsync(Email), Is.Null);
            Assert.That((await Accounts.ResetPasswordAsync(Email, link.Code, NewPassword)).Succeeded, Is.False);
            Assert.That((await Accounts.ChangePasswordAsync(id, new ChangePasswordInput { CurrentPassword = Password, Password = NewPassword, ConfirmPassword = NewPassword })).Succeeded, Is.False, "it would renew an open session");
        }
    }
}
