using Authorization.Infrastructure;
using Authorization.Query.Queries;
using Expense.Shared.CQRS;
using Expense.Shared.Data;
using Microsoft.EntityFrameworkCore;

namespace Authorization.Query.QueryHandlers
{
    internal class GetUserScopesQueryHandler(
        ApplicationAggregateArgument<AuthorizationContext> aggregateArgument)
        : IQueryHandler<GetUserScopesQuery, List<string>>
    {
        public async Task<List<string>> Handle(GetUserScopesQuery request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(request.Email))
            {
                return new List<string>();
            }

            // Query database to get user scopes by email
            var scopes = await aggregateArgument.Context.Users
                .Where(u => u.Email == request.Email)
                .SelectMany(u => u.UserRoles)
                .SelectMany(ur => ur.Role.RoleFunctions)
                .Select(rf => rf.Scope)
                .Distinct()
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return scopes;
        }
    }
}
