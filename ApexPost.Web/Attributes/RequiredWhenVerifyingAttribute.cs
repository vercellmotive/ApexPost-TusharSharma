using System.ComponentModel.DataAnnotations;

namespace ApexPost.Web.Attributes;

/// <summary>
/// Requires the identity document type when the form's <c>IncludeIdentityVerification</c> box is ticked. Without a ticked
/// box the type is not used, so it may be left out.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class RequiredWhenVerifyingAttribute : ValidationAttribute
{
    public RequiredWhenVerifyingAttribute()
        : base("Choose the identity document type.")
    {
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        ArgumentNullException.ThrowIfNull(validationContext);
        var verifying = validationContext.ObjectType.GetProperty("IncludeIdentityVerification")?.GetValue(validationContext.ObjectInstance) is true;
        return verifying && value is null
            ? new ValidationResult(FormatErrorMessage(validationContext.DisplayName), [validationContext.MemberName!])
            : ValidationResult.Success;
    }
}
