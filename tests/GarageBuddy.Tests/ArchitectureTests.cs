using System.Reflection;
using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Web.Hosting;
using Microsoft.AspNetCore.Mvc;

namespace GarageBuddy.Tests;

/// <summary>The agreements about the structure. When one fails, either the change or the agreement is wrong.</summary>
public sealed class ArchitectureTests
{
    private static readonly Dictionary<Assembly, string[]> Allowed = new()
    {
        [typeof(Entity).Assembly] = [],
        [typeof(User).Assembly] = ["GarageBuddy.Kernel"],
        [typeof(Garage).Assembly] = ["GarageBuddy.Kernel"],
        [typeof(Vehicle).Assembly] = ["GarageBuddy.Access", "GarageBuddy.Kernel"],
    };

    private static IEnumerable<Type> Controllers => typeof(GarageApp).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(ControllerBase)) && !t.IsAbstract);

    [Test]
    public void A_module_knows_only_the_modules_below_it()
    {
        foreach (var (module, allowed) in Allowed)
        {
            var known = module.GetReferencedAssemblies().Select(a => a.Name!).Where(n => n.StartsWith("GarageBuddy", StringComparison.Ordinal));
            Assert.That(known, Is.SubsetOf(allowed), module.GetName().Name);
        }

        var all = typeof(GarageDbContext).Assembly.GetReferencedAssemblies().Select(a => a.Name!).Where(n => n.StartsWith("GarageBuddy", StringComparison.Ordinal));
        Assert.That(all, Is.EquivalentTo(Allowed.Keys.Select(m => m.GetName().Name)), "a new module has to be added to the list above");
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
            .SelectMany(t => t.GetProperties()).Where(p => p.SetMethod is { IsPublic: true } set && !IsInit(set) || IsOpenList(p.PropertyType))
            .Select(p => $"{p.DeclaringType!.Name}.{p.Name}");

        Assert.That(open, Is.Empty);

        static bool IsInit(MethodInfo set) =>
            set.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(System.Runtime.CompilerServices.IsExternalInit));

        // Anyone can add to a List or an ICollection, so a record shows its rows as IReadOnlyList.
        static bool IsOpenList(Type type)
        {
            return !type.IsArray
                && type.GetInterfaces().Append(type).Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ICollection<>));
        }
    }

    [Test]
    public void Pages_ask_the_modules_and_never_the_database()
    {
        var direct = Controllers.Where(c => c.GetConstructors().SelectMany(k => k.GetParameters())
            .Concat(c.GetMethods().SelectMany(m => m.GetParameters()))
            .Any(p => p.ParameterType.IsAssignableTo(typeof(DbContext))));

        Assert.That(direct, Is.Empty);
    }
}
