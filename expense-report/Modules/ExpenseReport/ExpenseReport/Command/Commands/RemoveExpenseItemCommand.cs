using Expense.Shared.CQRS;

namespace ExpenseReport.Command.Commands;

public record RemoveExpenseItemCommand(Guid ItemId, Guid ReportId, Guid UserId) : ICommand;
