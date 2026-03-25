using Authorization.Domain.Dtos;
using Expense.Shared.CQRS;

namespace Authorization.Command.Commands
{
    public record CredentialSignInCommand(string Email, string Password) : ICommand<AuthenticationDto>;
}
