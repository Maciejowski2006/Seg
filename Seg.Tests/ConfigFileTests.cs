using FluentAssertions;
using Xunit;

namespace Seg.Tests;

public sealed class ConfigFileTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory();
    private readonly JsonConfigSerializer<TestSettings> _json = new(TestJson.Default.TestSettings);
    private string FilePath => Path.Combine(_directory.FullName, "nested", "settings.json");

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void CreatesMissingParentsAndUsesDefaultsOnlyOnce()
    {
        ConfigFile<TestSettings> file = new(FilePath, _json);
        file.Exists.Should().BeFalse();
        TestSettings created = file.LoadOrCreate(() => new() { Name = "first" });
        file.Exists.Should().BeTrue();
        created.Name.Should().Be("first");

        TestSettings existing = file.LoadOrCreate(() => throw new InvalidOperationException());
        existing.Name.Should().Be("first");
        existing.Should().NotBeSameAs(created);
    }

    [Fact]
    public void LoadObservesExternalEditsAndDeleteIsIdempotent()
    {
        ConfigFile<TestSettings> file = new(FilePath, _json);
        file.Delete();
        file.Save(new() { Name = "original" });
        File.WriteAllText(FilePath, """{"Name":"edited"}""");
        file.Load().Name.Should().Be("edited");

        file.Delete();
        file.Delete();
        file.Exists.Should().BeFalse();
        file.Invoking(f => f.Load()).Should().ThrowExactly<FileNotFoundException>();
    }

    [Fact]
    public void ConcurrentCreatorWinsWithoutBeingOverwritten()
    {
        ConfigFile<TestSettings> file = new(FilePath, _json);
        TestSettings loaded = file.LoadOrCreate(() =>
        {
            // Publish a competing file between the initial open and the create.
            ConfigFile<TestSettings> competitor = new(FilePath, _json);
            competitor.Save(new() { Name = "winner" });
            return new() { Name = "loser" };
        });

        loaded.Name.Should().Be("winner");
        file.Load().Name.Should().Be("winner");
        Directory.GetFiles(Path.GetDirectoryName(FilePath)!).Should().ContainSingle();
    }

    [Fact]
    public void RejectsNullRootsAndNullDefaults()
    {
        ConfigFile<TestSettings> file = new(FilePath, _json);
        file.Invoking(f => f.Save(null!)).Should().ThrowExactly<ArgumentNullException>();
        file.Invoking(f => f.LoadOrCreate(() => null!)).Should().ThrowExactly<ArgumentNullException>();
        file.Exists.Should().BeFalse();

        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, "null");
        file.Invoking(f => f.LoadOrCreate(() => new())).Should().ThrowExactly<InvalidDataException>();
        File.ReadAllText(FilePath).Should().Be("null");
    }

    [Fact]
    public void FailedSerializationDiscardsPartialOutputAndPreservesOriginal()
    {
        ConfigFile<TestSettings> original = new(FilePath, _json);
        original.Save(new() { Name = "original" });
        ConfigFile<TestSettings> file = new(FilePath, new FailingSerializer());

        file.Invoking(f => f.Save(new())).Should().ThrowExactly<IOException>();
        original.Load().Name.Should().Be("original");
        Directory.GetFiles(Path.GetDirectoryName(FilePath)!).Should().ContainSingle();
    }

    [Fact]
    public void MissingFileInsideDeserializerDoesNotTriggerCreation()
    {
        ConfigFile<TestSettings> original = new(FilePath, _json);
        original.Save(new());
        ConfigFile<TestSettings> file = new(FilePath, new FailingSerializer());
        Action load = () => file.LoadOrCreate(() => throw new InvalidOperationException());
        load.Should().ThrowExactly<FileNotFoundException>().Which.Message.Should().Be("referenced file");
    }

    [Fact]
    public void SupportsUserProvidedStorage()
    {
        MemoryStore store = new();
        ConfigFile<TestSettings> file = new(store, _json);
        file.LoadOrCreate(() => new() { Name = "first" });
        store.Exists.Should().BeTrue();
        file.Save(new() { Name = "second" });
        file.Load().Name.Should().Be("second");
        file.Delete();
        store.Exists.Should().BeFalse();
    }

    private sealed class FailingSerializer : IConfigSerializer<TestSettings>
    {
        public TestSettings Deserialize(Stream source) => throw new FileNotFoundException("referenced file");

        public void Serialize(Stream destination, TestSettings value)
        {
            destination.Write("partial"u8);
            throw new IOException("Write failed.");
        }
    }

    private sealed class MemoryStore : IConfigStore
    {
        private byte[]? _data;
        public bool Exists => _data is not null;
        public Stream OpenRead() => new MemoryStream(_data ?? throw new FileNotFoundException());

        public bool TryWrite(Action<Stream> write, bool overwrite)
        {
            using MemoryStream buffer = new();
            write(buffer);
            if (!overwrite && Exists)
                return false;
            _data = buffer.ToArray();
            return true;
        }

        public void Delete() => _data = null;
    }
}
