java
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

        switch (label.toLowerCase()) {
            case "warp":
                if (args.length == 0) {
                    player.sendMessage("/warp <name>");
                    return true;
                }
                String warpName = args[0];
                // Logic to teleport the player to the specified warp
                player.sendMessage("Teleporting to " + warpName);
                break;
            case "warps":
                // Logic to list all available warps
                player.sendMessage("Available warps: [warp1, warp2, ...]");
                break;
            default:
                player.sendMessage("Unknown command. Use /warp or /warps.");
        }

        return true;
    }
}
