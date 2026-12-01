using MudBlazor;
using MudBlazor.Services;
using StarterProject.Client.Extensions;

namespace StarterProject.Client.Web;

public static class WebServiceExtensions
{
    public static IServiceCollection AddStarterProjectWebServices(this IServiceCollection services)
    {
        services.AddStarterProjectClientServices();
        services.AddMudServices(options =>
            options.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomRight);
        services.AddLocalization(options => options.ResourcesPath = "Resources");
        return services;
    }
}
