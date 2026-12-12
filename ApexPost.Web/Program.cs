using ApexPost.Infrastructure.Persistence;
using ApexPost.Observability;
using ApexPost.Web.Configuration;

var builder = WebApplication.CreateBuilder(args);

// Week 6 (A5): Serilog, masking, enrichers and OpenTelemetry. See OBSERVABILITY.md.
builder.AddApexPostObservability("ApexPost.Web");

builder.Services
    .AddApexPostOptions()
    .AddApexPostMvc()
    .AddApexPostSecurity()
    .AddApexPostRateLimiting()
    .AddApexPostApplication()
    .AddSqlServerPersistence();

var app = builder.Build();

app.UseApexPostPipeline();
app.MapApexPostEndpoints();

app.Run();

public partial class Program { }
