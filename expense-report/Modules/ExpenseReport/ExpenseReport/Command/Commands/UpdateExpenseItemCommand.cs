using Expense.Shared.CQRS;
using FluentValidation;

namespace ExpenseReport.Command.Commands;

public record UpdateExpenseItemCommand(
    Guid ItemId,
    Guid ReportId,
    Guid UserId,
    decimal Amount,
    string Currency,
    string Category,
    string MerchantName,
    DateOnly TransactionDate) : ICommand;

public class UpdateExpenseItemCommandValidator : AbstractValidator<UpdateExpenseItemCommand>
{
    public UpdateExpenseItemCommandValidator()
    {
        RuleFor(x => x.ItemId)
            .NotEmpty();

        RuleFor(x => x.ReportId)
            .NotEmpty();

        RuleFor(x => x.UserId)
            .NotEmpty();

        RuleFor(x => x.Amount)
            .GreaterThan(0);

        RuleFor(x => x.Currency)
            .NotEmpty()
            .Length(3);

        RuleFor(x => x.Category)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.MerchantName)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.TransactionDate)
            .LessThanOrEqualTo(DateOnly.FromDateTime(DateTime.UtcNow));
    }
}
