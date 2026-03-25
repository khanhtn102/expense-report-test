using Expense.Shared.CQRS;
using ExpenseReport.Domain.Dtos;

namespace ExpenseReport.Query.Queries;

public record GetExpenseReportByIdQuery(Guid ReportId, Guid? UserId) : IQuery<ExpenseReportDto>;
