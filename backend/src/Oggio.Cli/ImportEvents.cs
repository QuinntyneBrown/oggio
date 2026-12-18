using Oggio.Infrastructure.Collections;
using Oggio.Infrastructure.Transfer;
namespace Oggio.Cli;

/// <summary>Validates a file, compares it with the destination and, when asked, applies it.</summary>
internal static class ImportEvents
{
    public static int Run(Target target, string path, bool preview, TransferReport report, TextWriter error,
        CliEnvironment environment)
    {
        var counts = new ImportCounts();
        long read = 0;
        (long? Added, long? Updated) committed = (0, 0);
        int Finish(string outcome, int exit, string sentence) => report.Finish(outcome, exit, new
        {
            read, proposed = new { added = counts.Added, updated = counts.Updated }, unchanged = counts.Unchanged,
            older = counts.Older, conflicts = counts.Conflicts, rejected = counts.Rejected,
            committed = new { added = committed.Added, updated = committed.Updated }
        }, sentence);

        try
        {
            using var staged = new StagedFile();
            ValidationResult valid;
            try
            {
                using var file = File.OpenRead(path);
                valid = TransferReaderV1.Read(file, environment.Clock.GetUtcNow(), staged, environment.Cancel);
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                error.WriteLine("The input file could not be read.");
                return Finish("failed", ExitCodes.Failed, "Nothing was changed.");
            }
            read = valid.ReadCount;
            if (!valid.IsValid)
            {
                foreach (var issue in valid.Issues) error.WriteLine($"{issue.Path}  {issue.Code}");
                if (valid.ErrorCount > valid.Issues.Count) error.WriteLine($"{valid.ErrorCount - valid.Issues.Count} more problems are not listed.");
                return Finish("invalid", ExitCodes.Usage, "The file is invalid. Nothing was changed.");
            }
            staged.Seal();

            var plan = ImportPlanner.Compare(staged, target.Connection, target.Production, environment.Cancel);
            counts = plan.Counts;
            foreach (var source in plan.Sources)
                report.Progress($"source {TransferReport.Digest(source.Url)}: {source.Added} to add, {source.Updated} to update");
            foreach (var note in plan.Notes)
                error.WriteLine($"source {TransferReport.Digest(note.Source)} {note.Path}  {note.Reason}{(note.Event == null ? "" : $"  event {note.Event}")}");
            if (counts.Rejected + counts.Conflicts > plan.Notes.Count)
                error.WriteLine($"{counts.Rejected + counts.Conflicts - plan.Notes.Count} more are not listed.");

            var summary = $"{counts.Added} to add, {counts.Updated} to update, {counts.Unchanged} unchanged, " +
                $"{counts.Older} older, {counts.Conflicts} conflicting, {counts.Rejected} rejected.";
            if (!plan.CanApply)
                return Finish("conflict", ExitCodes.Usage, summary + " Resolve the conflicts. Nothing was changed.");
            // The tags the file gives its events are added to those events (L2-397 criterion 6). None is taken off, so
            // the same file can be imported again, and a file without tags changes none.
            var retags = new List<(string Event, string[] Add)>();
            if (staged.Tagged() is { Count: > 0 } tagged)
            {
                if (!preview && !CollectionEditStore.May(target.Connection, target.Production, "dbo.SetItemTags"))
                {
                    error.WriteLine("The file carries tags and your sign-in cannot store them. Ask an owner to run infra/setup.ps1 -PermissionsOnly, which lets oggio_transfer_writer store tags.");
                    return Finish("refused", ExitCodes.Refused, "Nothing was changed.");
                }
                var stored = TagCommands.Read(target);
                foreach (var group in tagged.GroupBy(entry => entry.Event, StringComparer.Ordinal))
                {
                    var wanted = TagCommands.Of(stored, Oggio.Domain.TagRules.Event, group.Key).Concat(group.SelectMany(entry => entry.Tags))
                        .DistinctBy(Oggio.Domain.TagRules.Key).ToArray();
                    if (TagCommands.Plan(stored, Oggio.Domain.TagRules.Event, group.Key, wanted).Add is { Length: > 0 } add) retags.Add((group.Key, add));
                }
                if (retags.Count > 0) summary += $" Tags to add to {retags.Count} {(retags.Count == 1 ? "event" : "events")}.";
            }
            var (outcome, exit) = counts.Rejected > 0 ? ("completedWithExclusions", ExitCodes.Excluded) : ("completed", ExitCodes.Success);
            if (preview) return Finish(outcome, exit, summary + " Preview only. Nothing was changed.");

            environment.Fault?.Invoke("import.compared");
            TransferCommitter.Apply(staged, plan, target.Connection, target.Production, environment.Cancel, environment.Fault);
            committed = (counts.Added, counts.Updated);
            if (retags.Count > 0)
            {
                using var transaction = target.Connection.BeginTransaction();
                var ticks = environment.Clock.GetUtcNow().UtcTicks;
                foreach (var (id, add) in retags) TagCommands.Set(target, transaction, Oggio.Domain.TagRules.Event, id, add, [], ticks);
                transaction.Commit();
            }
            return Finish(outcome, exit, summary + " Committed.");
        }
        catch (ConcurrentChangeException)
        {
            error.WriteLine("A compared source changed while importing. Nothing was changed. Run the command again.");
        }
        catch (CommitUnknownException)
        {
            committed = (null, null);
            error.WriteLine("The connection was lost while committing, so the outcome is unknown. Compare before trying again:");
            error.WriteLine($"  og events import --{(target.Production ? "production" : "local")} --input {Quote(Path.GetFullPath(path))} --dry-run");
            return Finish("unknown", ExitCodes.Failed, "The outcome is unknown.");
        }
        catch (OperationCanceledException)
        {
            error.WriteLine("Cancelled.");
        }
        catch (InvalidDataException failure)
        {
            error.WriteLine(failure.Message);
        }
        catch (System.Data.Common.DbException failure)
        {
            var known = TargetResolver.Failure(failure);
            error.WriteLine(known.Message);
            if (known.Exit == ExitCodes.Refused) return Finish("refused", known.Exit, "Nothing was changed.");
        }
        catch (IOException)
        {
            error.WriteLine("Storage failed.");
        }
        return Finish("failed", ExitCodes.Failed, "Nothing was changed.");
    }

    // One argument for PowerShell on Windows and for a POSIX shell elsewhere.
    private static string Quote(string value) =>
        $"'{value.Replace("'", OperatingSystem.IsWindows() ? "''" : "'\\''")}'";
}
