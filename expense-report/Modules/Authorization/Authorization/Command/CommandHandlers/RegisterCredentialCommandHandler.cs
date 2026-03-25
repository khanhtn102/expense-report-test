using Authorization.Command.Commands;
using Authorization.Infrastructure;
using Expense.Shared.CQRS;
using Expense.Shared.Data;
using Expense.Shared.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Authorization.Command.CommandHandlers
{
    internal class RegisterCredentialCommandHandler(
        ApplicationAggregateArgument<AuthorizationContext> aggregateArgument)
        : ICommandHandler<RegisterCredentialCommand>
    {
        public async Task<Unit> Handle(RegisterCredentialCommand request, CancellationToken cancellationToken)
        {
            var user = await aggregateArgument.Context.Users
                .Include(u => u.Credential)
                .FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken)
                .ConfigureAwait(false);

            if (user is null)
            {
                throw new BusinessException($"User not found with email: [{request.Email}]");
            }

            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(request.Password);
            user.RegisterCredential(hashedPassword);

            await aggregateArgument.Context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            return Unit.Value;
        }
    }
}
