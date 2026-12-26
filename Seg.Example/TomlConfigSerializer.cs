using Tomlyn;

namespace Seg.Example;

/// <summary>Reads and writes TOML configuration documents using Tomlyn.</summary>
/// <typeparam name="T">The type of the configuration root.</typeparam>
/// <param name="typeInfo">Serialization metadata for <typeparamref name="T"/> from a source-generated context.</param>
/// <exception cref="ArgumentNullException"><paramref name="typeInfo"/> is null.</exception>
public sealed class TomlConfigSerializer<T>(TomlTypeInfo<T> typeInfo) : IConfigSerializer<T> where T : notnull
{
    private readonly TomlTypeInfo<T> _typeInfo = typeInfo ?? throw new ArgumentNullException(nameof(typeInfo));

    /// <summary>Reads a TOML document without closing the stream.</summary>
    /// <param name="source">The stream containing the TOML document.</param>
    /// <returns>The deserialized configuration, or <see langword="null"/> if the serializer returns a null root.</returns>
    public T? Deserialize(Stream source) => TomlSerializer.Deserialize(source, _typeInfo);

    /// <summary>Writes the configuration as TOML without closing the stream.</summary>
    /// <param name="destination">The stream that receives the TOML document.</param>
    /// <param name="value">The configuration to serialize.</param>
    public void Serialize(Stream destination, T value) => TomlSerializer.Serialize(destination, value, _typeInfo);
}
