
package com.example.unchi;

import org.bukkit.command.Command;
import org.bukkit.command.CommandExecutor;
import org.bukkit.command.CommandSender;
import org.bukkit.entity.Player;

public class HelloCommand implements CommandExecutor {
    @Override
    public boolean onCommand(CommandSender sender, Command command, String label, String[] args) {
        if (sender instanceof Player) {
            sender.sendMessage("Hello from UnchiPl!");
        } else {
            sender.sendMessage("Hello from UnchiPl (console)!");
        }
        return true;
    }
}
