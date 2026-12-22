using System.Net.Http.Headers;

namespace ApexPost.Branch.Services;

/// <summary>
/// Adds the signed-in user's JWT to every request the typed client sends. The token lives in this object only, in
/// memory: it is never written to the device, logged or shown.
/// </summary>
internal sealed class BearerTokenHandler() : DelegatingHandler(new HttpClientHandler())
{
    public string? Token { get; set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (Token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
