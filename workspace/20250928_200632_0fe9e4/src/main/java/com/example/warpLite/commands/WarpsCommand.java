package com.example.warpLite.commands;

import org.bukkit.Bukkit;
import org.bukkit.ChatColor;
import org.bukkit.command.Command;
import org.bukkit.command.CommandExecutor;
import org.bukkit.command.CommandSender;
import org.bukkit.entity.Player;

public class WarpsCommand implements CommandExecutor {

    @Override
    public boolean onCommand(CommandSender sender, Command command, String label, String[] args) {
        if (!(sender instanceof Player)) {
            sender.sendMessage(ChatColor.RED + "This command can only be used by players.");
            return true;
        }

        Player player = (Player) sender;

        if (command.getName().equalsIgnoreCase("warp")) {
            if (args.length == 0) {
                player.sendMessage(ChatColor.RED + "Usage: /warp <name>");
                return true;
            }
            String warpName = args[0];
            // Logic to teleport the player to the specified warp
            player.sendMessage(ChatColor.GREEN + "Teleported to " + warpName);
        } else if (command.getName().equalsIgnoreCase("WarpLite") || command.getName().equalsIgnoreCase("warps")) {
            // Logic to list all warps or perform other actions related to warps
            player.sendMessage(ChatColor.AQUA + "List of warps:");
            // Example: Bukkit.getServer().getWorlds().forEach(world -> world.getEntities().stream()
            // .filter(entity -> entity instanceof Player)
            // .map(Player.class::cast)
            // .filter(p -> p.hasPermission("warp.use"))
            // .forEach(p -> p.sendMessage(ChatColor.GREEN + "Player online: " + p.getName()));
        }

        return true;
    }
}