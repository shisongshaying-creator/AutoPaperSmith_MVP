package com.example.any;

import org.bukkit.Bukkit;
import org.bukkit.ChatColor;
import org.bukkit.configuration.file.FileConfiguration;
import org.bukkit.entity.Player;
import org.bukkit.event.EventHandler;
import org.bukkit.event.Listener;
import org.bukkit.event.player.PlayerJoinEvent;
import org.bukkit.plugin.PluginManager;
import org.bukkit.plugin.java.JavaPlugin;

public class AnyPlugin extends JavaPlugin implements Listener {
    private FileConfiguration mutesConfig;

    @Override
    public void onEnable() {
        saveDefaultConfig();
        mutesConfig = getConfig();
        PluginManager pm = getServer().getPluginManager();
        pm.registerEvents(this, this);
    }

    @EventHandler
    public void onPlayerJoin(PlayerJoinEvent event) {
        Player player = event.getPlayer();
        if (mutesConfig.contains(player.getName())) {
            player.sendMessage(ChatColor.RED + "/mute command to manage.");
            player.setMuted(true);
        }
    }
}