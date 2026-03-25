using Expense.Shared.Domain.Constracts;

namespace Expense.Shared.Domain;

public abstract class AuditEntity<T> : BaseEntity<T>, IAuditEntity
{
    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public bool IsDeleted { get; set; }
}
