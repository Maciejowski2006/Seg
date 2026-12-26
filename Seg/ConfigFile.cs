namespace Seg;

/// <summary>Manages a typed configuration document. Each load reads the current contents.</summary>
/// <typeparam name="T">The type of the configuration root.</typeparam>
/// <param name="store">The store that holds the configuration document.</param>
/// <param name="serializer">The serializer used to read and write the document.</param>
public sealed class ConfigFile<T>(IConfigStore store, IConfigSerializer<T> serializer) where T : notnull
{
	private readonly IConfigStore _store = store;
	private readonly IConfigSerializer<T> _serializer = serializer;

	/// <summary>Initializes a configuration backed by a file on disk.</summary>
	/// <param name="path">The absolute or relative path to the configuration file.</param>
	/// <param name="serializer">The serializer used to read and write the file.</param>
	public ConfigFile(string path, IConfigSerializer<T> serializer) : this(new FileConfigStore(path), serializer) { }

	/// <summary>Gets a value indicating whether the configuration document exists.</summary>
	public bool Exists => _store.Exists;

	/// <summary>Reads the current document from the store.</summary>
	/// <returns>The deserialized configuration.</returns>
	/// <exception cref="FileNotFoundException">The document does not exist.</exception>
	/// <exception cref="DirectoryNotFoundException">The parent directory does not exist.</exception>
	/// <exception cref="InvalidDataException">The configuration root is null.</exception>
	public T Load() => Read(_store.OpenRead());

	/// <summary>Loads the document or creates it if missing. Existing documents are never overwritten.</summary>
	/// <param name="createDefault">A factory called only when the document is missing.</param>
	/// <returns>
	/// The newly saved default or the configuration read from the store if the document
	/// already existed or another writer created it first.
	/// </returns>
	/// <exception cref="ArgumentNullException"><paramref name="createDefault"/> is null or returns null.</exception>
	/// <exception cref="InvalidDataException">The stored configuration root is null.</exception>
	public T LoadOrCreate(Func<T> createDefault)
	{
		ArgumentNullException.ThrowIfNull(createDefault);
		Stream source;
		try
		{
			source = _store.OpenRead();
		}
		catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
		{
			T value = createDefault();
			return TryWrite(value, overwrite: false) ? value : Load();
		}

		return Read(source);
	}

	/// <summary>Creates or replaces the document.</summary>
	/// <param name="value">The configuration to serialize and save.</param>
	/// <exception cref="ArgumentNullException"><paramref name="value"/> is null.</exception>
	/// <exception cref="IOException">The store could not save the document.</exception>
	public void Save(T value)
	{
		if (!TryWrite(value, overwrite: true))
			throw new IOException("The configuration store refused to replace the document.");
	}

	/// <summary>Deletes the document if it exists.</summary>
	public void Delete() => _store.Delete();

	private T Read(Stream source)
	{
		using (source)
			return _serializer.Deserialize(source) ?? throw new InvalidDataException("The configuration root is null.");
	}

	private bool TryWrite(T value, bool overwrite)
	{
		ArgumentNullException.ThrowIfNull(value);
		return _store.TryWrite(stream => _serializer.Serialize(stream, value), overwrite);
	}
}
