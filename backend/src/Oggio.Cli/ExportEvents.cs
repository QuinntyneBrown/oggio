using Oggio.Infrastructure.Discovery;
using Oggio.Infrastructure.Transfer;
namespace Oggio.Cli;

/// <summary>Writes every current listing of one database to a new file, or writes nothing.</summary>
internal static class ExportEvents
{
    public static int Run(Target target, string path, TransferReport report, TextWriter error, CliEnvironment environment)
    {
        long read = 0;
        try
        {
            using var file = new OutputFile(path);
            using var writer = new TransferWriter(file.Stream);
            using (var transaction = TransferReader.Snapshot(target.Connection, target.Production))
            {
                writer.ReadDetails(transaction, target.Production);
                var directory = TransferReader.Directory(target.Connection, transaction, target.Production);
                // Once a new address has its own snapshot, the former one is history. Exporting it would
                // bring back events the publisher has since dropped.
                var superseded = directory.Where(source => source.FormerUrl != null &&
                        TransferReader.Row(target.Connection, transaction, target.Production, FeedStore.Id(source.Url)) is { Data: not "null" })
                    .Select(source => FeedStore.Id(source.FormerUrl!)).ToHashSet(StringComparer.Ordinal);
                var formats = directory
                    .SelectMany(source => new[] { (source.Url, source.Format), (Url: source.FormerUrl!, source.Format) })
                    .Where(pair => pair.Url != null).DistinctBy(pair => pair.Url).ToDictionary(pair => pair.Url, pair => pair.Format);
                foreach (var row in TransferReader.Rows(target.Connection, transaction, target.Production))
                {
                    environment.Cancel.ThrowIfCancellationRequested();
                    if (superseded.Contains(row.Id)) row.Data = "null";
                    if (EffectiveFeed.Blocks(row) is not { } blocks)
                    {
                        error.WriteLine($"The snapshot of source row {TransferReport.Digest(row.Id)} is unreadable. Nothing was exported.");
                        return Failed(report, read);
                    }
                    // Blocks with the same source and observation become one feed.
                    foreach (var group in blocks.GroupBy(b => (b.Source, b.CheckedAt, b.GeneratedAt)))
                    {
                        var listings = group.SelectMany(b => b.Listings).ToArray();
                        read += listings.Length;
                        writer.Write(new(group.Key.Source, group.Key.CheckedAt, group.Key.GeneratedAt, listings),
                            formats.GetValueOrDefault(group.Key.Source) is { Length: > 0 } format ? format : null);
                        report.Progress($"source {TransferReport.Digest(group.Key.Source)}: {listings.Length} events");
                        environment.Fault?.Invoke("export.feed");
                        environment.Cancel.ThrowIfCancellationRequested();
                    }
                }
            }
            writer.Finish();
            file.Publish();
            return report.Finish("completed", ExitCodes.Success, new { read, written = writer.Listings },
                $"{writer.Listings} events from {writer.Feeds} feeds written.");
        }
        catch (OperationCanceledException)
        {
            error.WriteLine("Cancelled. Nothing was exported.");
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            error.WriteLine("The output file could not be created. An existing file is never replaced.");
        }
        catch (System.Data.Common.DbException failure)
        {
            error.WriteLine(TargetResolver.Failure(failure).Message);
        }
        return Failed(report, read);
    }

    private static int Failed(TransferReport report, long read) =>
        report.Finish("failed", ExitCodes.Failed, new { read, written = 0 }, "Export failed.");
}
