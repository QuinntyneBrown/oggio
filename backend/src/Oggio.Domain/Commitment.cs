using System.Globalization;
namespace Oggio.Domain;

public record Commitment(Guid Id, string Name, string Day, string Start, string End, string Who = "Everyone", string Where = "")
{
    public bool IsValid() => Name.Length is > 0 and <= 60 && Where.Length <= 80 && Enum.GetNames<DayOfWeek>().Contains(Day)
       && TimeOnly.TryParseExact(Start, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var begin)
       && TimeOnly.TryParseExact(End, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var finish)
       && finish > begin;
}
