# Pause Together

A multiplayer pause for Vintage Story. While **everyone online is in the pause menu**, game time stops and creatures freeze. Everything starts again as soon as anyone goes back to playing.

- Alone on a server? Press Esc and the world waits for you, just like single player.
- Two players? The world keeps running until **both** of you are in the menu.
- Step away from your Steam Deck or PC without losing a day of crop growth, food freshness or progress toward winter, and without coming back to a drifter in your face.

Vintage Story only supports pausing in single player. On a server, the world normally keeps running until everyone disconnects. Pause Together fills that gap.

## What pausing does

Each effect can be switched on or off per server, so you can stop time only, freeze creatures only, or both (the default).

| Effect | Setting | What stops |
|---|---|---|
| Stop time | `PauseTime` | The game calendar: time of day, seasons, crop growth, food spoiling, and anything else that runs on game time. |
| Freeze creatures | `FreezeCreatures` | Creature AI: animals, monsters, villagers and pets stop chasing, attacking, wandering or fleeing. Physics still applies, so something mid-jump still lands. |
| No damage | `PreventDamageWhilePaused` | Players can't be hurt while paused. |

## How it works

Each player's game tells the server when they open or close the pause menu. When every counted player is in a menu (after a short delay, so tapping Esc doesn't flicker), the server pauses the world.

Both effects use the game's own mechanisms and never change your own settings:

- **Time** is stopped like vanilla `/time stop`, but through a separate time speed modifier that cancels the others out. An admin's `/time stop` or `/time speed` keeps working exactly as before.
- **Creatures** are frozen with the game's `runAiTasks` world setting. If an admin has already turned creature AI off, Pause Together leaves it alone.
- Both are **undone before every world save**, so removing the mod can never leave a world with time or creatures stuck frozen.

## Installing

Put the mod zip in the server's `Mods` folder. Every player needs it too, since each player's game reports when they're in the menu:

- **From the Mod DB:** players joining the server are offered the mod as a download automatically, like any other required mod.
- **From GitHub or elsewhere:** each player copies the zip into their own `Mods` folder. A player without it can't join the server.

In single player the game already pauses on its own; the mod is harmless there.

Requires Vintage Story 1.22 or newer.

## Settings

The server creates `ModConfig/pausetogether.json` on first start:

| Setting | Default | What it does |
|---|---|---|
| `Enabled` | `true` | Turn the mod on or off without uninstalling. |
| `PauseTime` | `true` | Stop game time while paused. |
| `FreezeCreatures` | `true` | Freeze creature AI while paused. |
| `PreventDamageWhilePaused` | `true` | Players take no damage while paused. |
| `PauseThresholdPercent` | `100` | Share of counted players who must be in a menu. `100` = everyone; `50` = half. |
| `IgnorePlayersWithoutMod` | `false` | Only matters if a player somehow joins without the mod (it's normally required). `false`: they keep the world running. `true`: they're left out of the count. |
| `MenuDialogCodes` | `["escapemenudialog"]` | Which dialogs count as a menu. Add `"worldmapdialog"` to also pause while the map is open. |
| `PauseDelaySeconds` | `1.0` | How long everyone must stay in a menu before the world pauses. |
| `AnnounceInChat` | `true` | Post a chat message when the world pauses and resumes. |

After editing the file, run `/pausetogether reload` or restart the server. The commands below change the main switches without editing the file.

## Commands

| Command | Privilege | What it does |
|---|---|---|
| `/pausetogether` or `/ptog` | `chat` | Shows whether the world is paused, what pausing does, and who is in a menu. |
| `/pausetogether status` | `chat` | Same as above. |
| `/pausetogether time on\|off` | `controlserver` | Whether pausing stops time. |
| `/pausetogether creatures on\|off` | `controlserver` | Whether pausing freezes creatures. |
| `/pausetogether damage on\|off` | `controlserver` | Whether players are protected from damage while paused. |
| `/pausetogether enable` / `disable` | `controlserver` | Turns the mod on or off. |
| `/pausetogether reload` | `controlserver` | Reloads `pausetogether.json`. |

Commands that change a setting save it to the config file and apply it immediately.

## Building from source

You need the .NET 10 SDK and a Vintage Story 1.22 install (client or server) to compile against.

```powershell
$env:VINTAGE_STORY = 'C:\path\to\Vintagestory'
.\build.ps1
```

The packaged mod is written to `dist/PauseTogether_v<version>.zip`. `tools/make_icon.py` regenerates `resources/modicon.png`.

## Bugs and ideas

Please open an issue at https://github.com/ianmaur/PauseTogether/issues.

## Licence

MIT. See [LICENSE](LICENSE).
