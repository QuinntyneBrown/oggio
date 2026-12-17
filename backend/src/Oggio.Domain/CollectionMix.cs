namespace Oggio.Domain;

// Merges the lists of a carousel's collections into one (L2-331 criterion 5).
public static class CollectionMix
{
    /// <summary>
    /// The first <paramref name="limit"/> events. <c>mix</c> takes one from each list in turn and passes over a list that
    /// has run out. <c>sequence</c> takes all of one list, then the next. Neither repeats an event. <c>From</c> is the
    /// position of the list that gave it.
    /// </summary>
    public static (string Id, int From)[] Combine(IReadOnlyList<string[]> lists, string combine, int limit)
    {
        var all = combine == "sequence" ? lists.SelectMany((list, from) => list.Select(id => (Id: id, From: from)))
            : InTurn([.. lists.Select(list => new Queue<string>(list))]);
        return [.. all.DistinctBy(x => x.Id).Take(limit)];
    }

    private static IEnumerable<(string Id, int From)> InTurn(Queue<string>[] lists)
    {
        // An event that an earlier turn took does not use up its list's turn.
        var taken = new HashSet<string>();
        while (lists.Any(list => list.Count > 0))
            for (var from = 0; from < lists.Length; from++)
                while (lists[from].TryDequeue(out var id))
                    if (taken.Add(id))
                    {
                        yield return (id, from);
                        break;
                    }
    }
}
