using System.Text;
using ApexPost.Courier.Offline.Domain;
using ApexPost.Courier.Offline.Storage;
using ApexPost.Testing.Offline;
using Couchbase.Lite;

namespace ApexPost.IntegrationTests.Offline;

/// <summary>
/// SEC-03 (Week 6): what someone who copies the courier's database folder off a lost device can read. The repository
/// still returns the plain values to the app, but the files on disk must not contain the signature name or the notes.
/// </summary>
public sealed class FieldEncryptionTests : IDisposable
{
    private const string Signature = "Zelda Fictionalperson";
    private const string Notes = "Gate code 4417, parcel behind the blue bin";
    private readonly TestCourierDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private ShipmentScan SaveDeliveredScan() => _db.Repository.Create(ShipmentScan.CreatePending(
        "APX-20260001", ScanType.Delivered, "C-1001", "Sydney NSW", Scans.Noon, Notes, Signature));

    [Fact]
    public void Create_ScanWithSignatureAndNotes_RepositoryReturnsPlainValues()
    {
        // Arrange
        var scan = SaveDeliveredScan();

        // Act
        var read = _db.Repository.Get(scan.Id)!;

        // Assert
        Assert.Equal(Signature, read.RecipientSignatureName);
        Assert.Equal(Notes, read.Notes);
    }

    [Fact]
    public void Create_ScanWithSignatureAndNotes_StoredDocumentHoldsOnlyCiphertext()
    {
        // Arrange
        var scan = SaveDeliveredScan();
        _db.Database.Dispose();

        // Open the folder with plain Couchbase Lite, as a tool reading a copied database would.
        // Act
        using var raw = new Database(CourierDatabase.DefaultName, new DatabaseConfiguration { Directory = _db.Folder });
        using var document = raw.GetDefaultCollection().GetDocument(scan.Id)!;
        var storedSignature = document.GetString(ScanFields.RecipientSignatureName)!;
        var storedNotes = document.GetString(ScanFields.Notes)!;

        // Assert
        Assert.StartsWith(AesGcmFieldProtector.Prefix, storedSignature, StringComparison.Ordinal);
        Assert.StartsWith(AesGcmFieldProtector.Prefix, storedNotes, StringComparison.Ordinal);
        Assert.Equal("Sydney NSW", document.GetString(ScanFields.Location));
    }

    [Fact]
    public void Create_ScanWithSignatureAndNotes_DatabaseFilesDoNotContainThePlainText()
    {
        // Arrange
        SaveDeliveredScan();
        _db.Database.Dispose();

        // Act
        var files = Directory.GetFiles(_db.Folder, "*", SearchOption.AllDirectories);
        var found = files.Where(file => Contains(File.ReadAllBytes(file), Signature) || Contains(File.ReadAllBytes(file), "Gate code")).ToList();

        // Assert
        Assert.NotEmpty(files);
        Assert.Empty(found);
    }

    [Fact]
    public void Open_NoFieldProtector_RefusesToOpen()
    {
        // Act
        var exception = Record.Exception(() => new CourierDatabase(new CourierDatabaseOptions { Directory = _db.Folder }));

        // Assert
        Assert.IsType<ArgumentException>(exception);
    }

    private static bool Contains(byte[] haystack, string text) =>
        haystack.AsSpan().IndexOf(Encoding.UTF8.GetBytes(text)) >= 0;
}
