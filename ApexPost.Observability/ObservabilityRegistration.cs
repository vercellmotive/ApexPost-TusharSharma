using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using Serilog.Context;
using Serilog.Events;
using Serilog.Sinks.OpenTelemetry;

namespace ApexPost.Observability;

/// <summary>
/// One call per app sets up logging and telemetry the same way everywhere (OBSERVABILITY.md):
/// Serilog from the <c>Serilog</c> configuration section (levels, overrides, console and rolling file sinks), the
/// enrichers and the masking that configuration cannot remove, and OpenTelemetry traces and metrics. With
/// <c>OpenTelemetry:OtlpEndpoint</c> set, logs, traces and metrics are also exported over OTLP, for example to the
/// .NET Aspire dashboard, where one trace id links the log lines of every app a request went through.
/// </summary>
public static class ObservabilityRegistration
{
    /// <summary>The OTLP endpoint setting, such as http://localhost:4317. Unset, nothing is exported.</summary>
    public const string OtlpEndpointSetting = "OpenTelemetry:OtlpEndpoint";

    /// <summary>Every ApexPost ActivitySource and Meter starts with this, such as ApexPost.Tracking.</summary>
    public const string ApexPostSources = "ApexPost.*";

    /// <summary>The service.version resource attribute of every log, trace and metric.</summary>
    public const string ServiceVersion = "week6";

    public static WebApplicationBuilder AddApexPostObservability(this WebApplicationBuilder builder, string serviceName)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var configuration = builder.Configuration;
        var otlpEndpoint = configuration[OtlpEndpointSetting];
        var exportOtlp = Uri.TryCreate(otlpEndpoint, UriKind.Absolute, out var otlp);

        // Serilog's console sink replaces the default console provider, so each line is written once. Providers added
        // after this (tests add capturing ones) still receive every event, through writeToProviders.
        builder.Logging.ClearProviders();

