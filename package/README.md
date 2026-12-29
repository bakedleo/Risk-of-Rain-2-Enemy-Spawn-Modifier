# Enemy Spawn Modifier

Sets a separate enemy spawn rate for each difficulty in Risk of Rain 2.

## Settings

Run the game once with the mod installed, then open **Config editor** in r2modman and pick `com.enemyspawnmodifier.plugin`. Restart the game after changing a setting.

| Setting | Default | Applies to |
| --- | --- | --- |
| Drizzle | 1 | Drizzle |
| Rainstorm | 1 | Rainstorm |
| Monsoon | 1 | Monsoon |
| Eclipse | 1 | Eclipse, all levels |
| Other | 1 | Difficulties added by other mods |
| Affect Stage Start | true | Whether enemies already on the map when a stage begins are affected too |

Rates go from 0 to 10. 1 is the normal game, 2 is double, 0.5 is half and 0 is none. Every rate starts at 1, so nothing changes until you edit one.

## Good to know

- The rate multiplies the budget the game spends on enemies. A bigger budget buys more enemies, and also more elites and tougher enemies.
- More enemies also means more gold and experience.
- The game's limit on how many monsters can be alive at once still applies.
- Teleporter bosses, shrine fights and Simulacrum waves have their own budgets, which this mod doesn't change.
- In multiplayer, the host's settings are the ones that count.
