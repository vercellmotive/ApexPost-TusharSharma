using ApexPost.Courier.Offline.Storage;

namespace ApexPost.UnitTests.Offline;

/// <summary>SEC-03 (Week 6): the field encryption used for signature names and notes in the courier's offline store.</summary>
public sealed class AesGcmFieldProtectorTests : IDisposable
{
    private const string Context = "scan::0b6f1c1e-0000-4000-8000-000000000001|recipientSignatureName";
    private readonly AesGcmFieldProtector _protector = new(AesGcmFieldProtector.NewKey());

    public void Dispose() => _protector.Dispose();

    [Fact]
    public void Protect_SignatureName_StoresNoPlainText()
    {
        // Act
        var stored = _protector.Protect("Mia Fictional", Context);

        // Assert
        Assert.StartsWith(AesGcmFieldProtector.Prefix, stored, StringComparison.Ordinal);
        Assert.DoesNotContain("Mia", stored, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Unprotect_SameContext_ReturnsTheOriginalText()
    {
        // Arrange
        var stored = _protector.Protect("Left with the neighbour, café door", Context);

        // Act
        var plain = _protector.Unprotect(stored, Context);

        // Assert
        Assert.Equal("Left with the neighbour, café door", plain);
    }

    [Fact]
    public void Protect_SameTextTwice_GivesDifferentCiphertexts()
    {
        // Act
        var first = _protector.Protect("Mia Fictional", Context);
        var second = _protector.Protect("Mia Fictional", Context);

        // Assert
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Unprotect_ValueCopiedFromAnotherDocument_Throws()
    {
        // Arrange
        var stored = _protector.Protect("Mia Fictional", "scan::other|recipientSignatureName");

        // Act
        var exception = Record.Exception(() => _protector.Unprotect(stored, Context));

        // Assert
        Assert.IsType<InvalidDataException>(exception);
    }

    [Fact]
    public void Unprotect_TamperedCiphertext_Throws()
    {
        // Arrange
        var stored = _protector.Protect("Mia Fictional", Context);
        var bytes = Convert.FromBase64String(stored[AesGcmFieldProtector.Prefix.Length..]);
        bytes[^1] ^= 0x01;
        var tampered = AesGcmFieldProtector.Prefix + Convert.ToBase64String(bytes);

        // Act
        var exception = Record.Exception(() => _protector.Unprotect(tampered, Context));

        // Assert
        Assert.IsType<InvalidDataException>(exception);
    }

    [Fact]
    public void Unprotect_AnotherDevicesKey_Throws()
    {
        // Arrange
        using var otherDevice = new AesGcmFieldProtector(AesGcmFieldProtector.NewKey());
        var stored = otherDevice.Protect("Mia Fictional", Context);

        // Act
        var exception = Record.Exception(() => _protector.Unprotect(stored, Context));

        // Assert
        Assert.IsType<InvalidDataException>(exception);
    }

    [Fact]
    public void Unprotect_ValueWrittenBeforeWeek6_ReturnsItUnchanged()
    {
        // Act
        var plain = _protector.Unprotect("Mia Fictional", Context);

        // Assert
        Assert.Equal("Mia Fictional", plain);
    }

    [Theory]
    [InlineData(16)]
    [InlineData(31)]
    [InlineData(33)]
    public void Constructor_KeyNot32Bytes_Throws(int length)
    {
        // Act
        var exception = Record.Exception(() => new AesGcmFieldProtector(new byte[length]));

        // Assert
        Assert.IsType<ArgumentException>(exception);
    }
}
