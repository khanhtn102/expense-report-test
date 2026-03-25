using Expense.Shared.CQRS;
using Expense.Shared.Data;
using Expense.Shared.Exceptions;
using ExpenseReport.Command.Commands;
using ExpenseReport.Domain.Repositories;
using ExpenseReport.Infrastructure;
using MediatR;

namespace ExpenseReport.Command.CommandHandlers;

internal sealed class UpdateExpenseReportCommandHandler(
    ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument,
    IExpenseReportRepository repository)
    : ICommandHandler<UpdateExpenseReportCommand>
{
    public async Task<Unit> Handle(UpdateExpenseReportCommand request, CancellationToken cancellationToken)
    {
        var report = await repository.FindReportByIdAndUserAsync(request.ReportId, request.UserId, cancellationToken)
            ?? throw new NotFoundException($"Expense report '{request.ReportId}' not found.");

        report.UpdateDetails(request.Title, request.Description);

        await repository.SaveReportAsync(report, cancellationToken);

        return Unit.Value;
    }
}
