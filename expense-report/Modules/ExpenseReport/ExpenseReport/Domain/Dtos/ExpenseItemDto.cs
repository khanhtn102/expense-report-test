namespace ExpenseReport.Domain.Dtos;

public record ExpenseItemDto(
    Guid Id,
    decimal Amount,
    string Currency,
    string Category,
    string MerchantName,
    DateOnly TransactionDate);
