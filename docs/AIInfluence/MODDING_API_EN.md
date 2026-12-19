# 🧩 AI Influence — Submod API (API 9)

[Русский](MODDING_API.md) · [English](MODDING_API_EN.md) · [简体中文](MODDING_API_ZH.md) · [Deutsch](MODDING_API_DE.md) · [Français](MODDING_API_FR.md) · [Italiano](MODDING_API_IT.md) · [Español](MODDING_API_ES.md) · [Português do Brasil](MODDING_API_PT.md) · [日本語](MODDING_API_JA.md) · [한국어](MODDING_API_KO.md) · [Türkçe](MODDING_API_TR.md) · [Polski](MODDING_API_PL.md) · [Українська](MODDING_API_UK.md) · [Nederlands](MODDING_API_NL.md) · [العربية](MODDING_API_AR.md) · [हिन्दी](MODDING_API_HI.md) · [Bahasa Indonesia](MODDING_API_ID.md) · [Tiếng Việt](MODDING_API_VI.md) · [ไทย](MODDING_API_TH.md) · [繁體中文](MODDING_API_ZH_TW.md)


The API gives other mods access to what the AI in AI Influence knows and does: NPC character, memory and relationships, what an NPC knows about the world, world events, spoken lines. Through it a submod can also give NPCs its own world rules, character facts, situation and actions, edit a reply's actions, and give NPCs reasons to approach the player or write a letter. All submod text is placed where it **does not break the provider's prompt cache**.

Backends (Player2, OpenRouter, etc.), keys and the prompts themselves are not part of the API.

---

## 📦 Setup

1. Reference `Modules/AIInfluence/bin/Win64_Shipping_Client/AIInfluence.Modding.dll` in your project. You do **not** need to copy the DLL into your mod: AI Influence loads it.
2. In your mod's `SubModule.xml`:

```xml
<DependedModules>
  <DependedModule Id="AIInfluence" />
</DependedModules>
```

3. Namespace `AIInfluence.Modding`, entry point — the static class `AIInfluenceApi`.

`AIInfluence.Modding.dll` is not obfuscated and has no game references: you can open it in any decompiler and build against it without Bannerlord. `AIInfluence.dll` itself is protected — do not reference it directly or call its types through reflection: names change from build to build.

Contract version: `AIInfluenceApi.Version` (now `9`). New members are only added. The exception is 7.1.0 (API 5): `NpcBond.Escalation` was removed (the mod has no escalation any more), and the model picks submod actions in the `mod` field of the `deeds` form (see section 4). Everything new in version 2 is marked **(API 2)** below, in version 3 (AI Influence 7.0.3) **(API 3)**, in version 4 (AI Influence 7.0.5) **(API 4)**.

---

## API 9 · Quests, scene movement and convoys

Call the API on the game thread after loading a campaign. Reference the DLL shipped with AI Influence. For a build targeting API 9, check `AIInfluenceApi.RuntimeVersion` and `IsReady`. If you support older installations, check `typeof(AIInfluenceApi).GetNestedType("Quests") != null` **before** entering a separate method that references API 9 types. The compiler inlines the constant `Version`.

### AIInfluenceApi.Quests

The API works with active AI Influence quests, including those created by other mods. Keep the ID returned by `CreateQuest`. A valid `modId` identifies the caller and does not confer exclusive ownership of a quest. Use 1–60 ASCII letters, digits, dots, underscores or hyphens. Invalid identifiers throw `ArgumentException`.

| Call | Behaviour |
|---|---|
| `CreateQuest(modId, draft)` | Requires `Features.AdvancedQuests`, a living NPC giver, title and description. Optional target and completer IDs must identify living NPCs. Reward 0–50000. Goals have unique labels and positive targets. Returns an ID or null. |
| `GetActiveQuests()`, `GetQuest(id)` | Snapshot of active quests or a single snapshot. Empty list or null when unavailable. The snapshot contains the description and counters, not the entire journal. |
| `UpdateQuest(modId, id, message)` | Adds a journal entry. Creation and text updates use the existing quest pipeline and may request AI staging. |
| `SetQuestProgress(modId, id, label, current)` | Sets the absolute value of a named goal from zero through its target. Reaching the target does not complete the quest. |
| `CompleteQuest`, `FailQuest` | Apply the usual quest outcome. Pass mod ID, quest ID and an optional reason. Success fills the remaining counters. |
| `CancelQuest`, `RemoveQuest` | End an active quest via Bannerlord cancellation and close its linked stagings. Cancel records the outcome in the giver’s history. Remove skips that entry. Neither erases the game's journal or older saves. |

A refused change returns `false`. Subscribe to `QuestChanged` for `created`, `updated`, `progress`, `completed`, `failed`, `timed_out`, `cancelled` and `removed`. `QuestProgressChanged` carries only changes to a counter. Read `change.Quest.Goals` and `change.Label`. Quest writes during these callbacks are rejected. Schedule follow-up changes for a later game tick. Unsubscribe with the same delegate. Track linked stagings with `Embodiment.GetBySource("quest:" + id)`.

### AIInfluenceApi.Embodiment

For a staging created by your mod use its `Id` and the local `BeingDraft.Ref`. Check `Pending`, `Accepted` and `Problems` before issuing commands. A draft can be accepted in part. Persist the staging ID separately from the quest ID. The example creates two independent records. Call `RecordDelivery` only after verifying the delivered quantity.

| Call | Behaviour |
|---|---|
| `Redirect(modId, id, reference, settlementId)` | Changes the destination of the first open location order and matching arrival watches. Pass an actual settlement ID. |
| `SetOrder(modId, id, reference, order, settlementId)` | Replaces the current location order on the next tick. Supported orders are `go_to`, `stay`, `patrol`, `defend`, `deliver`. A person on foot supports the first two. Delivery requires cargo. |
| `SetCargo(modId, id, reference, itemId, amount)` | Sets one trade good or food to an absolute quantity. Use a game item ID. A single created convoy must be inside a settlement with enough stock. Zero returns the goods. `Cargo` is the recorded manifest, actual goods may be consumed. |
| `RemoveBeing(modId, id, reference)` | Stops the participant's steps. Scene objects and resident markers leave the staging. Permanent heroes survive. Created parties may be `Returning` before `Gone`. No deletion of a campaign hero. |
| `MoveNpc(modId, heroId, x, y, z)`, `StopNpc(modId, heroId)` | Use a present, available AI hero and a reachable point in the current settlement scene. Coordinates are scene coordinates. The walk ends on arrival, interruption, scene cleanup or after 120 seconds. Only the caller can stop its walk. |

A true result means the command was accepted. For actual outcomes check `Events.RunEnded` with `Run.State == "done"` and the watch name `arrives`, `destroyed`, `captured` or `dies`. General notifications use `Events.Noticed` with `captured` or `died`. Cancelling a staging alone leaves its quest active. A world journal entry is managed separately through `World.PublishEvent` and `World.RemoveEvent`.

### C# example

```csharp
using System;
using AIInfluence.Modding;
using Api = AIInfluence.Modding.AIInfluenceApi;
using Q = AIInfluence.Modding.AIInfluenceApi.Quests;
using E = AIInfluence.Modding.AIInfluenceApi.Embodiment;

public static class SupplyExample
{
    const string Mod = "supply_demo";
    public static string Start(string giverId)
    {
        if (!Api.IsReady || !Api.Features.AdvancedQuests) return null;
        var draft = new QuestDraft {
            GiverId = giverId, Title = "Grain for the town",
            Description = "Deliver three sacks of grain.",
            Goals = { { "grain", 3 } }
        };
        return Q.CreateQuest(Mod, draft);
    }

    public static bool RecordDelivery(string id, int total)
    {
        if (Q.GetQuest(id) == null) return false;
        if (!Q.SetQuestProgress(Mod, id, "grain", total)) return false;
        return total < 3 || Q.CompleteQuest(Mod, id, "Delivered");
    }

    public static StagingResult Convoy(string originId, string targetId)
    {
        if (!Api.IsReady || !Api.Features.WorldActions) return null;
        var draft = new StagingDraft { Key = "grain", What = "Town supply",
            Words = "A convoy brings grain to the town." };
        draft.Beings.Add(new BeingDraft { Ref = "origin", Kind = "settlement", Real = originId });
        draft.Beings.Add(new BeingDraft { Ref = "town", Kind = "settlement", Real = targetId });
        draft.Beings.Add(new BeingDraft { Ref = "cart", Kind = "party", Where = "origin",
            Looks = "merchant caravan", Count = 12, Carries = "grain", Measures = 3 });
        draft.Does.Add(new RunDraft("cart", "deliver", "delivery").With("at", "town"));
        draft.Watch.Add(new RunDraft("cart", "destroyed", "lost"));
        return E.Stage(Mod, draft);
    }

    public static void Track(Action<QuestChange> progress, Action<StagingRunEvent> step)
    {
        Q.QuestProgressChanged += progress;
        E.Events.RunEnded += step;
    }

    public static void StopTracking(Action<QuestChange> progress, Action<StagingRunEvent> step)
    {
        Q.QuestProgressChanged -= progress;
        E.Events.RunEnded -= step;
    }
}
```

---

## ⚡ Short example

```csharp
using AIInfluence.Modding;

public class SubModule : TaleWorlds.MountAndBlade.MBSubModuleBase
{
    protected override void OnSubModuleLoad()
    {
        // A world rule for every NPC — once.
        AIInfluenceApi.Prompt.SetWorldRules("my_magic", "Magic exists in Calradia. Mages are rare, feared and serve only kings.");

        // A fact about a particular character.
        AIInfluenceApi.Prompt.RegisterCharacterNotes("my_magic",
            who => MagicState.IsMage(who.Id) ? "You are a trained fire mage. You hide it from strangers." : null);

        // This turn's situation.
        AIInfluenceApi.Prompt.RegisterTurnContext("my_magic",
            turn => MagicState.StormOver(turn.SettlementId) ? "A magical storm is raging over this place." : null);

        // Your own action.
        AIInfluenceApi.Actions.Register("my_magic", new ModAction
        {
            Name = "cast_fire",
            Usage = "target:<hero_id>",
            Description = "Cast a fire spell on someone. Only if you are a mage and truly decide to attack with magic.",
            IsAvailable = turn => turn.InScene && MagicState.IsMage(turn.Speaker.Id),
            Execute = call => MagicState.CastFire(call.Line.SpeakerId, call.Get("target"))
        });

        // Listen to lines.
        AIInfluenceApi.Events.NpcSpoke += line =>
        {
            if (line.Text.Contains("dragon")) MyQuests.OnDragonMentioned(line.SpeakerId);
        };
    }
}
```

---

## 📖 What the AI knows: reading

A campaign must be running: check `AIInfluenceApi.IsReady`, otherwise the calls throw `InvalidOperationException`. Call from the game's main thread. Everything is returned as a **copy** — changing it does nothing to the mod.

| Call | Returns |
|---|---|
| `Npcs.Get(heroId)` | The hero's `NpcKnowledge`, or `null` when AI Influence has no data for them yet (nobody talked to them, no knowledge was created). |
| `Npcs.GetRelations(heroId)` **(API 2)** | `NpcRelations`: the hero's trust and romance toward everyone they have dealt with, and their mood with its causes. `null` when there is no data. |
| `Npcs.GetKnownWorldEvents(heroId)` | World events this hero knows about, nearest first. **The same selection as in their prompt**: importance 1–4, kingdom, distance, rulers' statements. |
| `World.GetEvents(includeExpired)` | All world events (the World Events journal). |
| `World.GetRecentStatements(count)` | The latest rulers' statements, newest first. |
| `World.GetKingdomLaws(kingdomId)` **(API 2)** | Laws an AI ruler has enacted in the kingdom that are in force (`KingdomLawInfo`: `Id`, `KingdomId`, `Name`, `Description`). |
| `World.GetSettlementDiseases(settlementId)` **(API 2)** | Diseases in a settlement (`SettlementDiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity`, `Quarantined`). |
| `AIInfluenceApi.Features` **(API 2)** | Which systems the player has on: `Enabled` (the mod), `Diplomacy`, `Diseases`, `WorldEvents`, `Voice`. Without AI Influence — all `false`. |
| `AIInfluenceApi.ModVersion` | AI Influence version, e.g. `"7.0.0"`. |

`NpcKnowledge` fields:

