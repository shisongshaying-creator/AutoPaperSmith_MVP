package com.example.hello;

import org.bukkit.ChatColor;
import org.bukkit.Location;
import org.bukkit.command.Command;
import org.bukkit.command.CommandExecutor;
import org.bukkit.command.CommandSender;
import org.bukkit.entity.EntityType;
import org.bukkit.entity.Player;
import java.util.Random;

public class RandomMobSpawnCommand implements CommandExecutor {
    private final HelloPlugin plugin;

    public RandomMobSpawnCommand(HelloPlugin plugin) {
        this.plugin = plugin;
    }

    @Override
    public boolean onCommand(CommandSender sender, Command command, String label, String[] args) {
        if (!(sender instanceof Player)) {
            sender.sendMessage(ChatColor.RED + "This command can only be used by players.");
            return true;
        }

        Player player = (Player) sender;
        int radius = 10;
        if (args.length > 0) {
            try {
                radius = Integer.parseInt(args[0]);
            } catch (NumberFormatException e) {
                player.sendMessage(ChatColor.RED + "Invalid radius. Using default value of 10.");
            }
        }

        Location location = player.getLocation().add(new Random().nextDouble() * radius - radius / 2, 0, new Random().nextDouble() * radius - radius / 2);
        EntityType[] mobs = {EntityType.ZOMBIE, EntityType.SKELETON, EntityType.COW, EntityType.PIG};
        plugin.getServer().getWorld(player.getWorld()).spawnEntity(location, mobs[new Random().nextInt(mobs.length)]);

        player.sendMessage(ChatColor.GREEN + "Random mob spawned!");
        return true;
    }
}