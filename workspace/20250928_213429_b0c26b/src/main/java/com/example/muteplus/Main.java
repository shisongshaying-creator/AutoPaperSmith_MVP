package com.example.muteplus;

import org.bukkit.Bukkit;
import org.bukkit.ChatColor;
import org.bukkit.command.Command;
import org.bukkit.command.CommandExecutor;
import org.bukkit.command.CommandSender;
import org.bukkit.configuration.file.FileConfiguration;
import org.bukkit.entity.Player;
import org.bukkit.event.EventHandler;
import org.bukkit.event.Listener;
import org.bukkit.event.player.AsyncPlayerChatEvent;
import org.bukkit.plugin.java.JavaPlugin;

import java.util.HashSet;
import java.util.Set;

public class Main extends JavaPlugin implements Listener {
    private Set<String> mutedPlayers = new HashSet<>();
    private FileConfiguration config;

    @Override
    public void onEnable() {
        getServer().getPluginManager().registerEvents(this, this);
        saveDefaultConfig();
        config = getConfig();
        if (config.contains("mutes")) {
            mutedPlayers.addAll(config.getStringList("mutes"));
        }
    }

    @Override
    public void onDisable() {
        config.set("mutes", new HashSet<>(mutedPlayers));
        saveConfig();
    }

    @Override
    public boolean onCommand(CommandSender sender, Command command, String label, String[] args) {
        if (command.getName().equalsIgnoreCase("mute") && sender.hasPermission("muteplus.mute")) {
            if (args.length == 1) {
                Player target = Bukkit.getPlayer(args[0]);
                if (target != null) {
                    mutedPlayers.add(target.getName());
                    saveConfig();
                    sender.sendMessage(ChatColor.GREEN + target.getName() + " is now muted.");
                    return true;
                } else {
                    sender.sendMessage(ChatColor.RED + "Player not found.");
                    return true;
                }
            } else {
                sender.sendMessage(ChatColor.RED + "/mute <player>" + "\nUsage: /mute <player>\nPermission: muteplus.mute");
                return false;
            }
        } else if (command.getName().equalsIgnoreCase("unmute") && sender.hasPermission("muteplus.mute")) {
            if (args.length == 1) {
                Player target = Bukkit.getPlayer(args[0]);
                if (target != null) {
                    mutedPlayers.remove(target.getName());
                    saveConfig();
                    sender.sendMessage(ChatColor.GREEN + target.getName() + " is now unmuted.");
                    return true;
                } else {
                    sender.sendMessage(ChatColor.RED + "Player not found.");
                    return true;
                }
            } else {
                sender.sendMessage(ChatColor.RED + "/unmute <player>" + "\nUsage: /unmute <player>\nPermission: muteplus.mute");
                return false;
            }
        } else if (command.getName().equalsIgnoreCase("mutelist") && sender.hasPermission("muteplus.mute")) {
            StringBuilder list = new StringBuilder();
            for (String player : mutedPlayers) {
                list.append(player).append(", ");
            }
            sender.sendMessage(ChatColor.GREEN + "Muted players: " + list.toString().trim());
            return true;
        }
        return false;
    }

    @EventHandler
    public void onPlayerChat(AsyncPlayerChatEvent event) {
        if (mutedPlayers.contains(event.getPlayer().getName())) {
            event.setCancelled(true);
            event.getPlayer().sendMessage(ChatColor.RED + "You are muted.");
        }
    }
}