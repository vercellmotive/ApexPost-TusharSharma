extern alias admin;
using System.Net;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using ApiProblem = admin::ApexPost.Admin.Api.ApiProblem;
using ApiProblemKind = admin::ApexPost.Admin.Api.ApiProblemKind;
using ProblemAlert = admin::ApexPost.Admin.Components.Shared.ProblemAlert;
using RedirectToLogin = admin::ApexPost.Admin.Components.Shared.RedirectToLogin;
using ShipmentCreate = admin::ApexPost.Admin.Components.Pages.Shipments.ShipmentCreate;
using ShipmentDetails = admin::ApexPost.Admin.Components.Pages.Shipments.ShipmentDetails;
using ShipmentEdit = admin::ApexPost.Admin.Components.Pages.Shipments.ShipmentEdit;

namespace ApexPost.UnitTests.Admin;

/// <summary>
/// Part B (B2, B3): the interactive flows of the admin panel, rendered with bUnit against <see cref="StubApi"/>. They
/// cover what a page does with each kind of API answer: 201, 204, 400 ValidationProblemDetails, 401, 404 and 409.
/// </summary>
public sealed class AdminComponentTests : BunitContext
{
    private const string Shipments = "/api/v2/shipments";

    private static void FillShipmentForm(IRenderedComponent<ShipmentCreate> page, string trackingNumber = "APX-20261212")
    {
        page.Find("#trackingNumber").Change(trackingNumber);
        page.Find("#originBranchCode").Change("B001");
        page.Find("#recipientName").Change("Wren Fictional");
        page.Find("#recipientPhone").Change("+61 2 5550 9876");
        page.Find("#recipientAddress").Change("7 Sample Street");
        page.Find("#city").Change("Melbourne");
        page.Find("#weightKg").Change("3.2");
    }

