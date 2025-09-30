package com.example.warp.commands;

import org.bukkit.command.Command;
import org.bukkit.command.CommandExecutor;
import org.bukkit.command.CommandSender;
import org.bukkit.entity.Player;
import org.bukkit.ChatColor;
import org.bukkit.Location;
import com.example.warp.Main;

public class WarpCommand implements CommandExecutor {

    private final Main plugin;

    public WarpCommand(Main plugin) {
        this.plugin = plugin;
    }

    @Override
    public boolean onCommand(CommandSender sender, Command command, String label, String[] args) {
        if (!(sender instanceof Player)) {
            sender.sendMessage("Player only.");
            return true;
        }
        Player p = (Player) sender;

        if (args.length == 0) {
            p.sendMessage(ChatColor.YELLOW + "Usage: /warp set <name> | /warp <name> | /warp list");
            return true;
        }

        String sub = args[0].toLowerCase();

        switch (sub) {
            case "set":
                if (args.length < 2) {
                    p.sendMessage(ChatColor.RED + "名前を指定してください: /warp set <name>");
                    return true;
                }
                String name = args[1];
                plugin.getStorage().saveWarp(name, p.getLocation());
                p.sendMessage(ChatColor.GREEN + "保存しました: " + name);
                return true;

            case "list":
                var list = plugin.getStorage().listWarps();
                if (list.isEmpty()) {
                    p.sendMessage(ChatColor.GRAY + "保存されたワープはありません。");
                } else {
                    p.sendMessage(ChatColor.AQUA + "Warps: " + String.join(", ", list));
                }
                return true;

            default:
                // teleport （権限 warplite.use）
                if (!p.hasPermission(Main.PERM_USE)) {
                    p.sendMessage(ChatColor.RED + "権限がありません (" + Main.PERM_USE + ")");
                    return true;
                }
                String target = sub;
                Location loc = plugin.getStorage().getWarp(plugin.getServer(), target);
                if (loc == null) {
                    p.sendMessage(ChatColor.RED + "ワープが見つかりません: " + target);
                    return true;
                }
                p.teleport(loc);
                p.sendMessage(ChatColor.GREEN + "テレポート: " + target);
                return true;
        }
    }
}
