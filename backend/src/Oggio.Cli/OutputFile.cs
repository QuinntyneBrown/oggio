namespace Oggio.Cli;

/// <summary>Writes beside the destination and moves into place only when the document is complete.</summary>
internal sealed class OutputFile : IDisposable
{
    private readonly string destination, temporary;
    public FileStream Stream { get; }

    public OutputFile(string path)
    {
        destination = Path.GetFullPath(path);
        temporary = $"{destination}.{Guid.NewGuid():N}.tmp";
        if (File.Exists(destination) || Directory.Exists(destination)) throw new IOException("The output path already exists.");
        Stream = new(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    }

    public void Publish()
    {
        Stream.Flush(flushToDisk: true);
        Stream.Dispose();
        File.Move(temporary, destination, overwrite: false);
    }

    public void Dispose()
    {
        Stream.Dispose();
        if (File.Exists(temporary)) File.Delete(temporary);
    }
}
