using Expense.Shared.CQRS;

namespace ExpenseReport.Command.Commands;

public record ResetExpenseReportCommand(Guid ReportId, Guid UserId) : ICommand;
