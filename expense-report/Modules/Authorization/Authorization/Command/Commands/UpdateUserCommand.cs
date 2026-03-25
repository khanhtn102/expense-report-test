using FluentValidation;

namespace Authorization.Command.Commands
{
    public record UpdateUserCommand(
        Guid Id,
        string FirstName,
        string LastName,
        string Email,
        List<Guid> RoleIds)
        : CreateUserCommand(FirstName, LastName, Email, RoleIds);

    public class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
    {
        public UpdateUserCommandValidator()
        {
            Include(new CreateUserCommandValidator());
            RuleFor(x => x.Id)
                .NotEmpty();
        }
    }
}
