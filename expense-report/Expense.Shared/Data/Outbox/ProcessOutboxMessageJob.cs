using Expense.Shared.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Quartz;

namespace Expense.Shared.Data.Outbox
{
    [DisallowConcurrentExecution]
    internal class ProcessOutboxMessageJob<TDataContext>(
        TDataContext dbContext,
        IServiceScopeFactory serviceScopeFactory)
        : IJob where TDataContext : DbContext
    {
        public async Task Execute(IJobExecutionContext context)
        {
            var messages = await dbContext.Set<OutboxMessage>()
                .Where(n => n.ProcessedOnUtc == null)
                .Take(20)
                .ToListAsync(context.CancellationToken)
                .ConfigureAwait(false);

            foreach (var message in messages)
            {
                try
                {
                    var domainEvent = message.Data.GetObject<IDomainEvent>();
                    if (domainEvent is null)
                    {
                        continue;
                    }

                    using var scope = serviceScopeFactory.CreateScope();
                    var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                    await mediator.Publish(domainEvent).ConfigureAwait(false);

                    message.Processed();
                }
                catch (Exception ex)
                {
                }
            }

            await dbContext.SaveChangesAsync().ConfigureAwait(false);
        }
    }
}
