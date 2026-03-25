namespace ExpenseReport.Domain.Dtos;

public record ExpenseReportDto(
    Guid Id,
    Guid UserId,
    string Title,
    string? Description,
    string Status,
    decimal TotalAmount,
    IReadOnlyList<ExpenseItemDto> Items);
