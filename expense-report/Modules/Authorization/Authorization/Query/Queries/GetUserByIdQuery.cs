using Authorization.Domain.Dtos;
using Expense.Shared.CQRS;

namespace Authorization.Query.Queries
{
    public class GetUserByIdQuery : IQuery<UserDto>
    {
        public Guid Id { get; }

        public GetUserByIdQuery(Guid id)
        {
            Id = id;
        }
    }
}
