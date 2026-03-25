using Expense.Shared.Authorization;
using ExpenseReport.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Expense.Api.Authorization;

public static class ScopePolicyRegistration
{
    public static IServiceCollection AddExpenseReportScopePolicies(this IServiceCollection services)
    {
        services.AddScoped<IAuthorizationHandler, ScopeAuthorizationHandler>();

        services.AddAuthorization(options =>
        {
            options.AddPolicy(ExpenseReportScopes.Create, p => p.AddRequirements(new ScopeRequirement(ExpenseReportScopes.Create)));
            options.AddPolicy(ExpenseReportScopes.Read, p => p.AddRequirements(new ScopeRequirement(ExpenseReportScopes.Read)));
            options.AddPolicy(ExpenseReportScopes.Update, p => p.AddRequirements(new ScopeRequirement(ExpenseReportScopes.Update)));
            options.AddPolicy(ExpenseReportScopes.Delete, p => p.AddRequirements(new ScopeRequirement(ExpenseReportScopes.Delete)));
            options.AddPolicy(ExpenseReportScopes.Submit, p => p.AddRequirements(new ScopeRequirement(ExpenseReportScopes.Submit)));
            options.AddPolicy(ExpenseReportScopes.Reset, p => p.AddRequirements(new ScopeRequirement(ExpenseReportScopes.Reset)));
            options.AddPolicy(ExpenseReportScopes.ReadAll, p => p.AddRequirements(new ScopeRequirement(ExpenseReportScopes.ReadAll)));
            options.AddPolicy(ExpenseReportScopes.Approve, p => p.AddRequirements(new ScopeRequirement(ExpenseReportScopes.Approve)));
            options.AddPolicy(ExpenseReportScopes.Reject, p => p.AddRequirements(new ScopeRequirement(ExpenseReportScopes.Reject)));
            options.AddPolicy(ExpenseItemScopes.Create, p => p.AddRequirements(new ScopeRequirement(ExpenseItemScopes.Create)));
            options.AddPolicy(ExpenseItemScopes.Update, p => p.AddRequirements(new ScopeRequirement(ExpenseItemScopes.Update)));
            options.AddPolicy(ExpenseItemScopes.Delete, p => p.AddRequirements(new ScopeRequirement(ExpenseItemScopes.Delete)));
        });

        return services;
    }
}
