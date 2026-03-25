using Expense.Shared.CQRS;

namespace ExpenseReport.Command.Commands;

public record SubmitExpenseReportCommand(Guid ReportId, Guid UserId) : ICommand;
