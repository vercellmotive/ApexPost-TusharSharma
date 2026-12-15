using System.ComponentModel.DataAnnotations;
using ApexPost.Domain.Enums;
using ApexPost.Web.Models;

namespace ApexPost.UnitTests.CounterPlatform;

/// <summary>SonarQube S6964: an omitted document type must not become Passport when identity verification is ticked.</summary>
public sealed class RequiredWhenVerifyingAttributeTests
{
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void MoneyOrder_VerificationTickedWithoutDocumentType_IsRefused()
    {
        // Arrange
        var model = new MoneyOrderFormViewModel { CounterId = "C1", Amount = 10m, Sender = "Ann", Recipient = "Bo", IncludeIdentityVerification = true, DocumentNumber = "X1" };

        // Act
        var results = Validate(model);

        // Assert
        var error = Assert.Single(results);
        Assert.Equal(["DocumentType"], error.MemberNames);
        Assert.Equal("Choose the identity document type.", error.ErrorMessage);
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(true, DocumentType.DriversLicense)]
    public void MoneyOrder_DocumentTypeNotNeededOrGiven_IsAccepted(bool verifying, DocumentType? type)
    {
        // Arrange
        var model = new MoneyOrderFormViewModel { CounterId = "C1", Amount = 10m, Sender = "Ann", Recipient = "Bo", IncludeIdentityVerification = verifying, DocumentType = type, DocumentNumber = "X1" };

        // Act
        var results = Validate(model);

        // Assert
        Assert.Empty(results);
    }

    [Fact]
    public void IdentityVerification_DocumentTypeOmitted_IsRefused()
    {
        // Arrange
        var model = new IdentityVerificationFormViewModel { CounterId = "C1", DocumentNumber = "X1" };

        // Act
        var results = Validate(model);

        // Assert
        Assert.Equal(["DocumentType"], Assert.Single(results).MemberNames);
    }

    [Fact]
    public void Transaction_VerificationTickedWithoutDocumentType_IsRefused()
    {
        // Arrange
        var model = new TransactionFormViewModel { CounterId = "C1", IncludeIdentityVerification = true, DocumentNumber = "X1" };

        // Act
        var results = Validate(model);

        // Assert
        Assert.Contains(results, result => result.MemberNames.Contains("DocumentType"));
    }
}
