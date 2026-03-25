using NetArchTest.Rules;
using Xunit;

namespace Expense.Architecture.Tests;

/// <summary>
/// Enforces layer dependency rules for the expense-report modular monolith.
/// Each module must follow: Domain → (no deps) | Application → Domain | Infrastructure → Domain | API → Application.
/// </summary>
public sealed class ArchitectureTests
{
    private const string EfCoreNamespace = "Microsoft.EntityFrameworkCore";
    private const string InfrastructureNamespace = "Infrastructure";
    private const string ApiNamespace = "Expense.Api";

    // ──────────────────────────────────────────────
    // Domain layer
    // ──────────────────────────────────────────────

    [Fact]
    public void Domain_ShouldNotDependOn_EntityFrameworkCore()
    {
        var result = Types.InCurrentDomain()
            .That().ResideInNamespaceMatching(@".*\.Domain\..*")
            .ShouldNot().HaveDependencyOn(EfCoreNamespace)
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    [Fact]
    public void Domain_ShouldNotDependOn_Infrastructure()
    {
        var result = Types.InCurrentDomain()
            .That().ResideInNamespaceMatching(@".*\.Domain\..*")
            .ShouldNot().HaveDependencyOn(InfrastructureNamespace)
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    // ──────────────────────────────────────────────
    // Application layer (Command / Query handlers)
    // ──────────────────────────────────────────────

    [Fact]
    public void CommandHandlers_ShouldNotDependOn_EntityFrameworkCore()
    {
        var result = Types.InCurrentDomain()
            .That().ResideInNamespaceMatching(@".*\.Command\..*")
            .ShouldNot().HaveDependencyOn(EfCoreNamespace)
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    [Fact]
    public void QueryHandlers_ShouldNotDependOn_EntityFrameworkCore()
    {
        var result = Types.InCurrentDomain()
            .That().ResideInNamespaceMatching(@".*\.Query\..*")
            .ShouldNot().HaveDependencyOn(EfCoreNamespace)
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    // ──────────────────────────────────────────────
    // Infrastructure layer
    // ──────────────────────────────────────────────

    [Fact]
    public void Infrastructure_ShouldNotDependOn_Api()
    {
        var result = Types.InCurrentDomain()
            .That().ResideInNamespaceMatching(@".*\.Infrastructure\..*")
            .ShouldNot().HaveDependencyOn(ApiNamespace)
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    // ──────────────────────────────────────────────
    // API / Endpoint layer
    // ──────────────────────────────────────────────

    [Fact]
    public void Endpoints_ShouldNotDependOn_InfrastructureRepositories()
    {
        var result = Types.InCurrentDomain()
            .That().ResideInNamespaceMatching(@".*\.APIs\..*")
            .ShouldNot().HaveDependencyOn($"{InfrastructureNamespace}.Repositories")
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    // ──────────────────────────────────────────────
    // Shared layer
    // ──────────────────────────────────────────────

    [Fact]
    public void Shared_ShouldNotDependOn_AnyModule()
    {
        var result = Types.InCurrentDomain()
            .That().ResideInNamespace("Expense.Shared")
            .ShouldNot().HaveDependencyOnAny("Authorization", "ExpenseReport")
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    [Fact]
    public void SharedContracts_ShouldOnlyDependOn_MediatR()
    {
        var result = Types.InCurrentDomain()
            .That().ResideInNamespace("Expense.Shared.Contracts")
            .ShouldNot().HaveDependencyOnAny("Expense.Shared", "Authorization", "ExpenseReport")
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    // ──────────────────────────────────────────────
    // Module isolation
    // ──────────────────────────────────────────────

    [Fact]
    public void Modules_ShouldNotDependOn_EachOther()
    {
        // Authorization module must not reference other modules
        var result = Types.InCurrentDomain()
            .That().ResideInNamespace("Authorization")
            .ShouldNot().HaveDependencyOnAny("ExpenseReport")
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    // ──────────────────────────────────────────────
    // Helper
    // ──────────────────────────────────────────────

    private static string FormatFailure(TestResult result)
    {
        var failingTypes = string.Join(", ", result.FailingTypeNames ?? []);
        return $"Architecture violation. Failing types: {failingTypes}";
    }
}
