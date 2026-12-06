# Pause Together

A multiplayer pause for Vintage Story. Game time stops while **everyone online is in the pause menu**, and starts again as soon as anyone goes back to playing.

- Alone on a server? Press Esc and the world waits for you, just like single player.
- Two players? Time keeps running until **both** of you are in the menu.
- Step away from your Steam Deck or PC without losing a day of crop growth, food freshness or progress toward winter.

Vintage Story only supports pausing in single player. On a server, time normally keeps running until everyone disconnects. Pause Together fills that gap.

## How it works

Each player's game tells the server when they open or close the pause menu. When every counted player is in a menu (after a short delay, so tapping Esc doesn't flicker the clock), the server stops the game calendar. Everything that depends on game time waits: the time of day, seasons, crop growth, food spoiling, and so on.

Time is stopped the same way as vanilla `/time stop`, but Pause Together never changes your own time settings. It adds its own time speed modifier that cancels the others out, so an admin's `/time stop` or `/time speed` keeps working exactly as before. The modifier is also removed before every world save, so uninstalling the mod can never leave a world stuck with time frozen.

**Note:** this pauses the *clock*, not the whole world. Creatures still move while time is paused. By default, players can't take damage while time is paused (`PreventDamageWhilePaused`), so nobody is attacked while away from the keyboard.

## Installing

Put the mod zip in the `Mods` folder of the **server**, and of **each player** who wants their pause menu to count.

- Players without the mod can still join the server.
- By default they count as "always playing", so time doesn't pause while they're online (see `IgnorePlayersWithoutMod`).
- In single player the game already pauses on its own; the mod is harmless there.

Requires Vintage Story 1.22 or newer.

## Settings

The server creates `ModConfig/pausetogether.json` on first start:

| Setting | Default | What it does |
|---|---|---|
| `Enabled` | `true` | Turn pausing on or off without uninstalling. |
| `PauseThresholdPercent` | `100` | Share of counted players who must be in a menu. `100` = everyone; `50` = half. |
| `IgnorePlayersWithoutMod` | `false` | `false`: players without the mod keep time running. `true`: they're left out of the count. |
| `MenuDialogCodes` | `["escapemenudialog"]` | Which dialogs count as a menu. Add `"worldmapdialog"` to also pause while the map is open. |
| `PauseDelaySeconds` | `1.0` | How long everyone must stay in a menu before time pauses. |
| `AnnounceInChat` | `true` | Post a chat message when time pauses and resumes. |
| `PreventDamageWhilePaused` | `true` | Players take no damage while time is paused. |

After editing the file, run `/pausetogether reload` or restart the server.

## Commands

| Command | Privilege | What it does |
|---|---|---|
| `/pausetogether` or `/ptog` | `chat` | Shows whether time is paused and who is in a menu. |
| `/pausetogether status` | `chat` | Same as above. |
| `/pausetogether enable` / `disable` | `controlserver` | Turns pausing on or off (saved to the config). |
| `/pausetogether reload` | `controlserver` | Reloads `pausetogether.json`. |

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
