// backend/Models/DesignPlan.cs
using System.Text.Json.Serialization;
using System.Collections.Generic;

public class DesignPlan
{
	[JsonPropertyName("mainClassFqn")] public string MainClassFqn { get; set; } = "com.example.myplugin.Main";
	[JsonPropertyName("files")] public List<DesignFile> Files { get; set; } = new();
}

public class DesignFile
{
	// 例: src/main/java/com/example/x/Main.java, src/main/resources/plugin.yml
	[JsonPropertyName("path")] public string Path { get; set; } = "";
	// role: main / command:<name> / listener:<event> / util / config など
	[JsonPropertyName("role")] public string Role { get; set; } = "util";
}
