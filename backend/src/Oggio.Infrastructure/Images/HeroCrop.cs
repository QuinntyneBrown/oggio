using SkiaSharp;

namespace Oggio.Infrastructure.Images;

/// <summary>The crops of a collection's hero (L2-327 criterion 8). Every crop is a JPEG, so link previews and mail apps read it.</summary>
public static class HeroCrop
{
    // A page crop is never drawn larger than the photo. Link previews and emails need their exact size.
    private static readonly Dictionary<string, (int Width, int Height, bool Exact)> Sizes = new()
    {
        ["640"] = (640, 274, false), ["1280"] = (1280, 549, false), ["2400"] = (2400, 1029, false),
        ["og"] = (1200, 630, true), ["email"] = (1200, 600, true)
    };

    public const int MinimumWidth = 2400;
    public const int MinimumHeight = 1000;

    /// <summary>
    /// A generated picture checked with the hero rules of an upload (L2-327, L2-357): landscape, at least
    /// 2400 × 1000 px, then encoded again by <see cref="PhotoEncoder"/>. A PNG over 8 MiB is first encoded as a JPEG.
    /// </summary>
    /// <exception cref="ArgumentException">The picture breaks a rule. The message says which.</exception>
    public static EncodedPhoto Encode(byte[] original)
    {
        var (width, height) = Size(original);
        if (width <= height) throw new ArgumentException("The picture is not wider than it is tall.");
        if (width < MinimumWidth || height < MinimumHeight)
            throw new ArgumentException($"The picture is {width} × {height}. A hero needs at least {MinimumWidth} × {MinimumHeight}.");
        if (original.Length > PhotoEncoder.MaximumBytes)
        {
            using var bitmap = SKBitmap.Decode(original) ?? throw new ArgumentException("The picture could not be read.");
            using var jpeg = bitmap.Encode(SKEncodedImageFormat.Jpeg, 92);
            original = jpeg.ToArray();
        }
        return PhotoEncoder.Encode(original, MinimumWidth);
    }

    private static (int Width, int Height) Size(byte[] original)
    {
        using var stream = new MemoryStream(original, writable: false);
        using var codec = SKCodec.Create(stream);
        if (codec?.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png))
            throw new ArgumentException("The picture is not a JPEG or PNG.");
        return (codec.Info.Width, codec.Info.Height);
    }

    public static bool Known(string focus, string size) => focus is "top" or "middle" or "bottom" && Sizes.ContainsKey(size);

    public static byte[] Render(byte[] photo, string focus, string size)
    {
        var (width, height, exact) = Sizes[size];
        using var source = SKBitmap.Decode(photo) ?? throw new InvalidOperationException("A stored photo could not be read.");
        var scale = Math.Min((float)source.Width / width, (float)source.Height / height);
        var (w, h) = (width * scale, height * scale);
        var x = (source.Width - w) / 2;
        var y = (source.Height - h) * focus switch { "top" => 0f, "bottom" => 1f, _ => 0.5f };
        if (!exact && scale < 1) (width, height) = ((int)w, (int)h);
        using var target = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Opaque));
        using var image = SKImage.FromBitmap(source);
        target.Canvas.DrawImage(image, SKRect.Create(x, y, w, h), SKRect.Create(width, height),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        using var drawn = target.Snapshot();
        using var encoded = drawn.Encode(SKEncodedImageFormat.Jpeg, 82);
        return encoded.ToArray();
    }
}

/// <summary>A smaller copy of an event's photo, for a card that draws it small (L2-342 criterion 4).</summary>
public static class CardPicture
{
    public const int Width = 640;

    /// <summary>The photo as a JPEG no wider than a card needs, or null when it is already that small.</summary>
    public static byte[]? Render(byte[] photo)
    {
        using var source = SKBitmap.Decode(photo);
        if (source == null || source.Width <= Width) return null;
        var size = new SKImageInfo(Width, (int)Math.Round(source.Height * (double)Width / source.Width), SKColorType.Rgba8888, SKAlphaType.Opaque);
        using var target = SKSurface.Create(size);
        using var image = SKImage.FromBitmap(source);
        target.Canvas.DrawImage(image, SKRect.Create(size.Width, size.Height), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        using var drawn = target.Snapshot();
        using var encoded = drawn.Encode(SKEncodedImageFormat.Jpeg, 80);
        return encoded.ToArray();
    }
}
