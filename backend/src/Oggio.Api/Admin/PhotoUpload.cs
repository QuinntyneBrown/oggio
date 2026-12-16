using System.Globalization;
using Microsoft.Extensions.Caching.Memory;
using Oggio.Infrastructure;
using SkiaSharp;

namespace Oggio.Api;

internal static class PhotoUpload
{
    public const int MaximumBytes = 8 * 1024 * 1024;
    // Keep simultaneous decodes from exhausting the small API container.
    private static readonly SemaphoreSlim Decoder = new(1);

    public static async Task<byte[]> Preview(IMemoryCache cache, Guid id, Func<Stream> open, int width, CancellationToken token)
    {
        var key = ("home-photo", id, width);
        if (cache.Get<byte[]>(key) is { } cached) return cached;
        await Decoder.WaitAsync(token);
        try
        {
            // Concurrent requests for this size share the first completed decode.
            if (cache.Get<byte[]>(key) is { } ready) return ready;
            using var stream = open();
            using var photo = SKBitmap.Decode(stream);
            width = Math.Min(width, photo.Width);
            var height = Math.Max(1, (int)Math.Round((double)photo.Height * width / photo.Width));
            using var preview = photo.Resize(new SKImageInfo(width, height), new SKSamplingOptions(SKFilterMode.Linear));
            using var encoded = preview.Encode(SKEncodedImageFormat.Webp, 85);
            return cache.Set(key, encoded.ToArray(), TimeSpan.FromMinutes(10));
        }
        finally { Decoder.Release(); }
    }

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
