using Expense.Shared.CQRS;
using Expense.Shared.Data;
using Expense.Shared.Exceptions;
using ExpenseReport.Command.Commands;
using ExpenseReport.Domain.Models;
using ExpenseReport.Domain.Repositories;
using ExpenseReport.Infrastructure;
using MediatR;

namespace ExpenseReport.Command.CommandHandlers;

internal sealed class DeleteExpenseReportCommandHandler(
    ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument,
    IExpenseReportRepository repository)
    : ICommandHandler<DeleteExpenseReportCommand>
{
    public async Task<Unit> Handle(DeleteExpenseReportCommand request, CancellationToken cancellationToken)
    {
        var report = await repository.FindReportByIdAndUserAsync(request.ReportId, request.UserId, cancellationToken)
            ?? throw new NotFoundException($"Expense report '{request.ReportId}' not found.");

        if (report.Status != ReportStatus.Draft)
        {
            throw new BusinessException("Only DRAFT reports can be deleted.");
        }

        await repository.DeleteReportAsync(report, cancellationToken);

        return Unit.Value;
    }
}
