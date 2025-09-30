package com.example.hello;

import org.bukkit.plugin.java.JavaPlugin;

public class HelloPlugin extends JavaPlugin {
    @Override
    public void onEnable() {
        getCommand("randomMobSpawn").setExecutor(new RandomMobSpawnCommand(this));
        getServer().getPluginManager().registerEvents(new PlayerCommandPreprocessListener(), this);
    }
}