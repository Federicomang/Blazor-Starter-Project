using BlazorFeatures.Abstractions;
using BlazorFeatures.Base.Server;
using BlazorFeatures.Base.Server.Extensions;
using BlazorFeatures.Tools.Server;
using BlazorFeatures.Tools.Server.Operations;
using BlazorFeatures.Tools.Server.Web;
using BlazorFeatures.Tools.Operations.EntityFrameworkCore;
using BlazorFeatures.Tools.Operations.Hangfire;
using Duende.AccessTokenManagement;
using FluentValidation;
using Hangfire;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NLog.Web;
using OpenIddict.Abstractions;
using OpenIddict.Validation.AspNetCore;
using Scalar.AspNetCore;
using StarterProject.Client;
using StarterProject.Client.Features.Identity;
using StarterProject.Client.Web;
using StarterProject.Database;
using StarterProject.Database.Entities;
using StarterProject.Database.Entities.OpenIddict;
using StarterProject.Database.Interceptors;
using StarterProject.Extensions;
using StarterProject.Features;
using StarterProject.Infrastructure;
using StarterProject.Infrastructure.Localization;
using StarterProject.Middlewares;
using StarterProject.OpenApi;
using StarterProject.Options;
using StarterProject.Tools;
using StarterProject.Web;
using System.Reflection;
using System.Text.Json;
using ServerWebFeatures = BlazorFeatures.Base.Server.Web.Extensions.ServiceExtensions;
using static StarterProject.Extensions.HttpContextExtensions;

var builder = WebApplication.CreateBuilder(args);

var clientFeatureAssembly = typeof(ApplicationConstants).Assembly;
var clientWebAssembly = typeof(Routes).Assembly;
var thisAssembly = typeof(App).Assembly;

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents()
    .AddAuthenticationStateSerialization();

builder.Services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
{
    options.SerializerOptions.PropertyNameCaseInsensitive = true;
});

builder.Services.Configure<IdentityOptions>(options =>
{
    options.ClaimsIdentity.UserIdClaimType = OpenIddictConstants.Claims.Subject;
    options.ClaimsIdentity.EmailClaimType = OpenIddictConstants.Claims.Email;
    options.ClaimsIdentity.UserNameClaimType = OpenIddictConstants.Claims.Name;
    options.ClaimsIdentity.RoleClaimType = OpenIddictConstants.Claims.Role;
});

builder.Services.AddIdentityCore<User>().AddRoles<IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders().AddSignInManager();


// Configura NLog leggendo direttamente da appsettings.json
//builder.Logging.ClearProviders();
//builder.Logging.AddNLog(builder.Configuration);
builder.Logging.ClearProviders();
builder.Logging.SetMinimumLevel(LogLevel.Warning); // trace o Warning se vuoi più filtrato
builder.Host.UseNLog(); // carica NLog leggendo appsettings.json

var smartScheme = "SmartScheme";
var proxyEnabled = builder.Configuration.GetValue<bool>("ProxyEnabled");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = smartScheme;
    options.DefaultChallengeScheme = smartScheme;
    options.DefaultSignInScheme = smartScheme;
}).AddPolicyScheme(smartScheme, "Auto select Cookie or Bearer", options =>
{
    options.ForwardDefaultSelector = context =>
    {
        // 1) Se c'è Authorization: Bearer ... → usa Bearer
        var auth = context.Request.Headers.Authorization.ToString();
        string scheme;

        if (!string.IsNullOrEmpty(auth) && auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            scheme = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
        }
        else
        {
            // 2) Se è una navigazione HTML o se esiste il cookie di Identity → usa Cookie
            var acceptsHtml = context.Request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase);

            var hasIdentityCookie = context.Request.Cookies.ContainsKey(".AspNetCore.Identity.Application"); // nome cookie di Identity

            if (acceptsHtml || hasIdentityCookie)
            {
                scheme = IdentityConstants.ApplicationScheme;
            }
            else
            {
                // 3) Fallback: API senza token → Bearer (così non fai redirect per le API)
                scheme = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
            }
        }

        context.Items[HttpContextItems.DATA_PREFIX + nameof(HttpContextItems.AuthenticationScheme)] = scheme;
        return scheme;
    };
}).AddCookie(IdentityConstants.ApplicationScheme, options =>
{
    options.LoginPath = "/login";
    options.LogoutPath = "/login";
    options.AccessDeniedPath = "/accessDenied";
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.HttpContext.IsBrowserRequest())
        {
            context.Response.Redirect(context.RedirectUri);
        }
        else
        {
            context.Response.Headers.Location = context.RedirectUri;
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        }
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.HttpContext.IsBrowserRequest())
        {
            context.Response.Redirect(context.RedirectUri);
        }
        else
        {
            context.Response.Headers.Location = context.RedirectUri;
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        }
        return Task.CompletedTask;
    };
});

