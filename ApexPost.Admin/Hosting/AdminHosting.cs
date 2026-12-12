using System.ComponentModel.DataAnnotations;
using ApexPost.Admin.Api;
using ApexPost.Admin.Auth;
using ApexPost.Admin.Components;
using ApexPost.Observability;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Options;

namespace ApexPost.Admin.Hosting;

/// <summary>Where the ApexPost API is, from the <c>ApexPostApi</c> configuration section.</summary>
public sealed class ApexPostApiOptions
{
    public const string Section = "ApexPostApi";

    /// <summary>The API's base address, such as https://localhost:7180/. HTTPS only: the requests carry bearer tokens.</summary>
    [Required]
    public Uri? BaseUrl { get; set; }

    /// <summary>How long one API call may take before the panel reports the API as unavailable.</summary>
    [Range(1, 120)]
    public int TimeoutSeconds { get; set; } = 15;
}

internal static class AdminHosting
{
    public static IServiceCollection AddApexPostAdmin(this IServiceCollection services)
    {
        services.AddRazorComponents().AddInteractiveServerComponents();

        services.AddOptions<ApexPostApiOptions>()
            .BindConfiguration(ApexPostApiOptions.Section)
            .ValidateDataAnnotations()
            .Validate(options => options.BaseUrl?.Scheme == Uri.UriSchemeHttps, "ApexPostApi:BaseUrl must be an https:// address.")
            .ValidateOnStart();

        // One named client for the API. A typed ApexPostClient is made per call around it, with the signed-in user's
        // token, so a token never sits in a shared HttpClient (AdminApi).
        services.AddHttpClient(AdminApi.ClientName, (provider, client) =>
        {
            var options = provider.GetRequiredService<IOptions<ApexPostApiOptions>>().Value;
            client.BaseAddress = options.BaseUrl;
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });
        services.AddScoped<AdminApi>();
        services.AddScoped<AdminSignIn>();
        services.AddSingleton(TimeProvider.System);

        // The browser holds only an encrypted, HttpOnly cookie. The API's JWT is inside it, never in browser storage
        // or JavaScript. The cookie ends when the token ends, and is never extended (no sliding expiry).
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "__Host-ApexPostAdmin";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.Path = "/";
                options.LoginPath = "/login";
                options.AccessDeniedPath = "/access-denied";
                options.SlidingExpiration = false;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.Events.OnValidatePrincipal = AdminSession.RejectExpiredAsync;
            });
        services.AddAuthorizationBuilder()
            .AddPolicy(AdminPolicies.SignedIn, policy => policy.RequireRole(AdminRoles.Admin, AdminRoles.Auditor))
            .AddPolicy(AdminPolicies.CanEdit, policy => policy.RequireRole(AdminRoles.Admin));
        services.AddCascadingAuthenticationState();
        services.AddScoped<AuthenticationStateProvider, TokenExpiryAuthenticationStateProvider>();
        return services;
    }

    public static WebApplication UseApexPostAdmin(this WebApplication app)
    {
        app.UseApexPostCorrelationId();
        app.UseAdminSecurityHeaders();
        app.UseApexPostRequestLogging();
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Error", createScopeForErrors: true);
            app.UseHsts();
        }

        app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

        // DEBUGGING-LOG investigation (Week 6): the status page is for page navigations only. Re-executing a refused
        // POST, such as a sign-out with a missing antiforgery token (400), ran the antiforgery check a second time on
        // the already-rejected form, which threw, so the user got an exception page instead of 400.
        app.Use((context, next) =>
        {
            if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method)
                && context.Features.Get<Microsoft.AspNetCore.Diagnostics.IStatusCodePagesFeature>() is { } statusPages)
            {
                statusPages.Enabled = false;
            }

            return next(context);
        });
        app.UseHttpsRedirection();
        app.UseAuthentication();
        app.UseApexPostUserLogContext();
        app.UseAuthorization();
        app.UseAntiforgery();

        app.MapStaticAssets();
        app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
        app.MapAdminSignOut();
        return app;
    }

    /// <summary>
    /// Security headers for the panel's pages. The CSP allows only the app's own scripts, styles and SignalR
    /// connection, so an injected script or style from anywhere else does not run.
    /// </summary>
    private static WebApplication UseAdminSecurityHeaders(this WebApplication app)
    {
        app.Use((context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.XContentTypeOptions = "nosniff";
                headers.XFrameOptions = "DENY";
                headers["Referrer-Policy"] = "no-referrer";
                headers.ContentSecurityPolicy =
                    "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; connect-src 'self'; " +
                    "font-src 'self'; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
                return Task.CompletedTask;
            });
            return next(context);
        });
        return app;
    }
}
