using System.Text.Json;

namespace StarterProject.Client.Extensions;

public static class ServiceExtensions
{
    public static IServiceCollection AddStarterProjectClientServices(this IServiceCollection services)
    {
        services.Configure<JsonSerializerOptions>(options =>
            options.PropertyNameCaseInsensitive = true);
        return services;
    }
}
