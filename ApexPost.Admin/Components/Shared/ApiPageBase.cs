using ApexPost.Admin.Api;
using Microsoft.AspNetCore.Components;

namespace ApexPost.Admin.Components.Shared;

/// <summary>
/// Base for pages that call the API. <see cref="Accept{T}"/> keeps the problem of a failed call for
/// <c>ProblemAlert</c> to show, and handles the one problem a page cannot show: an expired session, which sends the
/// user to sign in again and back to the same page afterwards.
/// </summary>
public abstract class ApiPageBase : ComponentBase
{
    [Inject]
    protected AdminApi Api { get; set; } = default!;

    [Inject]
    protected NavigationManager Navigation { get; set; } = default!;

    protected ApiProblem? Problem { get; set; }

    /// <summary>True when the call succeeded. Otherwise records its problem, and signs in again if the session expired.</summary>
    protected bool Accept<T>(ApiResult<T> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.Succeeded)
        {
            Problem = null;
            return true;
        }

        Problem = result.Problem;
        if (result.Problem.Kind == ApiProblemKind.SessionExpired)
        {
            SignInAgain();
        }

        return false;
    }

    protected void SignInAgain()
    {
        var returnUrl = "/" + Navigation.ToBaseRelativePath(Navigation.Uri);
        Navigation.NavigateTo($"login?reason=expired&ReturnUrl={Uri.EscapeDataString(returnUrl)}", forceLoad: true);
    }
}
