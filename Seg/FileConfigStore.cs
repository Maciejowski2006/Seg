namespace Seg;

/// <summary>Writes to a temporary file in the destination directory before publishing a change.</summary>
public sealed class FileConfigStore : IConfigStore
{
    private readonly string _path;

    /// <summary>Initializes a store for a single file.</summary>
    /// <param name="path">The file path, resolved to an absolute path when the store is created.</param>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is null.</exception>
    /// <exception cref="ArgumentException">The path is blank or lacks a file name.</exception>
    public FileConfigStore(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _path = Path.GetFullPath(path);
        if (Path.GetFileName(_path).Length == 0)
            throw new ArgumentException("Expected a file path.", nameof(path));
    }

    /// <summary>Gets a value indicating whether the configuration file exists.</summary>
    public bool Exists => File.Exists(_path);

    /// <summary>Opens the configuration file for reading.</summary>
    /// <returns>A readable file stream that the caller must dispose.</returns>
    /// <exception cref="FileNotFoundException">The file does not exist.</exception>
    /// <exception cref="DirectoryNotFoundException">The parent directory does not exist.</exception>
    public Stream OpenRead() => new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);

    /// <summary>Creates missing directories and moves a completed temporary file into place.</summary>
    /// <param name="write">A synchronous callback that writes the document to the temporary file stream.</param>
    /// <param name="overwrite">Whether to allow replacement of an existing file.</param>
    /// <returns>
    /// <see langword="true"/> if the file was saved, or <see langword="false"/> if it already
    /// existed and <paramref name="overwrite"/> was <see langword="false"/>.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="write"/> is null.</exception>
    public bool TryWrite(Action<Stream> write, bool overwrite)
    {
        ArgumentNullException.ThrowIfNull(write);
        string directory = Path.GetDirectoryName(_path)!;
        Directory.CreateDirectory(directory);
        string temporaryPath = Path.Combine(directory, Path.GetRandomFileName());
        FileStreamOptions options = new()
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None
        };
        if (!OperatingSystem.IsWindows())
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;

        // Only clean up a temporary file that we successfully created.
        FileStream stream = new(temporaryPath, options);
        bool published = false;
        try
        {
            using (stream)
                write(stream);

            try
            {
                File.Move(temporaryPath, _path, overwrite);
                published = true;
                return true;
            }
            catch (IOException) when (!overwrite && Exists)
            {
                return false;
            }
        }
        finally
        {
            if (!published)
                File.Delete(temporaryPath);
        }
    }

    /// <summary>Deletes the configuration file if it exists.</summary>
    public void Delete()
    {
        try
        {
            File.Delete(_path);
        }
        catch (DirectoryNotFoundException)
        {
            // A missing parent means the document is already absent.
        }
    }
}
