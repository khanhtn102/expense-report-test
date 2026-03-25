using System.Security.Claims;
using Authorization.Query.Queries;
using Expense.Shared.Authorization;
using Expense.Shared.Consts.Caching;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Memory;

namespace Expense.Api.Authorization;

internal sealed class ScopeAuthorizationHandler(IMemoryCache cache, ISender sender)
    : AuthorizationHandler<ScopeRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ScopeRequirement requirement)
    {
        var email = context.User.FindFirstValue(ClaimTypes.Email)
                    ?? context.User.FindFirstValue("email");

        if (string.IsNullOrEmpty(email))
        {
            return;
        }

        var cacheKey = CacheKey.ScopesPrefix + email;

        if (!cache.TryGetValue(cacheKey, out List<string> scopes))
        {
            scopes = await sender.Send(new GetUserScopesQuery(email));

            cache.Set(cacheKey, scopes, new MemoryCacheEntryOptions
            {
                SlidingExpiration = TimeSpan.FromMinutes(30)
            });
        }

        if (scopes != null && scopes.Contains(requirement.Scope))
        {
            context.Succeed(requirement);
        }
    }
}
