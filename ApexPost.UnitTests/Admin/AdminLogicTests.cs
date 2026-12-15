extern alias admin;
using System.Globalization;
using System.Net;
using System.Security.Claims;
using System.Text;
using ApexPost.Client;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using AdminClaims = admin::ApexPost.Admin.Auth.AdminClaims;
using AdminSession = admin::ApexPost.Admin.Auth.AdminSession;
using AdminSignIn = admin::ApexPost.Admin.Auth.AdminSignIn;
using ApiErrorMapper = admin::ApexPost.Admin.Api.ApiErrorMapper;
using ApiProblemKind = admin::ApexPost.Admin.Api.ApiProblemKind;
using ApiValidationErrors = admin::ApexPost.Admin.Components.Shared.ApiValidationErrors;
using Display = admin::ApexPost.Admin.Forms.Display;
using ReturnUrls = admin::ApexPost.Admin.Auth.ReturnUrls;
using ShipmentForm = admin::ApexPost.Admin.Forms.ShipmentForm;
using TokenExpiryAuthenticationStateProvider = admin::ApexPost.Admin.Auth.TokenExpiryAuthenticationStateProvider;

namespace ApexPost.UnitTests.Admin;

/// <summary>Part B: the admin panel's rules that need no rendering.</summary>
public sealed class AdminLogicTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private static ClaimsPrincipal User(DateTimeOffset? expires, string? token = "token")
    {
        var claims = new List<Claim> { new(ClaimTypes.Name, "Ada") };
        if (token is not null)
        {
            claims.Add(new Claim(AdminClaims.AccessToken, token));
        }

        if (expires is { } value)
        {
            claims.Add(new Claim(AdminClaims.ExpiresAt, value.ToString("O", CultureInfo.InvariantCulture)));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Cookies"));
    }

    // Return URLs: the login page must never send a user to another site (open redirect).

    [Theory]
    [InlineData("/", true)]
    [InlineData("/shipments?status=Created", true)]
    [InlineData("/shipments/APX-10000001", true)]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("https://evil.example", false)]
    [InlineData("//evil.example", false)]
    [InlineData("/\\evil.example", false)]
    [InlineData("shipments", false)]
    [InlineData("/redirect?to=https://evil.example", false)]
    [InlineData("/\r\nSet-Cookie: x=1", false)]
    public void IsLocal_ReturnUrl_AcceptsOnlyPathsOfThisApp(string? url, bool expected)
    {
        // Act
        var local = ReturnUrls.IsLocal(url);

        // Assert
        Assert.Equal(expected, local);
    }

    [Fact]
    public void Safe_ExternalUrl_FallsBackToHome()
    {
        // Act
        var target = ReturnUrls.Safe("https://evil.example/phish");

        // Assert
        Assert.Equal("/", target);
    }

    // Session expiry.

    [Fact]
    public void IsActive_TokenNotExpired_IsTrue()
    {
        // Act
        var active = AdminSession.IsActive(User(Now.AddMinutes(1)), Now);

        // Assert
        Assert.True(active);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void IsActive_TokenExpiredOrExpiringNow_IsFalse(int minutes)
    {
        // Act
        var active = AdminSession.IsActive(User(Now.AddMinutes(minutes)), Now);

        // Assert
        Assert.False(active);
    }

    [Fact]
    public void IsActive_NoTokenOrNoExpiry_IsFalse()
    {
        // Act
        var noToken = AdminSession.IsActive(User(Now.AddMinutes(10), token: null), Now);
        var noExpiry = AdminSession.IsActive(User(expires: null), Now);
        var anonymous = AdminSession.IsActive(new ClaimsPrincipal(new ClaimsIdentity()), Now);

        // Assert
        Assert.False(noToken);
        Assert.False(noExpiry);
        Assert.False(anonymous);
    }

    [Fact]
    public async Task Revalidation_TokenExpiredDuringTheCircuit_EndsTheSessionAndSaysWhy()
    {
        // Arrange
        var clock = new FakeTimeProvider(Now);
        using var provider = new TokenExpiryAuthenticationStateProvider(NullLoggerFactory.Instance, clock);
        var state = new AuthenticationState(User(Now.AddMinutes(5)));
        var validate = typeof(TokenExpiryAuthenticationStateProvider).GetMethod("ValidateAuthenticationStateAsync", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;

        // Act
        var before = await (Task<bool>)validate.Invoke(provider, [state, CancellationToken.None])!;
        clock.Advance(TimeSpan.FromMinutes(6));
        var after = await (Task<bool>)validate.Invoke(provider, [state, CancellationToken.None])!;

        // Assert
        Assert.True(before);
        Assert.False(after);
        Assert.True(provider.SessionExpired);
    }

    // Sign-in: the cookie principal.

    [Fact]
    public void CreatePrincipal_SignInResponse_HoldsStaffIdRoleTokenAndExpiry()
    {
        // Arrange
        var payload = Convert.ToBase64String(Encoding.UTF8.GetBytes("{\"sub\":\"STF015\",\"role\":\"Admin\"}")).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var response = new SignInResponse
        {
            AccessToken = $"eyJhbGciOiJIUzI1NiJ9.{payload}.signature",
            TokenType = "Bearer",
            ExpiresAtUtc = Now.AddMinutes(30),
            Roles = ["Admin"],
            DisplayName = "Olive Ford",
        };

        // Act
        var principal = AdminSignIn.CreatePrincipal(response);
        var cookie = AdminSignIn.CookieProperties(principal);

        // Assert
        Assert.Equal("STF015", principal.FindFirstValue(AdminClaims.StaffId));
        Assert.Equal("Olive Ford", principal.Identity!.Name);
        Assert.True(principal.IsInRole("Admin"));
        Assert.Equal(response.AccessToken, AdminSession.AccessToken(principal));
        Assert.Equal(Now.AddMinutes(30), AdminSession.ExpiresAt(principal));
        Assert.Equal(Now.AddMinutes(30), cookie.ExpiresUtc);
        Assert.False(cookie.AllowRefresh);
    }

    [Theory]
    [InlineData("not-a-jwt")]
    [InlineData("a.!!!.c")]
    [InlineData("a.e30.c")]
    public void ReadSubject_MalformedOrNoSub_IsNull(string jwt)
    {
        // Act
        var subject = AdminSignIn.ReadSubject(jwt);

        // Assert
        Assert.Null(subject);
    }

    // API errors.

    [Fact]
    public void TryMap_ValidationProblem_KeepsFieldErrorsAndTraceId()
    {
        // Arrange
        var problem = new ValidationProblemDetails
        {
            Title = "One or more validation errors occurred.",
            Errors = new Dictionary<string, ICollection<string>> { ["recipientPhone"] = ["Bad phone."] },
            AdditionalProperties = new Dictionary<string, object> { ["traceId"] = "00-abc-01" },
        };
        var exception = new ApexPostApiException<ValidationProblemDetails>("400", 400, null, new Dictionary<string, IEnumerable<string>>(), problem, null);

        // Act
        var mapped = ApiErrorMapper.TryMap(exception, CancellationToken.None, out var result);

        // Assert
        Assert.True(mapped);
        Assert.Equal(ApiProblemKind.Validation, result!.Kind);
        Assert.Equal(["Bad phone."], result.FieldErrors["RECIPIENTPHONE"]);
        Assert.Equal("00-abc-01", result.TraceId);
    }

    [Theory]
    [InlineData(401, ApiProblemKind.SessionExpired)]
    [InlineData(403, ApiProblemKind.Forbidden)]
    [InlineData(404, ApiProblemKind.NotFound)]
    [InlineData(409, ApiProblemKind.Conflict)]
    [InlineData(429, ApiProblemKind.TooManyRequests)]
    [InlineData(500, ApiProblemKind.ServerError)]
    [InlineData(418, ApiProblemKind.Unexpected)]
    public void TryMap_ProblemDetailsStatus_GivesItsKind(int status, ApiProblemKind expected)
    {
        // Arrange
        var exception = new ApexPostApiException<ProblemDetails>("error", status, null, new Dictionary<string, IEnumerable<string>>(), new ProblemDetails { Title = "Title", Detail = "Detail" }, null);

        // Act
        ApiErrorMapper.TryMap(exception, CancellationToken.None, out var result);

        // Assert
        Assert.Equal(expected, result!.Kind);
        Assert.Equal("Detail", result.Detail);
    }

    [Fact]
    public void TryMap_ConnectionFailureOrTimeout_IsUnavailable()
    {
        // Act
        ApiErrorMapper.TryMap(new HttpRequestException("refused"), CancellationToken.None, out var refused);
        ApiErrorMapper.TryMap(new TaskCanceledException("timeout"), CancellationToken.None, out var timedOut);

        // Assert
        Assert.Equal(ApiProblemKind.Unavailable, refused!.Kind);
        Assert.Equal(ApiProblemKind.Unavailable, timedOut!.Kind);
    }

    [Fact]
    public void TryMap_CancelledByTheCaller_IsNotAnApiProblem()
    {
        // Arrange
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        // Act
        var mapped = ApiErrorMapper.TryMap(new TaskCanceledException(), cancelled.Token, out _);
        var other = ApiErrorMapper.TryMap(new InvalidOperationException(), CancellationToken.None, out _);

        // Assert
        Assert.False(mapped);
        Assert.False(other);
    }

    // Matching API field names to form fields.

    [Theory]
    [InlineData("recipientPhone", "RecipientPhone")]
    [InlineData("TrackingNumber", "TrackingNumber")]
    [InlineData("request.weightKg", "WeightKg")]
    [InlineData("unknownField", "")]
    public void FieldFor_ApiFieldName_FindsTheFormField(string apiField, string expected)
    {
        // Arrange
        var form = new ShipmentForm();

        // Act
        var field = ApiValidationErrors.FieldFor(form, apiField);

        // Assert
        Assert.Equal(expected, field.FieldName);
    }

    // The form and what it sends.

    [Fact]
    public void ToCreateRequest_TypedValues_AreTrimmedAndCodesUpperCased()
    {
        // Arrange
        var form = new ShipmentForm
        {
            TrackingNumber = " apx-20261212 ",
            OriginBranchCode = "b001",
            RecipientName = " Wren Fictional ",
            RecipientPhone = "+61 2 5550 9876",
            RecipientAddress = "7 Sample Street",
            City = "Melbourne",
            WeightKg = 3.25m,
        };

        // Act
        var request = form.ToCreateRequest();

        // Assert
        Assert.Equal("APX-20261212", request.TrackingNumber);
        Assert.Equal("B001", request.OriginBranchCode);
        Assert.Equal("Wren Fictional", request.RecipientName);
        Assert.Equal(3.25, request.WeightKg);
    }

    [Fact]
    public void From_ShipmentResponse_FillsTheEditForm()
    {
        // Arrange
        var shipment = new ShipmentResponse
        {
            TrackingNumber = "APX-10000001",
            OriginBranchCode = "B001",
            Recipient = new RecipientResponse { Name = "Mia", Phone = "+61 2 5550 1234", Address = "12 Example Lane", City = "Sydney" },
            WeightKg = 2.5,
            Status = ShipmentStatus.Created,
        };

        // Act
        var form = ShipmentForm.From(shipment);
        var update = form.ToUpdateRequest();

        // Assert
        Assert.Equal(2.5m, form.WeightKg);
        Assert.Equal("Sydney", update.City);
        Assert.Equal(2.5, update.WeightKg);
    }

    [Theory]
    [InlineData(ShipmentStatus.OutForDelivery, "Out for delivery", "text-bg-primary")]
    [InlineData(ShipmentStatus.Delivered, "Delivered", "text-bg-success")]
    [InlineData(ShipmentStatus.Failed, "Failed", "text-bg-danger")]
    public void Status_Value_HasALabelAndColour(ShipmentStatus status, string label, string css)
    {
        // Act
        var text = Display.Status(status);
        var style = Display.StatusCss(status);

        // Assert
        Assert.Equal(label, text);
        Assert.Equal(css, style);
    }

    [Theory]
    [InlineData("Shipment APX-10000011 is InTransit. Only a shipment in Created status can be deleted.", "Shipment APX-10000011 is in transit. Only a shipment in Created status can be deleted.")]
    [InlineData("Shipment APX-10000012 is PickedUp and cannot move to OutForDelivery.", "Shipment APX-10000012 is picked up and cannot move to out for delivery.")]
    [InlineData("Shipment APX-10000005 is Delivered, so its details can no longer change.", "Shipment APX-10000005 is Delivered, so its details can no longer change.")]
    [InlineData("InTransitX and XInTransit are not status names.", "InTransitX and XInTransit are not status names.")]
    [InlineData("", "")]
    [InlineData(null, null)]
    public void InWords_ApiMessage_SpellsOutMultiWordStatuses(string? apiText, string? expected)
    {
        // Act
        var text = Display.InWords(apiText);

        // Assert
        Assert.Equal(expected, text);
    }

    [Theory]
    [InlineData(ShipmentStatus.Created, true, false)]
    [InlineData(ShipmentStatus.PickedUp, false, false)]
    [InlineData(ShipmentStatus.OutForDelivery, false, false)]
    [InlineData(ShipmentStatus.Delivered, false, true)]
    [InlineData(ShipmentStatus.Failed, false, true)]
    public void CanDeleteAndIsClosed_Status_MatchTheApisRules(ShipmentStatus status, bool canDelete, bool closed)
    {
        // Act
        var deletable = Display.CanDelete(status);
        var isClosed = Display.IsClosed(status);

        // Assert
        Assert.Equal(canDelete, deletable);
        Assert.Equal(closed, isClosed);
    }

    /// <summary>The panel's copy of the rules must not drift from the API's domain: checked for every status.</summary>
    [Fact]
    public void IsClosedAndCanDelete_EveryStatus_AgreeWithTheTrackingDomain()
    {
        // Arrange
        var statuses = Enum.GetValues<ApexPost.Tracking.Domain.ShipmentStatus>();

        // Act
        var mismatches = statuses.Where(status =>
        {
            var panel = Enum.Parse<ShipmentStatus>(status.ToString());
            var shipment = ApexPost.Testing.Tracking.Make.ShipmentIn(status);
            return Display.IsClosed(panel) != shipment.IsClosed || Display.CanDelete(panel) != shipment.CanBeDeleted;
        }).ToList();

        // Assert
        Assert.Empty(mismatches);
    }

    /// <summary>
    /// DEBUGGING-LOG investigation 2: a prerendered page that loads API data must keep it for the interactive render,
    /// or every visit reads the API twice (the edit page did). The API log count is the evidence; this guards the pattern.
    /// </summary>
    [Theory]
    [InlineData(typeof(admin::ApexPost.Admin.Components.Pages.Home))]
    [InlineData(typeof(admin::ApexPost.Admin.Components.Pages.Shipments.ShipmentList))]
    [InlineData(typeof(admin::ApexPost.Admin.Components.Pages.Shipments.ShipmentDetails))]
    [InlineData(typeof(admin::ApexPost.Admin.Components.Pages.Shipments.ShipmentEdit))]
    public void DataPage_Prerendered_KeepsWhatItLoadedForTheCircuit(Type page)
    {
        // Act
        var persisted = page.GetProperties().Where(property => property.IsDefined(typeof(Microsoft.AspNetCore.Components.PersistentStateAttribute), inherit: true)).ToList();

        // Assert
        Assert.NotEmpty(persisted);
    }

    [Fact]
    public void Time_AnyOffset_IsShownInUtc()
    {
        // Act
        var text = Display.Time(new DateTimeOffset(2026, 12, 12, 21, 30, 0, TimeSpan.FromHours(11)));

        // Assert
        Assert.Equal("12 Dec 2026, 10:30 UTC", text);
    }

    [Fact]
    public void StatusCode_ApiProblemHeadline_IsPlainForEveryKind()
    {
        // Act
        var headlines = Enum.GetValues<ApiProblemKind>()
            .Select(kind => new admin::ApexPost.Admin.Api.ApiProblem(kind, (int)HttpStatusCode.BadRequest, null, null, new Dictionary<string, string[]>(), null).Headline)
            .ToList();

        // Assert
        Assert.All(headlines, headline => Assert.False(string.IsNullOrWhiteSpace(headline)));
        Assert.Equal(headlines.Count, headlines.Distinct().Count());
    }
}
