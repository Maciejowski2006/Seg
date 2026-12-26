# Seg

Seg is a **serializer-agnostic** library for typed configuration files targeting **.NET 8, .NET 10, and .NET 11**. It supports **NativeAOT and trimming**, includes **System.Text.Json** support, and has no third-party runtime dependencies.

[`ConfigFile<T>`](Seg/ConfigFile.cs) handles loading, creating, saving, and deleting a document. You choose the serializer and supply either a file path or a custom store. The same API works across formats.

## Get started with JSON

This console app creates `config/settings.json` on first run and increments a counter on every run.

```csharp
using System;
using System.Text.Json.Serialization;
using Seg;

ConfigFile<Settings> file = new(
    "config/settings.json",
    new JsonConfigSerializer<Settings>(SettingsJson.Default.Settings));

Settings settings = file.LoadOrCreate(() => new());
settings.LaunchCount++;
file.Save(settings);

Console.WriteLine($"Launch {settings.LaunchCount}");

public sealed class Settings
{
    public int LaunchCount { get; set; }
}

// Generate the metadata used by SettingsJson.Default.Settings.
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(Settings))]
internal partial class SettingsJson : JsonSerializerContext { }
```

[`JsonConfigSerializer<T>`](Seg/JsonConfigSerializer.cs) accepts a `JsonTypeInfo<T>`.

## File behavior

| Member | Behavior |
| --- | --- |
| `Exists` | Checks whether the document exists. |
| `Load()` | Reads the current contents on every call, including edits made outside the app. Throws if the file is missing. |
| `LoadOrCreate(factory)` | Calls the factory only when the document is missing. If another writer creates it first, loads that writer's document. |
| `Save(value)` | Creates or replaces the entire document. Changes to a loaded object are only persisted when you save it. |
| `Delete()` | Removes the document if it exists. |

**Malformed files are preserved.** `LoadOrCreate` propagates parsing errors. If the serializer returns a null root, Seg throws `InvalidDataException`. Neither case triggers the default factory.

The default [file store](Seg/FileConfigStore.cs) creates missing parent directories and writes to a temporary file in the same directory. It moves the file into place after serialization succeeds, so a failed serialization leaves the previous file intact. A successful save can discard comments, unknown fields, and formatting. On Unix, replacement files have owner-only permissions.

## Use another serializer

Implement [`IConfigSerializer<T>`](Seg/IConfigSerializer.cs) in your application and pass it to `ConfigFile<T>`. The serializer controls the format, regardless of the file extension. Leave both streams open, flush buffered writes before returning, and let errors propagate.

This example stores a theme name as plain text.

```csharp
using System.IO;
using Seg;

ConfigFile<string> file = new("theme.txt", new TextSerializer());
string theme = file.LoadOrCreate(() => "dark");

public sealed class TextSerializer : IConfigSerializer<string>
{
    public string Deserialize(Stream source)
    {
        using StreamReader reader = new(source, leaveOpen: true);
        return reader.ReadToEnd();
    }

    public void Serialize(Stream destination, string value)
    {
        using StreamWriter writer = new(destination, leaveOpen: true);
        writer.Write(value);
    }
}
```

The example project includes adapters for [TOML with Tomlyn](Seg.Example/TomlConfigSerializer.cs) and [YAML with SharpYaml](Seg.Example/YamlConfigSerializer.cs).

## Use another store

Pass an [`IConfigStore`](Seg/IConfigStore.cs) in place of the path to control where the document lives. The store supplies streams and commits writes only after the serializer succeeds. See the [in-memory store used in the tests](Seg.Tests/ConfigFileTests.cs).

## NativeAOT and trimming

Seg enables NativeAOT and trimming analysis. Use source-generated JSON metadata as shown above and check that any custom serializers, converters, and stores also support trimming and NativeAOT.

The [example project](Seg.Example/Seg.Example.csproj) enables `PublishAot` and disables reflection-based serialization. With the native build tools installed, publish and run it on Linux x64 from the repository root.

```sh
dotnet publish Seg.Example -c Release -r linux-x64
./Seg.Example/bin/Release/net10.0/linux-x64/publish/Seg.Example Ada
```

## Run the example and tests

The [Seg library](Seg/Seg.csproj) targets `net8.0`, `net10.0`, and `net11.0`. The [example](Seg.Example/Seg.Example.csproj) and [tests](Seg.Tests/Seg.Tests.csproj) both target `net10.0` only.

The repository's [`global.json`](global.json) selects the .NET 11 SDK to build all three library targets. Install the .NET 10 runtime to run the example and tests.

The [example](Seg.Example/Program.cs) reads or creates `settings.json` in the working directory. Its optional argument updates the display name. Run it again without arguments to read the saved value.

```sh
dotnet run --project Seg.Example -- Ada
dotnet run --project Seg.Example
dotnet test -c Release
```

To try TOML or YAML, change `path` in [Program.cs](Seg.Example/Program.cs) to `"settings.toml"` or `"settings.yaml"`. The example selects the serializer by extension.