- **Character** (empty until the AI creates it — usually after the first talk): `Personality`, `Backstory`, `SpeechQuirks`, `CognitiveStyle`, `Drives`, `Values`, `SocialBehavior`, `Religion`, `Naivety`, `Reputation`, `PersonalSecret` (the character's own secret), `SampleLines`, `CharacterDescription` (description from the Content Editor or a submod).
- **Letters** **(API 3)**: `AllowsLetters` — whether the hero writes to the player of their own accord (the Content Editor box "Sends the player letters"; the hero may also change it in talk).
- **Archetype and dials**: `Archetypes` (archetype ids from `archetypes.json`), `Morality`, `Profanity`, `Piety`, `Voice`.
- **Knowledge**: `KnownInformation` and `KnownSecrets` — lists of `KnownFact` (`Id`, `Text` — as the AI reads it, `Category` — information category or secret access level).
- **Memory**: `ConversationHistory` — the stored conversation history exactly as it goes into the prompt (lines, overheard speech, `[System: …]` and `[Event: …]` notes); `Memories` — Memory Book pages; `RecentEvents` — campaign events the hero noticed; `HeardWorldEventIds` — ids of world events they have heard.
- **Other**: `IsSick`, `Diseases`, `LastConversationDay` (campaign day of the last talk, `-1` — never).

`NpcRelations` **(API 2)**: `HeroId`, `Bonds` (a list of `NpcBond`), `With(id)` — the bond with one person, `Mood` and `MoodReason` (a short summary: `calm`, `grieving`, `mixed: proud and grieving`), `MoodCauses` (`Feeling`, `Reason`, `Lifts` — lifts the mood or weighs on it, `Strength` 1–3, `StartDay`, `Days`).

`NpcBond`: `WithId` (the player is `main_hero`), `Trust` (0–1), `Interactions`, `LastTalkDay`, `ClaimedName` (the name this person gave), `Romance` (0–100), `LastRomanceDay`, `LastIntimateDay`.

`WorldEventInfo`: `Id`, `Type`, `Title`, `Description`, `Importance` (1–4), `CreatedDay`, `ExpiresDay`, `IsExpired`, `PlayerInvolved`, `KingdomIds`, `HeroIds`, `SettlementIds`, `Updates` (how the event developed), `Statements` (rulers' statements about it).

---

## ✍️ What you can write

Main thread, running campaign.

**NPCs**

| Call | What it does |
|---|---|
| `Npcs.Initialize(modId, heroId)` **(API 7)** | Creates the hero's AI Influence data (their JSON file) right now — the same way the mod does by itself when the hero comes near the player (clan members, nearby parties and armies): the hero's record, the information and secrets they know, the file saved. After this `Npcs.Get` returns the hero, and the methods that need "data for the hero" (`AddHistoryNote`, `AdjustTrust` and others) work. A hero who already has data is left as is. The AI writes the character texts in the first talk, as usual. `false` — no such living hero, or it is the player. Main thread. |
| `Npcs.AddHistoryNote(modId, heroId, text)` | Appends `[Event: text]` to the **end** of the hero's history. The hero will remember it in every later talk. `false` when there is no data for the hero yet. |
| `Npcs.AdjustTrust(modId, heroId, withId, delta)` **(API 2)** | Changes the hero's trust in a person (result kept within 0–1; the player is `main_hero`). Returns the new value or `null`. |
| `Npcs.AdjustRomance(modId, heroId, withId, delta)` **(API 2)** | Changes the hero's romance level toward a person (0–100). Returns the new value or `null`. |
| `Npcs.AddMood(modId, heroId, mood)` **(API 2)** | Gives the hero a cause of mood (`MoodDraft`: `Feeling` — one or two words in English, `Reason`, `Lifts`, `Strength` 1–3, `Days` 0.25–30). It fades by itself after `Days` days; a hero keeps at most five causes, the weakest go first. |
| `Npcs.SetCharacterDescription(modId, heroId, text)` **(API 2)** | The hero's description — the same field the Content Editor writes; the AI builds and keeps the character around it. For canon characters of your setting. Creates the hero's data when there is none yet. |
| `Npcs.GrantInformation(modId, heroId, infoId)` **(API 2)** | The hero learns an entry of `world_info.json` by id. `false` when there is no such entry. |
| `Npcs.GrantSecret(modId, heroId, secretId)` **(API 2)** | The hero learns a secret of `world_secrets.json` by id. |
| `Npcs.RegisterIdResolver(modId, oldId => newId)` **(API 2)** | For mods that rename or replace heroes: when the model names an id the game no longer knows, AI Influence asks you for the current id (return `null` when you do not know it). Called from any thread: only look it up in your own data, fast. |
| `Npcs.RequestMeeting(modId, heroId, reason)` **(API 2)** | The hero seeks the player out for your reason: comes to talk when nearby, otherwise sends a messenger — like AI Influence's own NPC initiative. The reason (English) is told to the hero only in that talk. `false` when the hero cannot (dead, prisoner, another request is waiting). **(API 6)** The overload `RequestMeeting(modId, heroId, reason, out MeetingRefusal refusal)` tells why: `None` (taken up), `NoHero` (no such hero, or the player), `Dead`, `Prisoner`, `PlayerUnreachable` (the player is a prisoner and this hero's messenger already failed to find them), `Busy` (another hero — any — is already on the way to the player or waits for the talk to open; it passes, ask later), `NoReason` (empty reason). |
| `Npcs.HideDialogStats(modId, heroId, hidden = true)` **(API 6)** | Hides (or shows again, `hidden = false`) the relation / trust / romance gauges next to this hero's name in the conversation window — for a mod that shows its own panel for its heroes. Hidden while at least one mod hides it. Not saved — set it again after loading. `Npcs.AreDialogStatsHidden(heroId)` tells whether it is hidden now. Any thread. |
| `Npcs.SendLetter(modId, heroId, text, delayHours)` **(API 2)** | A letter with your text from the hero reaches the player after `delayHours` hours (0–240). The hero remembers having written it. |
| `Npcs.SetAllowsLetters(modId, heroId, allow)` **(API 3)** | Turns this hero's own letters to the player on or off — the same "Sends the player letters" box as in the Content Editor (`NpcKnowledge.AllowsLetters`). Kept in the save. The hero may change it in a later talk ("write to me" / "stop writing"). On means the hero *may* write; how often is up to the NPC initiative settings (and the hero needs several talks with the player). It does not touch letters already on the way, answers to the player's letters, heroes in the player's party or army (they come up in person) or `SendLetter`. Creates the hero's data when there is none yet. `false` when there is no such hero. Main thread. |
| `Npcs.BlockLetters(modId, block)` **(API 3)** | Stops **all** NPCs from writing to the player of their own accord while your mod keeps the block, whatever each hero's own box says: e.g. while the player is at sea or in your dungeon. An initiative already on its way to a letter is dropped too. Same exceptions as `SetAllowsLetters`, and `RequestMeeting` still goes. Not saved — set it again after loading if you need it. Several mods can block at once: letters return when none does. `Npcs.LettersBlocked` tells whether anyone blocks now. Any thread. |

**World**

| Call | What it does |
|---|---|
| `World.PublishEvent(modId, draft)` | Publishes a world event (`WorldEventDraft`: `Title`, `Description`, `Type`, `Importance` 1–4, `KingdomIds`, `HeroIds`, `SettlementIds`, `PlayerInvolved`). It enters the journal and spreads to NPCs by importance, exactly like events the mod writes itself. Returns the id; the event is added in the background, `Events.WorldEventAdded` fires when it is in. |
| `World.ReportLocalNews(modId, news)` **(API 2)** | Local news: something that happened in a settlement (`LocalNewsDraft`: `Description`, `SettlementId`, `HeroId` — who it happened to) spreads to the heroes nearby as one of their recent events, like tournaments and weddings. It does not go to the journal. |
| `World.SetDefaultData(modId, file, text)` **(API 2)** | Your own world data for **new** campaigns instead of the built-in Calradia — see below. |

**Actions**

| Call | What it does |
|---|---|
| `Actions.QueueForNextReply(modId, speakerId, command)` **(API 2)** | Adds a command to this NPC's **next reply**, as if the model had written it: `romance:flirt,target:main_hero` or your own `mod:bless,target:main_hero`. It passes the same checks as the model's actions. Waits up to 10 minutes, up to 4 commands per speaker. Any thread. `Actions.ClearQueued(modId, speakerId)` cancels. |

### Taking back what you added (API 2)

Everything a submod can add can be taken back. Main thread unless noted.

| Add | Take back |
|---|---|
| `Npcs.Initialize` **(API 7)** | Not taken back: it is the same data the mod creates for every hero near the player, and the mod never deletes it either. |
| `Npcs.AddHistoryNote` | `Npcs.RemoveHistoryNote(modId, heroId, text)` — removes the `[Event: text]` lines with exactly this text; the hero forgets it. Returns how many lines were removed. The history is rewritten — do it rarely. |
| `Npcs.AddMood` | `Npcs.RemoveMood(modId, heroId, feeling, reason = null)` — removes mood causes with this feeling (and this reason, when given) before they fade by themselves. |
| `Npcs.SetCharacterDescription` | The same call with `null` or an empty string clears the description. |
| `Npcs.GrantInformation` / `Npcs.GrantSecret` | `Npcs.RevokeInformation(modId, heroId, infoId)` / `Npcs.RevokeSecret(modId, heroId, secretId)` — the hero forgets the entry or the secret. `false` when they did not know it. |
| `Npcs.AdjustTrust` / `Npcs.AdjustRomance` | The same call with the opposite `delta`. |
| `Npcs.RequestMeeting` | `Npcs.CancelMeeting(modId, heroId)` — withdraws the request while it waits. `false` once the talk has begun. |
| `Npcs.SendLetter` | `Npcs.CancelLetters(modId, heroId)` — stops the submods' letters from this hero that have not arrived; the hero no longer remembers writing them. Returns how many were stopped. |
| `Npcs.SetAllowsLetters` | The same call with the old value (read it first with `Npcs.Get(heroId).AllowsLetters`). |
| `Npcs.HideDialogStats` **(API 6)** | The same call with `hidden = false`, or `UnregisterAll`. |
| `Npcs.BlockLetters` | `Npcs.BlockLetters(modId, false)` or `UnregisterAll(modId)`. |
| `Npcs.RegisterIdResolver` | The same call with `null`. |
| `World.PublishEvent` | `World.RemoveEvent(modId, eventId)` — the event leaves the journal, its economic effects stop, every NPC forgets it. Works for any event, not only yours. One just published may still be on its way in — then `false`. |
| `World.ReportLocalNews` | `World.RemoveLocalNews(modId, description)` — news with this text stops spreading and the heroes who heard it forget it. Returns how many heroes forgot it. |
| `World.SetDefaultData` | The same call with `null` or an empty string. Files a campaign has already created are not touched. |
| `Prompt.SetWorldRules` / `RegisterCharacterNotes` / `RegisterTurnContext` | The same call with `null`. |
| `Actions.Register` | `Actions.Unregister(modId, name)`. |
| `Actions.QueueForNextReply` | `Actions.ClearQueued(modId, speakerId)` (any thread). |
| `Diseases.StartOutbreak` / `Diseases.SpreadTo` | `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` — the outbreak ends now, as if its time ran out: it stops spreading and its quarantine ends. The sick stay sick until they recover; with `cureEveryone = true` heroes recover at once and troops at the next daily check. |
| `Diseases.InfectHero` | `Diseases.CureHero(modId, heroId, diseaseId = null)`. |
| `Diseases.InfectParty` | `Diseases.CureParty(modId, partyId, diseaseId = null)` — sick troops and prisoners recover at the next daily check, the usual way. |
| `Diseases.SetQuarantine(…, true)` | `Diseases.SetQuarantine(…, false)`. |
| `Hospitals.AddHerbs` **(API 4)** | `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` with the same amount. |
| `Hospitals.SetHospitalLevel` **(API 4)** | The same call with the old level (read it first: `Hospitals.GetMedicalLevel(…).HospitalLevel`). |
| `Diseases.StartTreatment` / `StartTroopTreatment` **(API 4)** | `Diseases.StopTreatment` / `StopTroopTreatment`. Herbs and gold spent are not returned: give them back yourself with `AddHerbs` and the hero's gold if you need to. |
| `Diseases.GiveProtection` **(API 4)** | `Diseases.RemoveProtection(modId, heroId)`. |
| Event subscription `+=` | `-=`. |
| Everything at once | `AIInfluenceApi.UnregisterAll(modId)` — removes world rules, text providers, actions, the queue, world data, the id resolver and the letters block (not event subscriptions, and not what is already written into the game). |

Lines and acts in a scene (`Scene.*`) happen at once — there is nothing to cancel there.

### World data for total conversions — `World.SetDefaultData` (API 2)

`WorldDataFile`: `World` (`world.txt`, the world description, plain text), `WorldInfo` (`world_info.json`), `WorldSecrets` (`world_secrets.json`), `Religions` (`religion.json`), `CulturalTraditions` (`cultural_traditions.json`), `Archetypes` (`archetypes.json`). These are the same files the Content Editor edits.

- The text is used only when a campaign **creates** the file, so call it in `OnSubModuleLoad`. A campaign that already has its files keeps them; the player's own edits are never overwritten.
- JSON must have the same shape as AI Influence's own (use the files from any campaign's save folder as a sample).
- When several mods give the same file, the text of the mod whose id comes first alphabetically wins. The log says whose text was used.

---

## 🧠 Prompt text and the cache

The provider (Player2, OpenRouter, DeepSeek…) serves from its cache the **beginning** of a prompt that matches the previous request. Any difference breaks the cache from that point to the end. That is why all submod text stands where it does not touch the cache:

```
┌─ shared by all speakers ────────────────────────────────┐
│ Mission · World · JSON format · rules · check steps     │
│ constant actions · Overheard speech                     │
│ ▶ 1. World rules added by other mods      ← SetWorldRules
├─ the speaker's own part (cached) ─── ### Character ### ─┤
│ passport · briefing · knowledge · situation · Lie detect│
│ romance                                                 │
╞═ CACHE BOUNDARY ════════════════════════════════════════╡
│ conversation history                                    │
│ who is around · participants · last turn · places       │
│ ▶ 2. More about you                ← RegisterCharacterNotes
│ ▶ 3. Also true right now            ← RegisterTurnContext
│ this turn's deeds form (`deeds`) …                      │
│ ▶ 4. `mod` field of the form         ← Actions.Register │
│ STEP 6 (deeds check) · answer format                    │
└─────────────────────────────────────────────────────────┘
```

Prompts of ordinary residents are built the same way.

- **Everything after the boundary** (character notes, the turn's situation, actions) can change however and however often you like: that part is new every turn anyway, it does not touch the cache.
- **World rules** are the only submod text in the cached part. It is a string, not a function: the text changes only when you call `SetWorldRules` with a different text yourself. The same text again is not a change. Set it once (on load or game start).
- Reply editing, trust, romance, history and events happen after the model's answer or in the tail; they do not touch the cache.

**When no submod has registered anything, the prompt does not change by a single character.**

### 1. World rules — `Prompt.SetWorldRules(modId, text)`

- For every NPC: heroes and residents, in dialogue, in circles, in letters and in off-screen talks. **(API 2)** The AI that writes world events and rulers' statements gets them too.
- No length limit, but every NPC gets this text in every request: keep it short. `null` or empty removes it. Several mods go in alphabetical order of id.

### 2. Character facts — `Prompt.RegisterCharacterNotes(modId, who => …)`

- The function is called each time a prompt is built for any NPC. Return text or `null`.
- `PromptSubject` is identity only: `Id` (hero id or `scene_agent_N` for a resident), `Name`, `IsHero`, `CharacterId`, `CultureId`, `IsFemale`, `IsChild`.
- **(API 2)** It stands after the history, before the turn's situation: the text may be anything and change every turn — the cache is not touched. (In version 1 the notes stood in the speaker's cached part.)
- No length limit.

### 3. This turn's situation — `Prompt.RegisterTurnContext(modId, turn => …)`

- Stands after the history. Change it however you like.
- `PromptTurn`: `Speaker` (as above), `Kind` (`Conversation` — with the player, `Background` — NPCs in a scene without the player, `Remote` — off-screen on the map, `Letter` — a letter), `InScene`, `PlayerPresent`, `SettlementId`, `ParticipantHeroIds` (the player is `main_hero`).
- No length limit.

### 4. Your actions — `Actions.Register(modId, new ModAction { … })`

- Since 7.1.0 submod actions are the `mod` field of the turn's `deeds` form, after the history: showing and hiding an action (`IsAvailable`) does not touch the cache. The field appears only when at least one action is offered to this NPC this turn; each is printed on its own line with your `Description`.
- Offered in the dialogue window and in scene circles (with and without the player) — to heroes and residents. Not in letters or off-screen talks: nobody would carry them out there.
- The model picks the action in the `deeds.mod` list as `mod:<Name>` with comma-separated parameters: `"deeds": {"mod": ["mod:cast_fire,target:lord_1_1"]}`. The name is matched exactly (case-insensitive); everything after the first comma reaches `Execute` as written.
- `Name` — 2–40 chars: lower-case Latin letters, digits, `_`. Names are shared by all mods: a name taken by another mod will not register.
- `Usage` — how to write the parameters (`target:<hero_id>`). `Description` — in English, what it does and when it fits.
- `Execute(call)` runs **on the main thread when the line is delivered**. `ModActionCall`: `Action`, `Raw`, `Parameters` (lower-case keys), `Get("target")`, `Line` (the line itself).
- The model can make mistakes — check the parameters in `Execute`. A `mod:` action nobody registered is dropped and logged.

