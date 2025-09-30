
package com.example.warpLite;

import org.bukkit.plugin.java.JavaPlugin;

public class Main extends JavaPlugin {
    @Override
    public void onEnable() {
        getLogger().info("OK_SIGNAL: " + getName() + " enabled");
        // register command
        if (getCommand("hello") != null) {
            getCommand("hello").setExecutor(new HelloCommand());
        }
        // register listener
        getServer().getPluginManager().registerEvents(new JoinListener(), this);
    }

    @Override
    public void onDisable() {
        getLogger().info(getName() + " disabled");
    }
}
