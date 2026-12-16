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
        var committed = (Added: 0L, Updated: 0L);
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
            var (outcome, exit) = counts.Rejected > 0 ? ("completedWithExclusions", ExitCodes.Excluded) : ("completed", ExitCodes.Success);
            if (preview) return Finish(outcome, exit, summary + " Preview only. Nothing was changed.");
            error.WriteLine("og events import is not available in this version yet.");
            return Finish("failed", ExitCodes.Failed, "Nothing was changed.");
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
            error.WriteLine(TargetResolver.Failure(failure).Message);
        }
        catch (IOException)
        {
            error.WriteLine("Temporary storage failed.");
        }
        return Finish("failed", ExitCodes.Failed, "Nothing was changed.");
    }
}
