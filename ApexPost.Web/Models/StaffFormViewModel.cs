using System.ComponentModel.DataAnnotations;
using ApexPost.Application.Queries;
using ApexPost.Domain.Enums;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ApexPost.Web.Models;

public sealed class StaffFormViewModel : IValidatableObject
{
    [BindNever]
    [ValidateNever]
    public IReadOnlyList<BranchRowDto> Branches { get; set; } = [];

    public string? Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    // Nullable with [Required]: an omitted role is refused instead of becoming the first role (S6964).
    [Required]
    [EnumDataType(typeof(StaffRole))]
    public StaffRole? Role { get; set; }

    [Required]
    public string HomeBranchCode { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [StringLength(256, MinimumLength = 12)]
    public string? Password { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Id is null && string.IsNullOrEmpty(Password))
        {
            yield return new ValidationResult("A password is required for a new staff member.", [nameof(Password)]);
        }
    }
}
