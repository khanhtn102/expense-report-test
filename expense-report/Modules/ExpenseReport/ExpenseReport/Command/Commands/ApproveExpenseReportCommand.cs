using Expense.Shared.CQRS;

namespace ExpenseReport.Command.Commands;

public record ApproveExpenseReportCommand(Guid ReportId) : ICommand;
