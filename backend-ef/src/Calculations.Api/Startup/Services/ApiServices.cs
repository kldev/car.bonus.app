using Calculations.Api.Common.Http;

namespace Calculations.Api.Startup.Services;

public static class ApiServices
{
    extension(WebApplicationBuilder builder)
    {
        /// <summary>JSON of the HTTP contract: months as "2026-11" and car codes as "OWN_CAR", like the Quarkus API.</summary>
        public void AddHrApi()
        {
            builder.Services.ConfigureHttpJsonOptions(options =>
            {
                options.SerializerOptions.Converters.Add(new YearMonthJsonConverter());
                options.SerializerOptions.Converters.Add(new CarCodeJsonConverter());
            });
        }
    }
}
