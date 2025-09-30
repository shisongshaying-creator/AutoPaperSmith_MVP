package com.example.hello;

import org.bukkit.command.Command;
import org.bukkit.command.CommandExecutor;
import org.bukkit.command.CommandSender;

public class MuteListCommand implements CommandExecutor {
    @Override
    public boolean onCommand(CommandSender sender, Command command, String label, String[] args) {
        if (!sender.hasPermission("hello.mutelist")) {
            sender.sendMessage("You do not have permission to use this command.");
            return true;
        }

        StringBuilder message = new StringBuilder("Muted players: ");
        for (String player : MuteStorage.getMutedPlayers()) {
            message.append(player).append(", ");
        }

        if (message.length() > 13) {
            message.setLength(message.length() - 2);
        }

        sender.sendMessage(message.toString());

        return true;
    }
}