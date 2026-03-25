using Expense.Shared.Domain.Constracts;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace Expense.Shared.Data.Interceptors
{
    public class DispatchDomainEventsInterceptor(IServiceScopeFactory serviceScopeFactory) : SaveChangesInterceptor
    {
        public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
        {
            var data = await base.SavedChangesAsync(eventData, result, cancellationToken).ConfigureAwait(false);
            DispatchDomainEvents(eventData.Context);
            return data;
        }

        private void DispatchDomainEvents(DbContext? context)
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

            domainEvents.ForEach(async n =>
            {
                using var scope = serviceScopeFactory.CreateScope();
                var mediator = scope.ServiceProvider.GetService<IMediator>();
                await mediator.Publish(n);
            });
        }
    }
}
