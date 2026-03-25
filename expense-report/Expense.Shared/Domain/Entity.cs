using Expense.Shared.Domain.Constracts;

namespace Expense.Shared.Domain;

public abstract class Entity<T> : IEntity
{
    public T Id { get; protected set; }
}
