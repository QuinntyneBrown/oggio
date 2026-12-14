using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

internal static class LocalHttps
{
    public static HttpClient Client(string runtime) => DataServices.CalendarClient(primary =>
        new CalendarProtocol(primary, (message, token) => Request(runtime, message, token)));

    private sealed record Reply(int Status, byte[] Body, string? ContentType, string? Robots,
        string? Tag, string? Modified);

    // The same runtime that launched ingest supplies modern TLS on macOS.
    // Only the public request goes to stdin. No inherited environment,
    // shell, application data, credentials, redirects or temporary files.
    private static async Task<HttpResponseMessage> Request(string runtime, HttpRequestMessage message, CancellationToken token)
    {
        var start = new ProcessStartInfo(runtime)
        {
            UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true,
            ArgumentList = { Path.Combine(AppContext.BaseDirectory, "calendar-https.mjs") }
        };
        start.Environment.Clear();
        using var process = Process.Start(start) ?? throw new HttpRequestException("Cannot start local HTTPS reader.");
        try
        {
            await JsonSerializer.SerializeAsync(process.StandardInput.BaseStream, new
            {
                url = message.RequestUri!.AbsoluteUri, limit = DataServices.CalendarByteLimit,
                agent = message.Headers.UserAgent.ToString(), accept = message.Headers.Accept.ToString(),
                tag = message.Headers.IfNoneMatch.ToString(),
                modified = message.Headers.IfModifiedSince?.ToString("R", System.Globalization.CultureInfo.InvariantCulture)
            }, cancellationToken: token);
            process.StandardInput.Close();
            var payload = await process.StandardOutput.ReadToEndAsync(token);
            await process.WaitForExitAsync(token);
            if (process.ExitCode != 0 || JsonSerializer.Deserialize<Reply>(payload) is not { } reply ||
                reply.Body.Length > DataServices.CalendarByteLimit)
                throw new HttpRequestException("Calendar TLS 1.3 request failed.");
            var result = new HttpResponseMessage((HttpStatusCode)reply.Status)
            {
                RequestMessage = message, Content = new ByteArrayContent(reply.Body)
            };
            if (reply.Robots != null) result.Headers.TryAddWithoutValidation("X-Robots-Tag", reply.Robots);
            if (reply.Tag != null) result.Headers.TryAddWithoutValidation("ETag", reply.Tag);
            if (reply.Modified != null) result.Content.Headers.TryAddWithoutValidation("Last-Modified", reply.Modified);
            if (reply.ContentType != null) result.Content.Headers.TryAddWithoutValidation("Content-Type", reply.ContentType);
            return result;
        }
        catch (Exception error) when (error is IOException or JsonException)
        {
            throw new HttpRequestException("Invalid local HTTPS response.", error);
        }
        finally
        {
            if (!process.HasExited) process.Kill();
        }
    }
}