### 5. Editing a reply's actions — `Events.ReplyReceived` (API 2)

The model's reply has arrived and its actions are not read yet. The handler gets an `NpcReply` and may change the `Commands` list: add an action, remove one (a veto), fix a stale id. The list then passes AI Influence's usual checks, so an action that is not allowed is still dropped.

- Called **once per reply**, for every kind of talk: dialogue window, circles, letters, NPC-to-NPC talks.
- **Not the main thread** (the one that received the reply). Only read your own data and edit the list; do not call the game. Be fast.
- `NpcReply`: `SpeakerId`, `SpeakerName`, `SpeakerIsHero`, `AddressedId`, `Text` (read-only), `Commands`. Helpers: `Has("accept_marriage")`, `Remove("accept_marriage")`, `ReplaceId("old_id", "new_id")`, `NpcReply.VerbOf(command)`.
- Up to 16 commands of any length; empty ones are dropped. Every edit is logged with `[MOD_API]`.

```csharp
// Your own action instead of marriage; stale lord ids replaced with new ones.
AIInfluenceApi.Events.ReplyReceived += reply =>
{
    if (reply.Has("accept_marriage") && MyState.WantsConcubinage(reply.SpeakerId))
    {
        reply.Remove("accept_marriage");
        reply.Commands.Add("mod:ic_concubine,target:main_hero");
    }
    foreach (var renamed in MyState.RenamedLords)        // your own dictionary, no game calls
        reply.ReplaceId(renamed.Key, renamed.Value);
};

// A HUD button: the NPC answers with a flirt in the next line.
AIInfluenceApi.Actions.QueueForNextReply("ic", npc.StringId, "romance:flirt,target:main_hero");
```

### Why not elsewhere

- **The start of the prompt, Mission, JSON format, shared rules.** These are the first characters for every NPC: any change resets the cache of the whole prompt for everyone. That is why world rules stand at the end of the shared part.
- **The speaker's own part (passport, briefing, knowledge).** Inserting there would rewrite everything up to the boundary on every change. That is why character notes stand after the history.
- **Inside the conversation history.** The history grows at its end and is read from the cache in chunks; inserting inside would shift the window. Writing to history is append-only (`AddHistoryNote`).
- **The `response` field and the answer field descriptions.** That is the cached shared part, and changing the answer format would break AI Influence's own parsing.
- **Service prompts** (choosing the next speaker, memory summaries). Small cache and a strict answer format; submods have no reason to be there.

---

## 🎬 Scene: quests and live conversations (API 2)

`AIInfluenceApi.Scene` works in a live scene (town, castle, village, map talk). Main thread only. Person ids: hero id or `scene_agent_N`. Each call returns `false` when it cannot be done (no scene, the person is not here, a fight is on).

| Call | What it does |
|---|---|
| `Scene.ApproachPlayer(modId, personId, situation)` | The person walks up to the player and speaks first about `situation` — what they came for, told to them as their own reason (English). |
| `Scene.StartNpcTalk(modId, personId, otherId, purpose)` | The person goes to another one and they talk about `purpose`; the player may overhear. |
| `Scene.SubmitPlayerLine(modId, text)` | Says a line for the player in the player's circle (e.g. from voice input). |
| `Scene.SubmitPlayerAct(modId, act)` | A visible act of the player without words in the player's circle: `bows deeply`, `winks at her`. |

---

## 🦠 Diseases (API 2)

`AIInfluenceApi.Diseases` is the mod's disease system: outbreaks in settlements, sick heroes and troops, quarantine. Main thread only. When the player has the disease system off (`Features.Diseases == false`), reads return empty lists and writes return `false`/`null`. Everything follows the mod's own rules: immunity, treatment, spread, death for severity 3+ (possible from 80% progress, certain at 100%), lasting effects after severity 4–5. Hospitals, herbs, courses and effect strength: see "Hospitals, herbs and treatment (API 4)".

**Reading**

| Call | What it returns |
|---|---|
| `Diseases.GetActive()` | All active diseases: outbreaks and seasonal ones (`DiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity` 1–5, `SettlementId` (`null` for seasonal), `SpreadRate`, `DurationDays`, `DaysLeft`, `Quarantined`). |
| `Diseases.Get(diseaseId)` | One disease, or `null` when unknown or over. |
| `Diseases.GetHeroDiseases(heroId)` | What the hero is sick with now (`HeroDiseaseInfo`: `DiseaseId`, `Name`, `Severity`, `Progress` 0–100, `Treated`, `InfectedDay`). |
| `Diseases.GetPartyDiseases(partyId)` | Sick troops and prisoners of a party (`PartyDiseaseInfo`: `InfectedTroops`, `Progress`, `Prisoners`). |
| `Diseases.IsQuarantined(settlementId)` | Whether the settlement is quarantined (because of a disease or by order). |

**Writing**

| Call | What it does |
|---|---|
| `Diseases.StartOutbreak(modId, new DiseaseDraft { … })` | A new outbreak in a settlement; from there it spreads to people, parties and nearby places like any other. Needs `Name`, `Description`, `SettlementId`; the rest is optional: `Type`, `Severity`, `DurationDays`, `SpreadRate`, penalties (`PhysicalSkillPenalty`, `CombatDamageModifier`, `CombatDefenseModifier`, `CombatSpeedModifier`, `MapSpeedModifier`, `MoraleModifier`), `DeathChance`. Values are clamped to the player's MCM limits. Returns the disease id. An outbreak is not news by itself: if people should know, call `World.ReportLocalNews` or `World.PublishEvent`. |
| `Diseases.SpreadTo(modId, diseaseId, settlementId)` | Carries a disease to another settlement (a new, shorter outbreak of the same illness, as when a caravan brings it). `null` when the place already has a disease. |
| `Diseases.InfectHero(modId, heroId, diseaseId)` | Infects a hero. `false` for a child, a hero who already has it, recovered from it before or is immune — the same checks as natural infection. |
| `Diseases.InfectParty(modId, partyId, diseaseId, count)` | Infects up to `count` healthy troops of a party. |
| `Diseases.CureParty(modId, partyId, diseaseId = null)` | Sick troops and prisoners of a party recover at the next daily check. |
| `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` | The outbreak ends now, as if its time ran out; with `cureEveryone` the sick recover too. |
| `Diseases.ChangeProgress(modId, heroId, diseaseId, delta)` | Moves a hero's disease progress: negative helps, positive worsens. At 0 the hero recovers at the next daily check; from 80 a disease of severity 3+ may kill, at 100 it does. `diseaseId = null` — all their diseases. Returns the new progress. |
| `Diseases.CureHero(modId, heroId, diseaseId = null)` | Cures at once, as a natural recovery: immunity to that disease, lasting effects of severity 4–5 stay. |
| `Diseases.SetQuarantine(modId, settlementId, quarantined, days = 0)` | Quarantines a settlement or lifts it, whoever owns it (like a ruler's order). `days = 0` — until lifted. |

```csharp
string pox = AIInfluenceApi.Diseases.StartOutbreak("my_mod", new DiseaseDraft
{
    Name = "Black Cough", Description = "A wet cough that turns black; spreads in crowded streets.",
    Severity = 3, SettlementId = "town_EN1", DurationDays = 40
});
AIInfluenceApi.World.ReportLocalNews("my_mod", new LocalNewsDraft
{
    SettlementId = "town_EN1", Description = "A black cough is spreading in the city."
});
```

## 🏥 Hospitals, herbs and treatment (API 4)

`AIInfluenceApi.Hospitals` and the new `AIInfluenceApi.Diseases` calls cover the mod's medicine since AI Influence 7.0.5. Main thread only. With the disease system off, reads are empty and writes return `false`/`null`. Feature flag: `Features.Hospitals`.

How it works:
- **Hospitals.** Every town has a "Hospital" building and every castle an "Infirmary", levels 1–3. The player and the AI build them. In a new game every kingdom's capital starts with a level 3 hospital.
- **Hospital treatment** is treatment with common herbs, x1.0 everywhere (since 7.1 it no longer depends on the hospital level or a capital). No common herbs, no hospital treatment. Only herbs bought for the course heal better: rare x1.3, valuable x1.6, exceptional x2.0, legendary x2.5.
- **The hospital level** sets the doctor (Medicine 30/80/140, a village healer 30; the governor's Clean Infrastructure and the patient's Good Lodgings raise him a step, up to 200) and how many and which herbs it makes. A capital makes 25% more herbs and alone makes legendary ones (with a level 3 hospital).
- **What is cured.** Hospital treatment cures severity 1–3. Severity 4 needs rare herbs or stronger, severity 5 exceptional or legendary only. A weaker course only holds the disease back.
- **The price of hospital treatment** follows the place's prosperity against the others of its kind (x0.7–1.6; a village pays 80% of its town's) and the stock of common herbs.
- **Herbs.** Hospitals make herbs every day into a stock. Villages get common, rare and valuable herbs from their town: all the town's villages together keep 20% of its current stock, shared equally. Stocks spoil by 5% a day; townsfolk and villagers use them.
- **Usage.** A hero's course or a protection takes 1 bundle; troops take 0.2 bundle per sick soldier. The stock is fractional: a herb treats while it covers the course (0.9 bundle: four soldiers, not a hero).
- **Who pays.** The AI treats every disease and nobody is treated for free: a hero pays (a lord is helped by the clan leader), a caravan from its own purse, villagers through the headman of their village, a patrol through the owner of its settlement.
- **Herb ids:** `herb_common`, `herb_rare`, `herb_valuable`, `herb_exceptional`, `herb_legendary`.

**Reading**

