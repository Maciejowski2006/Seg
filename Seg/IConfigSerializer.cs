namespace Seg;

/// <summary>Reads and writes a configuration document in a specific format.</summary>
/// <typeparam name="T">The type of the configuration root.</typeparam>
public interface IConfigSerializer<T> where T : notnull
{
    /// <summary>Reads a configuration document from a stream.</summary>
    /// <param name="source">The readable stream to leave open for the caller.</param>
    /// <returns>The deserialized configuration, or <see langword="null"/> for a null root.</returns>
    T? Deserialize(Stream source);

    /// <summary>Writes a complete configuration document to a stream.</summary>
    /// <param name="destination">The writable stream to leave open for the caller.</param>
    /// <param name="value">The configuration to serialize.</param>
    void Serialize(Stream destination, T value);
}
