using Expense.Shared.CQRS;
using ExpenseReport.Domain.Dtos;
using ExpenseReport.Domain.Models;

namespace ExpenseReport.Query.Queries;

public record ListExpenseReportsByUserQuery(Guid UserId, ReportStatus? Status) : IQuery<IReadOnlyList<ExpenseReportSummaryDto>>;
