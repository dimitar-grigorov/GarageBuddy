using ArchUnitNET.Domain;
using ArchUnitNET.Domain.Dependencies;
using ArchUnitNET.Loader;
using ArchUnitNET.NUnit;
using GarageBuddy.Application.Common.Interfaces;
using GarageBuddy.Domain.Common;
using GarageBuddy.Infrastructure.Data;
using GarageBuddy.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Mvc;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using Assembly = System.Reflection.Assembly;
using Type = System.Type;

namespace GarageBuddy.UnitTests;

/// <summary>The agreements about the structure. When one fails, either the change or the agreement is wrong.</summary>
public sealed class ArchitectureTests
{
    private static readonly Assembly Domain = typeof(Entity).Assembly;
    private static readonly Assembly Application = typeof(IGarageDbContext).Assembly;
    private static readonly Assembly Infrastructure = typeof(GarageDbContext).Assembly;
    private static readonly Assembly Web = typeof(Program).Assembly;

    // ArchUnitNET also sees what is used inside the methods.
    private static readonly Architecture Architecture = new ArchLoader().LoadAssemblies(Domain, Application, Infrastructure, Web).Build();

    /// <summary>What every area of Domain and Application may use. Never let two areas use each other: then they are one.</summary>
    private static readonly Dictionary<string, string[]> AllowedAreas = new()
    {
        ["Common"] = [],
        ["Customers"] = ["Common"],
        ["Garages"] = ["Common"],
        ["Vehicles"] = ["Common", "Customers"],
    };

    private static IEnumerable<string> Areas => AllowedAreas.Keys;

    [Test]
    public void Domain_References_AreOnlyDotNet()
    {
        Assert.That(
            GetReferences(Domain),
            Is.Empty,
            "GarageBuddy.Domain only says what is stored. What needs a library or another project goes to Application or Infrastructure.");
    }

    [Test]
    public void Application_References_AreOnlyDomainAndEntityFrameworkCore()
    {
        Assert.That(
            GetReferences(Application).Where(name => !name.StartsWith("Microsoft.Extensions.", StringComparison.Ordinal)),
            Is.SubsetOf(["GarageBuddy.Domain", "Microsoft.EntityFrameworkCore", "Microsoft.EntityFrameworkCore.Abstractions"]),
            "GarageBuddy.Application does not know the kind of database, the web or the mail. It asks through an interface, and Infrastructure implements it.");
    }

    [Test]
    public void Domain_Classes_AreTheTablesOfTheDatabase()
    {
        using var db = GarageDbContextFactory.Create(DatabaseProvider.PostgreSql, "Host=localhost");
        var tables = db.Model.GetEntityTypes().Select(t => t.ClrType).Where(IsOurs);
        var entities = Domain.GetTypes().Where(t => IsOurs(t) && t is { IsClass: true, IsAbstract: false, IsNested: false });

        Assert.That(
            tables,
            Is.EquivalentTo([.. entities, typeof(User), typeof(Role)]),
            "An entity is in GarageBuddy.Domain/<Area> and has a DbSet and a configuration, and nothing else is in Domain. Inputs and list items go to Application/<Area>/Models.");
    }

    [Test]
    public void Areas_InBothProjects_AreTheSame()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetAreas(Domain), Is.EquivalentTo(Areas), "Write in AllowedAreas above what the new area may use.");
            Assert.That(GetAreas(Application), Is.EquivalentTo(Areas), "Domain/Vehicles holds the entities, Application/Vehicles what can be done with them.");
        }
    }

    [TestCaseSource(nameof(Areas))]
    public void Area_WhatItUses_IsOnlyTheAllowedAreas(string area)
    {
        string[] allowed = [area, .. AllowedAreas[area]];

        // The database has a DbSet for every entity, so its interface in Common names all areas.
        Types().That().ResideInNamespaceMatching($@"^GarageBuddy\.(Domain|Application)\.{area}(\.|$)").And().AreNot(typeof(IGarageDbContext)).As($"The types of {area}")
            .Should().NotDependOnAny(Types().That().ResideInNamespaceMatching($@"^GarageBuddy\.(Domain|Application)\.(?!({string.Join('|', allowed)})(\.|$))").As("other areas"))
            .Because("AllowedAreas in this class does not name them. Let the controller call both services, or turn the dependency around")
            .Check(Architecture);
    }

    [Test]
    public void Controllers_WhatTheyUse_IsNeverTheDatabase()
    {
        Classes().That().AreAssignableTo(typeof(Controller)).As("Controllers")
            .Should().NotDependOnAny(typeof(IGarageDbContext), typeof(GarageDbContext))
            .Because("what a controller needs from the database is a method of a service in Application/<Area>/Services")
            .Check(Architecture);
    }

    // The types with nothing but a name are left out, because a controller names one to choose its service: NamedEntityService<FuelType>.
    [Test]
    public void Pages_WhatTheyUse_IsNeverAnEntity()
    {
        Types().That().ResideInAssembly(Web).As("Pages and controllers")
            .Should().NotDependOnAny(Types().That().AreAssignableTo(typeof(IAuditable)).And().AreNotAssignableTo(typeof(NamedEntity)).As("entities"))
            .Because("a form with an entity could change what the page does not show. It gets an input or a list item from Application/<Area>/Models")
            .Check(Architecture);
    }

    [Test]
    public void DatabaseChanges_Way_IsOnlySaveChanges()
    {
        string[] forbidden = ["ExecuteUpdate", "ExecuteDelete", "ExecuteSql"];
        var calls = Architecture.Types.SelectMany(t => t.Dependencies).OfType<MethodCallDependency>()
            .Where(call => forbidden.Any(name => call.TargetMember.Name.StartsWith(name, StringComparison.Ordinal)));

        Assert.That(
            calls.Select(call => $"{call.Origin.Name}.{call.OriginMember.Name.Split('(')[0]}"),
            Is.Empty,
            "ExecuteUpdate, ExecuteDelete and ExecuteSql go past AuditInterceptor, so nobody writes who made the change, the version stays the same and a row that is only deactivated can be deleted. Read the entities, change them and call SaveChangesAsync.");
    }

    private static bool IsOurs(Type type) => type.Namespace?.StartsWith("GarageBuddy", StringComparison.Ordinal) == true;

    /// <summary>What a project uses, without .NET itself. On Linux, measuring the coverage adds netstandard.</summary>
    private static IEnumerable<string> GetReferences(Assembly project) =>
        project.GetReferencedAssemblies().Select(a => a.Name!).Where(name => name != "netstandard" && !name.StartsWith("System", StringComparison.Ordinal));

    // GarageBuddy.Application.Vehicles.Services is of the area Vehicles.
    private static IEnumerable<string> GetAreas(Assembly project) =>
        project.GetTypes().Where(IsOurs).Select(t => t.Namespace!.Split('.').ElementAtOrDefault(2)).OfType<string>().Distinct();
}
