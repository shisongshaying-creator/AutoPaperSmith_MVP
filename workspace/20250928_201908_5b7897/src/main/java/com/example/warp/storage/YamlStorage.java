package com.example.warp.storage;

import org.bukkit.Location;
import org.bukkit.World;
import org.bukkit.Server;
import org.bukkit.configuration.file.YamlConfiguration;
import org.bukkit.configuration.file.FileConfiguration;
import org.bukkit.configuration.ConfigurationSection;

import java.io.File;
import java.io.IOException;
import java.util.*;

public class YamlStorage {

    private final File file;
    private final FileConfiguration config;

    public YamlStorage(File dataFolder, String fileName) {
        this.file = new File(dataFolder, fileName);
        this.config = YamlConfiguration.loadConfiguration(this.file);
    }

    public void ensure() {
        try {
            if (!file.exists()) {
                file.getParentFile().mkdirs();
                config.save(file);
            }
        } catch (IOException ignored) {}
    }

    public void saveWarp(String name, Location loc) {
        String base = "warps." + name.toLowerCase(Locale.ROOT);
        config.set(base + ".world", loc.getWorld().getName());
        config.set(base + ".x", loc.getX());
        config.set(base + ".y", loc.getY());
        config.set(base + ".z", loc.getZ());
        config.set(base + ".yaw", loc.getYaw());
        config.set(base + ".pitch", loc.getPitch());
        try {
            config.save(file);
        } catch (IOException e) {
            e.printStackTrace();
        }
    }

    public Location getWarp(Server server, String name) {
        String base = "warps." + name.toLowerCase(Locale.ROOT);
        String w = config.getString(base + ".world");
        if (w == null) return null;
        World world = server.getWorld(w);
        if (world == null) return null;
        double x = config.getDouble(base + ".x");
        double y = config.getDouble(base + ".y");
        double z = config.getDouble(base + ".z");
        float yaw = (float) config.getDouble(base + ".yaw");
        float pitch = (float) config.getDouble(base + ".pitch");
        return new Location(world, x, y, z, yaw, pitch);
    }

    public List<String> listWarps() {
        ConfigurationSection sec = config.getConfigurationSection("warps");
        if (sec == null) return Collections.emptyList();
        return new ArrayList<>(sec.getKeys(false));
    }
}
