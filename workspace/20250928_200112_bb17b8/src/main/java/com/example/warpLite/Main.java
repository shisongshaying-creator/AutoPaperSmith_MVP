java
package com.example.warpLite;

import org.bukkit.Bukkit;
import org.bukkit.command.Command;
import org.bukkit.command.CommandExecutor;
import org.bukkit.command.CommandSender;
import org.bukkit.entity.Player;
import org.bukkit.plugin.java.JavaPlugin;

public class Main extends JavaPlugin implements CommandExecutor {

    @Override
    public void onEnable() {
        getCommand("warp").setExecutor(this);
        getCommand("WarpLite").setExecutor(this);
        getCommand("warps").setExecutor(this);
    }

    @Override
    public boolean onCommand(CommandSender sender, Command command, String label, String[] args) {
        if (sender instanceof Player player) {
            switch (command.getName().toLowerCase()) {
                case "warp":
                    // Handle warp command logic here
                    player.sendMessage("Warp command executed");
                    return true;
                case "warps":
                    // Handle warps command logic here
                    player.sendMessage("Warps command executed");
                    return true;
                case "warpLite":
                    // Handle WarpLite command logic here
                    player.sendMessage("WarpLite command executed");
                    return true;
            }
        }
        sender.sendMessage("This command can only be used by players.");
        return false;
    }
}
