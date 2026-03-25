using Expense.Shared.CQRS;
using Expense.Shared.Data;
using Expense.Shared.Exceptions;
using ExpenseReport.Command.Commands;
using ExpenseReport.Domain.Repositories;
using ExpenseReport.Infrastructure;
using MediatR;

namespace ExpenseReport.Command.CommandHandlers;

internal sealed class SubmitExpenseReportCommandHandler(
    ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument,
    IExpenseReportRepository repository)
    : ICommandHandler<SubmitExpenseReportCommand>
{
    public async Task<Unit> Handle(SubmitExpenseReportCommand request, CancellationToken cancellationToken)
    {
        var report = await repository.FindReportByIdAndUserAsync(request.ReportId, request.UserId, cancellationToken)
            ?? throw new NotFoundException($"Expense report '{request.ReportId}' not found.");

        if (report.Items.Count == 0)
        {
            throw new BusinessException("Cannot submit a report with no expense items.");
        }

        report.Submit();

        await repository.SaveReportAsync(report, cancellationToken);

        return Unit.Value;
    }
}
