using System.Buffers.Binary;
using System.Buffers.Text;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Oggio.Api.Push;

/// <summary>The server's key pair (RFC 8292). The private key never leaves the server.</summary>
public sealed record VapidKeys(string PublicKey, string PrivateKey, string Subject)
{
    public static VapidKeys? From(IConfiguration config)
    {
        if (config["Push:PublicKey"] is not { Length: 87 } open ||
            config["Push:PrivateKey"] is not { Length: 43 } secret ||
            config["Push:Subject"] is not { } subject ||
            !subject.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
            !DirectoryEntry.ValidEmail(subject[7..])) return null;

        // The browser binds to this public key. A different signing key would make every push fail.
        try
        {
            using var signer = ECDsa.Create(new ECParameters
            {
                Curve = ECCurve.NamedCurves.nistP256,
                D = Base64Url.DecodeFromChars(secret),
            });
            var point = signer.ExportParameters(false).Q;
            if (Base64Url.EncodeToString((byte[])[4, .. point.X!, .. point.Y!]) != open) return null;
            return new(open, secret, subject);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException or ArgumentException)
        {
            return null;
        }
    }
}

/// <summary>One message to one browser: encrypted for it (RFC 8291) and signed by this server (RFC 8292).</summary>
public static class WebPush
{
    public static HttpRequestMessage Build(string endpoint, string p256dh, string auth, byte[] payload, VapidKeys keys,
        DateTimeOffset now, TimeSpan life)
    {
        var browser = Base64Url.DecodeFromChars(p256dh);
        using var ours = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        using var theirs = ECDiffieHellman.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, Q = Point(browser) });
        var q = ours.ExportParameters(false).Q;
        byte[] sender = [4, .. q.X!, .. q.Y!];
        byte[] info = [.. "WebPush: info\0"u8, .. browser, .. sender];
        var salt = RandomNumberGenerator.GetBytes(16);
        var ikm = HKDF.DeriveKey(HashAlgorithmName.SHA256, ours.DeriveRawSecretAgreement(theirs.PublicKey), 32,
            Base64Url.DecodeFromChars(auth), info);
        var key = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 16, salt, "Content-Encoding: aes128gcm\0"u8.ToArray());
        var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 12, salt, "Content-Encoding: nonce\0"u8.ToArray());

        // One record: the payload and the 0x02 that marks the last one.
        byte[] plain = [.. payload, 2];
        var cipher = new byte[plain.Length];
        var tag = new byte[16];
        using (var aes = new AesGcm(key, 16)) aes.Encrypt(nonce, plain, cipher, tag);
        var size = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(size, 4096);
        var content = new ByteArrayContent([.. salt, .. size, (byte)sender.Length, .. sender, .. cipher, .. tag]);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        content.Headers.ContentEncoding.Add("aes128gcm");

        var request = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = content };
        // L2-196: the push service drops it after this, so a late push never shows a stale pick.
        request.Headers.Add("TTL", ((int)life.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture));
        request.Headers.Add("Urgency", "normal");
        request.Headers.TryAddWithoutValidation("Authorization",
            $"vapid t={Token(new Uri(endpoint), keys, now)}, k={keys.PublicKey}");
        return request;
    }

    private static string Token(Uri endpoint, VapidKeys keys, DateTimeOffset now)
    {
        var open = Base64Url.DecodeFromChars(keys.PublicKey);
        using var signer = ECDsa.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256, Q = Point(open), D = Base64Url.DecodeFromChars(keys.PrivateKey),
        });
        static string Part(object value) => Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(value));
        var body = Part(new { typ = "JWT", alg = "ES256" }) + "." + Part(new
        {
            aud = endpoint.GetLeftPart(UriPartial.Authority), exp = now.AddHours(12).ToUnixTimeSeconds(), sub = keys.Subject,
        });
        return body + "." + Base64Url.EncodeToString(signer.SignData(Encoding.ASCII.GetBytes(body), HashAlgorithmName.SHA256));
    }

    private static ECPoint Point(byte[] key) => new() { X = key[1..33], Y = key[33..65] };
}
