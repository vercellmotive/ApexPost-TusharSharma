using System.ComponentModel.DataAnnotations;
using ApexPost.Domain.Enums;
using ApexPost.Web.Attributes;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ApexPost.Web.Models;

public interface ICounterChoices
{
    IReadOnlyList<string> Counters { get; set; }
}

public sealed class MoneyOrderFormViewModel : ICounterChoices
{
    [BindNever]
    [ValidateNever]
    public IReadOnlyList<string> Counters { get; set; } = [];

    [Required]
    public string CounterId { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "20000")]
    public decimal Amount { get; set; }

    [Required]
    [StringLength(100)]
    public string Sender { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Recipient { get; set; } = string.Empty;

    public bool IncludeIdentityVerification { get; set; }

    // Nullable (S6964): an omitted document type is refused when identity verification is ticked, instead of becoming Passport.
    [RequiredWhenVerifying]
    [EnumDataType(typeof(DocumentType))]
    public DocumentType? DocumentType { get; set; }

    [StringLength(64)]
    public string? DocumentNumber { get; set; }

    [Required]
    [RegularExpression("Cash|Card|EFTPOS")]
    public string PaymentMethod { get; set; } = "Cash";
}

public sealed class IdentityVerificationFormViewModel : ICounterChoices
{
    [BindNever]
    [ValidateNever]
    public IReadOnlyList<string> Counters { get; set; } = [];

    [Required]
    public string CounterId { get; set; } = string.Empty;

    // Nullable with [Required] (S6964): an omitted document type is refused instead of becoming Passport.
    [Required]
    [EnumDataType(typeof(DocumentType))]
    public DocumentType? DocumentType { get; set; }

    [Required]
    [StringLength(64)]
    public string DocumentNumber { get; set; } = string.Empty;
}
