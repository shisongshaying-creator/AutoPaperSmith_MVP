package com.example.hello;

import org.bukkit.configuration.file.FileConfiguration;
import org.bukkit.configuration.file.YamlConfiguration;
import java.io.File;
import java.util.ArrayList;
import java.util.List;

public class MuteStorage {
    private static FileConfiguration config;
    private static final String CONFIG_PATH = "plugins/AnyPlugin/mutes.yml";

    public static void init() {
        File file = new File(CONFIG_PATH);
        if (!file.exists()) {
            try {
                file.createNewFile();
            } catch (Exception e) {
                e.printStackTrace();
            }
        }

        config = YamlConfiguration.loadConfiguration(file);
    }

    public static void mute(Player player) {
        List<String> mutedPlayers = config.getStringList("muted-players");
        if (!mutedPlayers.contains(player.getName())) {
            mutedPlayers.add(player.getName());
            config.set("muted-players", mutedPlayers);
            try {
                config.save(new File(CONFIG_PATH));
            } catch (Exception e) {
                e.printStackTrace();
            }
        }
    }

    public static void unmute(Player player) {
        List<String> mutedPlayers = config.getStringList("muted-players");
        if (mutedPlayers.contains(player.getName())) {
            mutedPlayers.remove(player.getName());
            config.set("muted-players", mutedPlayers);
            try {
                config.save(new File(CONFIG_PATH));
            } catch (Exception e) {
                e.printStackTrace();
            }
        }
    }

    public static boolean isMuted(Player player) {
        return config.getStringList("muted-players").contains(player.getName());
    }

    public static List<String> getMutedPlayers() {
        return new ArrayList<>(config.getStringList("muted-players"));
    }
}