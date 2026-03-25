using Authorization.Domain.Dtos;
using Expense.Shared.CQRS;

namespace Authorization.Command.Commands
{
    public record RefreshTokenCommand(string RefreshToken, string SessionId) : ICommand<AuthenticationDto>;
}
