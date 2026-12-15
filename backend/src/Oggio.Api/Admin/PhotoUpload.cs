using System.Globalization;
using Oggio.Infrastructure;
using SkiaSharp;

namespace Oggio.Api;

internal static class PhotoUpload
{
    public const int MaximumBytes = 8 * 1024 * 1024;
    // Keep simultaneous decodes from exhausting the small API container.
    private static readonly SemaphoreSlim Decoder = new(1);

    public static async Task<(AdminPhoto Photo, EventImage Details)> Read(IFormFile? file, string member,
        DateTimeOffset now, CancellationToken token)
    {
        if (file == null || file.Length is <= 0 or > MaximumBytes)
            throw new ArgumentException("Choose a JPG or PNG up to 8 MB.");
        await Decoder.WaitAsync(token);
        try
        {
            using var stream = file.OpenReadStream();
            using var codec = SKCodec.Create(stream);
            if (codec == null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png))
                throw new ArgumentException("Choose a JPG or PNG.");
            var (width, height) = (codec.Info.Width, codec.Info.Height);
            if (width < 1600 || width <= height || codec.EncodedOrigin != SKEncodedOrigin.TopLeft)
                throw new ArgumentException("Save a landscape photo upright and at least 1600 px wide.");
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
            var id = Guid.NewGuid();
            var photo = new AdminPhoto { Id = id, Bytes = encoded.ToArray(),
                ContentType = codec.EncodedFormat == SKEncodedImageFormat.Jpeg ? "image/jpeg" : "image/png" };
            var size = encoded.Size >= 1024 * 1024 ? FormattableString.Invariant($"{encoded.Size / 1048576d:F1} MB")
                : $"{(encoded.Size + 1023) / 1024} KB";
            var day = TimeZoneInfo.ConvertTime(now, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto"))
                .ToString("d MMM", CultureInfo.InvariantCulture);
            return (photo, new EventImage(id.ToString("N"), $"/api/admin/photos/{id:N}", "", size,
                $"{width} × {height}", member, day));
        }
        finally { Decoder.Release(); }
    }
}
