using ApexPost.Api.Hosting;
using ApexPost.Api.Security;
using ApexPost.Observability;
using Microsoft.AspNetCore.Rewrite;

var builder = WebApplication.CreateBuilder(args);

// Week 6 (A5): Serilog, masking, enrichers and OpenTelemetry. See OBSERVABILITY.md.
builder.AddApexPostObservability("ApexPost.Api");
builder.Services.AddApexPostApi(builder.Configuration);

var app = builder.Build();

// The correlation id first, so every log line of the request carries it, errors included.
app.UseApexPostCorrelationId();

// So every response gets the headers, including errors written further down the pipeline (SEC-05).
app.UseApexPostSecurityHeaders();

// One structured event per request, with the status, time, user id and role.
app.UseApexPostRequestLogging();

app.UseExceptionHandler();

// Errors without a body, such as 404 for an unknown route or 405, also get ProblemDetails.
app.UseStatusCodePages();

// HTTPS everywhere, and HSTS outside Development. Bearer tokens and API keys must never cross plain HTTP.
app.UseApexPostTransportSecurity();

// Part B clients call /api/shipments without a version. Those URLs keep working as v1, so v1 changes nothing for them.
app.UseRewriter(new RewriteOptions().AddRewrite("^api/shipments(.*)$", "api/v1/shipments$1", skipRemainingRules: true));

if (app.Environment.IsDevelopment())
{
    // The documents and Swagger UI exist only on a developer's machine. Hiding them elsewhere is not security:
    // every endpoint is protected the same way whether or not it is documented.
    app.MapOpenApi().AllowAnonymous();
    app.UseSwaggerUI(options =>
    {
        // SEC-02 (Week 6): EnablePersistAuthorization() was removed. It kept the bearer token in the browser's
        // localStorage, where any script on the origin can read it and it outlives the browser session. The token now
        // lives only in the page's memory, so a refresh means pasting it again.
        options.RoutePrefix = "swagger";
        options.DocumentTitle = "ApexPost Logistics API";
        foreach (var (documentName, label, _) in ApiVersions.Documents)
        {
            options.SwaggerEndpoint($"/openapi/{documentName}.json", label);
        }
    });
}

// Before authentication, so a flood of bad tokens or keys is turned away cheaply.
app.UseRateLimiter();
app.UseAuthentication();
app.UseApexPostUserLogContext();
app.UseAuthorization();

app.MapControllers();
app.MapPartnerEndpoints();
app.MapDevelopmentTokens();

await app.RunAsync();

/// <summary>The API entry point. Public so integration tests can host it with WebApplicationFactory.</summary>
public partial class Program
{
    /// <summary>Only the generated entry point creates it.</summary>
    protected Program()
    {
    }
}
