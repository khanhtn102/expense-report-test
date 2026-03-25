using Authorization.Command.Commands;
using Authorization.Infrastructure;
using Expense.Shared.CQRS;
using Expense.Shared.Data;
using Expense.Shared.Exceptions;
using MediatR;

namespace Authorization.Command.CommandHandlers
{
    internal class UpdateUserCommandHandler(
        ApplicationAggregateArgument<AuthorizationContext> aggregateArgument)
        : ICommandHandler<UpdateUserCommand>
    {
        public async Task<Unit> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
        {
            var user = await aggregateArgument.Context.Users.FindAsync(request.Id).ConfigureAwait(false);
            if (user is null)
            {
                throw new NotFoundException($"Not found user with Id: [{request.Id}]");
            }

            user.Update(request.FirstName, request.LastName, request.Email, request.RoleIds);

            await aggregateArgument.Context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            return Unit.Value;
        }
    }
}
