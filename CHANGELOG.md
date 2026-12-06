# Changelog

## 1.1.1

- The mod is now required on clients as well as the server. Every player's game has to report when it's in the menu, so a player without the mod would keep the world from ever pausing. When installed from the Mod DB, joining players are offered the mod as an automatic download.
- **Note for servers updating from 1.1.0 or earlier:** players need the mod installed to join.

## 1.1.0

- New: creatures freeze while paused. Animals, monsters, villagers and pets stop what they're doing until someone returns (uses the game's own `runAiTasks` world setting).
- New settings `PauseTime` and `FreezeCreatures` (both on by default), so a server can stop time only, freeze creatures only, or both.
- New admin commands: `/pausetogether time on|off`, `/pausetogether creatures on|off` and `/pausetogether damage on|off`. Changes are saved to the config and apply immediately.
- `/pausetogether status` now shows what pausing does on the server.
- The creature setting is restored before every world save and never touched if an admin had already turned creature AI off.
- Existing `pausetogether.json` files gain the new settings automatically.

## 1.0.0

- First release.
- Game time pauses on a multiplayer server while every counted player is in the pause menu, and resumes as soon as anyone leaves it.
- Settings in `ModConfig/pausetogether.json`: pause threshold, which menus count, delay before pausing, chat announcements, damage protection while paused, and how to count players without the mod.
- `/pausetogether` (alias `/ptog`) shows status; `enable`, `disable` and `reload` for admins.
