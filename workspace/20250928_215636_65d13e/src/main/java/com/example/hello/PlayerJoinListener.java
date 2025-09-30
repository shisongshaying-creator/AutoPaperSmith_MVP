package com.example.hello;

import org.bukkit.event.EventHandler;
import org.bukkit.event.Listener;
import org.bukkit.event.player.PlayerJoinEvent;
import org.bukkit.ChatColor;

public class PlayerJoinListener implements Listener {
    @EventHandler
    public void onPlayerJoin(PlayerJoinEvent event) {
        if (MuteStorage.isMuted(event.getPlayer())) {
            event.getPlayer().sendMessage(ChatColor.RED + "/mute has been used.");
        }
    }
}