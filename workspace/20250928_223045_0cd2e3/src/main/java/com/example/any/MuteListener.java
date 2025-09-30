package com.example.any;

import org.bukkit.event.EventHandler;
import org.bukkit.event.Listener;
import org.bukkit.event.player.AsyncPlayerChatEvent;
import org.bukkit.entity.Player;

public class MuteListener implements Listener {
    private final MutesStorage mutesStorage;

    public MuteListener(MutesStorage mutesStorage) {
        this.mutesStorage = mutesStorage;
    }

    @EventHandler
    public void onPlayerChat(AsyncPlayerChatEvent event) {
        Player player = event.getPlayer();
        if (mutesStorage.isMuted(player.getName())) {
            event.setCancelled(true);
            player.sendMessage("You are muted and cannot chat.");
        }
    }
}