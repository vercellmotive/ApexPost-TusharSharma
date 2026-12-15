namespace ApexPost.Api.Security;

/// <summary>
/// SEC-05 (Week 6): response headers that stop a browser from misusing an API response. Until Week 6 the API sent
/// none of them (the Week 3 web app already had its own); see SECURITY-FINDINGS.md. They are added just
/// before the response starts, so error responses written by the exception handler, the bearer handler and the rate
/// limiter get them too.
/// </summary>
internal static class SecurityHeaders
{
    /// <summary>An API returns data, never pages: nothing may load, run or frame it.</summary>
    public const string ApiContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";

    public static WebApplication UseApexPostSecurityHeaders(this WebApplication app)
    {
        app.Use((context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                Apply(context);
                return Task.CompletedTask;
            });
            return next(context);
        });
        return app;
    }

    internal static void Apply(HttpContext context)
    {
        var headers = context.Response.Headers;

        // A JSON body must never be sniffed into HTML or script.
        headers.XContentTypeOptions = "nosniff";
        headers["Referrer-Policy"] = "no-referrer";
        headers.XFrameOptions = "DENY";

        // Swagger UI (Development only) is a page with its own scripts and styles, so it keeps the browser default.
        if (!context.Request.Path.StartsWithSegments("/swagger"))
        {
            headers.ContentSecurityPolicy = ApiContentSecurityPolicy;
        }

        // Shipment responses carry recipient names, phones and addresses. No browser or proxy cache may keep them.
        if (context.Request.Path.StartsWithSegments("/api") && !headers.ContainsKey("Cache-Control"))
        {
            headers.CacheControl = "no-store";
        }
    }
}
