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
