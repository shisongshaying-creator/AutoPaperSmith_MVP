// backend/Models/AiManifest.cs
using System.Text.Json.Serialization;

public class AiManifest
{
	[JsonPropertyName("plugin")]
	public PluginInfo Plugin { get; set; } = new();

	[JsonPropertyName("files")]
	public List<AiFile> Files { get; set; } = new();
}

public class PluginInfo
{
	[JsonPropertyName("name")] public string Name { get; set; } = "MyPlugin";
	[JsonPropertyName("main")] public string Main { get; set; } = "com.example.myplugin.Main";
	[JsonPropertyName("version")] public string Version { get; set; } = "1.0.0";
	[JsonPropertyName("apiVersion")] public string ApiVersion { get; set; } = "1.20";
}

public class AiFile
{
	// Workspace からの相対パス（例: "src/main/java/com/example/x/Main.java" or "src/main/resources/plugin.yml"）
	[JsonPropertyName("path")] public string Path { get; set; } = "";
	// ファイルの内容（コードブロックやBOMを含めない素のテキスト）
	[JsonPropertyName("content")] public string Content { get; set; } = "";
}
