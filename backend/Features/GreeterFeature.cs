// backend/Features/GreeterFeature.cs
using System.Text.RegularExpressions;

public class GreeterFeature : IFeature
{
	public string Name => "GreeterOnce";

	public bool Match(ParsedSpec spec)
	{
		var s = (spec.SpecText ?? "").ToLowerInvariant();
		return Regex.IsMatch(s, "(参加時|ログイン時|join)") && Regex.IsMatch(s, "(案内|メッセージ|ヒント)");
	}

	public IEnumerable<(string Path, string Kind)> Plan(ParsedSpec spec)
	{
		var basePath = spec.PackageName.Replace('.', '/');
		yield return ($"src/main/java/{basePath}/listeners/JoinListener.java", "feature-greeter-listener");
	}

	public void ContributePluginYml(ParsedSpec spec, Dictionary<string, object> pluginYml)
	{
		// コマンドはなし。plugin.yml への追加不要。
	}

	public string Generate(string kind, ParsedSpec spec, string fqn, string simple)
	{
		if (kind != "feature-greeter-listener") return "";
		var pkg = spec.PackageName;
		return @$"package {pkg}.listeners;

import org.bukkit.event.Listener;
import org.bukkit.event.EventHandler;
import org.bukkit.event.player.PlayerJoinEvent;
import org.bukkit.NamespacedKey;
import org.bukkit.persistence.PersistentDataType;
import {pkg}.Main;

public class {simple} implements Listener {{

    private final Main plugin;
    private final NamespacedKey key;

    public {simple}(Main plugin) {{
        this.plugin = plugin;
        this.key = new NamespacedKey(plugin, ""notified"");
    }}

    @EventHandler
    public void onJoin(PlayerJoinEvent e) {{
        var p = e.getPlayer();
        var data = p.getPersistentDataContainer();
        if (data.has(key, PersistentDataType.BYTE)) return;
        p.sendMessage(""ヒント: /warp list を使ってね"");
        data.set(key, PersistentDataType.BYTE, (byte)1);
    }}
}}
";
	}
}
