using Expense.Shared.CQRS;
using Expense.Shared.Data;
using Expense.Shared.Exceptions;
using ExpenseReport.Domain.Dtos;
using ExpenseReport.Domain.Repositories;
using ExpenseReport.Infrastructure;
using ExpenseReport.Query.Queries;

namespace ExpenseReport.Query.QueryHandlers;

internal sealed class GetExpenseReportByIdQueryHandler(
    ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument,
    IExpenseReportRepository repository)
    : IQueryHandler<GetExpenseReportByIdQuery, ExpenseReportDto>
{
    public async Task<ExpenseReportDto> Handle(GetExpenseReportByIdQuery request, CancellationToken cancellationToken)
    {
        var report = request.UserId.HasValue
            ? await repository.FindReportByIdAndUserAsync(request.ReportId, request.UserId.Value, cancellationToken)
            : await repository.FindReportByIdAsync(request.ReportId, cancellationToken);

        if (report is null)
        {
            throw new NotFoundException($"Expense report '{request.ReportId}' not found.");
        }

        return aggregateArgument.Mapper.Map<ExpenseReportDto>(report);
    }
}
