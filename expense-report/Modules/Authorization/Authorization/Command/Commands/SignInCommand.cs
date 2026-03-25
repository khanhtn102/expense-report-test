using Authorization.Domain.Dtos;
using Expense.Shared.CQRS;

namespace Authorization.Command.Commands
{
    public record SignInCommand(string Code) : ICommand<AuthenticationDto>;
}
