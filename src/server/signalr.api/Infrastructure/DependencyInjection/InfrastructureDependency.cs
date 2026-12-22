using StackExchange.Redis;

namespace SignalR.Api.Infrastructure.DependencyInjection;

/// <summary>
/// Contains the infrastructure dependencies.
/// </summary>
public static class InfrastructureDependency
{
    /// <summary>
    /// Adds SignalR, and a Redis backplane when a Redis connection string is set.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The app configuration.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddInfrastructureDependencies(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var signalR = services.AddSignalR();

        // With several servers, Redis passes each message to every server.
        var redis = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrEmpty(redis))
        {
            signalR.AddStackExchangeRedis(redis, options =>
                options.Configuration.ChannelPrefix = RedisChannel.Literal("SignalRChat"));
        }

        return services;
    }
}
