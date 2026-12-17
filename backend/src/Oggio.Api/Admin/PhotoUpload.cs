using System.Globalization;
using Microsoft.Extensions.Caching.Memory;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Images;
using SkiaSharp;

namespace Oggio.Api;

internal static class PhotoUpload
{
    public const int MaximumBytes = PhotoEncoder.MaximumBytes;
    private static SemaphoreSlim Decoder => PhotoEncoder.Decoder;

    public static async Task<byte[]> Preview(IMemoryCache cache, Guid id, Func<Stream> open,
        int width, int height, CancellationToken token)
    {
        var key = ("home-photo", id, width, height);
        if (cache.Get<byte[]>(key) is { } cached) return cached;
        await Decoder.WaitAsync(token);
        try
        {
            // Concurrent requests for this size share the first completed decode.
            if (cache.Get<byte[]>(key) is { } ready) return ready;
            using var stream = open();
            using var photo = SKBitmap.Decode(stream);
            // Match object-fit: cover. Keep enough vertical detail for tall panes and never upscale.
            width = Math.Min(width, photo.Width);
            height = Math.Min(height, photo.Height);
            var scale = Math.Min((float)photo.Width / width, (float)photo.Height / height);
            var x = (photo.Width - width * scale) / 2;
            var y = (photo.Height - height * scale) / 2;
            using var preview = new SKBitmap(width, height);
            using var image = SKImage.FromBitmap(photo);
            using var canvas = new SKCanvas(preview);
            canvas.DrawImage(image, new SKRect(x, y, photo.Width - x, photo.Height - y),
                SKRect.Create(width, height), new SKSamplingOptions(SKFilterMode.Linear));
            using var encoded = preview.Encode(SKEncodedImageFormat.Webp, 85);
            return cache.Set(key, encoded.ToArray(), TimeSpan.FromMinutes(10));
        }
        finally { Decoder.Release(); }
    }

    /// <summary>The day a photo was added, as the gallery shows it.</summary>
    public static string Day(DateTimeOffset now) =>
        TimeZoneInfo.ConvertTime(now, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")).ToString("d MMM", CultureInfo.InvariantCulture);

    public static async Task<(AdminPhoto Photo, EventImage Details)> Read(IFormFile? file, string member,
        DateTimeOffset now, CancellationToken token)
    {
        if (file == null || file.Length is <= 0 or > MaximumBytes)
            throw new ArgumentException("Choose a JPG or PNG up to 8 MB.");
        var original = new byte[file.Length];
        await using (var stream = file.OpenReadStream()) await stream.ReadExactlyAsync(original, token);
        await Decoder.WaitAsync(token);
        try
        {
            var encoded = PhotoEncoder.Encode(original, PhotoEncoder.UploadWidth);
            var id = Guid.NewGuid();
            var photo = new AdminPhoto { Id = id, Bytes = encoded.Bytes, ContentType = encoded.ContentType };
            return (photo, new EventImage(id.ToString("N"), $"/api/admin/photos/{id:N}", "", encoded.Size,
                encoded.Dims, member, Day(now)));
        }
        finally { Decoder.Release(); }
    }
}
