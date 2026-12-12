using System.Reflection;
using System.Text.RegularExpressions;
using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;
using CompanyScorecard.SharedKernel.Domain;
using CompanyScorecard.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using Assembly = System.Reflection.Assembly;

namespace CompanyScorecard.Architecture.Tests;

/// <summary>docs/architecture.md, "Forbidden dependencies" F-1…F-5 (F-6 önyüzde ESLint ile).</summary>
public sealed class ArchitectureTests
{
    private static readonly string[] Modules = ["Identity", "Customers", "Scorecard"];

    /// <summary>Kiracı-üstü kimlik deposu: F-4'ün adıyla tanınan tek istisnası (ADR-0002).</summary>
    private const string CredentialStoreNamespace = "CompanyScorecard.Identity.Credentials";

    private static readonly Assembly[] ScorecardAssemblies = LoadScorecardAssemblies();

    private static readonly ArchUnitNET.Domain.Architecture Architecture = new ArchLoader()
        .LoadAssemblies([.. ScorecardAssemblies, typeof(DbContext).Assembly])
        .Build();

    [Fact]
    public void F1_Modules_ReferenceOtherModulesOnlyThroughContracts()
    {
        foreach (var module in Modules)
        {
            foreach (var other in Modules.Where(m => m != module))
            {
                Types().That().ResideInAssembly(ModuleAssembly(module))
                    .Should().NotDependOnAny(Types().That().ResideInAssembly(ModuleAssembly(other)))
                    .Because($"{module}, {other} modülüne yalnız {other}.Contracts üzerinden erişebilir (F-1)")
                    .WithoutRequiringPositiveResults()
                    .Check(Architecture);
            }
        }
    }

    [Fact]
    public void F1_Contracts_DoNotReferenceImplementations()
    {
        var implementations = ScorecardAssemblies.Where(a => !a.GetName().Name!.EndsWith(".Contracts", StringComparison.Ordinal)).ToArray();
        foreach (var module in Modules)
        {
            Types().That().ResideInAssembly(ContractsAssembly(module))
                .Should().NotDependOnAny(Types().That().ResideInAssembly(implementations[0], implementations[1..]))
                .Because("Contracts projeleri hiçbir uygulama projesine referans vermez (F-1)")
                .WithoutRequiringPositiveResults()
                .Check(Architecture);
        }
    }

    [Fact]
    public void F2_DomainLayer_DoesNotDependOnEfCoreOrAspNetCore()
    {
        Types().That().ResideInNamespaceMatching(@"^CompanyScorecard\..*\.Domain$")
            .Should().NotDependOnAny(Types().That().ResideInNamespaceMatching(@"^Microsoft\.(EntityFrameworkCore|AspNetCore)(\..*)?$"))
            .Because("Domain katmanı EF Core'a ve ASP.NET Core'a referans vermez (F-2)")
            .Check(Architecture);
    }

    [Fact]
    public void F3_ScorecardModule_NeverSavesChanges()
    {
        Types().That().ResideInAssembly(ModuleAssembly("Scorecard"))
            .Should().NotCallAny(MethodMembers().That().HaveNameStartingWith("SaveChanges"))
            .Because("Scorecard modülü yalnız okur (F-3)")
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Fact]
    public void F4_DbContexts_DeriveFromTenantDbContext()
    {
        Classes().That().AreAssignableTo(typeof(DbContext)).And().ResideInNamespaceMatching(@"^CompanyScorecard\.")
            .And().AreNot(typeof(TenantDbContext))
            .And().DoNotResideInNamespaceMatching("^" + Regex.Escape(CredentialStoreNamespace) + "$")
            .Should().BeAssignableTo(typeof(TenantDbContext))
            .Because("her DbContext kiracı filtresini TenantDbContext'ten devralır; tek istisna kimlik deposudur (F-4, ADR-0002)")
            .Check(Architecture);
    }

