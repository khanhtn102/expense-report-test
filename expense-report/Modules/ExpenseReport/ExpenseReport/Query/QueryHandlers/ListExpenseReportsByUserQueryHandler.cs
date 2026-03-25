using Expense.Shared.CQRS;
using Expense.Shared.Data;
using ExpenseReport.Domain.Dtos;
using ExpenseReport.Domain.Repositories;
using ExpenseReport.Infrastructure;
using ExpenseReport.Query.Queries;

namespace ExpenseReport.Query.QueryHandlers;

internal sealed class ListExpenseReportsByUserQueryHandler(
    ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument,
    IExpenseReportRepository repository)
    : IQueryHandler<ListExpenseReportsByUserQuery, IReadOnlyList<ExpenseReportSummaryDto>>
{
    public async Task<IReadOnlyList<ExpenseReportSummaryDto>> Handle(ListExpenseReportsByUserQuery request, CancellationToken cancellationToken)
    {
        var reports = await repository.ListReportsByUserAsync(request.UserId, request.Status, cancellationToken);

        return aggregateArgument.Mapper.Map<IReadOnlyList<ExpenseReportSummaryDto>>(reports);
    }
}
