using ApexPost.Admin.Hosting;
using ApexPost.Observability;

var builder = WebApplication.CreateBuilder(args);

// The same logging, masking and telemetry as the API and the counter web app (OBSERVABILITY.md). HttpClient calls to the
// API carry the W3C traceparent header, so one trace runs from the admin panel through the API to SQL Server.
builder.AddApexPostObservability("ApexPost.Admin");
builder.Services.AddApexPostAdmin();

var app = builder.Build();
app.UseApexPostAdmin();
await app.RunAsync();

/// <summary>The admin panel entry point. Public so integration tests can host it with WebApplicationFactory.</summary>
public partial class Program
{
    /// <summary>Only the generated entry point creates it.</summary>
    protected Program()
    {
    }
}
