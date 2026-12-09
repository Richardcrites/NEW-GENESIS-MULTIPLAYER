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

### Sleep now (safe) (1.5)
Right-click a bed → **Sleep now (safe)** (or *Sleep now on the floor (safe)* elsewhere).
It goes straight to sleep with the steps the game takes at the very end of going to bed
(hours from tiredness, bed quality and traits; fade out; faster clock) and never runs the
game's Sleep click, where the freeze was logged. Best after **Rest** on the bed, which works.
Refuses when you are not tired enough or a zombie is chasing you or very close. Steps are
logged as `[SWMSleepNow] step n/5`.

### Hide / bring back companion (1.4)
Stay With Me's companion is a zombie body, so the game counts her as a zombie near you and
refuses sleep and fast-forward while she is close.

- **Right-click** anywhere → **Companion: hide (sleep / fast-forward)**. Her body is put away
  exactly like Stay With Me does before a save (`Bridge.onSave`), keeping items, mode, pose and
  fight settings. Stay With Me's automatic return a minute later is held off.
- **Right-click** → **Companion: bring back**. She reappears where she was; in follow mode she
  walks back to you.
- She **stays hidden across save/load** until you bring her back.
- Optional **key**: Sandbox options → *Stay With Me - Sleep Fix* → *Hide/bring back key*
  (key code, 0 = none; e.g. 35 = H).
- Sandbox *Hide companion while you go to sleep* (default on) does it automatically for Sleep.

### What it changes (1.3)
Logs from 1.1 showed the freeze happens the instant **Sleep** is clicked, inside
`ISWorldObjectContextMenu.onSleep`, before the walk to the bed. Version 1.3 replaces that click:
it parks the companion first (so she can't block the bed), then runs only the game's own Sleep
code, skipping every mod's hook on the click (including Stay With Me's goodnight line). She stays
parked until you reach the bed, or for 20 seconds if you never get there.

### Earlier behaviour (still in place)
Stay With Me wraps the game's "reached the bed" sleep function, re-wraps it whenever another
mod replaces it, and temporarily patches the zombie counters so its zombie-bodied companion
doesn't block sleep. The freeze happened inside that function. This patch replaces that chain
with one plain step: park the companion (Stay With Me's own parking, the same as it does in
multiplayer), wait a few ticks for the game to recount zombies, then run the game's own sleep
check once. Stay With Me brings the companion back when you wake, or right away if the game
refuses sleep.

### Remove
Disable it in the Mods menu. Nothing is stored in your save.
