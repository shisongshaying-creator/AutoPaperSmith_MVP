package com.example.hello;

import org.bukkit.plugin.java.JavaPlugin;

public class Main extends JavaPlugin {
    @Override
    public void onEnable() {
        getCommand("mute").setExecutor(new MuteCommand(this));
        getCommand("unmute").setExecutor(new UnmuteCommand(this));
        getCommand("mutelist").setExecutor(new MuteListCommand(this));
        getServer().getPluginManager().registerEvents(new PlayerJoinListener(), this);
    }
}