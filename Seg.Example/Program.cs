using Seg;
using Seg.Example;
using SettingsJson = Seg.Example.SettingsJson;
using SettingsToml = Seg.Example.SettingsToml;
using SettingsYaml = Seg.Example.SettingsYaml;

string path = "settings.json";
IConfigSerializer<Settings>? serializer = Path.GetExtension(path).ToLowerInvariant() switch
{
    ".json" => new JsonConfigSerializer<Settings>(SettingsJson.Default.Settings),
    ".toml" => new TomlConfigSerializer<Settings>(SettingsToml.Default.Settings),
    ".yaml" or ".yml" => new YamlConfigSerializer<Settings>(SettingsYaml.Default.Settings),
    _ => null
};

if (serializer is null || args.Length > 1)
{
    Console.Error.WriteLine("Usage: Seg.Example [display-name]");
    return 1;
}

ConfigFile<Settings> file = new(path, serializer);
Settings settings = file.LoadOrCreate(() => new());
if (args.Length == 1)
{
    settings.DisplayName = args[0];
    file.Save(settings);
    settings = file.Load();
}

Console.WriteLine(Path.GetFullPath(path));
Console.WriteLine($"Hello, {settings.DisplayName}! Refresh interval is {settings.RefreshSeconds} seconds.");
return 0;

/// <summary>Settings used by the configuration example.</summary>
public sealed class Settings
{
    /// <summary>Gets or sets the name shown in the greeting.</summary>
    public string DisplayName { get; set; } = "World";

    /// <summary>Gets or sets the refresh interval in seconds.</summary>
    public int RefreshSeconds { get; set; } = 30;
}
