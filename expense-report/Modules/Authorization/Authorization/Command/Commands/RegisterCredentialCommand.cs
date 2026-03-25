using Expense.Shared.CQRS;
using FluentValidation;

namespace Authorization.Command.Commands
{
    public record RegisterCredentialCommand(string Email, string Password) : ICommand;

    public class RegisterCredentialCommandValidator : AbstractValidator<RegisterCredentialCommand>
    {
        public RegisterCredentialCommandValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty()
                .MaximumLength(100)
                .EmailAddress();

            RuleFor(x => x.Password)
                .NotEmpty()
                .MinimumLength(8)
                .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
                .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter.")
                .Matches("[0-9]").WithMessage("Password must contain at least one digit.");
        }
    }
}