    [Fact]
    public void F4_CredentialStore_IsTheOnlyUnfilteredContext_AndHoldsNoTenantData()
    {
        // ADR-0002: TenantDbContext'ten türemeyen DbContext yalnız kimlik deposu ad alanında olabilir;
        // modelinde organizasyona ait (ITenantOwned) ya da Domain katmanından bir varlık bulunamaz.
        var unfiltered = ScorecardAssemblies.SelectMany(a => a.GetTypes())
            .Where(t => !t.IsAbstract && typeof(DbContext).IsAssignableFrom(t) && !typeof(TenantDbContext).IsAssignableFrom(t))
            .ToList();

        Assert.Equal([CredentialStoreNamespace], unfiltered.Select(t => t.Namespace).Distinct());
        foreach (var contextType in unfiltered)
        {
            using var context = ModelOnlyContext.Create(contextType);
            var offenders = context.Model.GetEntityTypes()
                .Where(e => e.ClrType.Namespace != CredentialStoreNamespace || typeof(ITenantOwned).IsAssignableFrom(e.ClrType))
                .Select(e => e.ClrType.FullName)
                .ToList();
            Assert.True(offenders.Count == 0, $"Kimlik deposunda kiracıya ait ya da yabancı varlık (ADR-0002): {string.Join(", ", offenders)}");
        }
    }

    [Fact]
    public void F4_TenantOwnedEntities_AreFiltered()
    {
        var contexts = ScorecardAssemblies.SelectMany(a => a.GetTypes())
            .Where(t => !t.IsAbstract && typeof(TenantDbContext).IsAssignableFrom(t))
            .ToList();
        Assert.NotEmpty(contexts);

        foreach (var contextType in contexts)
        {
            using var context = ModelOnlyContext.Create(contextType);
            foreach (var entityType in context.Model.GetEntityTypes().Where(e => typeof(ITenantOwned).IsAssignableFrom(e.ClrType)))
            {
                Assert.True(
                    entityType.GetDeclaredQueryFilters().Any(f => f.Key == TenantDbContext.TenantFilterName),
                    $"{contextType.Name}.{entityType.ClrType.Name} organizasyona ait ama kiracı filtresi yok (F-4)");
            }
        }
    }

    [Fact]
    public void F4_TypesCarryingOrganizationId_AreTenantOwned()
    {
        // Domain'deki her tür ve her DbContext modelindeki her varlık: OrganizationId taşıyorsa ITenantOwned'dır
        // (docs/architecture.md, F-4). Organization kiracının kendisidir; OrganizationId taşımaz.
        var domainTypes = ScorecardAssemblies.SelectMany(a => a.GetTypes())
            .Where(t => t.Namespace?.EndsWith(".Domain", StringComparison.Ordinal) == true);
        var modelTypes = ScorecardAssemblies.SelectMany(a => a.GetTypes())
            .Where(t => !t.IsAbstract && typeof(TenantDbContext).IsAssignableFrom(t))
            .SelectMany(contextType =>
            {
                using var context = ModelOnlyContext.Create(contextType);
                return context.Model.GetEntityTypes().Select(e => e.ClrType).ToList();
            });

        var offenders = domainTypes.Concat(modelTypes)
            .Where(t => t.GetProperty(nameof(ITenantOwned.OrganizationId)) is not null && !typeof(ITenantOwned).IsAssignableFrom(t))
            .Select(t => t.FullName)
            .Distinct()
            .ToList();

        Assert.True(offenders.Count == 0, $"OrganizationId taşıyan ama ITenantOwned olmayan tür (F-4): {string.Join(", ", offenders)}");
    }

    [Fact]
    public void F5_CredentialStore_IsReachableOnlyFromIdentity()
    {
        Types().That().DoNotResideInAssembly(ModuleAssembly("Identity"))
            .Should().NotDependOnAny(Types().That().ResideInNamespaceMatching(@"^CompanyScorecard\.Identity\.Credentials(\..*)?$"))
            .Because("kimlik bilgisi tablolarına yalnız Identity erişir (F-5)")
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    private static Assembly ModuleAssembly(string module) => Assembly.Load($"CompanyScorecard.{module}");

    private static Assembly ContractsAssembly(string module) => Assembly.Load($"CompanyScorecard.{module}.Contracts");

    private static Assembly[] LoadScorecardAssemblies()
    {
        string[] names =
        [
            "CompanyScorecard.Api",
            "CompanyScorecard.SharedKernel",
            .. Modules.SelectMany(m => new[] { $"CompanyScorecard.{m}", $"CompanyScorecard.{m}.Contracts" }),
        ];
        return [.. names.Select(Assembly.Load)];
    }
}
