package com.example.any;

import org.bukkit.command.Command;
import org.bukkit.command.CommandExecutor;
import org.bukkit.command.CommandSender;
import org.bukkit.entity.Player;
import org.bukkit.plugin.Plugin;

public class UnmuteCommand implements CommandExecutor {
    private final Plugin plugin;

    public UnmuteCommand(Plugin plugin) {
        this.plugin = plugin;
    }

    @Override
    public boolean onCommand(CommandSender sender, Command command, String label, String[] args) {
        if (!(sender instanceof Player)) {
            sender.sendMessage("This command can only be used by players.");
            return true;
        }

        Player player = (Player) sender;
        if (!player.hasPermission("anyplugin.unmute")) {
            player.sendMessage("You do not have permission to unmute players.");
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

        MuteManager unmuteManager = new MuteManager(plugin);
        if (!unmuteManager.isMuted(target)) {
            player.sendMessage(target.getName() + " is not muted.");
            return true;
        }

        unmuteManager.unmute(target);
        player.sendMessage(target.getName() + " has been unmuted.");
        target.sendMessage("You have been unmuted.");

        return true;
    }
}