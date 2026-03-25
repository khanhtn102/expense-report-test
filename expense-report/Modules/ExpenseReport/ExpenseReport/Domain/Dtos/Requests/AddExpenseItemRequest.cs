namespace ExpenseReport.Domain.Dtos.Requests;

public record AddExpenseItemRequest(
    decimal Amount,
    string Currency,
    string Category,
    string MerchantName,
    DateOnly TransactionDate);
