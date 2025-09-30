package com.example.any;

import org.bukkit.command.Command;
import org.bukkit.command.CommandExecutor;
import org.bukkit.command.CommandSender;
import org.bukkit.entity.Player;
import org.bukkit.plugin.Plugin;

public class MuteCommand implements CommandExecutor {
    private final Plugin plugin;
    private final MutesStorage mutesStorage;

    public MuteCommand(Plugin plugin, MutesStorage mutesStorage) {
        this.plugin = plugin;
        this.mutesStorage = mutesStorage;
    }

    @Override
    public boolean onCommand(CommandSender sender, Command command, String label, String[] args) {
        if (!(sender instanceof Player)) {
            sender.sendMessage("This command can only be used by players.");
            return true;
        }

        Player player = (Player) sender;
        if (!player.hasPermission("anyplugin.mute")) {
            player.sendMessage("You do not have permission to mute players.");
            return true;
        }

        if (args.length != 1) {
            player.sendMessage("Usage: /mute <player>");
            return true;
        }

        Player target = plugin.getServer().getPlayer(args[0]);
        if (target == null) {
            player.sendMessage("Player not found.");
            return true;
        }

        mutesStorage.mute(target.getName());
        player.sendMessage("Player " + target.getName() + " has been muted.");
        target.sendMessage("You have been muted by an administrator.");

        return true;
    }
}