        // writeToProviders keeps other ILoggerProviders (tests add capturing ones) receiving events as well.
        // preserveStaticLogger: each host keeps its own logger instead of replacing the process-wide Log.Logger, so
        // two hosts in one process (the integration tests) never write into each other's sinks.
        builder.Services.AddSerilog(
            (services, logger) => ConfigureLogger(logger, configuration, services, serviceName, exportOtlp ? otlp : null),
            preserveStaticLogger: true,
            writeToProviders: true);

        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName, serviceVersion: ServiceVersion, serviceInstanceId: Environment.MachineName))
            .WithTracing(tracing =>
            {
                tracing
                    .AddSource(ApexPostSources)
                    .AddAspNetCoreInstrumentation(options =>
                    {
                        options.RecordException = true;
                        options.Filter = context => !IsNoise(context.Request.Path);
                    })
                    .AddHttpClientInstrumentation(options => options.RecordException = true)
                    .AddSqlClientInstrumentation();
                if (exportOtlp)
                {
                    tracing.AddOtlpExporter(options => options.Endpoint = otlp!);
                }
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddMeter(ApexPostSources)
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation();
                if (exportOtlp)
                {
                    metrics.AddOtlpExporter(options => options.Endpoint = otlp!);
                }
            });
        return builder;
    }

    /// <summary>The logger every app gets. Public so tests can build exactly the same pipeline.</summary>
    public static LoggerConfiguration ConfigureLogger(
        LoggerConfiguration logger,
        IConfiguration configuration,
        IServiceProvider? services,
        string serviceName,
        Uri? otlpEndpoint = null)
    {
        ArgumentNullException.ThrowIfNull(logger);
        logger.ReadFrom.Configuration(configuration);
        if (services is not null)
        {
            // Sinks registered as ILogEventSink in DI, such as a test's capturing sink.
            logger.ReadFrom.Services(services);
        }

        logger
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Application", serviceName)
            .Destructure.With<SensitiveDataDestructuringPolicy>()

            // Last, so it sees what every other enricher added.
            .Enrich.With<SensitiveDataMaskingEnricher>();

        if (otlpEndpoint is not null)
        {
            logger.WriteTo.OpenTelemetry(options =>
            {
                options.Endpoint = otlpEndpoint.ToString();
                options.Protocol = OtlpProtocol.Grpc;
                // The same resource as the traces and metrics (see AddService above), so a viewer such as the Aspire
                // dashboard shows one resource per app with its logs, traces and metrics together, not two replicas.
                options.ResourceAttributes = new Dictionary<string, object>
                {
                    ["service.name"] = serviceName,
                    ["service.version"] = ServiceVersion,
                    ["service.instance.id"] = Environment.MachineName,
                };
            });
        }

        return logger;
    }

    /// <summary>
    /// Adds the correlation id to the log context and the response. Call it first, before the exception handler, so
    /// error logs carry it too.
    /// </summary>
    public static WebApplication UseApexPostCorrelationId(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.UseMiddleware<CorrelationIdMiddleware>();
        return app;
    }

    /// <summary>
    /// One structured log event per request (UseSerilogRequestLogging), with the user id and role, the correlation id
    /// and the trace id. Call it after the correlation id and before routing.
    /// </summary>
    public static WebApplication UseApexPostRequestLogging(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        // This host's logger, not the static Log.Logger the middleware would otherwise use.
        var hostLogger = app.Services.GetRequiredService<Serilog.ILogger>();
        app.UseSerilogRequestLogging(options =>
        {
            options.Logger = hostLogger;
            options.MessageTemplate = "HTTP {RequestMethod:l} {RequestPath:l} responded {StatusCode} in {Elapsed:0.0} ms";
            options.GetLevel = RequestLevel;
            options.EnrichDiagnosticContext = (diagnostics, context) =>
            {
                diagnostics.Set("UserId", UserId(context.User));
                diagnostics.Set("UserRole", Roles(context.User));
                if (context.Items[CorrelationIdMiddleware.ItemKey] is string correlationId)
                {
                    diagnostics.Set("CorrelationId", correlationId);
                }

                if (context.GetEndpoint()?.DisplayName is { } endpoint)
                {
                    diagnostics.Set("Endpoint", endpoint);
                }
            };
        });
        return app;
    }

    /// <summary>
    /// Adds the signed-in user's id and role to every log event of the request. Call it after UseAuthentication.
    /// Only ids are logged (a staff id such as STF001 or a courier id), never a name or email.
    /// </summary>
    public static WebApplication UseApexPostUserLogContext(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.Use(async (context, next) =>
        {
            using (LogContext.PushProperty("UserId", UserId(context.User)))
            using (LogContext.PushProperty("UserRole", Roles(context.User)))
            {
                await next(context);
            }
        });
        return app;
    }

    // Errors for failed requests, Verbose for static files and SignalR traffic, Information for the rest.
    internal static LogEventLevel RequestLevel(HttpContext context, double elapsedMilliseconds, Exception? exception)
    {
        if (exception is not null || context.Response.StatusCode >= StatusCodes.Status500InternalServerError)
        {
            return LogEventLevel.Error;
        }

        return IsNoise(context.Request.Path) ? LogEventLevel.Verbose : LogEventLevel.Information;
    }

    internal static string UserId(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true
            ? user.FindFirst("sub")?.Value ?? user.FindFirst("StaffId")?.Value ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "unknown"
            : "anonymous";

    internal static string Roles(ClaimsPrincipal user) =>
        string.Join(",", user.Claims.Where(claim => claim.Type is "role" or "Role" or ClaimTypes.Role).Select(claim => claim.Value).Distinct());

    // Static files, Blazor's framework files and its SignalR circuit traffic: they would drown the useful requests.
    private static bool IsNoise(PathString path) =>
        path.StartsWithSegments("/_framework") || path.StartsWithSegments("/_blazor") || path.StartsWithSegments("/_content")
        || path.StartsWithSegments("/lib") || path.StartsWithSegments("/css") || path.StartsWithSegments("/js") || path.StartsWithSegments("/favicon.ico");
}

/// <summary>
/// The correlation id of a request: the caller's X-Correlation-Id when it is a safe value (letters, digits, - and _,
/// up to 64 characters), otherwise the W3C trace id, so the id in the logs, the response header and the trace view
/// are the same.
/// </summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-Id";
    public const string ItemKey = "CorrelationId";

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var supplied = context.Request.Headers[HeaderName].ToString();
        var correlationId = IsSafe(supplied) ? supplied : Activity.Current?.TraceId.ToHexString() ?? context.TraceIdentifier;
        context.Items[ItemKey] = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty(ItemKey, correlationId))
        {
            await next(context);
        }
    }

    internal static bool IsSafe(string value) =>
        value.Length is > 0 and <= 64 && value.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');
}
