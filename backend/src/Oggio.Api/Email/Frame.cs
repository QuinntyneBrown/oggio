using System.Text.Encodings.Web;

namespace Oggio.Api.Email;

/// <summary>L2-189 criteria 6 and 7: one column, no remote content, light and dark, and one-click unsubscribe.</summary>
internal static class Frame
{
    private const string Style =
            "body{margin:0;padding:16px;background:#ffffff;color:#1c1b2e;font-family:Arial,sans-serif;font-size:16px;line-height:1.5}" +
            "main{max-width:600px;margin:0 auto}h1{font-size:24px}h2{font-size:20px}a{color:#00287a}" +
            ".button{display:inline-block;min-height:44px;line-height:44px;padding:0 20px;border-radius:22px;background:#00287a;color:#ffffff;text-decoration:none}" +
            ".foot{font-size:16px;color:#4a4860}" +
            "@media (prefers-color-scheme:dark){body{background:#14131f;color:#f4f3fb}a{color:#b9c6ff}" +
            ".button{background:#b9c6ff;color:#14131f}.foot{color:#c4c2d6}}";

    public static Mail Mail(string to, string subject, string preheader, string body, string text, string unsubscribe) =>
        Plain(to, subject, preheader, body, text) with
        {
            Headers = new Dictionary<string, string>
            {
                ["List-Unsubscribe"] = $"<{unsubscribe}>",
                ["List-Unsubscribe-Post"] = "List-Unsubscribe=One-Click",
            },
        };

    /// <summary>A message with nothing to unsubscribe from.</summary>
    public static Mail Plain(string to, string subject, string preheader, string body, string text)
    {
        var html = "<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\">" +
            "<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">" +
            "<meta name=\"color-scheme\" content=\"light dark\"><style>" + Style +
            $"</style></head><body><div style=\"display:none\">{HtmlEncoder.Default.Encode(preheader)}</div><main>{body}</main></body></html>";
        return new(to, OneLine(subject), OneLine(preheader), html, text, new Dictionary<string, string>());
    }

    // A listing's title must never add a header.
    private static string OneLine(string value) => value.ReplaceLineEndings(" ");
}
