using System.Security.Claims;
using ApexPost.Api.Contracts;

namespace ApexPost.Api.Security;

/// <summary>
/// SEC-04 (Week 6 authorization review, IDOR test in SECURITY-FINDINGS.md): by changing the tracking number in the scan
/// history URL, any courier could read every scan of every shipment, including the name of the person who signed for a delivery and the free
/// text notes another courier typed. Couriers still see the whole journey (type, place, time and courier), because
/// they hand parcels over to each other, but the personal and free-text fields of a scan are shown only to the courier
/// who recorded it and to Admin staff. Auditors and other couriers see them as null.
/// </summary>
internal static class ScanPrivacy
{
    public static ScanResponse ForCaller(ScanResponse scan, ClaimsPrincipal caller)
    {
        ArgumentNullException.ThrowIfNull(scan);
        ArgumentNullException.ThrowIfNull(caller);
        return CanSeePersonalDetails(scan, caller) ? scan : scan with { Notes = null, RecipientSignatureName = null };
    }

    private static bool CanSeePersonalDetails(ScanResponse scan, ClaimsPrincipal caller)
    {
        if (caller.IsInRole(ApexPostRoles.Admin))
        {
            return true;
        }

        var courierId = caller.FindFirst(ApexPostRoles.CourierIdClaim)?.Value;
        return !string.IsNullOrWhiteSpace(courierId) && string.Equals(scan.CourierId, courierId, StringComparison.Ordinal);
    }
}
