using System.Security.Cryptography;
using System.Text;

namespace ApexPost.Courier.Offline.Storage;

/// <summary>
/// Encrypts the personal and free-text fields of a scan before they reach the local database, and decrypts them when
/// they are read. SEC-03 (Week 6): Couchbase Lite Community Edition cannot encrypt the database file, so until Week 6
/// the name of the person who signed for a parcel and the courier's notes were stored as plain text on the device.
/// </summary>
public interface IFieldProtector
{
    /// <summary>Encrypts a value. <paramref name="context"/> binds it to one field of one document.</summary>
    string Protect(string plaintext, string context);

    /// <summary>Decrypts a value written by <see cref="Protect"/> with the same context.</summary>
    /// <exception cref="InvalidDataException">The value was changed, moved to another field, or encrypted with another key.</exception>
    string Unprotect(string stored, string context);
}

/// <summary>
/// AES-256-GCM with a random 96-bit nonce per value. The stored text is <c>enc:v1:</c> followed by base64 of
/// nonce, ciphertext and the 128-bit tag. The document id and field name are the associated data, so a value copied
/// into another scan or another field fails to decrypt instead of showing the wrong person's name.
/// The key is not stored with the data: the app keeps it in the platform's secure storage (Keychain, Android
/// Keystore, DPAPI). See MOBILE-SECURITY.md.
/// </summary>
public sealed class AesGcmFieldProtector : IFieldProtector, IDisposable
{
    /// <summary>Marks an encrypted value. A value without it was written before Week 6 and is read as it is.</summary>
    public const string Prefix = "enc:v1:";

    /// <summary>The key length in bytes (AES-256).</summary>
    public const int KeySize = 32;

    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly AesGcm _aes;
    private readonly Lock _gate = new();

    public AesGcmFieldProtector(ReadOnlySpan<byte> key)
    {
        if (key.Length != KeySize)
        {
            throw new ArgumentException($"The field key must be {KeySize} bytes.", nameof(key));
        }

        _aes = new AesGcm(key, TagSize);
    }

    /// <summary>A new random key, for a device that has none yet.</summary>
    public static byte[] NewKey() => RandomNumberGenerator.GetBytes(KeySize);

    public string Protect(string plaintext, string context)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        ArgumentException.ThrowIfNullOrEmpty(context);

        var plain = Encoding.UTF8.GetBytes(plaintext);
        var buffer = new byte[NonceSize + plain.Length + TagSize];
        var nonce = buffer.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        lock (_gate)
        {
            _aes.Encrypt(nonce, plain, buffer.AsSpan(NonceSize, plain.Length), buffer.AsSpan(NonceSize + plain.Length, TagSize), Encoding.UTF8.GetBytes(context));
        }

        return Prefix + Convert.ToBase64String(buffer);
    }

    public string Unprotect(string stored, string context)
    {
        ArgumentNullException.ThrowIfNull(stored);
        ArgumentException.ThrowIfNullOrEmpty(context);
        if (!stored.StartsWith(Prefix, StringComparison.Ordinal))
        {
            // Written by the Week 4 app. It is encrypted the next time the scan is saved.
            return stored;
        }

        byte[] buffer;
        try
        {
            buffer = Convert.FromBase64String(stored[Prefix.Length..]);
        }
        catch (FormatException exception)
        {
            throw new InvalidDataException($"The encrypted value of {context} is not valid base64.", exception);
        }

        if (buffer.Length < NonceSize + TagSize)
        {
            throw new InvalidDataException($"The encrypted value of {context} is too short.");
        }

        var cipherLength = buffer.Length - NonceSize - TagSize;
        var plain = new byte[cipherLength];
        try
        {
            lock (_gate)
            {
                _aes.Decrypt(buffer.AsSpan(0, NonceSize), buffer.AsSpan(NonceSize, cipherLength), buffer.AsSpan(NonceSize + cipherLength, TagSize), plain, Encoding.UTF8.GetBytes(context));
            }
        }
        catch (AuthenticationTagMismatchException exception)
        {
            throw new InvalidDataException($"The encrypted value of {context} was changed, belongs to another field, or was encrypted with another key.", exception);
        }

        return Encoding.UTF8.GetString(plain);
    }

    public void Dispose() => _aes.Dispose();
}
