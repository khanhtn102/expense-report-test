using Expense.Shared.CQRS;
using FluentValidation;

namespace ExpenseReport.Command.Commands;

public record UpdateExpenseReportCommand(Guid ReportId, Guid UserId, string Title, string? Description) : ICommand;

public class UpdateExpenseReportCommandValidator : AbstractValidator<UpdateExpenseReportCommand>
{
    public UpdateExpenseReportCommandValidator()
    {
        RuleFor(x => x.ReportId)
            .NotEmpty();

        RuleFor(x => x.UserId)
            .NotEmpty();

        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);
    }
}