| Call | Returns |
|---|---|
| `Hospitals.GetMedicalLevel(settlementId)` | `MedicalLevelInfo`: `MedicalLevel` (always 1 since 7.1: how far hospital treatment reaches), `HospitalLevel` 1–3 (0 for a village), `HospitalBuildingId`, `IsCapital`, `DoctorMedicine` (the doctor, governor perk counted), `CareQuality` (always 1.0 since 7.1), `CareShortOfHerbs` (under 0.2 common herbs: no hospital treatment here). |
| `Hospitals.GetHerbs()` | The five herbs (`HerbInfo`): `Id`, `Name`, `Strength` 1–5, `TreatmentQuality`, `CuresUpToLevel` 1–3 (which severity a course with this herb cures: 2 — severity 4, 3 — a plague), `ImmunityBonus`, `ProtectionDays`, base prices, `MadeFromHospitalLevel`. |
| `Hospitals.GetHerbStock(settlementId)` | The stock of a town, castle or village (`HerbStockInfo`): `Stock` in bundles, `DailyIncome`, `Normal` (the price is x1 there: 10 days of production for a town or castle; for a village its part of the 20% of its town's stock), `Limit`, `PriceFactor` (x0.8–x1.75), `ProtectionPrice`. |
| `Diseases.GetProtection(heroId)` | The herb protecting a hero now (`ProtectionInfo`: `HerbId`, `ImmunityBonus`, `DaysLeft`) or `null`. |
| `Diseases.GetHeroEffects(heroId)` | What all of a hero's diseases take away now, together (`DiseaseEffectsInfo`: damage, armor, battle speed, accuracy, map speed multipliers, morale, physical skills). Each disease is as strong as its progress makes it (half at 0%, full at 100%); lasting effects of severe diseases are included. |

The existing data got new fields:
- `DiseaseInfo.RequiredMedicalLevel` and `DiseaseInfo.Effects` (full strength);
- on `HeroDiseaseInfo` and `PartyDiseaseInfo`:
  - `RequiredMedicalLevel`;
  - `EffectStrength` 0.5–1;
  - `Course`: `none`, `curing`, `holding` (it only holds the disease back) or `aftercare`;
  - `CourseDaysLeft`, `CourseHerbId`;
- on a party, also `Treated`.

**Writing**

| Call | What it does |
|---|---|
| `Hospitals.AddHerbs(modId, settlementId, herbId, bundles)` | Brings herbs to a place (a caravan, a herbalist's quest), up to 10000 at once, above the production limit if you want. Returns the new stock. |
| `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` | Takes herbs away (a theft, a fire, a requisition), never below zero. |
| `Hospitals.SetHospitalLevel(modId, settlementId, level)` | Sets the Hospital or Infirmary level 1–3, as if it had been built up or damaged. Construction points are kept. `false` for a village. |
| `Diseases.StartTreatment(modId, heroId, diseaseId, settlementId, herbId = null, payerId = null)` | Starts a course for one disease of a hero at a place, as the hospital would. `herbId = null` — hospital treatment (common herbs, x1.0), else a herb from its stock; the course takes bundles of its herb (`false` when there are none). `payerId` pays the usual price (`false` when short of gold), `null` — free. A herb too weak for the disease only holds it. `false` while a course or its after-care runs. |
| `Diseases.StartTroopTreatment(modId, partyId, diseaseId, settlementId, herbId = null, payerId = null, prisoners = false)` | The same for a party's sick troops (or prisoners): one course for the worst untreated wave of the disease (waves keep their own progress and are not joined), 0.2 bundle per sick soldier; `false` when the stock does not cover the whole wave. |
| `Diseases.StopTreatment(modId, heroId, diseaseId = null)` / `StopTroopTreatment(modId, partyId, diseaseId = null, prisoners = false)` | Ends the course and after-care now (any, not only yours). Nothing is refunded. |
| `Diseases.GiveProtection(modId, heroId, herbId, days = 0)` | Protects a hero with a herb, free and not from a stock (a gift, a potion of your mod): its immunity bonus for `days` (0 = the herb's own term, max 365). Replaces the old protection. |
| `Diseases.RemoveProtection(modId, heroId)` | Takes the herb protection away. |

```csharp
// A herbalist's caravan brings rare herbs to Pravend
AIInfluenceApi.Hospitals.AddHerbs("my_mod", "town_V1", "herb_rare", 20);

// A lord with a plague is treated with the legendary herb at his own cost, if the place has it
var plague = AIInfluenceApi.Diseases.GetHeroDiseases("lord_1_1").FirstOrDefault(d => d.Severity >= 5);
if (plague != null)
    AIInfluenceApi.Diseases.StartTreatment("my_mod", "lord_1_1", plague.DiseaseId, "town_V1", "herb_legendary", payerId: "lord_1_1");
```

---

## ⚔️ Battle: commanding troops (API 6)

In field battles (and in armed fights inside settlements) lords command their troops through the AI — the "Battle Tactics AI" setting. `AIInfluenceApi.Battle` lets a submod read the field, listen to orders, give its own and teach commanders new orders.

Everything here works **only inside such a battle and only on the main thread**. Outside it reads return `null` or an empty list and writes return `false`. Whether the player has the system on: `AIInfluenceApi.Features.BattleTactics`.

A formation has one name everywhere: `T<team index>F<slot>`, e.g. `T1F2`. It stays the same for the whole battle. The game object: `Mission.Current.Teams.First(t => t.TeamIndex == info.TeamIndex).GetFormation((FormationClass)info.FormationIndex)`.

### Reading

| Call | Gives |
|---|---|
| `Battle.Get()` | `BattleInfo`: time, teams, each with its commander and formations |
| `Battle.GetFormation("T1F2")` | One formation |
| `Battle.GetCommanders()` | Who commands through the AI now, which formations, his last plan |
| `Battle.IsActive` | Whether a battle with AI command is going on |

`BattleFormationInfo`: `Kind` (infantry, archers…), `Men`, `Lost`, `LostLastMinute`, `Morale`, `Tier`, `X`/`Y`, `Bowshot`, `Movement` (charge, advance, move, hold, fall_back, follow, retreat), `MoveX`/`MoveY`, `TargetId`, `Arrangement`, `CustomOrder`, `HoldingFire`, `Dismounted`, `Combat` (idle, melee, under_ranged, fighting, fleeing), `CaptainId`, `NearestEnemyId`, `NearestEnemyDistance`, `Word` (the captain's standing order in words).

`Control` — who decides for the formation now: `player`, `ai_commander` (the lord of the host through the AI), `ai_captain` (its own captain through the AI), `native` (the game's battle AI), `mod` (held by a submod's order).

### Orders

```csharp
// Cavalry T1F3 charges the enemy archers T0F2; for 60 seconds its own commander leaves the order alone.
bool ok = AIInfluenceApi.Battle.GiveOrder("my.mod",
    new BattleOrder { Formation = "T1F3", Movement = "charge", Target = "T0F2" },
    out string refusal, holdSeconds: 60);

// Give the formation back to its commander (or to the game's battle AI when it has none).
AIInfluenceApi.Battle.ReleaseFormation("my.mod", "T1F3");
```

The words are the ones AI commanders use: `Movement` — `charge`, `advance`, `move` (needs `X` and `Y`), `hold`, `fall_back`, `follow`, `retreat`, `auto` (back to the game's battle AI); `Arrangement` — `line`, `shield_wall`, `loose`, `circle`, `square`, `skein`, `column`, `scatter`; `Form` — `deep`, `wide`, `wider`; `Firing` — `fire_at_will`, `hold_fire`; `Mount` — `mount`, `dismount`. Only what is set changes.

- Any formation of any team may be ordered.
- `holdSeconds` matters for a formation that has its own AI commander or captain: he leaves the order alone for that long. A formation without one keeps the order until you release it.
- When the order is not carried out, `GiveOrder` returns `false` and `refusal` says why (a point outside the field, no way through, the formation already does that, another submod's veto).

| Call | Does | Take back with |
|---|---|---|
| `GiveOrder(modId, order, out refusal, holdSeconds)` | An order to a formation | `ReleaseFormation` |
| `TellCaptain(modId, formationId, text, from)` | A standing order in words: the captain carries it out himself until the next one. Needs a formation with a thinking captain | `ClearWord` |
| `SubmitPlayerCommand(modId, text)` | A spoken order on the player's behalf, like Alt+B | — |
| `RequestDecision(modId, heroId, reason)` | The commander decides now instead of at his turn; `reason` is what he is told ("reinforcements have arrived") | — |
| `Shout(modId, heroId, text)` | A hero on the field cries these words: message log, text over his head and voice follow the same hearing rules | — |

### What commanders are told

| Call | Where it goes | Remove with |
|---|---|---|
| `SetRules(modId, text)` | Rules of battle for all AI commanders (in English, no length limit), after the player's own rules file | `SetRules(modId, null)` |
| `SetCommanderNote(modId, heroId, text)` | A note for one commander or captain, shown at each of his decisions (no length limit) | `SetCommanderNote(modId, heroId, null)` |

Rules sit in the fixed part of a commander's prompt: change them rarely, every change makes commanders reread it whole. Notes sit in the changing part and break nothing.

### Who commands

| Call | Does | Undo with |
|---|---|---|
| `SetTeamAiCommand(modId, teamIndex, false)` | Switches AI command off for a team: the game's battle AI leads its formations, no requests | the same call with `true` |
| `SetHeroAiCommand(modId, heroId, false)` | The same for one hero, commander or captain | the same call with `true` |
| `SetCommander(modId, teamIndex, heroId)` | Names the commander of a team (a hero alive on the field in that team) | `SetCommander(modId, teamIndex, null)` |

All of this lasts until the battle ends. The player's own command cannot be taken.

### Your own orders

A submod can teach commanders a new order — a manoeuvre, a formation shape or anything else. The order is listed next to the built-in ones, an AI commander chooses it himself when he sees fit, and your code carries it out. The player can use it too when he commands in words.

```csharp
AIInfluenceApi.Battle.RegisterOrder("my.mod", new BattleCustomOrder
{
    Name = "feigned_retreat",
    Kind = BattleOrderKind.Movement,
    Description = "Riders turn and run as if beaten, then wheel round and charge those who chase them. Worth it against infantry that leaves its line to pursue.",
    Argument = "metres to run before turning",          // optional
    Execute = call =>
    {
        var team = Mission.Current.Teams.First(t => t.TeamIndex == call.TeamIndex);
        var formation = team.GetFormation((FormationClass)call.FormationIndex);
        if (!formation.HasAnyMountedUnit) { call.Refusal = "only mounted troops can do it"; return false; }
        MyManoeuvres.StartFeignedRetreat(formation, call.TargetId, call.Argument);
        return true;
    }
});
```

| `Kind` | How the AI writes it | For |
|---|---|---|
| `Movement` | `"movement": "feigned_retreat"` | A way to move or fight; replaces the current movement order |
| `Arrangement` | `"arrangement": "tortoise"` | A shape of the formation |
| `Extra` | `"special": "war_cry"` | Anything else, next to the usual fields |

- Name: lower-case letters, digits and `_`, 2 to 40 chars, different from built-in orders and other submods' orders.
- `Description` is required: the model learns what the order does and when it fits from it alone. Write it in English, one or two sentences.
- `Execute` receives `FormationId`, `TeamIndex`, `FormationIndex`, `CommanderId`, `Argument`, and `TargetId` and `X`/`Y` when the commander gave them.
- Return `true` when the troops took the order. To refuse, return `false` and fill `Refusal`: an AI commander is told the reason and decides again.
- You move the troops yourself. If the manoeuvre takes time, drive it from your own `MissionBehavior`; while a `Movement` order is running, the commander's field report shows the formation as carrying out "feigned_retreat" and `BattleFormationInfo.CustomOrder` holds its name. The next movement order clears it.
- Remove an order: `UnregisterOrder(modId, name)`.

### Battle events

Subscribe with `AIInfluenceApi.Battle.<Event> += ...`. All arrive on the main thread.

| Event | When |
|---|---|
| `Started` / `Ended` | A battle with AI command began / ended |
| `OrderChecking` | An order is about to be carried out (an AI commander's, the player's spoken one or a submod's). `Cancel = true` stops it; the commander is told `CancelReason` |
| `OrderGiven` | An order was carried out; `Order` holds only what really changed |
| `ShoutChecking` | A commander is about to cry out: `Text` may be replaced, `Cancel = true` keeps him silent |
| `CommanderShouted` | A commander cried out; `PlayerNear` — whether the player heard |
| `CommanderChanged` | The commander of a team changed |
| `WordGiven` | A captain was given a standing order in words (by the player, an AI commander or a submod) |
| `PlayerCommanded` | The player gave an order in words (before the AI turned it into orders) |

```csharp
// The king forbade retreat: nobody leaves the field.
AIInfluenceApi.Battle.OrderChecking += info =>
{
    if (info.Order.Movement == "retreat") { info.Cancel = true; info.CancelReason = "the king forbade retreat"; }
};
```

## 👶 Births and parentage (API 6)

The `AIInfluenceApi.Family` section. Main thread only; the player is `main_hero` in ids.

**How AI Influence treats it.** The game's data is what people know. The truth is kept apart and told to the mother alone.

- **A married woman's child by another man** — her husband is written as the father, the child lives in their clan. Only the mother knows the real father.
- **An unmarried woman (who has a clan)** — the child has no father in the game's data and lives in the mother's clan. A father appears when he is named: by the mother's word and the man's consent, by giving him the child, or by marrying the mother.
- **Who may be the father.** The mod keeps a journal of intimacy. A man who lay with the woman within `ConceptionWindowDays` of the conception hears of the birth as someone close to her and knows the child may be his. Only such a man (or the real father) will be named by an NPC of its own accord.
- **A child dies in the game only as stillborn**: no hero exists. The father of such a birth can be named too, while its record lives (21 days).

### Reading

| Call | Returns |
|---|---|
| `Family.GetParentage(childId)` | `ParentageInfo`: `MotherId`, `FatherId` (the father people know; `null` — none named), `RealFatherId` (the father only the mother knows of, when different), `MaybeFatherIds` (who may be named), `ClanId`, `IsAlive`, `IsMinor` |
| `Family.GetRecentBirths()` | Births of the last 21 days and the news "a father was named" (`IsNaming`), newest first: `BirthInfo` with `MotherId`, `FatherId`, `RealFatherId`, `MaybeFatherIds`, `ChildIds`, `Stillborn`, `DaysAgo`, `SettlementId` |
| `Family.GetChildrenWithoutFather(motherId)` | Living children of this mother with no father named before people |
| `Family.GetIntimacies(womanId)` | The journal "who lay with this woman and when" (`IntimacyRecord`: `ManId`, `DaysAgo`); kept for about the length of a pregnancy |
| `Family.ConceptionWindowDays` | How many days either way from the conception a man may think the child is his (3 with the usual 36-day pregnancy) |

### Writing

| Call | What it does | Taking it back |
|---|---|---|
| `Family.NoteIntimacy(modId, womanId, manId, daysAgo = 0)` | Writes an intimacy into the journal: for a submod with intimacy of its own (between two NPCs, say). Starts no pregnancy | `Family.ForgetIntimacy(modId, womanId, manId)` — returns how many entries were removed |
| `Family.NameFather(modId, childId, manId)` | Names a man the father before people: he is written as the father in the game, the child stays where it lives. A submod may name any living adult man; if he is not the real father, the real one stays with the mother. `false` when a father is already named | `Family.UnnameFather(modId, childId)` |
| `Family.UnnameFather(modId, childId)` | The father is unknown to people again; the man who was written stays as the real father, known to the mother. `false` for a child of the mother's husband | `Family.NameFather` |
| `Family.SetRealFather(modId, childId, manId)` | Sets the father only the mother knows of. Changes nothing in what people know | The same call with `null` |
| `Family.AddMaybeFather(modId, childId, manId)` | Adds a man to those who may be named the father of a child without one | `Family.RemoveMaybeFather(modId, childId, manId)` |
| `Family.HandOver(modId, childId, toParentId)` | Moves a minor child into the clan of its other parent by the same rules as in a talk: they are its mother and father, not married to each other, the child lives in the giver's clan. A father not yet named is named by this | Hand it over the other way |

### Events

Subscribe with `AIInfluenceApi.Family.Events.<Event> += ...`.

| Event | When |
|---|---|
| `PaternityDeciding` (`BirthDecision`) | The game has just delivered a child (or a stillbirth) and the mod has changed nothing yet. `Handling` holds what the mod is about to do: `Vanilla`, `HusbandAsFather` or `MotherAlone`. Set `Vanilla` to keep the father and the clan as the game decided. The news of the birth is recorded either way |
| `ChildBorn` (`BirthInfo`) | A birth was recorded: who people take for the father, who he really is, who may think the child his |
| `FatherNamed` (`FatherNamedInfo`) | A father was named before people. `By`: `Word` (the mother's word and the man's consent), `HandOver`, `Marriage`, `Mod`. For a stillborn child `ChildId` is `null` and `Stillborn` is `true` |
| `ChildHandedOver` (`ChildHandOverInfo`) | A child moved to its other parent: `FromId`, `ToId`, `FatherNamed` |

```csharp
// A submod with its own rules for children born out of wedlock: keep the game's father and clan.
AIInfluenceApi.Family.Events.PaternityDeciding += birth =>
{
    if (birth.Handling == PaternityHandling.MotherAlone)
        birth.Handling = PaternityHandling.Vanilla;
};

// Intimacy of your own between two NPCs: let him know later that the child may be his.
AIInfluenceApi.Family.NoteIntimacy("my_mod", womanId, manId);
```

## 🌍 AI Acts in the World (API 8)

Section `AIInfluenceApi.Embodiment`. Main thread only; the player is `main_hero` in ids.

> **Early version.** The system is new (AI Influence 8.0) and will change. Do not hard-code the names of capabilities and their fields — read them from `Embodiment.GetCapabilities()`.

**How it works in AI Influence.** The text of a quest, a world event or a ruler's statement is read by a separate AI request that decides what of it appears in the game. The result is a **staging** — one record for one text:

- **Beings** (`Beings`) — who and what the text speaks of. Either real ones from the game (a hero, a clan, a kingdom, a settlement, a hideout, a party) or ones made from a description: a party on the map, a thing in a scene, a person, marked residents of a scene.
- **Deeds** (`Runs`, layer `does`) — what a being does: travels, patrols, carries goods, gathers an army.
- **Watches** (`Runs`, layer `watch`) — what the game must notice: a party destroyed, a thing picked up, goods sold, a prisoner free. A watch that came true is "the step is done".
- **Facts** (`Facts`) — what has already happened, lines written by the code. Later events and statements are written from them, and characters speak from them.

A staging lives while something in it is under way, then winds down: real lords go back to their own business, made parties join a garrison, things are taken out of scenes. The facts stay on record.

**What the system never does** — and neither does your staging: it does not declare war or peace, does not change a settlement's prosperity, food or loyalty, and does not decide the outcome of a battle, captivity or death. Outcomes come only from the game.

Whether the system is on: `Features.WorldActions` (world events, statements and submods' stagings) and `Features.AdvancedQuests` (quests).

### Reading

| Call | Returns |
|---|---|
| `Embodiment.GetActive()` | Stagings that are under way or winding down, oldest first (`StagingInfo`) |
| `Embodiment.GetAll()` | The whole record, finished ones too: their facts are kept |
| `Embodiment.Get(stagingId)` | One staging by id (`stage_12`), finished or not |
| `Embodiment.GetBySource(source)` | Active stagings of one source: `quest:<quest id>`, `event:<event id>`, your `mod:<modId>:<key>`. One source may have several: a quest is read again at each of its updates |
| `Embodiment.GetOwn(modId, key = null)` | Active stagings of your submod; with a key — only those under it |
| `Embodiment.GetFor(gameId)` | Active stagings in which this hero, party, settlement, clan or kingdom takes part |
| `Embodiment.IsCreatedParty(partyId)` | The party was made by a staging and is still about its business |
| `Embodiment.IsLedParty(partyId)` | The party (a real lord's or a made one) is led by a staging right now: its orders are not its own. Leave its AI alone, or cancel the staging first |
| `Embodiment.GetCapabilities()` | Everything the engine can run (`does`) and notice (`watch`), with fields and meanings — the very list the AI is given |
| `Embodiment.SourceOf(modId, key = null)` | The source of your stagings: `mod:<modId>` or `mod:<modId>:<key>` |

`StagingInfo`: `Id`, `Source`, `SourceKind` (`quest`, `event`, `statement`, `mod`), `SourceId` (the quest's or event's id; a submod's key), `ModId`, `Key`, `AuthorId`, `What`, `Words` (the text itself), `Beings`, `Runs`, `Facts`, `CreatedDay`, `Closing`, `Done`, `Description` (the staging in one English line — the way events, statements and characters are told of it). It is a snapshot: it does not change after you got it.

`StagedBeingInfo`: `Ref` (a short name inside the staging), `Kind` (`StagedBeingKinds`), `GameId` (the id in the game; comma-separated for a clan with several parties; `null` for a thing and for residents), `Created` (made by the staging, or real), `Name`, `Count`, `SettlementId` and `Inside` (where a thing lies or residents stand), `GoodsItemId` (the game item a thing becomes in the player's hands), `Gone`.

`StagedRunInfo`: `Layer` (`does` / `watch`), `Name` (the capability), `Who` (a being's `Ref`), `Label` (a watch's label), `State` (`waiting`, `running`, `done`, `failed`), `FailReason`, `Fields` (the entry's fields as text), `Target` and `Progress` (a watch: how many units it waits for and how many are done — pieces of a thing, coins, men; 1 for a plain watch).

### Refusing and cancelling

| Call | What it does |
|---|---|
| `Embodiment.Events.Checking` (`StagingCheck`) | A staging is about to be accepted — the mod's or a submod's; nothing is made yet. `check.Refuse("reason")` stops all of it: the quest, event or statement stays plain words |
| `Embodiment.Cancel(modId, stagingId)` | Winds down any staging: deeds stop, lords go back to their own business, made parties walk home, things are removed. Recorded facts stay. The quest or event whose staging you cancelled goes on as plain text |
| `Embodiment.CancelOwn(modId, key = null)` | Winds down your submod's stagings; returns how many |

### Your own staging

Two ways in. Both work while the "AI Acts in the World" setting is on; if it is switched off later, the staging winds down like any other.

**Ready-made, no AI** — `Embodiment.Stage(modId, draft)`. You name who exists, what they do and what to watch for. The engine checks the draft the way it checks the AI's stagings: it finds what is real, makes the rest, and drops what it cannot run, with a reason. Returns `StagingResult`: `Id` and `Accepted`, `Problems` (what was dropped and why; a staging can be accepted in part), `Pending` (the draft has a new person, whose character the AI writes first — the outcome comes as `Accepted` or `NotStaged`).

```csharp
// A gang by a town that falls on caravans; sacks of grain in the square for the player to take.
var draft = new StagingDraft
{
    Key = "grain_trouble",
    What = "Trouble with grain, set up by the mod My Mod",
    Words = "Robbers watch the road, and the grain lies in the square unguarded.",
};
draft.Beings.Add(new BeingDraft { Ref = "town", Kind = StagedBeingKinds.Settlement, Real = "town_V1" });
draft.Beings.Add(new BeingDraft { Ref = "gang", Kind = StagedBeingKinds.Party, Looks = "bandits, ragged robbers",
    Name = "Road gang", Count = 25, Of = "bandits", Where = "town" });
draft.Beings.Add(new BeingDraft { Ref = "sacks", Kind = StagedBeingKinds.Thing, Looks = "sack, grain",
    Name = "Sack of grain", Count = 3, Where = "town", Inside = "center", Goods = "grain" });

draft.Does.Add(new RunDraft("gang", "prey_on").With("at", "town").With("whom", "caravans").With("until", "gang_gone"));
draft.Watch.Add(new RunDraft("gang", "destroyed", "gang_gone"));
draft.Watch.Add(new RunDraft("sacks", "taken", "grain_taken"));

StagingResult result = AIInfluenceApi.Embodiment.Stage("my_mod", draft);
foreach (string problem in result.Problems)
    Log(problem);

// The step is done — no polling.
AIInfluenceApi.Embodiment.Events.RunEnded += e =>
{
    if (e.Staging.ModId == "my_mod" && e.Run.Label == "grain_taken" && e.Run.State == StagedRunStates.Done)
        GiveReward();
};
```

Rules of a draft:

- `Real` is a real being of the game; nothing else is needed then. Without `Real` the engine makes it: `party`, `thing`, `person`, `resident`. A settlement, a clan and a kingdom cannot be made.
- Words in `Looks`, `Goods`, `Carries` are plain English: the engine looks them up in the game's own catalogues (troops, a thing's model, goods). The most telling word first.
- A party of a side that has lords of its own (`Of` is a clan id) is carried out by a real free lord; a new party is raised only when there is none.
- A thing named as a measure of goods (`Goods`) becomes that game item in the player's hands. A real object is used when the scene already has one.
- `Commands = true` (needs `AuthorId`): the author gives orders to his own people, like a ruler in a statement. Only his people may be moved then.
- Names of capabilities and fields come from `GetCapabilities()`. A field that names a being takes a `Ref` of the same draft or a real id. Any deed may also carry `days` (it ends after that long) and `until` (the label of a watch: it ends when that comes true). `whom` takes `caravans`, `villagers`, `bandits`, `lords`, `main_hero`, a clan or kingdom id, or a `Ref`.
- World events, statements and those who take part know of your staging: they read `What`, `Words` and the facts.

**From a text, through the AI** — `Embodiment.StageText(modId, key, text, authorId = null, what = null, commands = false, knownIds = null)`. A text in any language goes the same way as a world event: the AI decides what of it appears in the game. Costs one short request (two when the text has names that are not in `knownIds`). `true` — the text was taken; how it ended comes as `Accepted` or `NotStaged` with your source.

```csharp
AIInfluenceApi.Embodiment.StageText("my_mod", "rumour_17",
    "They say a gang has turned up near Savent and robs the grain carts.",
    what: "A rumour spread by the mod My Mod", knownIds: new[] { "village_V3_2" });
```

**A fact of your own** — `Embodiment.AddFact(modId, stagingId, text)`: one line about what has really happened. Characters later speak from facts and events are written from them, so do not put plans or guesses there. Take it back with `Embodiment.RemoveFact(modId, stagingId, text)`.

| Added | How to take it back |
|---|---|
| `Embodiment.Stage`, `Embodiment.StageText` | `Embodiment.Cancel(modId, stagingId)` or `Embodiment.CancelOwn(modId, key)` |
| `Embodiment.AddFact` | `Embodiment.RemoveFact(modId, stagingId, text)` |

### Events

Subscribe: `AIInfluenceApi.Embodiment.Events.<Event> += ...`.

| Event | When |
|---|---|
| `Checking` (`StagingCheck`) | Before a staging is accepted; it can be refused (see above). `Staging.Id` is still `null`, ids of beings to be made are not known yet |
| `Accepted` (`StagingInfo`) | A staging was accepted: its beings exist, its deeds are queued, its watches are set |
| `NotStaged` (`StagingRefusal`) | A text was read and nothing came of it: nothing to stage, the engine dropped all of it, a submod refused it, or the AI request failed. `Reasons` are in English (may be empty) |
| `FactRecorded` (`StagingFactInfo`) | A fact was recorded: something really happened in the game |
| `RunEnded` (`StagingRunEvent`) | An entry ended: a watch came true or a deed was carried out (`done`), or it failed (`failed`, the reason is in `FailReason`). Entries cut short by the end of the staging are not reported one by one — `Closed` comes instead |
| `Closed` (`StagingInfo`) | A staging began to wind down: by itself, with the end of its quest or event, by the settings, or through `Cancel` |
| `Noticed` (`WorldNotice`) | The game reported something — whether or not any staging watches for it |

`WorldNotice` is the very stream of the game's reports the watches work from, gathered in one place: `Kind` (`WorldNoticeKinds`), `HeroId`, `PartyId`, `SettlementId`, `ItemId`, `Amount`, `What`, `Text`.

| `Kind` | What happened |
|---|---|
| `sold`, `bought` | The player sold or bought goods at a settlement's market (`ItemId`, `Amount`, `SettlementId`) |
| `given`, `received` | The player gave or received gold (`ItemId` = `null`) or goods: a hero, a party, a settlement, a resident |
| `prisoners_handed`, `recruited` | The player handed over prisoners or recruited men in a settlement (`Amount`) |
| `tournament_won`, `entered` | The player won a tournament; entered a settlement |
| `captured`, `freed`, `died` | A hero was taken prisoner, is free again (how — in `Text`), died |
| `built`, `cleared` | A building was finished in a town (`What`); an outlaws' hideout was cleared |
| `talked`, `settled` | The player spoke with a resident marked for a matter; someone did what a matter asked of them |

```csharp
// My own rule: keep the AI from fielding parties in my special region.
AIInfluenceApi.Embodiment.Events.Checking += check =>
{
    if (check.Staging.Beings.Any(b => b.Kind == StagedBeingKinds.Settlement && MyRegion.Contains(b.GameId)))
        check.Refuse("this region is run by My Mod");
};

// What the player sold and where — without subscribing to the game's own events.
AIInfluenceApi.Embodiment.Events.Noticed += n =>
{
    if (n.Kind == WorldNoticeKinds.Sold)
        MyTradeLog.Add(n.SettlementId, n.ItemId, n.Amount);
};
```

---

## 🔔 Events

Handlers run on the main thread (except `ReplyReceived` and `DiplomacyChecking`, see below). An exception in one handler does not affect the others or the mod (it is logged, first 3 times).

| Event | When |
|---|---|
| `Events.NpcSpoke` (`NpcLine`) | An NPC line was delivered: dialogue window or a scene circle (including NPCs talking among themselves). |
| `Events.PlayerSpoke` (`PlayerLine`) | The player said something to NPCs in the window or in a circle. |
| `Events.WorldEventAdded` (`WorldEventInfo`) | A world event was added (by the mod or a submod). |
| `Events.ReplyReceived` (`NpcReply`) **(API 2)** | The model's reply has arrived, its actions are not read yet; the command list can be edited. **Not the main thread.** |
| `Events.NpcLineApplied` (`NpcLine`) **(API 2)** | The effects of a line are applied: relations, transfers, decisions, built-in and submod actions. |
| `Events.IntimacyHappened` (`IntimacyInfo`) **(API 2)** | An intimate interaction of the player with an NPC took place; conception is already decided (romance written). Two NPCs together raise none — write your own into the journal with `Family.NoteIntimacy`. In the dialogue window it comes after the line's submod actions and before `NpcLineApplied`. |
| `Events.MarriageHappened` (`MarriageInfo`) **(API 2)** | AI Influence married two heroes. |
| `Events.RequestStarted` / `Events.RequestFinished` (`AiRequestInfo`) **(API 2)** | A text request to the AI was sent / ended: lines of talk, world events, statements, letters, verdicts and the rest. |
| `Events.HeroDied` (`DeathInfo`) **(API 2)** | A hero died. |
| `Events.BecameHero` (`PromotionInfo`) **(API 2)** | A resident or a soldier became a hero: their id changed from `scene_agent_N` to a hero id. |
| `Events.StatementMade` (`KingdomStatementInfo`) **(API 2)** | A ruler made a public statement. |
| `Events.DiplomacyChecking` (`DiplomacyActionInfo`) **(API 2)** | A ruler's AI is about to take a diplomatic action; set `Cancel = true` to stop it. **May be off the main thread**: decide from your own data. |
| `Events.DiplomacyTaken` (`DiplomacyActionInfo`) **(API 2)** | A ruler's AI took a diplomatic action. |
| `Events.LawsChanged` (`LawChangeInfo`) **(API 2)** | A ruler's AI changed the laws of a kingdom. |
| `Events.LetterDelivered` (`LetterInfo`) **(API 2)** | A letter from an NPC reached the player. |
| `Events.DiseaseAppeared` (`DiseaseInfo`) **(API 2)** | A disease appeared; `Origin`: `event` (an outbreak from a world event), `seasonal`, `spread` (carried to a new place), `mod`. |
| `Events.HeroFellIll` / `Events.HeroRecovered` (`HeroDiseaseChange`) **(API 2)** | A hero fell ill / recovered. A death from disease comes as `HeroDied` with `Kind = "Disease"`. |
| `Events.QuarantineChanged` (`QuarantineInfo`) **(API 2)** | A quarantine was set, lifted or ran out (`Quarantined`, `EndDay`). |
| `Events.HerbsBought` (`HerbPurchaseInfo`) **(API 4)** | Someone bought herbs: the player or an AI hero, a lord, a notable or a headman for his villagers (`ByAi`), for protection or a course (`Purpose`: `protection`/`treatment`), where, which, how many bundles (rounded up for troops) and for how much, who is treated (`PatientId`). A caravan paying from its purse raises none: it has no hero. |
| `Events.TreatmentStarted` (`TreatmentStartInfo`) **(API 4)** | A course began: a hero or a party's troops/prisoners, where, care or herb, curing or only holding (`HoldsOnly`), days, price, who started it (`Origin`: `player`, `ai`, `mod`). |
| `Events.HospitalLevelChanged` (`HospitalLevelInfo`) **(API 4)** | A Hospital or Infirmary changed its level: built up, damaged in a siege, set by a mod. |
| `Events.HerbsRanOut` (`HerbShortageInfo`) **(API 4)** | A place used up a herb: less than 0.2 bundle left, not even one soldier's course. For common herbs (`Strength` 1) there is no hospital treatment there until new ones come. |

`NpcLine`: `SpeakerId` (hero id; for a resident — `scene_agent_N`), `SpeakerName`, `SpeakerIsHero`, `Text`, `AddressedId`, `ListenerHeroIds`, `Place` (`DialogueWindow` / `SceneCircle`), `PlayerPresent`, `SettlementId`, `Actions` (the line's accepted actions as commands, e.g. `attack:main_hero`, `mod:` included).

`PlayerLine`: `Text`, `AddressedId`, `ListenerHeroIds`, `Place`, `SettlementId`.

`IntimacyInfo`: `NpcId`, `PartnerId` (the player is `main_hero`), `Conceived` (whether a pregnancy started), `MotherId`, `FatherId` (`null` for a same-sex pair), `SettlementId` (where the player is; `null` on the map), **(API 6)** `Id` (each interaction its own, also two of one pair on one day; the same in every handler), `Day` (campaign time in days, with the fraction).

`MarriageInfo`: `FirstId`, `SecondId`, `PlayerInvolved`.

`AiRequestInfo`: `Id` (the same at the start and at the end), `Kind` (`dialogue` — a line of talk, otherwise the task name: `dynamic_event_generation`, `npc_letter_response`, `settlement_verdict`…; `raw` — unnamed), `Subject` (for `dialogue`: the speaker's name), `Success`, `Seconds`, `ReplyText` (the model's raw answer; only in `RequestFinished` and only on success). The prompt itself is never given out. Image, video and speech requests are not included.

`DeathInfo`: `HeroId`, `Kind` (`OldAge`, `Childbirth`, `Disease`, `Battle`, `Execution`, `Murder`, `Roleplay`…), `KillerId` (the killer as people know it; a hidden killer is not revealed), `SettlementId`, `WasRuler`, `CampaignDay`.

`PromotionInfo`: `OldId`, `HeroId`, `Name`, `SettlementId`.

`DiplomacyActionInfo`: `Action` (`DeclareWar`, `ProposePeace`, `AcceptPeace`, `ProposeAlliance`, `DemandTribute`, `ExpelClan`, `GrantFief`…), `KingdomId`, `TargetKingdomId`, `TargetClanId`, `SettlementId`, `Reason`, `Cancel`.

`LawChangeInfo`: `KingdomId`, `Changes` (`Kind`, `LawId`, `Name`). `LetterInfo`: `FromId`, `Text`.

**Order of events for one line.** `RequestStarted` → `RequestFinished` → `ReplyReceived` → `NpcSpoke` → `NpcLineApplied`. In the dialogue window `NpcSpoke` comes **before** the line's effects and `NpcLineApplied` after them. A wedding or a fight that starts when the window closes happens later still: for a wedding there is `MarriageHappened`. In circles `NpcSpoke` and `NpcLineApplied` come one after the other, both after the effects.

"Waiting for reply" timer: start it on `RequestStarted`, stop it on `RequestFinished` with the same `Id`.

---

## ⚠️ Rules

- **`modId`** — 1–60 chars: Latin letters, digits, `_ . -`. The same in every call of your mod. `AIInfluenceApi.UnregisterAll(modId)` removes everything of yours (rules, functions, actions, queue, world data, id resolver, letters block) except event subscriptions.
- **You can register at any time**, including in `OnSubModuleLoad` — before a campaign. Data calls (`Npcs`, `World`, `Scene`) need a running campaign. Registrations live for the whole game session; registering the same name again replaces the old one.
- **Events are plain C# `event`s.** Subscribe once (e.g. in `OnSubModuleLoad`). With `+=` in `OnSessionLaunched` the handler runs twice after a second campaign load; `UnregisterAll` does not remove subscriptions.
- **Actions are offered in two kinds of talk:** `Conversation` (the player takes part) and `Background` (NPCs talk among themselves in a scene, the player is not near). An action about the player checks `turn.PlayerPresent` in `IsAvailable`. Letters and remote talks get no actions; notes and turn context go to every kind (look at `turn.Kind`).
- **Do not put `AIInfluence.Modding.dll` into your mod's folder** — reference it only (`Private = false`). A second loaded copy has its own empty storage: nothing reaches the prompt, with no error.
- **Prompt functions** (`RegisterCharacterNotes`, `RegisterTurnContext`, `IsAvailable`) and **id resolvers** may be called off the main thread. Read-only, fast, no game changes. An exception in them simply leaves the text out and is logged.
- **Write prompt text in English**, like the rest of AI Influence's prompt: the AI answers in the game's language on its own.
- **Line breaks** are unified to `\n`. Prompt text (world rules, character notes, turn context, battle rules and notes) is never cut, nor are short fields (descriptions, reasons, local news and the like): no text length is limited anywhere. Keep it short — long text costs the player time and money.
- In the mod log (`logs/mod_log.txt`) everything API-related is tagged `[MOD_API]`.

---

## 🧪 Quick in-game check

1. Register a world rule and start a campaign.
2. Ask any NPC about what the rule says — they should know it as part of the world.
3. Subscribe to `Events.NpcSpoke` and show `line.Text` with `InformationManager.DisplayMessage` — a message will appear with every line.

---

## 📜 API changelog

Newest first. The number in brackets is `AIInfluenceApi.Version`.

**API 9** · Quest lifecycle and progress events, participant controls, movement, cargo and runtime version checks.

**AI Influence 8.0.1 (API 8)**
- "AI Acts in the World" — section `AIInfluenceApi.Embodiment` (early version): reading stagings, events (`Accepted`, `NotStaged`, `FactRecorded`, `RunEnded`, `Closed`), the game's reports as one stream (`Noticed`), refusing (`Checking`) and cancelling (`Cancel`), a staging of your own from a ready draft (`Stage`) or from a text through the AI (`StageText`), facts of your own.
- `Features.WorldActions`, `Features.AdvancedQuests`.

**AI Influence 7.1.4 (API 7)**
- API version unchanged. All text length limits in the API are gone. The 300-character cap per command (`Actions.QueueForNextReply` and a reply's final command list after `ReplyReceived`): before, a long command (say, with a long `reason`) was silently dropped whole. History notes, hero descriptions, letters, meeting reasons, moods, local news and events, diseases, the player's lines and acts in a scene, words to a captain and battle reasons, action and order descriptions are no longer cut. `Actions.Register` no longer throws on a long `Description`/`Usage`, nor `World.SetDefaultData` on data over 200000 chars. Name and `modId` formats are unchanged.

**AI Influence 7.1.3 (API 7)**
- `Npcs.Initialize(modId, heroId)` — create a hero's AI Influence data whenever the submod needs it, without waiting for the hero to come near the player.

**AI Influence 7.1.2 (API 6)**
- The API version did not change (still `6`): there are no new members, only the behaviour of existing ones changed.
- Length limits on submods' prompt text are gone: `Prompt.SetWorldRules` (was 3000 chars), `Prompt.RegisterCharacterNotes` and `Prompt.RegisterTurnContext` (was 1500), `Battle.SetRules` (was 3000) and `Battle.SetCommanderNote` (was 1500). The text is no longer cut. Every NPC gets the world rules in every request, so long text costs the player time and money: keep it short.
- Limits on short fields (descriptions, reasons, local news, hero description, letters and the like) are unchanged.

**AI Influence 7.1.1 (API 6)**
- Battle: commanding troops, the `AIInfluenceApi.Battle` section.
- Births and parentage.
- `Npcs.RequestMeeting` with a refusal reason (`MeetingRefusal`), `Npcs.HideDialogStats`.
- `IntimacyInfo`: `Id` and `Day`.

**AI Influence 7.1.0 (API 5)**
- `NpcBond.Escalation` removed: the mod has no escalation any more.
- The model picks submod actions in the `mod` field of the `deeds` form.

**AI Influence 7.0.5 (API 4)**
- Hospitals, herbs and treatment: `Hospitals`, courses and protection in `Diseases`.
- Events `HerbsBought`, `TreatmentStarted`, `HospitalLevelChanged`, `HerbsRanOut`.

**AI Influence 7.0.3 (API 3)**
- Letters: `Npcs.SetAllowsLetters`, `Npcs.BlockLetters`, `NpcKnowledge.AllowsLetters`.

**API 2**
- Everything marked **(API 2)** in the text: relations and mood, writing trust, romance and a hero's description, meetings and letters from a hero, world events and local news, world data for conversions, the scene, diseases, editing a reply's actions, most events.
- Character notes moved after the conversation history: they no longer touch the cache.

**API 1 (AI Influence 7.0)**
- First version: reading NPC and world data, world rules, character notes, turn context, own actions, line events.


## Signatures and data types

### AIInfluenceApi

```csharp
Version = 9
int RuntimeVersion { get; }
bool IsReady { get; }
string ModVersion { get; }
void UnregisterAll(string modId)
```

### AIInfluenceApi.Actions

```csharp
void Register(string modId, ModAction action)
bool Unregister(string modId, string name)
bool QueueForNextReply(string modId, string speakerId, string command)
int ClearQueued(string modId, string speakerId)
```

### AIInfluenceApi.Battle

```csharp
bool IsActive { get; }
BattleInfo Get()
BattleFormationInfo GetFormation(string formationId)
IReadOnlyList<BattleCommanderInfo> GetCommanders()
bool GiveOrder(string modId, BattleOrder order, out string refusal, float holdSeconds = 0)
bool GiveOrder(string modId, BattleOrder order, float holdSeconds = 0)
bool ReleaseFormation(string modId, string formationId)
bool TellCaptain(string modId, string formationId, string text, string from = null)
bool ClearWord(string modId, string formationId)
bool SubmitPlayerCommand(string modId, string text)
void SetRules(string modId, string text)
void SetCommanderNote(string modId, string heroId, string text)
bool RequestDecision(string modId, string heroId, string reason)
bool Shout(string modId, string heroId, string text)
bool SetTeamAiCommand(string modId, int teamIndex, bool enabled)
bool SetHeroAiCommand(string modId, string heroId, bool enabled)
bool SetCommander(string modId, int teamIndex, string heroId)
void RegisterOrder(string modId, BattleCustomOrder order)
bool UnregisterOrder(string modId, string name)
event Action<BattleInfo> Started
event Action<BattleInfo> Ended
event Action<BattleOrderInfo> OrderChecking
event Action<BattleOrderInfo> OrderGiven
event Action<BattleShoutInfo> ShoutChecking
event Action<BattleShoutInfo> CommanderShouted
event Action<BattleCommanderChange> CommanderChanged
event Action<BattleWordInfo> WordGiven
event Action<BattlePlayerCommandInfo> PlayerCommanded
```

### AIInfluenceApi.Diseases

```csharp
IReadOnlyList<DiseaseInfo> GetActive()
DiseaseInfo Get(string diseaseId)
IReadOnlyList<HeroDiseaseInfo> GetHeroDiseases(string heroId)
IReadOnlyList<PartyDiseaseInfo> GetPartyDiseases(string partyId)
bool IsQuarantined(string settlementId)
string StartOutbreak(string modId, DiseaseDraft draft)
string SpreadTo(string modId, string diseaseId, string settlementId)
bool EndOutbreak(string modId, string diseaseId, bool cureEveryone = false)
bool InfectHero(string modId, string heroId, string diseaseId)
bool InfectParty(string modId, string partyId, string diseaseId, int count)
bool CureParty(string modId, string partyId, string diseaseId = null)
float? ChangeProgress(string modId, string heroId, string diseaseId, float delta)
bool CureHero(string modId, string heroId, string diseaseId = null)
bool SetQuarantine(string modId, string settlementId, bool quarantined, int days = 0)
bool StartTreatment(string modId, string heroId, string diseaseId, string settlementId, string herbId = null, string payerId = null)
bool StartTroopTreatment(string modId, string partyId, string diseaseId, string settlementId, string herbId = null, string payerId = null, bool prisoners = false)
bool StopTreatment(string modId, string heroId, string diseaseId = null)
bool StopTroopTreatment(string modId, string partyId, string diseaseId = null, bool prisoners = false)
bool GiveProtection(string modId, string heroId, string herbId, int days = 0)
bool RemoveProtection(string modId, string heroId)
ProtectionInfo GetProtection(string heroId)
DiseaseEffectsInfo GetHeroEffects(string heroId)
```

### AIInfluenceApi.Embodiment

```csharp
IReadOnlyList<StagingInfo> GetActive()
IReadOnlyList<StagingInfo> GetAll()
StagingInfo Get(string stagingId)
IReadOnlyList<StagingInfo> GetBySource(string source)
IReadOnlyList<StagingInfo> GetOwn(string modId, string key = null)
IReadOnlyList<StagingInfo> GetFor(string gameId)
bool IsCreatedParty(string partyId)
bool IsLedParty(string partyId)
IReadOnlyList<CapabilityInfo> GetCapabilities()
string SourceOf(string modId, string key = null)
StagingResult Stage(string modId, StagingDraft draft)
bool StageText(string modId, string key, string text, string authorId = null, string what = null, bool commands = false, IEnumerable<string> knownIds = null)
bool Cancel(string modId, string stagingId)
int CancelOwn(string modId, string key = null)
bool AddFact(string modId, string stagingId, string text)
int RemoveFact(string modId, string stagingId, string text)
bool MoveNpc(string modId, string heroId, float x, float y, float z)
bool StopNpc(string modId, string heroId)
bool RemoveBeing(string modId, string stagingId, string reference)
bool Redirect(string modId, string stagingId, string reference, string settlementId)
bool SetCargo(string modId, string stagingId, string reference, string itemId, int amount)
bool SetOrder(string modId, string stagingId, string reference, string order, string settlementId)
```

### AIInfluenceApi.Embodiment.Events

```csharp
event Action<StagingCheck> Checking
event Action<StagingInfo> Accepted
event Action<StagingRefusal> NotStaged
event Action<StagingFactInfo> FactRecorded
event Action<StagingRunEvent> RunEnded
event Action<StagingInfo> Closed
event Action<WorldNotice> Noticed
```

### AIInfluenceApi.Events

```csharp
event Action<NpcLine> NpcSpoke
event Action<PlayerLine> PlayerSpoke
event Action<WorldEventInfo> WorldEventAdded
event Action<NpcReply> ReplyReceived
event Action<NpcLine> NpcLineApplied
event Action<IntimacyInfo> IntimacyHappened
event Action<MarriageInfo> MarriageHappened
event Action<AiRequestInfo> RequestStarted
event Action<AiRequestInfo> RequestFinished
event Action<DeathInfo> HeroDied
event Action<PromotionInfo> BecameHero
event Action<KingdomStatementInfo> StatementMade
event Action<DiplomacyActionInfo> DiplomacyChecking
event Action<DiplomacyActionInfo> DiplomacyTaken
event Action<LawChangeInfo> LawsChanged
event Action<LetterInfo> LetterDelivered
event Action<DiseaseInfo> DiseaseAppeared
event Action<HeroDiseaseChange> HeroFellIll
event Action<HeroDiseaseChange> HeroRecovered
event Action<QuarantineInfo> QuarantineChanged
event Action<HerbPurchaseInfo> HerbsBought
event Action<TreatmentStartInfo> TreatmentStarted
event Action<HospitalLevelInfo> HospitalLevelChanged
event Action<HerbShortageInfo> HerbsRanOut
```

### AIInfluenceApi.Family

```csharp
double ConceptionWindowDays { get; }
ParentageInfo GetParentage(string childId)
IReadOnlyList<BirthInfo> GetRecentBirths()
IReadOnlyList<string> GetChildrenWithoutFather(string motherId)
IReadOnlyList<IntimacyRecord> GetIntimacies(string womanId)
bool NoteIntimacy(string modId, string womanId, string manId, double daysAgo = 0)
int ForgetIntimacy(string modId, string womanId, string manId)
bool NameFather(string modId, string childId, string manId)
bool UnnameFather(string modId, string childId)
bool SetRealFather(string modId, string childId, string manId)
bool AddMaybeFather(string modId, string childId, string manId)
bool RemoveMaybeFather(string modId, string childId, string manId)
bool HandOver(string modId, string childId, string toParentId)
```

### AIInfluenceApi.Family.Events

```csharp
event Action<BirthDecision> PaternityDeciding
event Action<BirthInfo> ChildBorn
event Action<FatherNamedInfo> FatherNamed
event Action<ChildHandOverInfo> ChildHandedOver
```

### AIInfluenceApi.Features

```csharp
bool Enabled { get; }
bool Diplomacy { get; }
bool Diseases { get; }
bool Hospitals { get; }
bool WorldEvents { get; }
bool Voice { get; }
bool BattleTactics { get; }
bool WorldActions { get; }
bool AdvancedQuests { get; }
```

### AIInfluenceApi.Hospitals

```csharp
MedicalLevelInfo GetMedicalLevel(string settlementId)
IReadOnlyList<HerbInfo> GetHerbs()
IReadOnlyList<HerbStockInfo> GetHerbStock(string settlementId)
float? AddHerbs(string modId, string settlementId, string herbId, float bundles)
float? TakeHerbs(string modId, string settlementId, string herbId, float bundles)
bool SetHospitalLevel(string modId, string settlementId, int level)
```

### AIInfluenceApi.Npcs

```csharp
bool LettersBlocked { get; }
NpcKnowledge Get(string heroId)
bool Initialize(string modId, string heroId)
IReadOnlyList<WorldEventInfo> GetKnownWorldEvents(string heroId)
bool AddHistoryNote(string modId, string heroId, string text)
int RemoveHistoryNote(string modId, string heroId, string text)
NpcRelations GetRelations(string heroId)
float? AdjustTrust(string modId, string heroId, string withId, float delta)
float? AdjustRomance(string modId, string heroId, string withId, float delta)
bool AddMood(string modId, string heroId, MoodDraft mood)
int RemoveMood(string modId, string heroId, string feeling, string reason = null)
bool SetCharacterDescription(string modId, string heroId, string text)
bool GrantInformation(string modId, string heroId, string infoId)
bool GrantSecret(string modId, string heroId, string secretId)
bool RevokeInformation(string modId, string heroId, string infoId)
bool RevokeSecret(string modId, string heroId, string secretId)
void RegisterIdResolver(string modId, Func<string, string> resolver)
bool RequestMeeting(string modId, string heroId, string reason)
bool RequestMeeting(string modId, string heroId, string reason, out MeetingRefusal refusal)
void HideDialogStats(string modId, string heroId, bool hidden = true)
bool AreDialogStatsHidden(string heroId)
bool CancelMeeting(string modId, string heroId)
bool SendLetter(string modId, string heroId, string text, float delayHours = 0)
int CancelLetters(string modId, string heroId)
bool SetAllowsLetters(string modId, string heroId, bool allow)
void BlockLetters(string modId, bool block)
```

### AIInfluenceApi.Prompt

```csharp
void SetWorldRules(string modId, string text)
void RegisterCharacterNotes(string modId, Func<PromptSubject, string> provider)
void RegisterTurnContext(string modId, Func<PromptTurn, string> provider)
```

### AIInfluenceApi.Quests

```csharp
IReadOnlyList<QuestSnapshot> GetActiveQuests()
QuestSnapshot GetQuest(string questId)
string CreateQuest(string modId, QuestDraft draft)
bool UpdateQuest(string modId, string questId, string message)
bool SetQuestProgress(string modId, string questId, string label, int current)
bool CompleteQuest(string modId, string questId, string reason = null)
bool FailQuest(string modId, string questId, string reason = null)
bool CancelQuest(string modId, string questId, string reason = null)
bool RemoveQuest(string modId, string questId)
event Action<QuestChange> QuestChanged
event Action<QuestChange> QuestProgressChanged
```

### AIInfluenceApi.Scene

```csharp
bool ApproachPlayer(string modId, string personId, string situation)
bool StartNpcTalk(string modId, string personId, string otherId, string purpose)
bool SubmitPlayerLine(string modId, string text)
bool SubmitPlayerAct(string modId, string act)
```

### AIInfluenceApi.World

```csharp
void SetDefaultData(string modId, WorldDataFile file, string text)
IReadOnlyList<KingdomLawInfo> GetKingdomLaws(string kingdomId)
IReadOnlyList<SettlementDiseaseInfo> GetSettlementDiseases(string settlementId)
bool ReportLocalNews(string modId, LocalNewsDraft news)
int RemoveLocalNews(string modId, string description)
IReadOnlyList<WorldEventInfo> GetEvents(bool includeExpired = false)
IReadOnlyList<KingdomStatementInfo> GetRecentStatements(int count = 20)
string PublishEvent(string modId, WorldEventDraft draft)
bool RemoveEvent(string modId, string eventId)
```

### AiRequestInfo

```csharp
long Id { get; set; }
string Kind { get; set; }
string Subject { get; set; }
bool Success { get; set; }
double Seconds { get; set; }
string ReplyText { get; set; }
```

### BattleCommanderChange

```csharp
int TeamIndex { get; set; }
string OldCommanderId { get; set; }
string NewCommanderId { get; set; }
string NewCommanderName { get; set; }
```

### BattleCommanderInfo

```csharp
string HeroId { get; set; }
string Name { get; set; }
int TeamIndex { get; set; }
string CaptainOfFormationId { get; set; }
IReadOnlyList<string> FormationIds { get; set; }
string Plan { get; set; }
float PlanAge { get; set; }
```

### BattleCustomOrder

```csharp
string Name { get; set; }
BattleOrderKind Kind { get; set; }
string Description { get; set; }
string Argument { get; set; }
Func<BattleCustomOrderCall, bool> Execute { get; set; }
```

### BattleCustomOrderCall

```csharp
string Order { get; set; }
string FormationId { get; set; }
int TeamIndex { get; set; }
int FormationIndex { get; set; }
string CommanderId { get; set; }
string Argument { get; set; }
string TargetId { get; set; }
float? X { get; set; }
float? Y { get; set; }
string Refusal { get; set; }
```

### BattleFormationInfo

```csharp
string Id { get; set; }
int TeamIndex { get; set; }
int FormationIndex { get; set; }
string Kind { get; set; }
int Men { get; set; }
int Lost { get; set; }
int LostLastMinute { get; set; }
float Morale { get; set; }
float Tier { get; set; }
float X { get; set; }
float Y { get; set; }
float Bowshot { get; set; }
string Movement { get; set; }
float? MoveX { get; set; }
float? MoveY { get; set; }
string TargetId { get; set; }
string Arrangement { get; set; }
string CustomOrder { get; set; }
bool HoldingFire { get; set; }
bool Dismounted { get; set; }
string Combat { get; set; }
string CaptainId { get; set; }
string CaptainName { get; set; }
string Control { get; set; }
string ControllerId { get; set; }
string NearestEnemyId { get; set; }
float NearestEnemyDistance { get; set; }
string Word { get; set; }
string WordFrom { get; set; }
```

### BattleInfo

```csharp
float Seconds { get; set; }
bool IsSettlementFight { get; set; }
string Description { get; set; }
IReadOnlyList<BattleTeamInfo> Teams { get; set; }
```

### BattleOrder

```csharp
string Formation { get; set; }
string Movement { get; set; }
string Target { get; set; }
float? X { get; set; }
float? Y { get; set; }
string Arrangement { get; set; }
string Form { get; set; }
string Firing { get; set; }
string Mount { get; set; }
string Special { get; set; }
string Argument { get; set; }
```

### BattleOrderInfo

```csharp
string CommanderId { get; set; }
string CommanderName { get; set; }
int TeamIndex { get; set; }
bool ByPlayer { get; set; }
string ModId { get; set; }
BattleOrder Order { get; set; }
bool Cancel { get; set; }
string CancelReason { get; set; }
```

### BattleOrderKind

```csharp
Movement = 0
Arrangement = 1
Extra = 2
```

### BattlePlayerCommandInfo

```csharp
string Text { get; set; }
string ModId { get; set; }
```

### BattleShoutInfo

```csharp
string CommanderId { get; set; }
string CommanderName { get; set; }
int TeamIndex { get; set; }
bool IsEnemyOfPlayer { get; set; }
string Text { get; set; }
bool Cancel { get; set; }
bool PlayerNear { get; set; }
```

### BattleTeamInfo

```csharp
int Index { get; set; }
string Side { get; set; }
bool IsPlayerTeam { get; set; }
bool IsEnemyOfPlayer { get; set; }
string CommanderId { get; set; }
string CommanderName { get; set; }
bool CommanderIsPlayer { get; set; }
IReadOnlyList<BattleFormationInfo> Formations { get; set; }
```

### BattleWordInfo

```csharp
string FormationId { get; set; }
string CaptainId { get; set; }
string From { get; set; }
string Text { get; set; }
```

### BeingDraft

```csharp
string Ref { get; set; }
string Kind { get; set; }
string Real { get; set; }
string Looks { get; set; }
string Name { get; set; }
int Count { get; set; }
string Of { get; set; }
string Where { get; set; }
string Inside { get; set; }
string By { get; set; }
string Goods { get; set; }
string Carries { get; set; }
int Measures { get; set; }
string Sex { get; set; }
string Age { get; set; }
string Trade { get; set; }
```

### BirthDecision

```csharp
string MotherId { get; set; }
string GameFatherId { get; set; }
string HusbandId { get; set; }
IReadOnlyList<string> ChildIds { get; set; }
int Stillborn { get; set; }
PaternityHandling Handling { get; set; }
```

### BirthInfo

```csharp
string MotherId { get; set; }
string FatherId { get; set; }
string RealFatherId { get; set; }
IReadOnlyList<string> MaybeFatherIds { get; set; }
IReadOnlyList<string> ChildIds { get; set; }
int Stillborn { get; set; }
double DaysAgo { get; set; }
string SettlementId { get; set; }
bool IsNaming { get; set; }
```

### CapabilityFieldInfo

```csharp
string Name { get; set; }
string Kind { get; set; }
string Meaning { get; set; }
bool Required { get; set; }
```

### CapabilityInfo

```csharp
string Layer { get; set; }
string Name { get; set; }
IReadOnlyList<string> For { get; set; }
string Meaning { get; set; }
IReadOnlyList<CapabilityFieldInfo> Fields { get; set; }
```

### ChildHandOverInfo

```csharp
string ChildId { get; set; }
string FromId { get; set; }
string ToId { get; set; }
bool FatherNamed { get; set; }
```

### DeathInfo

```csharp
string HeroId { get; set; }
string Kind { get; set; }
string KillerId { get; set; }
string SettlementId { get; set; }
bool WasRuler { get; set; }
double CampaignDay { get; set; }
```

### DiplomacyActionInfo

```csharp
string Action { get; set; }
string KingdomId { get; set; }
string TargetKingdomId { get; set; }
string TargetClanId { get; set; }
string SettlementId { get; set; }
string Reason { get; set; }
bool Cancel { get; set; }
```

### DiseaseDraft

```csharp
string Name { get; set; }
string Description { get; set; }
string Type { get; set; }
int Severity { get; set; }
string SettlementId { get; set; }
int DurationDays { get; set; }
float SpreadRate { get; set; }
float PhysicalSkillPenalty { get; set; }
float CombatDamageModifier { get; set; }
float CombatDefenseModifier { get; set; }
float CombatSpeedModifier { get; set; }
float MapSpeedModifier { get; set; }
float MoraleModifier { get; set; }
float DeathChance { get; set; }
```

### DiseaseEffectsInfo

```csharp
float DamageMultiplier { get; set; }
float ArmorMultiplier { get; set; }
float BattleSpeedMultiplier { get; set; }
float AccuracyMultiplier { get; set; }
float MapSpeedMultiplier { get; set; }
float Morale { get; set; }
float PhysicalSkills { get; set; }
```

### DiseaseInfo

```csharp
string Id { get; set; }
string Name { get; set; }
string Description { get; set; }
string Type { get; set; }
int Severity { get; set; }
string SettlementId { get; set; }
float SpreadRate { get; set; }
int DurationDays { get; set; }
float DaysLeft { get; set; }
bool Quarantined { get; set; }
string Origin { get; set; }
int RequiredMedicalLevel { get; set; }
DiseaseEffectsInfo Effects { get; set; }
```

### FatherNamedBy

```csharp
Word = 0
HandOver = 1
Marriage = 2
Mod = 3
```

### FatherNamedInfo

```csharp
string ChildId { get; set; }
string MotherId { get; set; }
string FatherId { get; set; }
bool Stillborn { get; set; }
FatherNamedBy By { get; set; }
```

### HerbInfo

```csharp
string Id { get; set; }
string Name { get; set; }
string Description { get; set; }
int Strength { get; set; }
float TreatmentQuality { get; set; }
int CuresUpToLevel { get; set; }
float ImmunityBonus { get; set; }
int ProtectionDays { get; set; }
int ProtectionBasePrice { get; set; }
float TreatmentBasePrice { get; set; }
int MadeFromHospitalLevel { get; set; }
```

### HerbPurchaseInfo

```csharp
string BuyerId { get; set; }
bool ByAi { get; set; }
string SettlementId { get; set; }
string HerbId { get; set; }
int Strength { get; set; }
int Bundles { get; set; }
int Price { get; set; }
string Purpose { get; set; }
string PatientId { get; set; }
```

### HerbShortageInfo

```csharp
string SettlementId { get; set; }
string HerbId { get; set; }
int Strength { get; set; }
```

### HerbStockInfo

```csharp
string SettlementId { get; set; }
string HerbId { get; set; }
string Name { get; set; }
int Strength { get; set; }
float Stock { get; set; }
float DailyIncome { get; set; }
float Normal { get; set; }
float Limit { get; set; }
float PriceFactor { get; set; }
int ProtectionPrice { get; set; }
```

### HeroDiseaseChange

```csharp
string HeroId { get; set; }
string DiseaseId { get; set; }
string Name { get; set; }
int Severity { get; set; }
```

### HeroDiseaseInfo

```csharp
string HeroId { get; set; }
string DiseaseId { get; set; }
string Name { get; set; }
int Severity { get; set; }
float Progress { get; set; }
bool Treated { get; set; }
float InfectedDay { get; set; }
int RequiredMedicalLevel { get; set; }
float EffectStrength { get; set; }
string Course { get; set; }
int CourseDaysLeft { get; set; }
string CourseHerbId { get; set; }
```

### HospitalLevelInfo

```csharp
string SettlementId { get; set; }
int Level { get; set; }
int PreviousLevel { get; set; }
```

### IntimacyInfo

```csharp
string NpcId { get; set; }
string PartnerId { get; set; }
bool Conceived { get; set; }
string MotherId { get; set; }
string FatherId { get; set; }
string SettlementId { get; set; }
string Id { get; set; }
double Day { get; set; }
```

### IntimacyRecord

```csharp
string WomanId { get; set; }
string ManId { get; set; }
double DaysAgo { get; set; }
```

### KingdomLawInfo

```csharp
string Id { get; set; }
string KingdomId { get; set; }
string Name { get; set; }
string Description { get; set; }
```

### KingdomStatementInfo

```csharp
string KingdomId { get; set; }
string Text { get; set; }
double CampaignDay { get; set; }
string EventId { get; set; }
int Importance { get; set; }
```

### KnownFact

```csharp
string Id { get; set; }
string Text { get; set; }
string Category { get; set; }
```

### LawChange

```csharp
string Kind { get; set; }
string LawId { get; set; }
string Name { get; set; }
```

### LawChangeInfo

```csharp
string KingdomId { get; set; }
IReadOnlyList<LawChange> Changes { get; set; }
```

### LetterInfo

```csharp
string FromId { get; set; }
string Text { get; set; }
```

### LocalNewsDraft

```csharp
string Description { get; set; }
string SettlementId { get; set; }
string HeroId { get; set; }
```

### MarriageInfo

```csharp
string FirstId { get; set; }
string SecondId { get; set; }
bool PlayerInvolved { get; set; }
```

### MedicalLevelInfo

```csharp
string SettlementId { get; set; }
int MedicalLevel { get; set; }
int HospitalLevel { get; set; }
string HospitalBuildingId { get; set; }
bool IsCapital { get; set; }
int DoctorMedicine { get; set; }
float CareQuality { get; set; }
bool CareShortOfHerbs { get; set; }
```

### MeetingRefusal

```csharp
None = 0
NoHero = 1
Dead = 2
Prisoner = 3
PlayerUnreachable = 4
Busy = 5
NoReason = 6
```

### ModAction

```csharp
string Name { get; set; }
string Usage { get; set; }
string Description { get; set; }
Func<PromptTurn, bool> IsAvailable { get; set; }
Action<ModActionCall> Execute { get; set; }
```

### ModActionCall

```csharp
string Action { get; set; }
string Raw { get; set; }
IReadOnlyDictionary<string, string> Parameters { get; set; }
NpcLine Line { get; set; }
string Get(string key)
```

### MoodDraft

```csharp
string Feeling { get; set; }
string Reason { get; set; }
bool Lifts { get; set; }
int Strength { get; set; }
float Days { get; set; }
```

### NpcBond

```csharp
string WithId { get; set; }
float Trust { get; set; }
int Interactions { get; set; }
double LastTalkDay { get; set; }
string ClaimedName { get; set; }
float Romance { get; set; }
int LastRomanceDay { get; set; }
int LastIntimateDay { get; set; }
```

### NpcKnowledge

```csharp
string HeroId { get; set; }
string Name { get; set; }
string Personality { get; set; }
string Backstory { get; set; }
string SpeechQuirks { get; set; }
string CognitiveStyle { get; set; }
string Drives { get; set; }
string Values { get; set; }
string SocialBehavior { get; set; }
string Religion { get; set; }
string Naivety { get; set; }
string Reputation { get; set; }
string PersonalSecret { get; set; }
string SampleLines { get; set; }
string CharacterDescription { get; set; }
bool AllowsLetters { get; set; }
IReadOnlyList<string> Archetypes { get; set; }
string Morality { get; set; }
string Profanity { get; set; }
string Piety { get; set; }
string Voice { get; set; }
IReadOnlyList<KnownFact> KnownInformation { get; set; }
IReadOnlyList<KnownFact> KnownSecrets { get; set; }
IReadOnlyList<string> ConversationHistory { get; set; }
IReadOnlyList<NpcMemory> Memories { get; set; }
IReadOnlyList<NpcRecentEvent> RecentEvents { get; set; }
IReadOnlyList<string> HeardWorldEventIds { get; set; }
bool IsSick { get; set; }
IReadOnlyList<string> Diseases { get; set; }
double LastConversationDay { get; set; }
```

### NpcLine

```csharp
string SpeakerId { get; set; }
string SpeakerName { get; set; }
bool SpeakerIsHero { get; set; }
string Text { get; set; }
string AddressedId { get; set; }
IReadOnlyList<string> ListenerHeroIds { get; set; }
TalkPlace Place { get; set; }
bool PlayerPresent { get; set; }
string SettlementId { get; set; }
IReadOnlyList<string> Actions { get; set; }
```

### NpcMemory

```csharp
string Id { get; set; }
double CampaignDay { get; set; }
string Title { get; set; }
string Summary { get; set; }
```

### NpcMoodCause

```csharp
string Feeling { get; set; }
string Reason { get; set; }
bool Lifts { get; set; }
int Strength { get; set; }
double StartDay { get; set; }
float Days { get; set; }
```

### NpcRecentEvent

```csharp
string Type { get; set; }
string Description { get; set; }
double CampaignDay { get; set; }
```

### NpcRelations

```csharp
string HeroId { get; set; }
IReadOnlyList<NpcBond> Bonds { get; set; }
string Mood { get; set; }
string MoodReason { get; set; }
IReadOnlyList<NpcMoodCause> MoodCauses { get; set; }
NpcBond With(string id)
```

### NpcReply

```csharp
string SpeakerId { get; set; }
string SpeakerName { get; set; }
bool SpeakerIsHero { get; set; }
string AddressedId { get; set; }
string Text { get; set; }
IList<string> Commands { get; set; }
string VerbOf(string command)
bool Has(string verb)
int Remove(string verb)
int ReplaceId(string oldId, string newId)
```

### ParentageInfo

```csharp
string ChildId { get; set; }
string MotherId { get; set; }
string FatherId { get; set; }
string RealFatherId { get; set; }
IReadOnlyList<string> MaybeFatherIds { get; set; }
string ClanId { get; set; }
bool IsAlive { get; set; }
bool IsMinor { get; set; }
```

### PartyDiseaseInfo

```csharp
string PartyId { get; set; }
string DiseaseId { get; set; }
string Name { get; set; }
int Severity { get; set; }
int InfectedTroops { get; set; }
float Progress { get; set; }
bool Prisoners { get; set; }
bool Treated { get; set; }
int RequiredMedicalLevel { get; set; }
float EffectStrength { get; set; }
string Course { get; set; }
int CourseDaysLeft { get; set; }
string CourseHerbId { get; set; }
```

### PaternityHandling

```csharp
Vanilla = 0
HusbandAsFather = 1
MotherAlone = 2
```

### PlayerLine

```csharp
string Text { get; set; }
string AddressedId { get; set; }
IReadOnlyList<string> ListenerHeroIds { get; set; }
TalkPlace Place { get; set; }
string SettlementId { get; set; }
```

### PromotionInfo

```csharp
string OldId { get; set; }
string HeroId { get; set; }
string Name { get; set; }
string SettlementId { get; set; }
```

### PromptSubject

```csharp
string Id { get; set; }
string Name { get; set; }
bool IsHero { get; set; }
string CharacterId { get; set; }
string CultureId { get; set; }
bool IsFemale { get; set; }
bool IsChild { get; set; }
```

### PromptTurn

```csharp
PromptSubject Speaker { get; set; }
TalkKind Kind { get; set; }
bool InScene { get; set; }
bool PlayerPresent { get; set; }
string SettlementId { get; set; }
IReadOnlyList<string> ParticipantHeroIds { get; set; }
```

### ProtectionInfo

```csharp
string HeroId { get; set; }
string HerbId { get; set; }
int Strength { get; set; }
float ImmunityBonus { get; set; }
int DaysLeft { get; set; }
```

### QuarantineInfo

```csharp
string SettlementId { get; set; }
bool Quarantined { get; set; }
float? EndDay { get; set; }
```

### QuestChange

```csharp
QuestSnapshot Quest { get; set; }
string Kind { get; set; }
string Label { get; set; }
string Message { get; set; }
```

### QuestDraft

```csharp
string GiverId { get; set; }
string Title { get; set; }
string Description { get; set; }
int RewardGold { get; set; }
string CompleterId { get; set; }
string VerificationNotes { get; set; }
List<string> TargetIds { get; set; }
Dictionary<string, int> Goals { get; set; }
```

### QuestGoal

```csharp
string Label { get; set; }
int Current { get; set; }
int Target { get; set; }
```

### QuestSnapshot

```csharp
string Id { get; set; }
string GiverId { get; set; }
string CompleterId { get; set; }
string Title { get; set; }
string Description { get; set; }
int RewardGold { get; set; }
IReadOnlyList<string> TargetIds { get; set; }
IReadOnlyList<QuestGoal> Goals { get; set; }
```

### RunDraft

```csharp
RunDraft(string who, string name, string label = null)
string Who { get; set; }
string Name { get; set; }
string Label { get; set; }
Dictionary<string, object> Fields { get; set; }
RunDraft With(string field, object value)
```

### SettlementDiseaseInfo

```csharp
string Id { get; set; }
string Name { get; set; }
string Description { get; set; }
string Type { get; set; }
int Severity { get; set; }
bool Quarantined { get; set; }
```

### StagedBeingInfo

```csharp
string Ref { get; set; }
string Kind { get; set; }
string GameId { get; set; }
bool Created { get; set; }
string Name { get; set; }
int Count { get; set; }
string SettlementId { get; set; }
string Inside { get; set; }
string GoodsItemId { get; set; }
IReadOnlyDictionary<string, int> Cargo { get; set; }
bool Returning { get; set; }
bool Gone { get; set; }
```

### StagedBeingKinds

```csharp
Party = "party"
Person = "person"
Thing = "thing"
Resident = "resident"
Settlement = "settlement"
Realm = "realm"
Clan = "clan"
```

### StagedRunInfo

```csharp
string Layer { get; set; }
string Name { get; set; }
string Who { get; set; }
string Label { get; set; }
string State { get; set; }
string FailReason { get; set; }
IReadOnlyDictionary<string, string> Fields { get; set; }
int Target { get; set; }
int Progress { get; set; }
```

### StagedRunLayers

```csharp
Does = "does"
Watch = "watch"
```

### StagedRunStates

```csharp
Waiting = "waiting"
Running = "running"
Done = "done"
Failed = "failed"
```

### StagingCheck

```csharp
StagingInfo Staging { get; set; }
bool Commands { get; set; }
bool IsRefused { get; }
string Reason { get; }
void Refuse(string reason)
```

### StagingDraft

```csharp
string Key { get; set; }
string AuthorId { get; set; }
bool Commands { get; set; }
string What { get; set; }
string Words { get; set; }
List<BeingDraft> Beings { get; set; }
List<RunDraft> Does { get; set; }
List<RunDraft> Watch { get; set; }
```

### StagingFactInfo

```csharp
string StagingId { get; set; }
string Source { get; set; }
double Day { get; set; }
string Text { get; set; }
```

### StagingInfo

```csharp
string Id { get; set; }
string Source { get; set; }
string SourceKind { get; set; }
string SourceId { get; set; }
string ModId { get; set; }
string Key { get; set; }
string AuthorId { get; set; }
string What { get; set; }
string Words { get; set; }
IReadOnlyList<StagedBeingInfo> Beings { get; set; }
IReadOnlyList<StagedRunInfo> Runs { get; set; }
IReadOnlyList<StagingFactInfo> Facts { get; set; }
double CreatedDay { get; set; }
bool Closing { get; set; }
bool Done { get; set; }
string Description { get; set; }
```

### StagingRefusal

```csharp
string Source { get; set; }
string ModId { get; set; }
string Key { get; set; }
IReadOnlyList<string> Reasons { get; set; }
```

### StagingResult

```csharp
string Id { get; set; }
bool Accepted { get; }
bool Pending { get; set; }
IReadOnlyList<string> Problems { get; set; }
```

### StagingRunEvent

```csharp
StagingInfo Staging { get; set; }
StagedRunInfo Run { get; set; }
```

### StagingSourceKinds

```csharp
Quest = "quest"
Event = "event"
Statement = "statement"
Mod = "mod"
```

### TalkKind

```csharp
Conversation = 0
Background = 1
Remote = 2
Letter = 3
```

### TalkPlace

```csharp
DialogueWindow = 0
SceneCircle = 1
```

### TreatmentStartInfo

```csharp
string HeroId { get; set; }
string PartyId { get; set; }
bool Prisoners { get; set; }
int SickTroops { get; set; }
string DiseaseId { get; set; }
string SettlementId { get; set; }
string HerbId { get; set; }
bool HoldsOnly { get; set; }
int CourseDays { get; set; }
int Price { get; set; }
string Origin { get; set; }
```

### WorldDataFile

```csharp
World = 0
WorldInfo = 1
WorldSecrets = 2
Religions = 3
CulturalTraditions = 4
Archetypes = 5
```

### WorldEventDraft

```csharp
string Title { get; set; }
string Description { get; set; }
string Type { get; set; }
int Importance { get; set; }
IList<string> KingdomIds { get; set; }
IList<string> HeroIds { get; set; }
IList<string> SettlementIds { get; set; }
bool PlayerInvolved { get; set; }
```

### WorldEventInfo

```csharp
string Id { get; set; }
string Type { get; set; }
string Title { get; set; }
string Description { get; set; }
int Importance { get; set; }
double CreatedDay { get; set; }
double ExpiresDay { get; set; }
bool IsExpired { get; set; }
bool PlayerInvolved { get; set; }
IReadOnlyList<string> KingdomIds { get; set; }
IReadOnlyList<string> HeroIds { get; set; }
IReadOnlyList<string> SettlementIds { get; set; }
IReadOnlyList<WorldEventUpdate> Updates { get; set; }
IReadOnlyList<KingdomStatementInfo> Statements { get; set; }
```

### WorldEventUpdate

```csharp
double CampaignDay { get; set; }
string Text { get; set; }
```

### WorldNotice

```csharp
string Kind { get; set; }
string HeroId { get; set; }
string PartyId { get; set; }
string SettlementId { get; set; }
string ItemId { get; set; }
int Amount { get; set; }
string What { get; set; }
string Text { get; set; }
```

### WorldNoticeKinds

```csharp
Captured = "captured"
Freed = "freed"
Died = "died"
Sold = "sold"
Bought = "bought"
Given = "given"
Received = "received"
PrisonersHanded = "prisoners_handed"
Recruited = "recruited"
TournamentWon = "tournament_won"
Entered = "entered"
Built = "built"
Cleared = "cleared"
Talked = "talked"
Settled = "settled"
```
