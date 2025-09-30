package com.example.warpLite;

import org.bukkit.plugin.java.JavaPlugin;
import org.bukkit.command.Command;
import org.bukkit.command.CommandSender;
import org.bukkit.entity.Player;

public class Main extends JavaPlugin {

    @Override
    public void onEnable() {
        this.getCommand("warp").setExecutor(this);
        this.getCommand("WarpLite").setExecutor(this);
        this.getCommand("warps").setExecutor(this);
    }

    @Override
    public boolean onCommand(CommandSender sender, Command command, String label, String[] args) {
        if (sender instanceof Player player) {
            switch (command.getName().toLowerCase()) {
                case "warp":
                    // Handle warp command logic here
                    return true;
                case "warplite":
                    // Handle WarpLite command logic here
                    return true;
                case "warps":
                    // Handle warps command logic here
                    return true;
                default:
                    player.sendMessage("Unknown command. Type /help for a list of commands.");
            }
        } else {
            sender.sendMessage("This command can only be used by players.");
        }
        return false;
    }
}