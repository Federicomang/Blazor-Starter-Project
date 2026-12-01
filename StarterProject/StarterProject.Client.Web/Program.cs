using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;
using BlazorFeatures.Tools.Client;
using BlazorFeatures.Tools.Client.Web;
using StarterProject.Client;
using StarterProject.Client.Web;
using System.Globalization;
using BlazorFeatures.Base.Client.Web.Extensions;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthenticationStateDeserialization();

builder.Services.AddStarterProjectWebServices();
builder.Services.AddFeatures(features =>
    features.AddAssemblies(
        typeof(ApplicationConstants).Assembly,
        typeof(BlazorFeaturesToolsClientAssemblyMarker).Assembly,
        typeof(BlazorFeaturesToolsClientWebAssemblyMarker).Assembly));

const string defaultHttpClientName = "MyApi";
builder.Services.AddHttpClient(defaultHttpClientName, client =>
{
    client.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress);
});

builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient(defaultHttpClientName));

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