var oidConfiguration = builder.Configuration.GetSection("OpenIddictConfiguration").Get<AppOpenIddictConfiguration>();

// 2️⃣ Configura OpenIddict
builder.Services.AddOpenIddict()
    .AddCore(opt =>
    {
        opt.UseEntityFrameworkCore()
           .UseDbContext<ApplicationDbContext>()
           .ReplaceDefaultEntities<OpenIddictApplication, OpenIddictAuthorization, OpenIddictScope, OpenIddictToken, string>();
    })
    .AddServer(opt =>
    {
        opt.SetTokenEndpointUris(DoLogin.ApiPath);
        opt.SetAuthorizationEndpointUris("api/identity/authorize");
        opt.SetEndSessionEndpointUris(Logout.ApiPath);

        // === FLUSSI CONSENTITI ===
        opt.AllowPasswordFlow();
        opt.AllowClientCredentialsFlow();
        opt.AllowAuthorizationCodeFlow();
        opt.AllowRefreshTokenFlow();

        // === AGGIUNTA CUSTOM GRANT TYPE ===
        foreach (var field in typeof(CustomGrants).GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (field.FieldType == typeof(string))
            {
                var value = field.IsLiteral
                    ? field.GetRawConstantValue()
                    : field.IsInitOnly
                        ? field.GetValue(null)
                        : null;
                if (value != null && value is string customGrant)
                {
                    opt.AllowCustomFlow(customGrant);
                }
            }
        }

        // === TOKEN FORMATO REFERENCE ===
        opt.UseReferenceAccessTokens();     // <--- token revocabili
        opt.UseReferenceRefreshTokens();    // <--- refresh token referenziati

        // === SCOPES ===
        opt.RegisterScopes(ApplicationScopes.GetAllScopes());

        // === CLIENT RISERVATI ===
        opt.AcceptAnonymousClients(); // mantieni se hai SPA native

        var isSecure = false;

        if (builder.Environment.IsDevelopment() || oidConfiguration == null)
        {
            opt.AddDevelopmentEncryptionCertificate();
            opt.AddDevelopmentSigningCertificate();
        }
        else
        {
            isSecure = oidConfiguration.IsSecure;
            oidConfiguration.Configure(opt);
        }

        var aspBuilder = opt.UseAspNetCore()
            .EnableTokenEndpointPassthrough()
            .EnableAuthorizationEndpointPassthrough()
            .EnableEndSessionEndpointPassthrough();
        if (!isSecure)
        {
            aspBuilder.DisableTransportSecurityRequirement();
        }
    })
    .AddValidation(opt =>
    {
        opt.UseLocalServer();
        opt.UseSystemNetHttp();
        opt.UseAspNetCore();
    });

builder.Services.AddValidatorsFromAssemblies([thisAssembly, clientFeatureAssembly, clientWebAssembly], includeInternalTypes: true);

builder.Services.AddAuthorization(options =>
{
    foreach (var document in OpenApiDocumentNames.Documents)
    {
        options.AddPolicy($"OpenApiDocument:{document.Name}", policy =>
        {
            policy.RequireAssertion(context => OpenApiDocumentNames.CanAccess(context.User, document.Name));
        });
    }

    options.AddPolicy("OpenApiDocument", policy =>
    {
        policy.RequireAssertion(context =>
        {
            var httpContext = context.Resource as HttpContext;
            var documentName = httpContext?.Request.RouteValues["documentName"]?.ToString();

            return OpenApiDocumentNames.CanAccess(context.User, documentName);
        });
    });
});

builder.Services.AddCascadingAuthenticationState();

var applicationConnection = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Configure the DefaultConnection database connection string.");

builder.Services.AddDbContextFactory<ApplicationDbContext>((sp, options) =>
{
    options.UseSqlServer(applicationConnection).AddInterceptors(sp.GetServices<IInterceptor>());
    options.UseOpenIddict<OpenIddictApplication, OpenIddictAuthorization, OpenIddictScope, OpenIddictToken, string>();
}, ServiceLifetime.Scoped);

builder.Services.AddServerFeatureBehavior<FluentValidationFeatureBehavior>();
builder.Services.AddStarterProjectWebServices();
ServerWebFeatures.AddFeatures(builder.Services, features =>
{
    features.SetDefaultDb<ApplicationDbContext>(applicationConnection);
    features.AddAssemblies(
        clientFeatureAssembly,
        thisAssembly,
        typeof(BlazorFeaturesToolsServerAssemblyMarker).Assembly,
        typeof(BlazorFeaturesToolsServerWebAssemblyMarker).Assembly);
    features.AddAssemblyContaining<EntityFrameworkDurableOperationStartupOptions>();
    features.AddAssemblyContaining<HangfireDurableOperationStartupOptions>();
    features.OptionsConfigurator = options =>
    {
        switch (options)
        {
            case EntityFrameworkDurableOperationStartupOptions entityFramework:
                entityFramework.Enabled = true;
                break;
            case HangfireDurableOperationStartupOptions hangfire:
                hangfire.Enabled = true;
                hangfire.RunWorker = true;
                break;
        }
    };
});

