// backend/Features/GenericCommandFeature.cs
public class GenericCommandFeature : IFeature
{
	public string Name => "GenericCommands";

	public bool Match(ParsedSpec spec) => spec.Commands.Count > 0;

	public IEnumerable<(string Path, string Kind)> Plan(ParsedSpec spec)
	{
		var basePath = spec.PackageName.Replace('.', '/');
		foreach (var c in spec.Commands)
		{
			if (string.Equals(c, "warp", StringComparison.OrdinalIgnoreCase)) continue; // Warp は WarpFeature が担当
			yield return ($"src/main/java/{basePath}/commands/{Cap(c)}Command.java", $"feature-generic-{c.ToLower()}");
		}
	}

	public void ContributePluginYml(ParsedSpec spec, Dictionary<string, object> yml)
	{
		if (!yml.TryGetValue("commands", out var cObj) || cObj is not Dictionary<string, object> cmds)
		{ cmds = new(); yml["commands"] = cmds; }

		foreach (var c in spec.Commands)
		{
			if (string.Equals(c, "warp", StringComparison.OrdinalIgnoreCase)) continue;
			cmds[c] = new Dictionary<string, object>
			{
				["description"] = $"{c} (auto-generated stub)",
				["usage"] = $"/{c}"
			};
		}
	}

	public string Generate(string kind, ParsedSpec spec, string fqn, string simple)
	{
		// すべて「未実装」と返す安全なスタブ
		var pkg = spec.PackageName;
		return @$"package {pkg}.commands;

import org.bukkit.command.Command;
import org.bukkit.command.CommandExecutor;
import org.bukkit.command.CommandSender;
import org.bukkit.ChatColor;

public class {simple} implements CommandExecutor {{
    @Override
    public boolean onCommand(CommandSender sender, Command command, String label, String[] args) {{
        sender.sendMessage(ChatColor.YELLOW + ""未実装: /"" + label + ""（Specにこの機能の詳細を書けば自動実装を試みます）"");
        return true;
    }}
}}
";
	}

	private static string Cap(string s) =>
		string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + (s.Length > 1 ? s.Substring(1) : "");
}
