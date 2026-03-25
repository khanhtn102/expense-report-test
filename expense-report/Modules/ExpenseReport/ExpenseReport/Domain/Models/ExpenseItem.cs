using Expense.Shared;
using Expense.Shared.Domain;

namespace ExpenseReport.Domain.Models;

internal sealed class ExpenseItem : BaseEntity<Guid>
{
    public Guid ReportId { get; private set; }

    public decimal Amount { get; private set; }

    public string Currency { get; private set; } = default!;

    public string Category { get; private set; } = default!;

    public string MerchantName { get; private set; } = default!;

    public DateOnly TransactionDate { get; private set; }

    private ExpenseItem()
    {
    }

    internal static ExpenseItem Create(
        Guid reportId,
        decimal amount,
        string currency,
        string category,
        string merchantName,
        DateOnly transactionDate)
    {
        return new ExpenseItem
        {
            Id = Utils.GetNewGuid(),
            ReportId = reportId,
            Amount = amount,
            Currency = currency,
            Category = category,
            MerchantName = merchantName,
            TransactionDate = transactionDate
        };
    }

    internal void Update(
        decimal amount,
        string currency,
        string category,
        string merchantName,
        DateOnly transactionDate)
    {
        Amount = amount;
        Currency = currency;
        Category = category;
        MerchantName = merchantName;
        TransactionDate = transactionDate;
    }
}
