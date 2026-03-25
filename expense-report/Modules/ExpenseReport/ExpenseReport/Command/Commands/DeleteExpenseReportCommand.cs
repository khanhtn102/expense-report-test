using Expense.Shared.CQRS;

namespace ExpenseReport.Command.Commands;

public record DeleteExpenseReportCommand(Guid ReportId, Guid UserId) : ICommand;
