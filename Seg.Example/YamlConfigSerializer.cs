using SharpYaml;

namespace Seg.Example;

/// <summary>Reads and writes YAML configuration documents using SharpYaml.</summary>
/// <typeparam name="T">The type of the configuration root.</typeparam>
/// <param name="typeInfo">Serialization metadata for <typeparamref name="T"/> from a source-generated context.</param>
/// <exception cref="ArgumentNullException"><paramref name="typeInfo"/> is null.</exception>
public sealed class YamlConfigSerializer<T>(YamlTypeInfo<T> typeInfo) : IConfigSerializer<T> where T : notnull
{
    private readonly YamlTypeInfo<T> _typeInfo = typeInfo ?? throw new ArgumentNullException(nameof(typeInfo));

    /// <summary>Reads a YAML document without closing the stream.</summary>
    /// <param name="source">The stream containing the YAML document.</param>
    /// <returns>The deserialized configuration, or <see langword="null"/> if the serializer returns a null root.</returns>
    public T? Deserialize(Stream source) => YamlSerializer.Deserialize(source, _typeInfo);

    /// <summary>Writes the configuration as YAML without closing the stream.</summary>
    /// <param name="destination">The stream that receives the YAML document.</param>
    /// <param name="value">The configuration to serialize.</param>
    public void Serialize(Stream destination, T value) => YamlSerializer.Serialize(destination, value, _typeInfo);
}
