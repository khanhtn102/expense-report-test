using Expense.Shared;
using Expense.Shared.Domain;
using Expense.Shared.Exceptions;

namespace ExpenseReport.Domain.Models;

internal sealed class ExpenseReport : Aggregate<Guid>
{
    private List<ExpenseItem> _items = [];

    public Guid UserId { get; private set; }

    public string Title { get; private set; } = default!;

    public string? Description { get; private set; }

    public ReportStatus Status { get; private set; }

    public decimal TotalAmount { get; private set; }

    public IReadOnlyList<ExpenseItem> Items => _items.AsReadOnly();

    private ExpenseReport()
    {
    }

    public static ExpenseReport Create(Guid userId, string title, string? description)
    {
        return new ExpenseReport
        {
            Id = Utils.GetNewGuid(),
            UserId = userId,
            Title = title,
            Description = description,
            Status = ReportStatus.Draft,
            TotalAmount = 0
        };
    }

    public void UpdateDetails(string title, string? description)
    {
        if (Status != ReportStatus.Draft)
        {
            throw new BusinessException("Only DRAFT reports can be edited.");
        }

        Title = title;
        Description = description;
    }

    public void Submit()
    {
        if (Status != ReportStatus.Draft)
        {
            throw new BusinessException("Only DRAFT reports can be submitted.");
        }

        Status = ReportStatus.Submitted;
    }

    public void Approve()
    {
        if (Status != ReportStatus.Submitted)
        {
            throw new BusinessException("Only SUBMITTED reports can be approved.");
        }

        Status = ReportStatus.Approved;
    }

    public void Reject()
    {
        if (Status != ReportStatus.Submitted)
        {
            throw new BusinessException("Only SUBMITTED reports can be rejected.");
        }

        Status = ReportStatus.Rejected;
    }

    public void ResetToDraft()
    {
        if (Status != ReportStatus.Rejected)
        {
            throw new BusinessException("Only REJECTED reports can be reset to draft.");
        }

        Status = ReportStatus.Draft;
    }

    public void RecordExpense(
        decimal amount,
        string currency,
        string category,
        string merchantName,
        DateOnly transactionDate)
    {
        if (Status != ReportStatus.Draft)
        {
            throw new BusinessException("Expense items can only be added to DRAFT reports.");
        }

        var item = ExpenseItem.Create(Id, amount, currency, category, merchantName, transactionDate);
        _items.Add(item);
        RecalculateTotalAmount();
    }

    public void CorrectExpense(
        Guid itemId,
        decimal amount,
        string currency,
        string category,
        string merchantName,
        DateOnly transactionDate)
    {
        if (Status != ReportStatus.Draft)
        {
            throw new BusinessException("Expense items can only be edited on DRAFT reports.");
        }

        var item = _items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new NotFoundException($"Expense item '{itemId}' not found on this report.");

        item.Update(amount, currency, category, merchantName, transactionDate);
        RecalculateTotalAmount();
    }

    public void RemoveExpense(Guid itemId)
    {
        if (Status != ReportStatus.Draft)
        {
            throw new BusinessException("Expense items can only be removed from DRAFT reports.");
        }

        var item = _items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new NotFoundException($"Expense item '{itemId}' not found on this report.");

        _items.Remove(item);
        RecalculateTotalAmount();
    }

    private void RecalculateTotalAmount()
    {
        TotalAmount = _items.Sum(i => i.Amount);
    }
}
