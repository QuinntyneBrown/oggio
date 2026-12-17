using System.Security.Cryptography;
using SkiaSharp;

namespace Oggio.Infrastructure.Images;

/// <summary>A photo decoded and encoded again, with nothing of the original file left but its pixels.</summary>
public sealed record EncodedPhoto(byte[] Bytes, string ContentType, int Width, int Height, string Hash)
{
    public string Size => Bytes.Length >= 1024 * 1024
        ? FormattableString.Invariant($"{Bytes.Length / 1048576d:F1} MB")
        : $"{(Bytes.Length + 1023) / 1024} KB";
    public string Dims => $"{Width} × {Height}";
}

/// <summary>
/// The one set of photo rules for Event Images (L2-116) and for og (L2-345): landscape JPEG or PNG, upright,
/// at most 8 MiB and 24 megapixels, decoded and encoded again so that metadata and file names are dropped.
/// </summary>
public static class PhotoEncoder
{
    public const int MaximumBytes = 8 * 1024 * 1024;
    /// <summary>Photos an editor uploads.</summary>
    public const int UploadWidth = 1600;
    /// <summary>Photos og takes from an organiser's listing or generates: web size (L2-345).</summary>
    public const int WebWidth = 1024;

    // Keep simultaneous decodes from exhausting the small API container.
    public static readonly SemaphoreSlim Decoder = new(1);

    /// <summary>The SHA-256 of the bytes as given, so that the same file or download is recognised again.</summary>
    public static string HashOf(ReadOnlySpan<byte> original) => Convert.ToHexStringLower(SHA256.HashData(original));

    /// <exception cref="ArgumentException">The photo breaks a rule. The message says what to do.</exception>
    public static EncodedPhoto Encode(byte[] original, int minimumWidth)
    {
        if (original.Length is <= 0 or > MaximumBytes)
            throw new ArgumentException("Choose a JPG or PNG up to 8 MB.");
        using var stream = new MemoryStream(original, writable: false);
        using var codec = SKCodec.Create(stream);
        if (codec == null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png))
            throw new ArgumentException("Choose a JPG or PNG.");
        var (width, height) = (codec.Info.Width, codec.Info.Height);
        if (width < minimumWidth || width <= height || codec.EncodedOrigin != SKEncodedOrigin.TopLeft)
            throw new ArgumentException($"Save a landscape photo upright and at least {minimumWidth} px wide.");
        if ((long)width * height > 24_000_000)
            throw new ArgumentException("Resize this photo to 24 megapixels or less.");
        // Decode every pixel. Discard the original file, location metadata
        // and filename. Never serve a client-provided content type.
        using var bitmap = new SKBitmap(width, height);
        if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success)
            throw new ArgumentException("Couldn’t read this photo. Try another file.");
        using var encoded = bitmap.Encode(codec.EncodedFormat, 90);
        if (encoded == null || encoded.Size > MaximumBytes)
            throw new ArgumentException("Resize this photo and try again.");
        return new(encoded.ToArray(), codec.EncodedFormat == SKEncodedImageFormat.Jpeg ? "image/jpeg" : "image/png",
            width, height, HashOf(original));
    }
}
