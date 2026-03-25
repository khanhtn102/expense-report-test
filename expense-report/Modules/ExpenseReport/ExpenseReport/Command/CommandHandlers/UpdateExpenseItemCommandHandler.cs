using Expense.Shared.CQRS;
using Expense.Shared.Data;
using Expense.Shared.Exceptions;
using ExpenseReport.Command.Commands;
using ExpenseReport.Domain.Repositories;
using ExpenseReport.Infrastructure;
using MediatR;

namespace ExpenseReport.Command.CommandHandlers;

internal sealed class UpdateExpenseItemCommandHandler(
    ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument,
    IExpenseReportRepository repository)
    : ICommandHandler<UpdateExpenseItemCommand>
{
    public async Task<Unit> Handle(UpdateExpenseItemCommand request, CancellationToken cancellationToken)
    {
        var report = await repository.FindReportByIdAndUserAsync(request.ReportId, request.UserId, cancellationToken)
            ?? throw new NotFoundException($"Expense report '{request.ReportId}' not found.");

        report.CorrectExpense(
            request.ItemId,
            request.Amount,
            request.Currency,
            request.Category,
            request.MerchantName,
            request.TransactionDate);

        await repository.SaveReportAsync(report, cancellationToken);

        return Unit.Value;
    }
}
