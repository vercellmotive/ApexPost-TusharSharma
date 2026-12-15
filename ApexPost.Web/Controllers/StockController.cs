using ApexPost.Application.Services;
using ApexPost.Domain.Common;
using ApexPost.Domain.Enums;
using ApexPost.Domain.ValueObjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using ApexPost.Web.Attributes;
using ApexPost.Web.Filters;
using ApexPost.Web.Models;
using System.Security.Claims;

namespace ApexPost.Web.Controllers;

[Authorize(Policy = "BranchManagerOnly")]
public sealed class StockController : Controller
{
    private readonly InventoryService _inventory;

    public StockController(InventoryService inventory)
    {
        _inventory = inventory;
    }

    [HttpPost]
    [AuditedAction("StockAdjustment")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Adjust(StockAdjustmentRequest request, CancellationToken ct)
    {
        // ValidationActionFilter has already refused a request without these; the pattern keeps the compiler sure of it.
        if (request is not { QuantityDelta: { } quantityDelta, ReasonCode: { } reasonCode })
        {
            return BadRequest();
        }

        HttpContext.AddAuditDetail("productSku", request.ProductSku);
        HttpContext.AddAuditDetail("quantityDelta", quantityDelta.ToString(CultureInfo.InvariantCulture));
        HttpContext.AddAuditDetail("reasonCode", reasonCode.ToString());

        var staffId = User.FindFirstValue("StaffId");
        var branchCode = User.FindFirstValue("BranchCode");
        if (staffId is null || branchCode is null)
        {
            return Forbid();
        }

        await _inventory.AdjustStockAsync(
            staffId,
            new BranchCode(branchCode),
            new Sku(request.ProductSku),
            quantityDelta,
            reasonCode,
            ct);
        TempData["Success"] = $"Stock for {request.ProductSku} was adjusted.";
        return RedirectToAction("Index", "Catalog");
    }
}
