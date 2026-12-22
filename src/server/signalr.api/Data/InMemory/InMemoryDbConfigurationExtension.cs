using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SignalR.Api.Data.InMemory
{
    /// <summary>
    /// Represents the class for in memory database configuration.
    /// </summary>
    public static class InMemoryDbConfigurationExtension
    {
        /// <summary>
        /// Injects In Memory database configurations into DI container.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <param name="configuration">Application Configuration.</param>
        /// <returns>The same service collection, for chaining.</returns>
        public static IServiceCollection AddInMemoryDatabase(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<InMemoryDataContext>(x => x.UseInMemoryDatabase(configuration.GetConnectionString("InMemoryDb") ?? "InMemoryDb"));
            services.AddScoped<IDataContext, InMemoryDataContext>();

            return services;
        }
    }
}
