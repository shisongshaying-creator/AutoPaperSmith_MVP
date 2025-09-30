package com.example.any;

import org.bukkit.command.Command;
import org.bukkit.command.CommandExecutor;
import org.bukkit.command.CommandSender;
import org.bukkit.entity.Player;
import java.util.List;

public class MuteListCommand implements CommandExecutor {
    private final Main plugin;
    private final MutesStorage mutesStorage;

    public MuteListCommand(Main plugin, MutesStorage mutesStorage) {
        this.plugin = plugin;
        this.mutesStorage = mutesStorage;
    }

    @Override
    public boolean onCommand(CommandSender sender, Command command, String label, String[] args) {
        if (!(sender instanceof Player)) {
            sender.sendMessage(plugin.getConfig().getString("messages.only-for-players"));
            return true;
        }

        if (!sender.hasPermission("anyplugin.mutelist")) {
            sender.sendMessage(plugin.getConfig().getString("messages.no-permission"));
            return true;
        }

        List<String> mutedPlayers = mutesStorage.getMutedPlayers();
        if (mutedPlayers.isEmpty()) {
            sender.sendMessage(plugin.getConfig().getString("messages.mute-list-empty"));
        } else {
            sender.sendMessage(plugin.getConfig().getString("messages.mute-list-header"));
            for (String player : mutedPlayers) {
                sender.sendMessage(player);
            }
        }

        return true;
    }
}