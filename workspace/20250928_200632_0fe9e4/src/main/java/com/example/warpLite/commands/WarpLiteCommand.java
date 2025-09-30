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

        if (command.getName().equalsIgnoreCase("warp")) {
            // Handle warp command logic here
            player.sendMessage("Warping to location...");
            return true;
        } else if (command.getName().equalsIgnoreCase("warps")) {
            // Handle warps list command logic here
            player.sendMessage("Listing warps...");
            return true;
        }

        player.sendMessage("Unknown subcommand. Use /warp, /Warplite, or /warps.");
        return false;
    }
}