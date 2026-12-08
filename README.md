# Project Zomboid patches

## SWMSleepFix — Stay With Me sleep freeze fix (unofficial)

Stops the game freezing when you click **Sleep** while a Stay With Me companion is near.
Singleplayer only; does nothing in multiplayer.

### Install
1. Copy the `SWMSleepFix` folder to `%UserProfile%\Zomboid\mods\`
   (you should end up with `%UserProfile%\Zomboid\mods\SWMSleepFix\common\mod.info`).
2. In the game's **Mods** menu, enable **Stay With Me - Sleep Freeze Fix**. Stay With Me must be on too.
3. Load your save and sleep.

### How to tell it's working
`%UserProfile%\Zomboid\console.txt` gets lines starting with `[SWMSleepFix]`:

- `sleep gate installed (game start), game function found` — patch active.
- `sleep: companion parked (true), waiting for the game to recount zombies` — you reached the bed.
- `counters clear after N ticks: sleeping the game's way` — sleep handed to the game.

If the game still freezes, send `console.txt`. Version 1.1 also writes `[SWMSleepTrace]` lines:
each sleep step (context-menu sleep functions and timed actions) logs `begin` and `end`, so the
last `begin` with no `end` names the step that froze.

**Existing saves:** Build 42 keeps a mod list per save. Enable the patch for the save itself
(Load → select the save → Mods), not only in the main-menu Mods screen.

### What it changes
Stay With Me wraps the game's "reached the bed" sleep function, re-wraps it whenever another
mod replaces it, and temporarily patches the zombie counters so its zombie-bodied companion
doesn't block sleep. The freeze happened inside that function. This patch replaces that chain
with one plain step: park the companion (Stay With Me's own parking, the same as it does in
multiplayer), wait a few ticks for the game to recount zombies, then run the game's own sleep
check once. Stay With Me brings the companion back when you wake, or right away if the game
refuses sleep.

### Remove
Disable it in the Mods menu. Nothing is stored in your save.
