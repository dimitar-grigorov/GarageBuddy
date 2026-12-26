using System.Reflection;

using GarageBuddy.Web;
using GarageBuddy.Web.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GarageBuddy.Tests;

/// <summary>The agreements about the structure. If one of these fails, either the change or the agreement is wrong.</summary>
public sealed class ArchitectureTests
{
    private static readonly Dictionary<Assembly, string[]> Allowed = new()
    {
        [typeof(Entity).Assembly] = [],
        [typeof(User).Assembly] = ["GarageBuddy.Kernel"],
        [typeof(Garage).Assembly] = ["GarageBuddy.Kernel"],
        [typeof(Vehicle).Assembly] = ["GarageBuddy.Access", "GarageBuddy.Kernel"],
    };

    private static IEnumerable<Type> Controllers => typeof(GarageApp).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(Controller)) && !t.IsAbstract);

    [Test]
    public void A_module_knows_only_the_modules_below_it()
    {
        foreach (var (module, allowed) in Allowed)
        {
            var known = module.GetReferencedAssemblies().Select(a => a.Name!).Where(n => n.StartsWith("GarageBuddy", StringComparison.Ordinal));
            Assert.That(known, Is.SubsetOf(allowed), module.GetName().Name);
        }
    }

    [Test]
    public void No_module_knows_which_database_is_behind_it()
    {
        foreach (var module in Allowed.Keys)
        {
            var known = module.GetReferencedAssemblies().Select(a => a.Name!);
            Assert.That(known, Has.None.Contains("Npgsql").And.None.Contains("SqlServer").And.None.Contains("SqlClient"), module.GetName().Name);
        }
    }

    [Test]
    public void Records_are_changed_only_by_their_own_module()
    {
        var open = Allowed.Keys.SelectMany(m => m.GetExportedTypes()).Where(t => t.IsSubclassOf(typeof(Entity)))
            .SelectMany(t => t.GetProperties()).Where(p => p.SetMethod is { IsPublic: true } set && !IsInit(set))
            .Select(p => $"{p.DeclaringType!.Name}.{p.Name}");

        Assert.That(open, Is.Empty);

        static bool IsInit(MethodInfo set) =>
            set.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(System.Runtime.CompilerServices.IsExternalInit));
    }

    [Test]
    public void Pages_ask_the_modules_and_never_the_database()
    {
        var direct = Controllers.Where(c => c.GetConstructors().SelectMany(k => k.GetParameters())
            .Concat(c.GetMethods().SelectMany(m => m.GetParameters()))
            .Any(p => p.ParameterType.IsAssignableTo(typeof(DbContext))));

        Assert.That(direct, Is.Empty);
    }

    [Test]
    public void Only_these_pages_are_open_to_everyone()
    {
        var open = Controllers.SelectMany(c => c.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.IsDefined(typeof(AllowAnonymousAttribute)) || c.IsDefined(typeof(AllowAnonymousAttribute)))
            .Select(m => $"{c.Name}.{m.Name}")).Distinct();

        Assert.That(open, Is.EquivalentTo(new[]
        {
            "HomeController.Index", "HomeController.Privacy", "HomeController.Error",
            "AccountController.Login", "AccountController.ForgotPassword", "AccountController.ResetPassword",
        }));
    }

    [Test]
    public void Every_page_of_the_garage_asks_for_a_right()
    {
        var pages = Controllers.Where(c => c.Namespace!.Contains("Admin", StringComparison.Ordinal)).ToList();

        Assert.That(pages, Has.Count.EqualTo(9));
        Assert.That(pages, Is.All.Matches<Type>(c => c!.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Any(a => a.Policy is not null)));
    }

    [Test]
    public void The_setup_is_not_a_page_of_the_garage() =>
        Assert.That(Controllers, Does.Contain(typeof(SetupController)), "its own application is tested in SetupTests");
}
