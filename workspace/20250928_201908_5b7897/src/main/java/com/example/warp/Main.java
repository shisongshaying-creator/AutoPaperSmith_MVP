package com.example.warp;

import org.bukkit.plugin.java.JavaPlugin;
import com.example.warp.commands.WarpCommand;
import com.example.warp.listeners.JoinListener;
import com.example.warp.storage.YamlStorage;

public class Main extends JavaPlugin {

    private YamlStorage storage;
    public static final String PERM_USE = "warplite.use";

    public YamlStorage getStorage() { return storage; }

    @Override
    public void onEnable() {
        if (!getDataFolder().exists()) getDataFolder().mkdirs();
        storage = new YamlStorage(getDataFolder(), "warps.yml");
        storage.ensure();

        if (getCommand("warp") != null) {
            getCommand("warp").setExecutor(new WarpCommand(this));
        }

        getServer().getPluginManager().registerEvents(new JoinListener(this), this);
        getLogger().info("OK_SIGNAL: " + getName() + " enabled");
    }

    @Override
    public void onDisable() {
        getLogger().info(getName() + " disabled");
    }
}
