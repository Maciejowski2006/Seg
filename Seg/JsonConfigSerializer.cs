using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Seg;

/// <summary>Reads and writes JSON configuration documents using System.Text.Json.</summary>
/// <typeparam name="T">The type of the configuration root.</typeparam>
/// <param name="typeInfo">Serialization metadata for <typeparamref name="T"/> from a source-generated context.</param>
/// <exception cref="ArgumentNullException"><paramref name="typeInfo"/> is null.</exception>
public sealed class JsonConfigSerializer<T>(JsonTypeInfo<T> typeInfo) : IConfigSerializer<T> where T : notnull
{
    private readonly JsonTypeInfo<T> _typeInfo = typeInfo;

    /// <summary>Reads a JSON document without closing the stream.</summary>
    /// <param name="source">The stream containing the JSON document.</param>
    /// <returns>The deserialized configuration, or <see langword="null"/> if the serializer returns a null root.</returns>
    public T? Deserialize(Stream source) => JsonSerializer.Deserialize(source, _typeInfo);

    /// <summary>Writes the configuration as JSON without closing the stream.</summary>
    /// <param name="destination">The stream that receives the JSON document.</param>
    /// <param name="value">The configuration to serialize.</param>
    public void Serialize(Stream destination, T value) => JsonSerializer.Serialize(destination, value, _typeInfo);
}
