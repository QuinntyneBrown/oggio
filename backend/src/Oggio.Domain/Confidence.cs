namespace Oggio.Domain;

public static class Confidence
{
    public static string Label(int days, TimeSpan age, int sources)
    {
        if (days == 0 && age.TotalHours <= 25) return "Verified";
        if (age.TotalHours <= 48 && (days <= 3 || days <= 7 && sources >= 2)) return "Likely";
        return "Early look";
    }
}
