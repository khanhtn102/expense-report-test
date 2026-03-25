using Expense.Shared.CQRS;

namespace ExpenseReport.Command.Commands;

public record RejectExpenseReportCommand(Guid ReportId) : ICommand;
