java
package com.example.warpLite;

import org.bukkit.plugin.java.JavaPlugin;
import org.bukkit.command.Command;
import org.bukkit.command.CommandSender;
import org.bukkit.entity.Player;

public class Main extends JavaPlugin {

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
                    break;
                case "warplite":
                    // Handle WarpLite command logic here
                    break;
                case "warps":
                    // Handle warps command logic here
                    break;
                default:
                    player.sendMessage("Unknown command. Type /help for a list of commands.");
                    return true;
            }
        } else {
            sender.sendMessage("This command can only be used by players.");
        }
        return true;
    }
}