    [Fact]
    public void CreateShipment_ApiAccepts_PostsWithBearerTokenAndOpensTheShipment()
    {
        // Arrange
        var api = this.UseAdminServices();
        api.Respond(HttpMethod.Post, Shipments, HttpStatusCode.Created, StubApi.Shipment("APX-20261212"));
        var page = Render<ShipmentCreate>();
        FillShipmentForm(page);

        // Act
        page.Find("form").Submit();

        // Assert
        var navigation = Services.GetRequiredService<NavigationManager>();
        page.WaitForAssertion(() => Assert.EndsWith("shipments/APX-20261212?created=true", navigation.Uri, StringComparison.Ordinal));
        var request = Assert.Single(api.Requests);
        Assert.Equal($"Bearer {AdminTestContext.Token}", request.Authorization);
        Assert.Contains("\"trackingNumber\":\"APX-20261212\"", request.Body, StringComparison.Ordinal);
        Assert.Contains("\"weightKg\":3.2", request.Body, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateShipment_ApiReturnsValidationProblem_ShowsEachMessageUnderItsField()
    {
        // Arrange
        var api = this.UseAdminServices();
        api.Respond(HttpMethod.Post, Shipments, HttpStatusCode.BadRequest, StubApi.Problem(400, "One or more validation errors occurred.",
            errors: new { recipientPhone = new[] { "Enter a phone number such as +61 2 5550 1234." }, originBranchCode = new[] { "Branch B001 is closed." } }));
        var page = Render<ShipmentCreate>();
        FillShipmentForm(page);

        // Act
        page.Find("form").Submit();

        // Assert
        page.WaitForAssertion(() =>
        {
            var messages = page.FindAll(".validation-message").Select(element => element.TextContent).ToList();
            Assert.Contains("Enter a phone number such as +61 2 5550 1234.", messages);
            Assert.Contains("Branch B001 is closed.", messages);
            Assert.Contains("Some fields need attention.", page.Find("[data-testid=problem]").TextContent, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void CreateShipment_TrackingNumberTaken_ShowsTheConflictOnTheField()
    {
        // Arrange
        var api = this.UseAdminServices();
        api.Respond(HttpMethod.Post, Shipments, HttpStatusCode.Conflict, StubApi.Problem(409, "Duplicate tracking number", "A shipment with tracking number APX-20261212 already exists."));
        var page = Render<ShipmentCreate>();
        FillShipmentForm(page);

        // Act
        page.Find("form").Submit();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Equal("Conflict", page.Find("[data-testid=problem]").GetAttribute("data-kind"));
            Assert.Contains("A shipment with tracking number APX-20261212 already exists.", page.FindAll(".validation-message").Select(element => element.TextContent));
        });
    }

    [Fact]
    public void CreateShipment_ApiReturns401_SendsTheUserToSignInAgain()
    {
        // Arrange
        var api = this.UseAdminServices();
        api.Respond(HttpMethod.Post, Shipments, HttpStatusCode.Unauthorized, StubApi.Problem(401, "Unauthorized", "The access token has expired. Sign in again."));
        var page = Render<ShipmentCreate>();
        FillShipmentForm(page);

        // Act
        page.Find("form").Submit();

        // Assert
        var navigation = Services.GetRequiredService<NavigationManager>();
        page.WaitForAssertion(() => Assert.Contains("login?reason=expired&ReturnUrl=", navigation.Uri, StringComparison.Ordinal));
    }

    [Fact]
    public void CreateShipment_TokenAlreadyExpired_NeverCallsTheApi()
    {
        // Arrange
        var api = this.UseAdminServices(validFor: TimeSpan.FromMinutes(-1));
        var page = Render<ShipmentCreate>();
        FillShipmentForm(page);

        // Act
        page.Find("form").Submit();

        // Assert
        var navigation = Services.GetRequiredService<NavigationManager>();
        page.WaitForAssertion(() => Assert.Contains("login?reason=expired", navigation.Uri, StringComparison.Ordinal));
        Assert.Empty(api.Requests);
    }

    [Fact]
    public void CreateShipment_InvalidTrackingNumber_IsCaughtBeforeAnyRequest()
    {
        // Arrange
        var api = this.UseAdminServices();
        var page = Render<ShipmentCreate>();
        FillShipmentForm(page, trackingNumber: "12345");

        // Act
        page.Find("form").Submit();

        // Assert
        Assert.Contains("Use APX- followed by eight digits, such as APX-10000001.", page.FindAll(".validation-message").Select(element => element.TextContent));
        Assert.Empty(api.Requests);
    }

    /// <summary>
    /// The page offers Delete only for a Created shipment, so a 409 comes from a race: a courier picked the shipment up
    /// while the page was open. The page shows the API's reason in words and reads the shipment again.
    /// </summary>
    [Fact]
    public void ShipmentDetails_PickedUpWhileThePageWasOpen_ShowsTheReasonAndStopsOfferingDelete()
    {
        // Arrange
        var api = this.UseAdminServices();
        api.Respond(HttpMethod.Get, $"{Shipments}/APX-10000011", HttpStatusCode.OK, StubApi.Shipment("APX-10000011", "Created"));
        api.Respond(HttpMethod.Get, $"{Shipments}/APX-10000011/scans", HttpStatusCode.OK, Array.Empty<object>());
        api.Respond(HttpMethod.Delete, $"{Shipments}/APX-10000011", HttpStatusCode.Conflict,
            StubApi.Problem(409, "Shipment cannot be deleted", "Shipment APX-10000011 is InTransit. Only a shipment in Created status can be deleted."));
        var page = Render<ShipmentDetails>(parameters => parameters.Add(component => component.TrackingNumber, "APX-10000011"));
        page.WaitForElement("h1");
        page.FindAll("button").Single(button => button.TextContent == "Delete").Click();
        api.Respond(HttpMethod.Get, $"{Shipments}/APX-10000011", HttpStatusCode.OK, StubApi.Shipment("APX-10000011", "InTransit"));

        // Act
        page.Find("[data-testid=confirm]").Click();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("Shipment APX-10000011 is in transit. Only a shipment in Created status can be deleted.",
            page.Find("[data-testid=problem]").TextContent, StringComparison.Ordinal));
        Assert.DoesNotContain(page.FindAll("button"), button => button.TextContent == "Delete");
        Assert.Equal(2, api.Requests.Count(request => request.Method == HttpMethod.Get && request.Path.EndsWith("/APX-10000011", StringComparison.Ordinal)));
        Assert.EndsWith("/", Services.GetRequiredService<NavigationManager>().Uri, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("PickedUp", true)]
    [InlineData("InTransit", true)]
    [InlineData("Delivered", false)]
    [InlineData("Failed", false)]
    public void ShipmentDetails_ShipmentPastCreated_OffersNoDeleteAndSaysWhy(string status, bool canEdit)
    {
        // Arrange
        var api = this.UseAdminServices();
        api.Respond(HttpMethod.Get, $"{Shipments}/APX-10000012", HttpStatusCode.OK, StubApi.Shipment("APX-10000012", status));
        api.Respond(HttpMethod.Get, $"{Shipments}/APX-10000012/scans", HttpStatusCode.OK, Array.Empty<object>());

        // Act
        var page = Render<ShipmentDetails>(parameters => parameters.Add(component => component.TrackingNumber, "APX-10000012"));

        // Assert
        page.WaitForElement("h1");
        Assert.DoesNotContain(page.FindAll("button"), button => button.TextContent == "Delete");
        Assert.Contains("only a shipment in Created status can be deleted", page.Find("[data-testid=delete-unavailable]").TextContent, StringComparison.Ordinal);
        Assert.Equal(canEdit, page.FindAll("a[href$='/edit']").Count == 1);
    }

    [Fact]
    public void ShipmentDetails_DeleteAccepted_ReturnsToTheListWithAMessage()
    {
        // Arrange
        var api = this.UseAdminServices();
        api.Respond(HttpMethod.Get, $"{Shipments}/APX-10000001", HttpStatusCode.OK, StubApi.Shipment());
        api.Respond(HttpMethod.Get, $"{Shipments}/APX-10000001/scans", HttpStatusCode.OK, Array.Empty<object>());
        api.Respond(HttpMethod.Delete, $"{Shipments}/APX-10000001", HttpStatusCode.NoContent);
        var page = Render<ShipmentDetails>(parameters => parameters.Add(component => component.TrackingNumber, "apx-10000001"));
        page.WaitForElement("h1");
        page.FindAll("button").Single(button => button.TextContent == "Delete").Click();

        // Act
        page.Find("[data-testid=confirm]").Click();

        // Assert
        var navigation = Services.GetRequiredService<NavigationManager>();
        page.WaitForAssertion(() => Assert.EndsWith("shipments?deleted=APX-10000001", navigation.Uri, StringComparison.Ordinal));
    }

    [Fact]
    public void ShipmentDetails_Auditor_HasNoEditOrDeleteButtons()
    {
        // Arrange
        var api = this.UseAdminServices(role: "Auditor");
        api.Respond(HttpMethod.Get, $"{Shipments}/APX-10000001", HttpStatusCode.OK, StubApi.Shipment());
        api.Respond(HttpMethod.Get, $"{Shipments}/APX-10000001/scans", HttpStatusCode.OK, Array.Empty<object>());

        // Act
        var page = Render<ShipmentDetails>(parameters => parameters.Add(component => component.TrackingNumber, "APX-10000001"));

        // Assert
        page.WaitForElement("h1");
        Assert.DoesNotContain(page.FindAll("button"), button => button.TextContent == "Delete");
        Assert.Empty(page.FindAll("a[href$='/edit']"));
    }

    [Fact]
    public void ShipmentEdit_ApiReturns409ForAClosedShipment_ShowsTheConflict()
    {
        // Arrange
        var api = this.UseAdminServices();
        api.Respond(HttpMethod.Get, $"{Shipments}/APX-10000005", HttpStatusCode.OK, StubApi.Shipment("APX-10000005", "Delivered"));
        api.Respond(HttpMethod.Put, $"{Shipments}/APX-10000005", HttpStatusCode.Conflict,
            StubApi.Problem(409, "Shipment is closed", "Shipment APX-10000005 is Delivered, so its details can no longer change."));
        var page = Render<ShipmentEdit>(parameters => parameters.Add(component => component.TrackingNumber, "APX-10000005"));
        page.WaitForElement("form");
        page.Find("#city").Change("Hobart");

        // Act
        page.Find("form").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("can no longer change", page.Find("[data-testid=problem]").TextContent, StringComparison.Ordinal));
        Assert.Contains(api.Requests, request => request.Method == HttpMethod.Put && request.Body!.Contains("\"city\":\"Hobart\"", StringComparison.Ordinal));
    }

    /// <summary>
    /// Week 6, A2 and A3 (SECURITY-FINDINGS.md, XSS): scan notes come from courier devices and recipient names from any
    /// admin, so both are untrusted. They must be shown as text. On the week6-vuln-demo branch the notes were rendered
    /// as MarkupString "to keep line breaks", and this test failed: the img element was in the page.
    /// </summary>
    [Fact]
    public void ShipmentDetails_ScriptInRecipientNameAndScanNotes_IsShownAsText()
    {
        // Arrange
        var api = this.UseAdminServices();
        api.Respond(HttpMethod.Get, $"{Shipments}/APX-10000001", HttpStatusCode.OK, StubApi.Shipment(name: "<script>alert('name')</script>"));
        api.Respond(HttpMethod.Get, $"{Shipments}/APX-10000001/scans", HttpStatusCode.OK, new[]
        {
            new
            {
                scanId = "scan::0b6f1c1e-0000-4000-8000-000000000001",
                scanType = "Pickup",
                courierId = "CR-1001",
                location = "Sydney depot",
                scannedAtUtc = "2026-11-09T01:30:00Z",
                notes = "Left at door<img src=x onerror=alert(document.domain)>",
                recipientSignatureName = (string?)null,
                receivedAtUtc = "2026-11-09T01:31:00Z",
            },
        });

        // Act
        var page = Render<ShipmentDetails>(parameters => parameters.Add(component => component.TrackingNumber, "APX-10000001"));

        // Assert
        page.WaitForElement("[data-testid=scan-table]");
        Assert.Empty(page.FindAll("img"));
        Assert.Empty(page.FindAll("script"));
        Assert.Contains("&lt;img src=x onerror=alert(document.domain)&gt;", page.Markup, StringComparison.Ordinal);
        Assert.Contains("&lt;script&gt;", page.Find("[data-testid=recipient-name]").InnerHtml, StringComparison.Ordinal);
    }

    [Fact]
    public void ProblemAlert_DetailWithMarkup_IsShownAsTextNeverRun()
    {
        // Arrange
        var problem = ApiProblem.FromStatus(400, "Bad request", "<img src=x onerror=alert(1)>");

        // Act
        var alert = Render<ProblemAlert>(parameters => parameters.Add(component => component.Problem, problem));

        // Assert
        Assert.Empty(alert.FindAll("img"));
        Assert.Contains("&lt;img src=x onerror=alert(1)&gt;", alert.Markup, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(ApiProblemKind.Validation, "alert-warning")]
    [InlineData(ApiProblemKind.Conflict, "alert-warning")]
    [InlineData(ApiProblemKind.NotFound, "alert-secondary")]
    [InlineData(ApiProblemKind.Forbidden, "alert-danger")]
    [InlineData(ApiProblemKind.ServerError, "alert-danger")]
    public void ProblemAlert_Kind_UsesAMatchingStyle(ApiProblemKind kind, string css)
    {
        // Arrange
        var problem = new ApiProblem(kind, 400, "Title", "Detail", new Dictionary<string, string[]>(), "trace-1");

        // Act
        var alert = Render<ProblemAlert>(parameters => parameters.Add(component => component.Problem, problem));

        // Assert
        Assert.Contains(css, alert.Find("[data-testid=problem]").ClassList);
        Assert.Contains("trace trace-1", alert.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void RedirectToLogin_Anonymous_GoesToLoginWithTheReturnUrl()
    {
        // Arrange
        AddAuthorization().SetNotAuthorized();
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("shipments?status=Created");

        // Act
        Render<RedirectToLogin>();

        // Assert
        Assert.EndsWith("login?ReturnUrl=%2Fshipments%3Fstatus%3DCreated", navigation.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public void RedirectToLogin_SignedInWithoutTheRole_GoesToAccessDenied()
    {
        // Arrange
        AddAuthorization().SetAuthorized("Cy Testclerk");
        var navigation = Services.GetRequiredService<NavigationManager>();

        // Act
        Render<RedirectToLogin>();

        // Assert
        Assert.EndsWith("access-denied", navigation.Uri, StringComparison.Ordinal);
    }
}
