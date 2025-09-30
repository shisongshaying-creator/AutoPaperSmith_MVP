package com.example.warpLite;

import org.bukkit.plugin.java.JavaPlugin;

public class Main extends JavaPlugin {
    @Override
    public void onEnable() {
        getLogger().info("OK_SIGNAL: " + getName() + " enabled");
        // register commands
        if (getCommand("warp") != null) getCommand("warp").setExecutor(new WarpCommand());
        if (getCommand("WarpLite") != null) getCommand("WarpLite").setExecutor(new WarpLiteCommand());
        if (getCommand("warps") != null) getCommand("warps").setExecutor(new WarpsCommand());
        // register listeners
        
    }
    @Override
    public void onDisable() {
        getLogger().info(getName() + " disabled");
    }
}
