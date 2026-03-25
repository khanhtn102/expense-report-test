using Authorization.Domain.Dtos;
using Authorization.Query.Queries;
using Expense.Shared.CQRS;

namespace Authorization.Query.QueryHandlers
{
    public class GetUserByIdQueryHandler : IQueryHandler<GetUserByIdQuery, UserDto>
    {
        public async Task<UserDto> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
        {
            return await Task.FromResult(new UserDto
            {
                Id = request.Id,
                Name = "John Doe",
                Email = "emial@.com"
            });
        }
    }
}
