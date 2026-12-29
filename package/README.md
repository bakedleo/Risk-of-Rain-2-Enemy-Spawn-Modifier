# Enemy Spawn Modifier

Multiplies how many monsters spawn, with a separate setting for each difficulty in Risk of Rain 2. At 2x you get two monsters for every one the game would have spawned, with the same mix of types and elites.

## Settings

**In the lobby:** the host sees a **Monster Count** section below Difficulty. Use - and + to change the count for the selected difficulty. The game remembers it for next time.

**In r2modman:** run the game once with the mod installed, then open **Config editor** and pick `com.enemyspawnmodifier.plugin`. Close the game before you edit it there.

| Setting | Default | Applies to |
| --- | --- | --- |
| Drizzle | 1 | Drizzle |
| Rainstorm | 1 | Rainstorm |
| Monsoon | 1 | Monsoon |
| Eclipse | 1 | Eclipse, all levels |
| Other | 1 | Difficulties added by other mods |
| Affect Stage Start | true | Whether monsters already on the map when a stage begins are multiplied too |

Values go from 0 to 10. 1 is the normal game, 2 is twice as many, 0.5 is half and 0 is none. Every difficulty starts at 1, so nothing changes until you edit one.

## Good to know

- The game normally stops spawning monsters when 40 are alive. That limit is multiplied too, so at 2x it is 80. High values can slow the game down.
- Each extra monster gives its normal gold and experience, so you earn more overall.
- Bosses called by the teleporter, shrine fights and Simulacrum waves keep their normal numbers.
- In multiplayer, only the host needs the mod. Other players don't see the lobby section.
