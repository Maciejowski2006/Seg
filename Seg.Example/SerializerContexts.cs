using System.Text.Json.Serialization;
using SharpYaml.Serialization;
using Tomlyn.Serialization;

namespace Seg.Example;

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(Settings))]
internal partial class SettingsJson : JsonSerializerContext { }

[TomlSerializable(typeof(Settings))]
internal partial class SettingsToml : TomlSerializerContext { }

[YamlSerializable(typeof(Settings))]
internal partial class SettingsYaml : YamlSerializerContext { }
