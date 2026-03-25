using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Quartz;

namespace Expense.Shared.Data.Outbox
{
    public static class OutboxProcessorRegistration
    {
        public static IServiceCollection AddOutboxMessagesProcessor<TDataContext>(this IServiceCollection services) where TDataContext : DbContext
        {
            services.AddQuartz(cfg =>
            {
                var jobkey = new JobKey($"ProcessOutboxMessageJob_{typeof(TDataContext)}");

                cfg
                .AddJob<ProcessOutboxMessageJob<TDataContext>>(jobkey)
                .AddTrigger(trigger =>
                    trigger.ForJob(jobkey)
                        .WithSimpleSchedule(schedule =>
                            schedule.WithIntervalInSeconds(10)
                                    .RepeatForever()));
            });

            services.AddQuartzHostedService(n => n.WaitForJobsToComplete = true);

            return services;
        }
    }
}
