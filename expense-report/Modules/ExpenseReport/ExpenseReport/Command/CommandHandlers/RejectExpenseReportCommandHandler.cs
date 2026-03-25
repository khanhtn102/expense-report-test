using Expense.Shared.CQRS;
using Expense.Shared.Data;
using Expense.Shared.Exceptions;
using ExpenseReport.Command.Commands;
using ExpenseReport.Domain.Repositories;
using ExpenseReport.Infrastructure;
using MediatR;

namespace ExpenseReport.Command.CommandHandlers;

internal sealed class RejectExpenseReportCommandHandler(
    ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument,
    IExpenseReportRepository repository)
    : ICommandHandler<RejectExpenseReportCommand>
{
    public async Task<Unit> Handle(RejectExpenseReportCommand request, CancellationToken cancellationToken)
    {
        var report = await repository.FindReportByIdAsync(request.ReportId, cancellationToken)
            ?? throw new NotFoundException($"Expense report '{request.ReportId}' not found.");

        report.Reject();

        await repository.SaveReportAsync(report, cancellationToken);

        return Unit.Value;
    }
}
