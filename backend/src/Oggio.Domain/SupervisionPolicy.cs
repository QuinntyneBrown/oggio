namespace Oggio.Domain;

public record SupervisionBand(int ThroughAge, int ChildrenPerCaregiver);

// A planning estimate for a group that stays together. Do not assume a
// swimming test, special equipment, or a child acting as another's caregiver.
public record SupervisionPolicy(Uri Evidence, SupervisionBand[] Bands)
{
    public int PlanFor(int[] ages)
    {
        var count = 0;
        var limit = int.MaxValue;
        foreach (var age in ages)
        {
            var band = Bands.FirstOrDefault(b => age <= b.ThroughAge);
            if (band == null) continue;
            count++;
            limit = Math.Min(limit, band.ChildrenPerCaregiver);
        }
        return count == 0 ? 0 : 1 + (count - 1) / limit;
    }
}
