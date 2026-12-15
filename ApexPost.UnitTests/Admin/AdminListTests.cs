extern alias admin;
using System.Net;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Pager = admin::ApexPost.Admin.Components.Shared.Pager;
using ShipmentList = admin::ApexPost.Admin.Components.Pages.Shipments.ShipmentList;

namespace ApexPost.UnitTests.Admin;

/// <summary>
/// Part B (B2, B3): the shipment list's filters, paging and answers, and the pager's page window, rendered with bUnit
/// against <see cref="StubApi"/>.
/// </summary>
public sealed class AdminListTests : BunitContext
{
    private const string Shipments = "/api/v2/shipments";

    private static object Page(int page, int totalPages, int totalCount, params object[] items) =>
        new { items, page, pageSize = 50, totalCount, totalPages };

    private void OpenAt(string relativeUri) => Services.GetRequiredService<NavigationManager>().NavigateTo(relativeUri);

    [Fact]
    public void List_FiltersInTheAddress_AreSentToTheApiAndKeptInThePagerLinks()
    {
        // Arrange
        var api = this.UseAdminServices();
        api.Respond(HttpMethod.Get, Shipments, HttpStatusCode.OK,
            Page(2, 5, 230, StubApi.Shipment("APX-10000011", "InTransit"), StubApi.Shipment("APX-10000012", "InTransit")));
        OpenAt("shipments?page=2&status=intransit&city=%20Sydney%20&size=50");

        // Act
        var page = Render<ShipmentList>();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("230 shipments · page 2 of 5", page.Markup, StringComparison.Ordinal));
        var query = Assert.Single(api.Queries);
        Assert.Contains("page=2", query, StringComparison.Ordinal);
        Assert.Contains("pageSize=50", query, StringComparison.Ordinal);
        Assert.Contains("status=InTransit", query, StringComparison.Ordinal);
        Assert.Contains("city=Sydney", query, StringComparison.Ordinal);
        Assert.Contains("APX-10000012", page.Markup, StringComparison.Ordinal);
        var previous = page.Find("a[aria-label='Previous page']");
        Assert.Equal("shipments?page=1&status=InTransit&city=Sydney&size=50", previous.GetAttribute("href"));
        Assert.Equal("page", page.Find("a[aria-current]").GetAttribute("aria-current"));
        Assert.Equal("InTransit", page.Find("#status").GetAttribute("value"));
    }

    [Fact]
    public void List_UnknownStatusAndSizeInTheAddress_FallBackToAllStatusesAndTwentyPerPage()
    {
        // Arrange
        var api = this.UseAdminServices();
        api.Respond(HttpMethod.Get, Shipments, HttpStatusCode.OK, Page(1, 1, 1, StubApi.Shipment()));
        OpenAt("shipments?page=-4&status=Teleported&size=999&city=%20");

        // Act
        var page = Render<ShipmentList>();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("APX-10000001", page.Markup, StringComparison.Ordinal));
        var query = Assert.Single(api.Queries);
        Assert.Contains("page=1", query, StringComparison.Ordinal);
        Assert.Contains("pageSize=20", query, StringComparison.Ordinal);
        Assert.DoesNotContain("status=", query, StringComparison.Ordinal);
        Assert.DoesNotContain("city=", query, StringComparison.Ordinal);
        Assert.Empty(page.FindAll("nav[aria-label=Pages]"));
    }

    [Fact]
    public void List_ApplyFilters_OpensTheFirstPageWithTheChosenFilters()
    {
        // Arrange
        var api = this.UseAdminServices();
        api.Respond(HttpMethod.Get, Shipments, HttpStatusCode.OK, Page(3, 4, 70, StubApi.Shipment()));
        OpenAt("shipments?page=3");
        var page = Render<ShipmentList>();
        page.WaitForAssertion(() => Assert.Contains("page 3 of 4", page.Markup, StringComparison.Ordinal));

        // Act
        page.Find("#status").Change("Delivered");
        page.Find("#city").Change(" Perth ");
        page.Find("#size").Change("10");
        page.Find("form").Submit();

        // Assert
        var navigation = Services.GetRequiredService<NavigationManager>();
        page.WaitForAssertion(() => Assert.EndsWith("shipments?page=1&status=Delivered&city=Perth&size=10", navigation.Uri, StringComparison.Ordinal));
    }

    [Fact]
    public void List_NoShipmentsMatch_SaysSoAndShowsNoPager()
    {
        // Arrange
        var api = this.UseAdminServices();
        api.Respond(HttpMethod.Get, Shipments, HttpStatusCode.OK, Page(1, 0, 0));
        OpenAt("shipments?city=Nowhere");

        // Act
        var page = Render<ShipmentList>();

        // Assert
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-testid=no-results]")));
        Assert.Empty(page.FindAll("table"));
    }

    [Fact]
    public void List_AfterADelete_ConfirmsWhichShipmentWasDeleted()
    {
        // Arrange
        var api = this.UseAdminServices();
        api.Respond(HttpMethod.Get, Shipments, HttpStatusCode.OK, Page(1, 1, 1, StubApi.Shipment("APX-10000002")));
        OpenAt("shipments?deleted=APX-10000009");

        // Act
        var page = Render<ShipmentList>();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("APX-10000009", page.Find(".alert-success").TextContent, StringComparison.Ordinal));
    }

    [Fact]
    public void List_ApiFails_ShowsTheProblemInsteadOfResults()
    {
        // Arrange
        var api = this.UseAdminServices();
        api.Respond(HttpMethod.Get, Shipments, HttpStatusCode.InternalServerError, StubApi.Problem(500, "An unexpected error occurred."));

        // Act
        var page = Render<ShipmentList>();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("00-test-trace-00", page.Find("[data-testid=problem]").TextContent, StringComparison.Ordinal));
        Assert.Empty(page.FindAll("table"));
    }

    [Theory]
    [InlineData(1, 1, "")]
    [InlineData(1, 3, "1,2,3")]
    [InlineData(1, 12, "1,2,3,4,5,6,7")]
    [InlineData(6, 12, "3,4,5,6,7,8,9")]
    [InlineData(12, 12, "6,7,8,9,10,11,12")]
    public void Pager_PageAndTotal_ShowsAtMostSevenNumbersAroundTheCurrentPage(int current, int total, string expected)
    {
        // Act
        var pager = Render<Pager>(parameters => parameters
            .Add(p => p.Page, current)
            .Add(p => p.TotalPages, total)
            .Add(p => p.HrefFor, number => $"shipments?page={number}"));

        // Assert
        var numbers = pager.FindAll("a.page-link:not([aria-label])").Select(link => link.TextContent);
        Assert.Equal(expected, string.Join(",", numbers));
        if (total > 1)
        {
            Assert.Equal(current == 1, pager.Find("a[aria-label='Previous page']").ParentElement!.ClassList.Contains("disabled"));
            Assert.Equal(current == total, pager.Find("a[aria-label='Next page']").ParentElement!.ClassList.Contains("disabled"));
            Assert.Equal($"shipments?page={Math.Min(total, current + 1)}", pager.Find("a[aria-label='Next page']").GetAttribute("href"));
        }
    }
}
