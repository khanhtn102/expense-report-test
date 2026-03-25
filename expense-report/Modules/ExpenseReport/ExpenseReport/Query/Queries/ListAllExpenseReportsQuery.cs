using Expense.Shared.CQRS;
using ExpenseReport.Domain.Dtos;
using ExpenseReport.Domain.Models;

namespace ExpenseReport.Query.Queries;

public record ListAllExpenseReportsQuery(ReportStatus? Status) : IQuery<IReadOnlyList<ExpenseReportSummaryDto>>;
