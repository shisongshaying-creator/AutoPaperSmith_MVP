package com.example.warpLite.commands;

import org.bukkit.command.Command;
import org.bukkit.command.CommandExecutor;
import org.bukkit.command.CommandSender;
import org.bukkit.entity.Player;

public class WarpsCommand implements CommandExecutor {

    @Override
    public boolean onCommand(CommandSender sender, Command command, String label, String[] args) {
        if (!(sender instanceof Player)) {
            sender.sendMessage("This command can only be used by players.");
            return true;
        }

        Player player = (Player) sender;

        switch (command.getName().toLowerCase()) {
            case "warp":
                // Handle warp command logic here
                break;
            case "warplite":
                // Handle WarpLite command logic here
                break;
            case "warps":
                // Handle warps command logic here
                break;
            default:
                player.sendMessage("Unknown subcommand. Use /warp, /warplite, or /warps.");
        }

        return true;
    }
}