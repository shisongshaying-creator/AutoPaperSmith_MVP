package com.example.any;

import org.bukkit.configuration.file.FileConfiguration;
import org.bukkit.configuration.file.YamlConfiguration;
import java.io.File;
import java.io.IOException;
import java.util.HashSet;
import java.util.Set;

public class MutesStorage {
    private File file;
    private FileConfiguration config;
    private Set<String> mutedPlayers;

    public MutesStorage() {
        this.file = new File(AnyPlugin.getInstance().getDataFolder(), "mutes.yml");
        this.config = YamlConfiguration.loadConfiguration(this.file);
        this.mutedPlayers = new HashSet<>(config.getStringList("muted-players"));
    }

    public void save() {
        config.set("muted-players", new ArrayList<>(mutedPlayers));
        try {
            config.save(file);
        } catch (IOException e) {
            e.printStackTrace();
        }
    }

    public boolean isMuted(String playerName) {
        return mutedPlayers.contains(playerName.toLowerCase());
    }

    public void mutePlayer(String playerName) {
        mutedPlayers.add(playerName.toLowerCase());
        save();
    }

    public void unmutePlayer(String playerName) {
        mutedPlayers.remove(playerName.toLowerCase());
        save();
    }

    public Set<String> getMutedPlayers() {
        return new HashSet<>(mutedPlayers);
    }
}