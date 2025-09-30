package com.example.any;

import org.bukkit.command.Command;
import org.bukkit.command.CommandExecutor;
import org.bukkit.command.CommandSender;
import org.bukkit.entity.Player;
import java.util.HashMap;
import java.util.Map;

public class MuteCommand implements CommandExecutor {
    private final Map<String, Boolean> mutes = new HashMap<>();

    @Override
    public boolean onCommand(CommandSender sender, Command command, String label, String[] args) {
        if (!(sender instanceof Player)) {
            sender.sendMessage("This command can only be used by players.");
            return true;
        }

        Player player = (Player) sender;
        if (args.length == 0) {
            player.sendMessage("Usage: /mute <player>");
            return true;
        }

        String target = args[0];
        if (!player.hasPermission("anyplugin.mute")) {
            player.sendMessage("You do not have permission to mute players.");
            return true;
        }

        if (mutes.containsKey(target)) {
            player.sendMessage(target + " is already muted.");
        } else {
            mutes.put(target, true);
            player.sendMessage(target + " has been muted.");
        }

        return true;
    }
}