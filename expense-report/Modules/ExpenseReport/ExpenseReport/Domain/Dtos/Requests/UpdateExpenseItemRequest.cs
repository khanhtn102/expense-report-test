namespace ExpenseReport.Domain.Dtos.Requests;

public record UpdateExpenseItemRequest(
    decimal Amount,
    string Currency,
    string Category,
    string MerchantName,
    DateOnly TransactionDate);
