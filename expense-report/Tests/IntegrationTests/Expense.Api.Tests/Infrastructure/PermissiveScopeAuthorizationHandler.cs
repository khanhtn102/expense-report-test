using Expense.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;

namespace Expense.Api.Tests.Infrastructure;

/// <summary>
/// Always succeeds for any ScopeRequirement — allows integration tests to bypass
/// scope-based authorization without seeding roles/functions in the test DB.
/// </summary>
internal sealed class PermissiveScopeAuthorizationHandler : AuthorizationHandler<ScopeRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ScopeRequirement requirement)
    {
        context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
