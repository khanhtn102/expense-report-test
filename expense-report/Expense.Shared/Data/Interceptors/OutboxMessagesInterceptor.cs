using Expense.Shared.Data.Outbox;
using Expense.Shared.Domain.Constracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Expense.Shared.Data.Interceptors
{
    public class OutboxMessagesInterceptor() : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            SetOutboxMessagesToContext(eventData.Context);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        private void SetOutboxMessagesToContext(DbContext? context)
        {
            if (context is null)
            {
                return;
            }

            var aggrefates = context.ChangeTracker.Entries()
                .Where(n => Utils.IsImplementedInterface(n.Entity, typeof(IAggregate)))
                .Select(n => n.Entity as IAggregate)
                .Where(n => n is not null && n.DomainEvents.Any());

            var domainEvents = aggrefates
                .SelectMany(n => n.DomainEvents)
                .ToList();

            aggrefates.ToList().ForEach(n => n.ClearDomainEvents());

            var outboxMessages = domainEvents
                .Select(n => new OutboxMessage(n.GetType().Name, n.GetJson()))
                .ToList();

            context.Set<OutboxMessage>().AddRange(outboxMessages);
        }
    }
}
