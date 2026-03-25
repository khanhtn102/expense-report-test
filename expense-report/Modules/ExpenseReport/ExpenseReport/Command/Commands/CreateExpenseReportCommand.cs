using Expense.Shared.CQRS;
using FluentValidation;

namespace ExpenseReport.Command.Commands;

public record CreateExpenseReportCommand(Guid UserId, string Title, string? Description) : ICommand<Guid>;

public class CreateExpenseReportCommandValidator : AbstractValidator<CreateExpenseReportCommand>
{
    public CreateExpenseReportCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty();

        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);
    }
}
