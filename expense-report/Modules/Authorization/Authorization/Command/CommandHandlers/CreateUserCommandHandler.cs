using Authorization.Command.Commands;
using Authorization.Domain.Models;
using Authorization.Infrastructure;
using Expense.Shared.CQRS;
using Expense.Shared.Data;
using MediatR;

namespace Authorization.Command.CommandHandlers
{
    internal class CreateUserCommandHandler(
        ApplicationAggregateArgument<AuthorizationContext> aggregateArgument)
        : ICommandHandler<CreateUserCommand>
    {
        public async Task<Unit> Handle(CreateUserCommand request, CancellationToken cancellationToken)
        {
            var user = User.Create(request.FirstName, request.LastName, request.Email);

            // Assign roles to user
            if (request.RoleIds?.Count > 0)
            {
                user.AssginRoles(request.RoleIds);
            }

            aggregateArgument.Context.Users.Add(user);
            await aggregateArgument.Context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            return Unit.Value;
        }
    }
}
