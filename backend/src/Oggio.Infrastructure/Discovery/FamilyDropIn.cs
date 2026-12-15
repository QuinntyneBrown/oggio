using System.Text.RegularExpressions;
using AngleSharp.Dom;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class LocalProgramAdapter
{
    private sealed record FamilyDropIn(bool Free, bool NoAdvanceRegistration);

    // Some layouts omit the whole audience sidebar. A visit still needs
    // an explicit invitation to children and adults, and a supervision
    // requirement in this programme's own description. Never infer either
    // from a venue name, an attraction elsewhere on the page or a title.
    private static FamilyDropIn? SupervisedDropIn(IDocument page, string title, string venue)
    {
        const string hidden = "[hidden],[aria-hidden=true],template,del,s,strike";
        if (page.QuerySelectorAll("h1.event-title") is not [var heading] ||
            page.QuerySelectorAll("[aria-label='Event location'] a") is not [var location] ||
            page.QuerySelectorAll(".event-content") is not [var body] ||
            page.QuerySelectorAll(".recurring-events-schedule") is not [var times] ||
            heading.NextElementSibling is not { LocalName: "p" } lead || !lead.ClassList.Contains("lead") ||
            lead.ParentElement != body.ParentElement ||
            new[] { heading, lead, location, body, times }.Any(e => e.Closest(hidden) != null) ||
            new[] { heading, lead, location, body }.Any(e => e.QuerySelector(hidden) != null) ||
            body.QuerySelector("h1,h2,h3,h4,h5,h6,time") != null) return null;

        var intro = WordsIn(lead);
        var description = WordsIn(body);
        var evidence = title + " " + intro + " " + description;
        if (intro.Length is < 1 or > 400 || description.Length is < 1 or > 4000 ||
            Unavailable(evidence) || !InPerson(evidence, venue) || AgeLimited(evidence) ||
            AdditionalLimits().IsMatch(WalkInStatement().Replace(evidence, " ")) || CalendarDate().IsMatch(evidence) ||
            !DropIn().IsMatch(description) || !Together().IsMatch(description) ||
            !Supervised().IsMatch(description)) return null;

        // Keep any posted price or donation field authoritative. Free parking,
        // an included activity or a member discount cannot establish entry.
        var statement = intro.TrimEnd('!', '.');
        var suffix = " at " + venue;
        if (statement.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            statement = statement[..^suffix.Length];
        var noBooking = WalkInStatement().IsMatch(description) &&
            !BookingCondition().IsMatch(WalkInStatement().Replace(evidence, " ")) &&
            body.QuerySelector("a,button,form") == null;
        return new(ExplicitlyFree().IsMatch(statement) && !CostOrCondition().IsMatch(evidence), noBooking);
    }

    private const RegexOptions Compare = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;

    [GeneratedRegex(@"\bdrop[ -]in\b", Compare)]
    private static partial Regex DropIn();

    [GeneratedRegex(@"\b(?:children|kids) (?:and|with|&) (?:their )?(?:parents|caregivers|adults)\b", Compare)]
    private static partial Regex Together();

    [GeneratedRegex(@"(?:^|[.!?] )(?:adult supervision is required|children must be accompanied by an adult)(?=[,!.]|$)", Compare)]
    private static partial Regex Supervised();

    // A drop-in can still require a reservation or a ticket. Only carry a
    // direct statement for this programme, without a competing instruction.
    [GeneratedRegex(@"(?:^|[.!?] |, but )no (?:pre[ -]?)?registration (?:is )?(?:necessary|needed|required)" +
        @"(?=$|[.!]|[—–]just drop in\b)", Compare)]
    private static partial Regex WalkInStatement();

    [GeneratedRegex(@"\b(?:pre[ -]?)?(?:regist\w*|book\w*|reserv\w*|tickets?|passes|sign[ -]?up|rsvp|enrol\w*|unless|if)\b", Compare)]
    private static partial Regex BookingCondition();

    [GeneratedRegex(@"\b(?:ages?|years?|months?|grades?|older|younger|under|over|infants?|toddlers?|teens?|" +
        @"limited to|only|restricted|members|exclusive|except|not|no drop|registration (?:is )?required)\b|\d", Compare)]
    private static partial Regex AdditionalLimits();

    [GeneratedRegex(@"\A(?:(?:\p{L}+ ){1,8}for )?(?:free family (?:fun|activities|games|crafts)|admission is free)\z", Compare)]
    private static partial Regex ExplicitlyFree();

    [GeneratedRegex(@"\$|\b(?:fees?|admission fee|discounts?|tickets?|purchases?|payments?|donations?|charges?|costs?|" +
        @"included|surcharge|not free|no free|if|unless|with admission|paid|pay)\b", Compare)]
    private static partial Regex CostOrCondition();
}
