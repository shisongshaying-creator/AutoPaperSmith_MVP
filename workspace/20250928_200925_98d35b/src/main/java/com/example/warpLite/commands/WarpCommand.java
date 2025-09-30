package com.example.warpLite.commands;

import org.bukkit.command.Command;
import org.bukkit.command.CommandExecutor;
import org.bukkit.command.CommandSender;
import org.bukkit.entity.Player;

public class WarpCommand implements CommandExecutor {

    @Override
    public boolean onCommand(CommandSender sender, Command command, String label, String[] args) {
        if (!(sender instanceof Player)) {
            sender.sendMessage("This command can only be used by players.");
            return true;
        }

        Player player = (Player) sender;

        switch (command.getName().toLowerCase()) {
            case "warp":
                if (args.length == 0) {
                    player.sendMessage("/warp <name>");
                    return true;
                }
                String warpName = args[0];
                // Logic to teleport player to the specified warp
                player.sendMessage("Teleported to " + warpName);
                break;
            case "warps":
                // Logic to list all warps
                player.sendMessage("List of warps:");
                break;
            case "warpLite":
                // Logic for WarpLite command
                player.sendMessage("WarpLite plugin version 1.20.1");
                break;
            default:
                return false;
        }

        return true;
    }
}