builder.Services.TryAddEnumerable(ServiceDescriptor.Scoped<IFeatureCallerContextEnricher, FeatureContextEnricher>());
builder.Services.AddScoped<ClaimsEnricher>();
builder.Services.AddScoped<CustomAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(x => x.GetRequiredService<CustomAuthStateProvider>());
builder.Services.AddScoped<CustomAuthenticationMiddleware>();
builder.Services.AddScoped<IInterceptor, DbContextIdentifierInterceptor>();
builder.Services.AddScoped<IInterceptor, DbContextAuditInterceptor>();

if (proxyEnabled)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders =
            ForwardedHeaders.XForwardedFor |
            ForwardedHeaders.XForwardedProto |
            ForwardedHeaders.XForwardedHost;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });
}

builder.Services.AddMemoryCache();

foreach (var document in OpenApiDocumentNames.Documents)
{
    builder.Services.AddOpenApi(document.Name, options =>
    {
        options.ConfigureStarterProjectOpenApi(document.Name);
    });
}

builder.Services.AddHttpClient();

var externalServices = builder.Configuration.GetSection("ExternalServices").GetChildren().ToList();
if (externalServices.Count > 0)
{
    var clientCredentialsBuilder = builder.Services.AddClientCredentialsTokenManagement();

    if (builder.Environment.IsDevelopment())
    {
        builder.Services.AddHttpClient(ClientCredentialsTokenManagementDefaults.BackChannelHttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
            });
    }

    foreach (var oauthService in externalServices)
    {
        var settings = oauthService.Get<AppOAuth2Options>()!;
        clientCredentialsBuilder = clientCredentialsBuilder.AddClient(oauthService.Key, client =>
        {
            client.TokenEndpoint = new Uri(settings.TokenEndpoint);
            client.ClientId = ClientId.Parse(settings.ClientId);
            client.ClientSecret = ClientSecret.Parse(settings.ClientSecret);
            client.Scope = Scope.Parse(settings.Scope);
        });
        var httpClientBuilder = builder.Services.AddHttpClient(oauthService.Key, client =>
        {
            client.BaseAddress = new Uri(settings.BaseAddress);
        });

        if (builder.Environment.IsDevelopment())
        {
            httpClientBuilder = httpClientBuilder.ConfigurePrimaryHttpMessageHandler(() =>
            {
                return new HttpClientHandler()
                {
                    ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
                };
            });
        }

        httpClientBuilder = httpClientBuilder.AddClientCredentialsTokenHandler(ClientCredentialsClientName.Parse(oauthService.Key));
    }
}

var app = builder.Build();

if (proxyEnabled)
{
    app.UseForwardedHeaders();
}

app.UseMiddleware<ExceptionMiddleware>();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.MapOpenApi().RequireAuthorization("OpenApiDocument");

foreach (var document in OpenApiDocumentNames.Documents)
{
    app.MapScalarApiReference(document.ScalarRoute, options =>
    {
        options.WithTitle(document.Title)
            .AddDocument(document.Name, document.Title);
    }).RequireAuthorization($"OpenApiDocument:{document.Name}");
}

await app.InitDb();

app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("en-US"),
    SupportedCultures = ApplicationConstants.SupportedCultures,
    SupportedUICultures = ApplicationConstants.SupportedCultures,
    RequestCultureProviders = [new HybridRequestCultureProvider()]
});

app.UseWebSockets();
app.UseRouting();

app.UseMiddleware<QueryParameterTokenMiddleware>();
app.UseAuthentication();
app.UseMiddleware<CustomAuthenticationMiddleware>();
app.UseAuthorization();

app.UseAntiforgery();
app.UseMiddleware<CustomAntiforgeryValidation>();

app.UseHangfireDashboard();

//app.MapGet("/api/addRole", async (RoleManager<IdentityRole> roleManager) =>
//{
//    var role = new IdentityRole();
//    role.Name = "Operatore";
//    role.NormalizedName = "OPERATORE";

//    var result = await roleManager.CreateAsync(role);

//    if (result.Succeeded) return Results.Ok();

//    return Results.BadRequest();
//});


//app.MapGet("/api/addUserRole", async (UserManager<User> userManager) =>
//{
//    //var user = new User();
//    var user = await userManager.FindByEmailAsync("test@test.test");

//    var result = await userManager.AddToRoleAsync(user, "Operatore");

//    if (result.Succeeded) return Results.Ok();

//    return Results.BadRequest();
//});

app.UseFeatures();

app.MapDurableOperationEndpoints().RequireAuthorization();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(clientWebAssembly);

app.Run();
