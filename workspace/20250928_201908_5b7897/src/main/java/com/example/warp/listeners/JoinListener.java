package com.example.warp.listeners;

import org.bukkit.event.Listener;
import org.bukkit.event.EventHandler;
import org.bukkit.event.player.PlayerJoinEvent;
import org.bukkit.NamespacedKey;
import org.bukkit.persistence.PersistentDataType;
import com.example.warp.Main;

public class JoinListener implements Listener {

    private final Main plugin;
    private final NamespacedKey key;

    public JoinListener(Main plugin) {
        this.plugin = plugin;
        this.key = new NamespacedKey(plugin, "notified");
    }

    @EventHandler
    public void onJoin(PlayerJoinEvent e) {
        var p = e.getPlayer();
        var data = p.getPersistentDataContainer();
        if (data.has(key, PersistentDataType.BYTE)) return; // 既に通知済み

        p.sendMessage("ヒント: /warp list を使ってね");
        data.set(key, PersistentDataType.BYTE, (byte)1);
    }
}
