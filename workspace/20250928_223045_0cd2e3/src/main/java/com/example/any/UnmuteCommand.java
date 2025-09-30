package com.example.any;

import org.bukkit.command.Command;
import org.bukkit.command.CommandExecutor;
import org.bukkit.command.CommandSender;
import org.bukkit.entity.Player;
import org.bukkit.permissions.Permission;

public class UnmuteCommand implements CommandExecutor {
    private final Main plugin;
    private final Permission permission;

    public UnmuteCommand(Main plugin) {
        this.plugin = plugin;
        this.permission = new Permission("anyplugin.unmute");
        plugin.getCommand("unmute").setExecutor(this);
    }

    @Override
    public boolean onCommand(CommandSender sender, Command command, String label, String[] args) {
        if (!(sender instanceof Player)) {
            sender.sendMessage("This command can only be used by players.");
            return true;
        }

        Player player = (Player) sender;
        if (!player.hasPermission(permission)) {
            player.sendMessage("You do not have permission to use this command.");
            return true;
        }

        if (args.length != 1) {
            player.sendMessage("Usage: /unmute <player>");
            return true;
        }

        Player target = plugin.getServer().getPlayer(args[0]);
        if (target == null) {
            player.sendMessage("Player not found.");
            return true;
        }

        MutesStorage mutesStorage = plugin.getMutesStorage();
        if (!mutesStorage.isMuted(target)) {
            player.sendMessage("Player is not muted.");
            return true;
        }

        mutesStorage.unmute(target);
        player.sendMessage("Player has been unmuted.");
        target.sendMessage("You have been unmuted by an administrator.");

        return true;
    }
}