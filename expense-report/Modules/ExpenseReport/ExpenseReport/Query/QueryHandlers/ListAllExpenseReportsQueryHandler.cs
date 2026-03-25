using Expense.Shared.CQRS;
using Expense.Shared.Data;
using ExpenseReport.Domain.Dtos;
using ExpenseReport.Domain.Repositories;
using ExpenseReport.Infrastructure;
using ExpenseReport.Query.Queries;

namespace ExpenseReport.Query.QueryHandlers;

internal sealed class ListAllExpenseReportsQueryHandler(
    ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument,
    IExpenseReportRepository repository)
    : IQueryHandler<ListAllExpenseReportsQuery, IReadOnlyList<ExpenseReportSummaryDto>>
{
    public async Task<IReadOnlyList<ExpenseReportSummaryDto>> Handle(ListAllExpenseReportsQuery request, CancellationToken cancellationToken)
    {
        var reports = await repository.ListAllReportsAsync(request.Status, cancellationToken);

        return aggregateArgument.Mapper.Map<IReadOnlyList<ExpenseReportSummaryDto>>(reports);
    }
}
