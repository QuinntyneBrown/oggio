using System.Globalization;
using System.Text;
using Oggio.Domain;
using TurnerSoftware.RobotsExclusionTools;

namespace Oggio.Infrastructure.Discovery;

// RFC 9309 §2.2.1. Combine all groups for our product, falling back to
// the wildcard groups. Some publishers use crawler names with digits.
// The path library can otherwise attach their rules to the previous group.
internal sealed record PublisherPolicy(RobotsFile Paths, TimeSpan Delay)
{
    public static PublisherPolicy Read(string text, Uri uri)
    {
        var fallback = new Rules();
        var product = new Rules();
        var seenRule = false;
        var any = false;
        var ours = false;
        var named = false;
        using var lines = new StringReader(text.TrimStart('\uFEFF'));
        while (lines.ReadLine() is { } line)
        {
            var delimiter = line.IndexOf(':');
            if (delimiter <= 0) continue;
            var field = line[..delimiter].Trim();
            var value = line[(delimiter + 1)..].Split('#', 2)[0].Trim();
            if (field.Equals("user-agent", StringComparison.OrdinalIgnoreCase))
            {
                if (seenRule) any = ours = seenRule = false;
                any |= value == "*";
                ours |= value.Equals(Product.Name, StringComparison.OrdinalIgnoreCase);
                named |= ours;
                continue;
            }
            if (!field.Equals("allow", StringComparison.OrdinalIgnoreCase) &&
                !field.Equals("disallow", StringComparison.OrdinalIgnoreCase) &&
                !field.Equals("crawl-delay", StringComparison.OrdinalIgnoreCase)) continue;
            seenRule = true;
            if (any) fallback.Add(field, value);
            if (ours) product.Add(field, value);
        }
        var chosen = named ? product : fallback;
        return new(chosen.Parse(uri), chosen.Delay);
    }

    private sealed class Rules
    {
        private readonly List<(string Field, string Path)> paths = [];
        public TimeSpan Delay { get; private set; } = TimeSpan.FromSeconds(10);

        public void Add(string field, string value)
        {
            if (field.Equals("crawl-delay", StringComparison.OrdinalIgnoreCase))
            {
                if (!double.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var seconds)
                    || seconds > TimeSpan.FromDays(1).TotalSeconds)
                    throw new InvalidDataException("Unsupported publisher delay.");
                if (seconds > Delay.TotalSeconds) Delay = TimeSpan.FromSeconds(seconds);
            }
            else if (value.Length > 0) paths.Add((field, value));
        }

        public RobotsFile Parse(Uri uri)
        {
            // The matcher takes the first match. RFC 9309 §2.2.2 gives
            // priority to the longest matching path, measured in octets.
            var text = new StringBuilder().AppendLine("User-agent: *");
            foreach (var (field, path) in paths.OrderByDescending(rule => Encoding.UTF8.GetByteCount(rule.Path))
                .ThenByDescending(rule => rule.Field.Equals("allow", StringComparison.OrdinalIgnoreCase)))
                text.Append(field).Append(": ").AppendLine(path);
            return new RobotsFileParser().FromString(text.ToString(), uri);
        }
    }
}
