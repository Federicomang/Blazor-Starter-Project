using Hangfire;

using BlazorFeatures.Tools.Hangfire;

namespace StarterProject.Infrastructure.Hangfire
{
    public static class HangfireServicesExtensions
    {
        private sealed class ApplicationHangfireRegistrationMarker;

        [Obsolete($"Use {nameof(AddApplicationHangfire)} instead.")]
        public static IServiceCollection AddHangfireInFeatures(this IServiceCollection services, string? connectionString)
            => services.AddApplicationHangfire(connectionString);

        public static IServiceCollection AddApplicationHangfire(this IServiceCollection services, string? connectionString)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

            if (services.Any(descriptor =>
                descriptor.ServiceType == typeof(ApplicationHangfireRegistrationMarker)))
            {
                throw new InvalidOperationException(
                    "Application Hangfire infrastructure has already been registered. " +
                    "Only the composition root may own and start the Hangfire server.");
            }

            services.AddSingleton<ApplicationHangfireRegistrationMarker>();

            services.AddHangfire((serviceProvider, configuration) => configuration
                .UseBlazorFeaturesHangfire(serviceProvider)
                .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings()
                .UseSqlServerStorage(connectionString));

            return services;
        }
    }
}
