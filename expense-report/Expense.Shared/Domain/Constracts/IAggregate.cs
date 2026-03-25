namespace Expense.Shared.Domain.Constracts
{
    public interface IAggregate : IAuditEntity
    {
        IReadOnlyList<IDomainEvent> DomainEvents { get; }

        void AddDomainEvent(IDomainEvent domainEvent);

        IDomainEvent[] ClearDomainEvents();
    }
}
