using System.Text.RegularExpressions;
using Oggio.Api.Controllers;

namespace Oggio.Api;

/// <summary>
/// L2-093: an API request body is at most 16 KiB, declared or streamed. The two exceptions are the
/// Admin uploads of an event photo (L2-116) and a collection's hero (L2-327), multipart POSTs that keep their
/// own limit of one photo and its form overhead; the 8 MiB file and image rules are checked by
/// <see cref="PhotoUpload"/> and <see cref="HeroUpload"/>. Saving or publishing a collection takes 64 KiB, because its
/// twelve sections can hold 14,400 characters of text (L2-329).
/// Nothing is raised for any other request.
/// </summary>
internal static partial class BodyLimit
{
    public const int Bytes = 16 * 1024;
    private const int AccountBytes = 1024;
    private const int CollectionBytes = 64 * 1024;

    [GeneratedRegex("^/api/admin/((?:manual-)?events/[^/]+/images|collections/heroes)/?$", RegexOptions.IgnoreCase)]
    private static partial Regex PhotoRoute();

    [GeneratedRegex("^(PUT /api/admin/collections/[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}|POST /api/admin/collections/[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}/publish)/?$", RegexOptions.IgnoreCase)]
    private static partial Regex CollectionRoute();

    // L2-188: the account's own writes are tiny, and take at most 1 KiB.
    private static int For(HttpRequest request) =>
        request.Path.StartsWithSegments("/api/account") ? AccountBytes :
        CollectionRoute().IsMatch($"{request.Method} {request.Path}") ? CollectionBytes : Bytes;

    internal static bool IsPhotoUpload(HttpRequest request) =>
        HttpMethods.IsPost(request.Method) && PhotoRoute().IsMatch(request.Path.Value ?? "") &&
        request.ContentType?.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase) == true;

    public static void UseBodyLimit(this WebApplication app) =>
        app.Use(async (context, next) =>
        {
            var request = context.Request;
            if (!request.Path.StartsWithSegments("/api") || IsPhotoUpload(request)) { await next(); return; }
            var limit = For(request);
            if (request.ContentLength > limit) { await TooLarge(context); return; }
            // A body with no length (chunked) is counted as it is read, before anything is saved.
            request.Body = new Counted(request.Body, limit);
            try { await next(); }
            catch (TooLargeException) when (!context.Response.HasStarted) { await TooLarge(context); }
        });

    private static Task TooLarge(HttpContext context)
    {
        // Same cap, including streamed requests. Group answers use L2-230's 400 response.
        var request = context.Request;
        var group = HttpMethods.IsPut(request.Method) &&
            request.Path.StartsWithSegments("/api/steps", out var rest) && GroupBody.IsGroup(rest.Value?.Trim('/') ?? "");
        return Results.Problem(statusCode: group ? StatusCodes.Status400BadRequest : StatusCodes.Status413PayloadTooLarge,
            detail: "The request is too large.").ExecuteAsync(context);
    }

    private sealed class TooLargeException : IOException;

    private sealed class Counted(Stream inner, int limit) : Stream
    {
        private long read;
        private int Count(int n)
        {
            read += n;
            if (read > limit) throw new TooLargeException();
            return n;
        }
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken token = default) =>
            Count(await inner.ReadAsync(buffer, token));
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken token) =>
            ReadAsync(buffer.AsMemory(offset, count), token).AsTask();
        public override int Read(byte[] buffer, int offset, int count) => Count(inner.Read(buffer, offset, count));
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
