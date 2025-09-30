// backend/Features/WarpFeature.cs
public class WarpFeature : IFeature
{
	public string Name => "Warp";

	public bool Match(ParsedSpec spec)
	{
		var s = (spec.SpecText ?? "").ToLowerInvariant();
		// /warp がある、かつ set/list/teleport などの語彙
		return spec.Commands.Contains("warp", StringComparer.OrdinalIgnoreCase)
			   || s.Contains("テレポ") || s.Contains("warp");
	}

	public IEnumerable<(string Path, string Kind)> Plan(ParsedSpec spec)
	{
		var basePath = spec.PackageName.Replace('.', '/');
		yield return ($"src/main/java/{basePath}/commands/WarpCommand.java", "feature-warp-command");
		yield return ($"src/main/java/{basePath}/storage/YamlStorage.java", "feature-warp-storage");
		// Main は Planner 側でまとめるのでここでは作らない
	}

	public void ContributePluginYml(ParsedSpec spec, Dictionary<string, object> yml)
	{
		if (!yml.TryGetValue("commands", out var cObj) || cObj is not Dictionary<string, object> cmds)
		{
			cmds = new(); yml["commands"] = cmds;
		}
		cmds["warp"] = new Dictionary<string, object>
		{
			["description"] = "warp set/list/<name>",
			["usage"] = "/warp set <name> | /warp list | /warp <name>",
			["permission"] = "warplite.use"
		};

		if (!yml.TryGetValue("permissions", out var pObj) || pObj is not Dictionary<string, object> perms)
		{
			perms = new(); yml["permissions"] = perms;
		}
		perms["warplite.use"] = new Dictionary<string, object> { { "default", "true" } };
	}

	public string Generate(string kind, ParsedSpec spec, string fqn, string simple)
	{
		// 先に出した Warp 実装（保存/TP/リスト）を再利用
		var pkg = spec.PackageName;
		if (kind == "feature-warp-command") return CodeWarpCommand(pkg, simple, spec.PluginName);
		if (kind == "feature-warp-storage") return CodeYamlStorage(pkg);
		return "// no-op";
	}

	private static string CodeWarpCommand(string pkg, string simple, string pluginName) => @$"package {pkg}.commands;

import org.bukkit.command.Command;
import org.bukkit.command.CommandExecutor;
import org.bukkit.command.CommandSender;
import org.bukkit.entity.Player;
import org.bukkit.ChatColor;
import org.bukkit.Location;
import {pkg}.Main;

public class {simple} implements CommandExecutor {{

    private final Main plugin;

    public {simple}(Main plugin) {{
        this.plugin = plugin;
    }}

    @Override
    public boolean onCommand(CommandSender sender, Command command, String label, String[] args) {{
        if (!(sender instanceof Player)) {{
            sender.sendMessage(""Player only."");
            return true;
        }}
        Player p = (Player) sender;

        if (args.length == 0) {{
            p.sendMessage(ChatColor.YELLOW + ""Usage: /warp set <name> | /warp <name> | /warp list"");
            return true;
        }}

        String sub = args[0].toLowerCase();

        switch (sub) {{
            case ""set"":
                if (args.length < 2) {{
                    p.sendMessage(ChatColor.RED + ""名前を指定してください: /warp set <name>"");
                    return true;
                }}
                String name = args[1];
                plugin.getStorage().saveWarp(name, p.getLocation());
                p.sendMessage(ChatColor.GREEN + ""保存しました: "" + name);
                return true;

            case ""list"":
                var list = plugin.getStorage().listWarps();
                if (list.isEmpty()) {{
                    p.sendMessage(ChatColor.GRAY + ""保存されたワープはありません。"");
                }} else {{
                    p.sendMessage(ChatColor.AQUA + ""Warps: "" + String.join("", "", list));
                }}
                return true;

            default:
                if (!p.hasPermission(Main.PERM_USE)) {{
                    p.sendMessage(ChatColor.RED + ""権限がありません ("" + Main.PERM_USE + "")"");
                    return true;
                }}
                String target = sub;
                Location loc = plugin.getStorage().getWarp(plugin.getServer(), target);
                if (loc == null) {{
                    p.sendMessage(ChatColor.RED + ""ワープが見つかりません: "" + target);
                    return true;
                }}
                p.teleport(loc);
                p.sendMessage(ChatColor.GREEN + ""テレポート: "" + target);
                return true;
        }}
    }}
}}
";

	private static String CodeYamlStorage(String pkg) => @$"package {pkg}.storage;

import org.bukkit.Location;
import org.bukkit.World;
import org.bukkit.Server;
import org.bukkit.configuration.file.YamlConfiguration;
import org.bukkit.configuration.file.FileConfiguration;
import org.bukkit.configuration.ConfigurationSection;

import java.io.File;
import java.io.IOException;
import java.util.*;

public class YamlStorage {{

    private final File file;
    private final FileConfiguration config;

    public YamlStorage(File dataFolder, String fileName) {{
        this.file = new File(dataFolder, fileName);
        this.config = YamlConfiguration.loadConfiguration(this.file);
    }}

    public void ensure() {{
        try {{
            if (!file.exists()) {{
                file.getParentFile().mkdirs();
                config.save(file);
            }}
        }} catch (IOException ignored) {{}}
    }}

    public void saveWarp(String name, Location loc) {{
        String base = ""warps."" + name.toLowerCase(Locale.ROOT);
        config.set(base + "".world"", loc.getWorld().getName());
        config.set(base + "".x"", loc.getX());
        config.set(base + "".y"", loc.getY());
        config.set(base + "".z"", loc.getZ());
        config.set(base + "".yaw"", loc.getYaw());
        config.set(base + "".pitch"", loc.getPitch());
        try {{
            config.save(file);
        }} catch (IOException e) {{
            e.printStackTrace();
        }}
    }}

    public Location getWarp(Server server, String name) {{
        String base = ""warps."" + name.toLowerCase(Locale.ROOT);
        String w = config.getString(base + "".world"");
        if (w == null) return null;
        World world = server.getWorld(w);
        if (world == null) return null;
        double x = config.getDouble(base + "".x"");
        double y = config.getDouble(base + "".y"");
        double z = config.getDouble(base + "".z"");
        float yaw = (float) config.getDouble(base + "".yaw"");
        float pitch = (float) config.getDouble(base + "".pitch"");
        return new Location(world, x, y, z, yaw, pitch);
    }}

    public List<String> listWarps() {{
        ConfigurationSection sec = config.getConfigurationSection(""warps"");
        if (sec == null) return Collections.emptyList();
        return new ArrayList<>(sec.getKeys(false));
    }}
}}
";
}
