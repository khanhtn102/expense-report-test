using Expense.Shared.CQRS;

namespace Authorization.Query.Queries
{
    public record GetUserScopesQuery(string Email) : IQuery<List<string>>;
}
