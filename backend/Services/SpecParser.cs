// backend/Services/SpecParser.cs（上書き）
using System.Text.RegularExpressions;

public record ParsedSpec(
	string PluginName,
	string PackageName,
	List<string> Commands,
	List<string> Permissions,
	List<string> Events,
	string? DataPath
)
{
	public string? SpecText { get; init; }  // ← 生のSpecを保持（Featureが自由に参照できる）
}

// backend/Services/SpecParser.cs （該当箇所だけ差し替え）
public class SpecParser
{
	public ParsedSpec Parse(GenerateRequest req)
	{
		var specText = req.Spec ?? "";

		// ★ Spec本文からも拾う（優先度: 明示 > Spec本文 > 既定）
		string plugin = !string.IsNullOrWhiteSpace(req.PluginName) ? req.PluginName.Trim()
			: Regex.Match(specText, @"プラグイン名\s*[:：]\s*([A-Za-z0-9_\-]+)").Groups.Count > 1
				? Regex.Match(specText, @"プラグイン名\s*[:：]\s*([A-Za-z0-9_\-]+)").Groups[1].Value.Trim()
				: "MyPlugin";

		string pkg = !string.IsNullOrWhiteSpace(req.PackageName) ? req.PackageName.Trim()
			: Regex.Match(specText, @"パッケージ\s*[:：]\s*([A-Za-z0-9_.]+)").Groups.Count > 1
				? Regex.Match(specText, @"パッケージ\s*[:：]\s*([A-Za-z0-9_.]+)").Groups[1].Value.Trim()
				: "com.example.myplugin";

		// 以降は今まで通り
		var cmds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (Match m in Regex.Matches(specText, @"(?<![A-Za-z0-9_/])\/([a-zA-Z0-9_\-]+)")) cmds.Add(m.Groups[1].Value);

		var perms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (Match m in Regex.Matches(specText, @"(?i)permission[s]?\s*:\s*([a-z0-9\.\-_,\s]+)"))
			foreach (var p in m.Groups[1].Value.Split(',', ' ', '\n', '\r')) if (!string.IsNullOrWhiteSpace(p)) perms.Add(p.Trim());

		var events = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (Match m in Regex.Matches(specText, @"(?i)(PlayerJoinEvent|PlayerQuitEvent|AsyncPlayerChatEvent|PlayerInteractEvent)"))
			events.Add(m.Groups[1].Value);

		string? dataPath = null;
		var d = Regex.Match(specText, @"plugins\/[A-Za-z0-9_\-]+\/[A-Za-z0-9_\-\.]+");
		dataPath = d.Success ? d.Value : $"plugins/{plugin}/data.yml";

		var parsed = new ParsedSpec(plugin, pkg,
			cmds.Select(x => x.ToLowerInvariant()).Distinct().ToList(),
			perms.ToList(), events.ToList(), dataPath)
		{ SpecText = specText };

		if (parsed.Commands.Count == 0) parsed.Commands.Add("hello");
		return parsed;
	}
}
