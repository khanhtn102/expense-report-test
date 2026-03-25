using Expense.Shared.CQRS;
using Expense.Shared.Data;
using ExpenseReport.Command.Commands;
using ExpenseReport.Domain.Repositories;
using ExpenseReport.Infrastructure;
using MediatR;
using Models = ExpenseReport.Domain.Models;

namespace ExpenseReport.Command.CommandHandlers;

internal sealed class CreateExpenseReportCommandHandler(
    ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument,
    IExpenseReportRepository repository)
    : ICommandHandler<CreateExpenseReportCommand, Guid>
{
    public async Task<Guid> Handle(CreateExpenseReportCommand request, CancellationToken cancellationToken)
    {
        var report = Models.ExpenseReport.Create(request.UserId, request.Title, request.Description);

        await repository.SaveReportAsync(report, cancellationToken);

        return report.Id;
    }
}
