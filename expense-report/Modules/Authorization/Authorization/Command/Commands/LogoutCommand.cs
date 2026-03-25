using Expense.Shared.CQRS;

namespace Authorization.Command.Commands
{
    public record LogoutCommand(string SessionId) : ICommand<bool>;
}
