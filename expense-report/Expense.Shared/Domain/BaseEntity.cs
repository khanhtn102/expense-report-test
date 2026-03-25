using Expense.Shared.Domain.Constracts;

namespace Expense.Shared.Domain;

public abstract class BaseEntity<T> : Entity<T>, IBaseEntity
{
    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }
}
