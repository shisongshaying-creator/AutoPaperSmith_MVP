package com.example.randomMobSpawn;

import org.bukkit.Bukkit;
import org.bukkit.Location;
import org.bukkit.Material;
import org.bukkit.command.Command;
import org.bukkit.command.CommandExecutor;
import org.bukkit.command.CommandSender;
import org.bukkit.entity.EntityType;
import org.bukkit.plugin.java.JavaPlugin;

public class Main extends JavaPlugin {
    @Override
    public void onEnable() {
        saveDefaultConfig();
    }

    @Override
    public boolean onCommand(CommandSender sender, Command command, String label, String[] args) {
        if (command.getName().equalsIgnoreCase("randomSpawn") && sender instanceof org.bukkit.entity.Player) {
            org.bukkit.entity.Player player = (org.bukkit.entity.Player) sender;
            Location location = player.getLocation();

            for (int i = 0; i < 10; i++) {
                int x = (int) (location.getX() + Math.random() * 20 - 10);
                int z = (int) (location.getZ() + Math.random() * 20 - 10);
                Location randomLocation = new Location(player.getWorld(), x, location.getY(), z);

                EntityType[] mobs = {EntityType.ZOMBIE, EntityType.SKELETON, EntityType.CREEPER};
                EntityType mobType = mobs[(int) (Math.random() * mobs.length)];

                player.getWorld().spawnEntity(randomLocation, mobType);
            }

            return true;
        }
        return false;
    }
}