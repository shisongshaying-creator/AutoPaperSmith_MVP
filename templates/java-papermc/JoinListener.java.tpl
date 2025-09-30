
package {{PACKAGE_NAME}};

import org.bukkit.event.EventHandler;
import org.bukkit.event.Listener;
import org.bukkit.event.player.PlayerJoinEvent;

public class JoinListener implements Listener {
    @EventHandler
    public void onJoin(PlayerJoinEvent e) {
        // simple log
        e.getPlayer().sendMessage("Welcome! (from {{PLUGIN_NAME}})");
    }
}
