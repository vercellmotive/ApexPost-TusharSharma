using System.Diagnostics.Metrics;

namespace ApexPost.Api.Hosting;

/// <summary>Week 6 (A5): the API's own metrics. Exported with every other "ApexPost.*" meter.</summary>
internal static class ApiTelemetry
{
    public const string Name = "ApexPost.Api";

    private static readonly Meter Meter = new(Name, "1.0");

    /// <summary>Staff sign-in attempts, tagged with the outcome (succeeded, refused, forbidden). Never the email.</summary>
    public static readonly Counter<long> SignInAttempts =
        Meter.CreateCounter<long>("apexpost.signin.attempts", unit: "{attempt}", description: "Staff sign-in attempts, by outcome.");

    public static void SignIn(string outcome) => SignInAttempts.Add(1, new KeyValuePair<string, object?>("outcome", outcome));
}
