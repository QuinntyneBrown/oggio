using Oggio.Application.Discovery;
using Oggio.Domain;
using System.Xml.Linq;
using AngleSharp.Html.Parser;
namespace Oggio.Infrastructure.Discovery;

public class FeedAdapter : IEventAdapter
{
    public string Format => "rss";
    public IEnumerable<Listing> Parse(Source source, string content)
    {
        var xml = XDocument.Parse(content.Trim());
        foreach (var item in xml.Descendants().Where(e => e.Name.LocalName is "item" or "entry"))
        {
            XElement? Field(string name) => item.Elements().FirstOrDefault(e => e.Name.LocalName.Equals(name, StringComparison.OrdinalIgnoreCase));
            var link = Field("link");
            var url = link?.Attribute("href")?.Value ?? link?.Value;
            var name = Field("title")?.Value;
            var start = Facts.ParseDate(Field("startdate")?.Value ?? Field("when")?.Attribute("startTime")?.Value, source.Zone);
            var end = Facts.ParseDate(Field("enddate")?.Value ?? Field("when")?.Attribute("endTime")?.Value, source.Zone);
            var venue = Field("location")?.Value ?? Field("where")?.Attribute("valueString")?.Value;
            var unknown = false;
            if (start == null && source.Region == "Ottawa" && Field("description") is { } description)
            {
                var html = new HtmlParser().ParseDocument(description.Value);
                var date = html.QuerySelector(".date-display-single");
                if (date == null || !html.Body!.TextContent.Contains("all ages", StringComparison.OrdinalIgnoreCase) ||
                  name?.Contains("storytime", StringComparison.OrdinalIgnoreCase) != true) continue;
                start = Facts.ParseDate(date.TextContent, source.Zone);
                venue = html.Body.TextContent.Split(date.TextContent).Last().Trim();
                // With no published finish, reserve the rest of the local day.
                if (start is { } at)
                {
                    var local = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(at, source.Zone);
                    end = Facts.ParseDate(local.Date.AddDays(1).ToString("s"), source.Zone);
                    unknown = true;
                }
            }
            if (Facts.Make(source, name, venue, url, start, end, unknownEnd: unknown) is { } result) yield return result;
        }
    }
}
