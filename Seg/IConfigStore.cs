namespace Seg;

/// <summary>Storage for one configuration document, independent of its format.</summary>
public interface IConfigStore
{
    /// <summary>Gets a value indicating whether the document exists.</summary>
    bool Exists { get; }

    /// <summary>Opens the current document for reading.</summary>
    /// <returns>A readable stream that the caller must dispose.</returns>
    /// <exception cref="FileNotFoundException">The document does not exist.</exception>
    /// <exception cref="DirectoryNotFoundException">The parent directory does not exist.</exception>
    Stream OpenRead();

    /// <summary>Commits the document only if <paramref name="write"/> completes successfully.</summary>
    /// <param name="write">A synchronous callback that writes the document to a stream owned by the store.</param>
    /// <param name="overwrite">Whether to allow replacement of an existing document.</param>
    /// <returns>
    /// <see langword="true"/> if the document was saved, or <see langword="false"/> if it already
    /// existed and <paramref name="overwrite"/> was <see langword="false"/>.
    /// </returns>
    bool TryWrite(Action<Stream> write, bool overwrite);

    /// <summary>Removes the document if present.</summary>
    void Delete();
}
