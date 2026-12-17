using Oggio.Infrastructure.Images;
using SkiaSharp;

namespace Oggio.Api;

/// <summary>Checks a hero against its own rules, then cleans it as every photo is (L2-327 criteria 3 and 4).</summary>
internal static class HeroUpload
{
    private const int Width = 2400;
    private const int Height = 1000;

    public static async Task<EncodedPhoto> Read(IFormFile? file, CancellationToken token)
    {
        if (file is not { Length: > 0 }) throw new ArgumentException("Choose a JPEG or PNG.");
        if (file.Length > PhotoEncoder.MaximumBytes) throw new ArgumentException("This image is over 8 MB.");
        var original = new byte[file.Length];
        await using (var stream = file.OpenReadStream()) await stream.ReadExactlyAsync(original, token);
        await PhotoEncoder.Decoder.WaitAsync(token);
        try
        {
            Check(original);
            return PhotoEncoder.Encode(original, Width);
        }
        finally { PhotoEncoder.Decoder.Release(); }
    }

    // Read from the header alone. PhotoEncoder checks again what the two share.
    private static void Check(byte[] original)
    {
        using var stream = new MemoryStream(original, writable: false);
        using var codec = SKCodec.Create(stream);
        if (codec?.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png))
            throw new ArgumentException("Choose a JPEG or PNG.");
        var (width, height) = (codec.Info.Width, codec.Info.Height);
        if (width <= height) throw new ArgumentException("Choose an image that is wider than it is tall.");
        if (width < Width || height < Height)
            throw new ArgumentException($"This image is {width} × {height}. Choose one at least {Width} × {Height}.");
    }
}
