using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;

namespace Oggio.Api.Accounts;

/// <summary>
/// L2-220 criterion 4: a stored file needs a key that is not stored with it. Data Protection keeps its
/// keys in the database, so a second layer uses a key derived from a configured secret.
/// </summary>
public sealed class ExportSeal(IDataProtectionProvider protection, IConfiguration config)
{
    private const int NonceSize = 12, TagSize = 16;

    private byte[]? Key => config["Email:UnsubscribeKey"] is { Length: > 0 } secret
        ? HKDF.DeriveKey(HashAlgorithmName.SHA256, Convert.FromBase64String(secret), 32,
            info: Encoding.UTF8.GetBytes("Oggio.Export.File"))
        : null;

    public bool Ready => Key != null;

    private IDataProtector Inner => protection.CreateProtector("Oggio.Export");

    public byte[] Seal(byte[] content)
    {
        var inner = Inner.Protect(content);
        var sealedFile = new byte[NonceSize + TagSize + inner.Length];
        var nonce = sealedFile.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        using var cipher = new AesGcm(Key ?? throw new InvalidOperationException("No export key."), TagSize);
        cipher.Encrypt(nonce, inner, sealedFile.AsSpan(NonceSize + TagSize), sealedFile.AsSpan(NonceSize, TagSize));
        return sealedFile;
    }

    public byte[] Open(byte[] sealedFile)
    {
        var inner = new byte[sealedFile.Length - NonceSize - TagSize];
        using var cipher = new AesGcm(Key ?? throw new InvalidOperationException("No export key."), TagSize);
        cipher.Decrypt(sealedFile.AsSpan(0, NonceSize), sealedFile.AsSpan(NonceSize + TagSize),
            sealedFile.AsSpan(NonceSize, TagSize), inner);
        return Inner.Unprotect(inner);
    }
}
