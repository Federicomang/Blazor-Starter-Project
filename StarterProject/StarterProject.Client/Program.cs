using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;
using BlazorFeatures.Tools.Client;
using StarterProject.Client;
using StarterProject.Client.Extensions;
using System.Globalization;
using BlazorFeatures.Base.Extensions;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthenticationStateDeserialization();

builder.Services.AddSharedServices(features =>
    features.AddAssemblies(
        typeof(ApplicationConstants).Assembly,
        typeof(BlazorFeaturesToolsClientAssemblyMarker).Assembly));

builder.Services.AddHttpClient(ApplicationConstants.DefaultHttpClientName, client =>
{
    client.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress);
});

builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient(ApplicationConstants.DefaultHttpClientName));

var app = builder.Build();
var services = app.Services;
services.UseFeatures();

var js = services.GetRequiredService<IJSRuntime>();
var culture = await js.InvokeAsync<string>("blazorCulture.get");

if (!string.IsNullOrWhiteSpace(culture))
{
    var ci = new CultureInfo(culture);
    CultureInfo.DefaultThreadCurrentCulture = ci;
    CultureInfo.DefaultThreadCurrentUICulture = ci;
}

await app.RunAsync();
