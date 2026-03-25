using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Expense.Shared.Configuration
{
    public static class MediatRRegistration
    {
        public static IServiceCollection AddMediatRWithAssemblies(this IServiceCollection services, params Assembly[] assemblies)
        {
            services.AddMediatR(config =>
            {
                config.RegisterServicesFromAssemblies(assemblies);

                // TODO: add behaviors, validators, logging, etc.
                config.AddOpenBehavior(typeof(ValidationBehavior<,>));
                //config.AddOpenBehavior(typeof(LoggingBehavior<,>));
            });

            services.AddValidatorsFromAssemblies(assemblies);

            return services;
        }
    }
}
