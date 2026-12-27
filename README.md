# Auto Upgrade Buildings

A [Farthest Frontier](https://www.farthestfrontier.com/) mod. The game upgrades homes automatically. This mod does the same for your other buildings, and you choose which types.

## Features

- An **Upgrades** button under the auto-upgrade lock in the top bar opens the settings window.
- An on/off switch for each building type and tier. Everything is off until you turn it on.
- A limit on how many buildings upgrade at the same time (default 2), because a building stops working while it is upgraded.
- An upgrade starts only when stock covers it and the upgrades already running.
- The game's own auto-upgrade lock also pauses this mod.
- Nothing starts while your town is under attack, and buildings marked for demolition are skipped.
- Homes keep using the game's own auto-upgrade.

Roads are included and have their own limit (default 5 sections at the same time). Bridges are not: the game has no bridge upgrade.

All normal upgrade requirements still apply: technology, population, desirability and materials.

## Requirements

The **Mono** build of Farthest Frontier (the second option when you start the game from Steam). It includes MelonLoader. The standard build cannot load mods. Tested to load on v1.1.2a.

## Install

Subscribe on the Steam Workshop, or copy `AutoUpgradeBuildings.dll` to `Farthest Frontier\Farthest Frontier (Mono)\Mods`.

Settings are saved in `Farthest Frontier (Mono)\UserData\AutoUpgradeBuildings.cfg` and apply to all towns.

## Build

Needs the .NET SDK and the game.

```powershell
./pack.ps1
```

If the game is not in the default Steam folder, pass its Mono folder: `./pack.ps1 -GamePath "D:\...\Farthest Frontier (Mono)"`.

The output is `dist\AutoUpgradeBuildings.dll` (Steam Workshop) and `dist\AutoUpgradeBuildings-<version>.zip` (Nexus Mods).

## License

MIT
