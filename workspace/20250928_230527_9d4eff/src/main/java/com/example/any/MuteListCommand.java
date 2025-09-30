package com.example.any;

import org.bukkit.command.Command;
import org.bukkit.command.CommandExecutor;
import org.bukkit.command.CommandSender;
import org.bukkit.entity.Player;
import java.util.List;

public class MuteListCommand implements CommandExecutor {
    @Override
    public boolean onCommand(CommandSender sender, Command command, String label, String[] args) {
        if (!(sender instanceof Player)) {
            sender.sendMessage("This command can only be used by players.");
            return true;
        }
        Player player = (Player) sender;
        if (!player.hasPermission("anyplugin.mutelist")) {
            player.sendMessage("You do not have permission to use this command.");
            return true;
        }

        List<String> mutedPlayers = MuteManager.getMutedPlayers();
        if (mutedPlayers.isEmpty()) {
            player.sendMessage("No players are currently muted.");
        } else {
            player.sendMessage("Muted Players:");
            for (String mutedPlayer : mutedPlayers) {
                player.sendMessage(mutedPlayer);
            }
        }

        return true;
    }
}