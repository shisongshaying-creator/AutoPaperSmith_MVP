package com.example.warpLite.commands;

import org.bukkit.command.Command;
import org.bukkit.command.CommandExecutor;
import org.bukkit.command.CommandSender;
import org.bukkit.entity.Player;

public class WarpLiteCommand implements CommandExecutor {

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
                // Add warp names here
                break;
            default:
                player.sendMessage("Unknown command. Use /warp, /WarpLite, or /warps.");
                return true;
        }

        return true;
    }
}