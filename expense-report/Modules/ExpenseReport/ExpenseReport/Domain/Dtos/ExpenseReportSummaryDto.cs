namespace ExpenseReport.Domain.Dtos;

public record ExpenseReportSummaryDto(
    Guid Id,
    Guid UserId,
    string Title,
    string Status,
    decimal TotalAmount);
