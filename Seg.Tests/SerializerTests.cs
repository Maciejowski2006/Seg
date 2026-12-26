using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Seg.Example;
using SharpYaml;
using SharpYaml.Serialization;
using Tomlyn;
using Tomlyn.Serialization;
using Xunit;

namespace Seg.Tests;

public sealed class SerializerTests
{
    [Theory]
    [InlineData("json", """{"Name":"manual","Ports":[42,43],"Server":{"Enabled":true}}""")]
    [InlineData("toml", "Name = \"manual\"\nPorts = [42, 43]\n[Server]\nEnabled = true")]
    [InlineData("yaml", "Name: manual\nPorts: [42, 43]\nServer:\n  Enabled: true")]
    public void ReadsHandWrittenFilesAndRoundTripsEdits(string format, string document)
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory();
        try
        {
            string path = Path.Combine(directory.FullName, $"settings.{format}");
            File.WriteAllText(path, document);
            ConfigFile<TestSettings> file = new(path, Serializer(format));
            TestSettings settings = file.Load();

            settings.Name.Should().Be("manual");
            settings.Ports.Should().Equal(42, 43);
            settings.Server.Enabled.Should().BeTrue();

            settings.Name = "α: #\"test\"\nsecond line";
            settings.Server.Enabled = false;
            file.Save(settings);

            TestSettings edited = file.Load();
            edited.Name.Should().Be(settings.Name);
            edited.Ports.Should().Equal(settings.Ports);
            edited.Server.Enabled.Should().BeFalse();
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData("json", "{", typeof(JsonException))]
    [InlineData("toml", "Name = [", typeof(TomlException))]
    [InlineData("yaml", "Name: [", typeof(YamlException))]
    public void InvalidInputIsNeverReplacedWithDefaults(string format, string document, Type exceptionType)
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, document);
            ConfigFile<TestSettings> file = new(path, Serializer(format));
            Action load = () => file.LoadOrCreate(() => new());
            load.Should().Throw<Exception>().Which.Should().BeAssignableTo(exceptionType);
            File.ReadAllText(path).Should().Be(document);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData("json")]
    [InlineData("toml")]
    [InlineData("yaml")]
    public void LeavesCallerOwnedStreamsOpen(string format)
    {
        IConfigSerializer<TestSettings> serializer = Serializer(format);
        using MemoryStream buffer = new();
        serializer.Serialize(buffer, new() { Name = "test" });
        buffer.Position = 0;
        (serializer.Deserialize(buffer)?.Name).Should().Be("test");
        buffer.CanRead.Should().BeTrue();
    }

    [Fact]
    public void ReflectionFallbackIsDisabled()
    {
        JsonSerializer.IsReflectionEnabledByDefault.Should().BeFalse();
        TomlSerializer.IsReflectionEnabledByDefault.Should().BeFalse();
        YamlSerializer.IsReflectionEnabledByDefault.Should().BeFalse();
    }

    private static IConfigSerializer<TestSettings> Serializer(string format) => format switch
    {
        "json" => new JsonConfigSerializer<TestSettings>(TestJson.Default.TestSettings),
        "toml" => new TomlConfigSerializer<TestSettings>(TestToml.Default.TestSettings),
        "yaml" => new YamlConfigSerializer<TestSettings>(TestYaml.Default.TestSettings),
        _ => throw new ArgumentOutOfRangeException(nameof(format))
    };
}

public sealed class TestSettings
{
    public string Name { get; set; } = "";
    public int[] Ports { get; set; } = [];
    public ServerSettings Server { get; set; } = new();
}

public sealed class ServerSettings
{
    public bool Enabled { get; set; }
}

[JsonSerializable(typeof(TestSettings))]
internal partial class TestJson : JsonSerializerContext { }

[TomlSerializable(typeof(TestSettings))]
internal partial class TestToml : TomlSerializerContext { }

[YamlSerializable(typeof(TestSettings))]
internal partial class TestYaml : YamlSerializerContext { }
