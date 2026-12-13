using Calculations.Api.Common;
using Calculations.Api.Common.Messaging;

namespace Calculations.Api.Startup.Services;

public static class ApplicationServices
{
    extension(WebApplicationBuilder builder)
    {
        /// <summary>Handlers through Mediator with one transaction per command, the clock and the person writing.</summary>
        public void AddHrApplication()
        {
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddScoped<CurrentPerson>();

            // Scoped: handlers take the DbContext. The source generator reads these options at compile time - keep them literal.
            builder.Services.AddMediator(options =>
            {
                options.ServiceLifetime = ServiceLifetime.Scoped;
                options.PipelineBehaviors = [typeof(TransactionBehavior<,>)];
            });
        }
    }
}
