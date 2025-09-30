// backend/Models/NormalizedSpec.cs
using System.Text.Json.Serialization;
using System.Collections.Generic;

public class NormalizedSpec
{
	[JsonPropertyName("pluginName")] public string PluginName { get; set; } = "MyPlugin";
	[JsonPropertyName("packageName")] public string PackageName { get; set; } = "com.example.myplugin";
	[JsonPropertyName("description")] public string? Description { get; set; }

	[JsonPropertyName("apiVersion")] public string ApiVersion { get; set; } = "1.20";
	[JsonPropertyName("javaVersion")] public int JavaVersion { get; set; } = 17;

	[JsonPropertyName("storagePath")] public string? StoragePath { get; set; } // 例: plugins/MyPlugin/warps.yml

	[JsonPropertyName("commands")] public List<NormalizedCommand> Commands { get; set; } = new();
	[JsonPropertyName("events")] public List<NormalizedEvent> Events { get; set; } = new();
	[JsonPropertyName("permissions")] public List<string> Permissions { get; set; } = new();
}

public class NormalizedCommand
{
	[JsonPropertyName("name")] public string Name { get; set; } = "";
	[JsonPropertyName("aliases")] public List<string>? Aliases { get; set; }
	[JsonPropertyName("usage")] public string? Usage { get; set; }
	[JsonPropertyName("permission")] public string? Permission { get; set; }
	[JsonPropertyName("behavior")] public string? Behavior { get; set; } // 自然文でもOK
}

public class NormalizedEvent
{
	[JsonPropertyName("event")] public string Event { get; set; } = ""; // 例: PlayerJoinEvent
	[JsonPropertyName("behavior")] public string? Behavior { get; set; }
	[JsonPropertyName("oncePerPlayer")] public bool OncePerPlayer { get; set; } = false;
}
