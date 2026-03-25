using Expense.Shared.CQRS;
using FluentValidation;

namespace Authorization.Command.Commands
{
    public record CreateUserCommand(string FirstName, string LastName, string Email, List<Guid> RoleIds) : ICommand;

    public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
    {
        public CreateUserCommandValidator()
        {
            RuleFor(x => x.FirstName)
                .NotEmpty()
                .MaximumLength(50);

            RuleFor(x => x.LastName)
                .NotEmpty()
                .MaximumLength(50);

            RuleFor(x => x.Email)
                .NotEmpty()
                .MaximumLength(100)
                .EmailAddress();
        }
    }
}
