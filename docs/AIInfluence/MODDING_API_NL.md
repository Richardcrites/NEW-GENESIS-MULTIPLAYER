# 🧩 AI Influence · API 9

[Русский](MODDING_API.md) · [English](MODDING_API_EN.md) · [简体中文](MODDING_API_ZH.md) · [Deutsch](MODDING_API_DE.md) · [Français](MODDING_API_FR.md) · [Italiano](MODDING_API_IT.md) · [Español](MODDING_API_ES.md) · [Português do Brasil](MODDING_API_PT.md) · [日本語](MODDING_API_JA.md) · [한국어](MODDING_API_KO.md) · [Türkçe](MODDING_API_TR.md) · [Polski](MODDING_API_PL.md) · [Українська](MODDING_API_UK.md) · [Nederlands](MODDING_API_NL.md) · [العربية](MODDING_API_AR.md) · [हिन्दी](MODDING_API_HI.md) · [Bahasa Indonesia](MODDING_API_ID.md) · [Tiếng Việt](MODDING_API_VI.md) · [ไทย](MODDING_API_TH.md) · [繁體中文](MODDING_API_ZH_TW.md)


Via de API van AI Influence kunnen andere mods de persoonlijkheid, herinneringen, relaties en kennis van NPC’s, wereldgebeurtenissen en dialogen opvragen. Een submod kan wereldregels, personagegegevens, context en acties toevoegen, acties in antwoorden wijzigen en NPC’s een reden geven om de speler aan te spreken of te schrijven. De tekst wordt zo ingevoegd dat de promptcache van de aanbieder behouden blijft.

Backends (Player2, OpenRouter, enz.), sleutels en de oproepen zelf maken geen deel uit van de API.

---

## 📦 Installatie

1. Referentie `Modules/AIInfluence/bin/Win64_Shipping_Client/AIInfluence.Modding.dll` in uw project. U hoeft de DLL niet te kopiëren in uw mod: AI Influence laadt het.
2. In je mod `SubModule.xml`:

```xml
<DependedModules>
  <DependedModule Id="AIInfluence" />
</DependedModules>
```

3. Naamruimte `AIInfluence.Modding`, toegangspunt — de statische klasse `AIInfluenceApi`.

`AIInfluence.Modding.dll` is niet verduisterd en heeft geen spelverwijzingen: u kunt het openen in elke decompiler en bouwen tegen het zonder Bannerlord. `AIInfluence.dll` het zelf beschermd is — niet rechtstreeks verwijzen naar het of zijn soorten door reflectie noemen: de namen veranderen van bouw naar bouw.

Contractversie: `AIInfluenceApi.Version` (nu `9`). Nieuwe leden worden alleen toegevoegd. De uitzondering is 7.1.0 (API 5): `NpcBond.Escalation` is verwijderd (de mod heeft geen escalatie meer), en het model selecteert add-on module acties in het veld `mod` van het formulier `deeds` (zie rubriek 4). Alles wat nieuw is in versie 2 is aangegeven (API 2) hieronder, in versie 3 (AI Influence 7.0.3) (API 3), in versie 4 (AI Influence 7.0.5) (API 4).

---

## API 9 · Opdrachten, beweging en konvooien

Roep de API op de game thread na het laden van een campagne. Referentie van de DLL die met AI Influence is verzonden. Voor een bouwdoelstelling API 9, controle `AIInfluenceApi.RuntimeVersion` en `IsReady`. Als u oudere installaties ondersteunt, moet u `typeof(AIInfluenceApi).GetNestedType("Quests") != null` controleren voordat u een aparte methode invoert die verwijst naar API 9 typen. De compiler geeft de constante in `Version`.

### AIInfluenceApi.Quests

De API werkt met actieve AI Influence quests, inclusief die gemaakt door andere mods. Bewaar de ID die `CreateQuest` teruggeeft. Een geldige `modId` identificeert de beller en verleent geen exclusief eigendom van een zoekopdracht. Gebruik 1–60 ASCII letters, cijfers, punten, ondertekeningen of kruispunten. Niet geldige identificatiepunten `ArgumentException`.

| Bel . | Gedrag |
|---|---|
| `CreateQuest(modId, draft)` | Het vereist `Features.AdvancedQuests`, een levende NPC aanbieder, titel en beschrijving. Facultatieve doelwit- en aanvullende identiteitsgegevens moeten levende personen identificeren NPCs. Beloning 0–50000. Doelen hebben een uniek etiket en positieve doelen. Geeft een ID of null terug. |
| `GetActiveQuests()`, `GetQuest(id)` | Snapshot van actieve quests of een enkele snapshot. Leeg lijst of nul wanneer niet beschikbaar. De snapshot bevat de beschrijving en de tellers, niet het hele dagboek. |
| `UpdateQuest(modId, id, message)` | Voegt een dagboek toe. Creatie- en tekstupdates maken gebruik van de bestaande quest-pipeline en kunnen een scenario met AI-scenario aanvragen. |
| `SetQuestProgress(modId, id, label, current)` | Stel de absolute waarde van een aangeduid doel van nul door het doel. Het bereiken van het doel is niet de voltooiing van de missie. |
| `CompleteQuest`, `FailQuest` | Gebruik de gebruikelijke zoekresultaten. Pass-mod-ID, quest-ID en een optionele reden. Succes vult de overgebleven tellers. |
| `CancelQuest`, `RemoveQuest` | Beëindigen van een actieve quest via Bannerlord annulering en sluiten van de gekoppelde in fase gestelde scenario's. Verwijder de gegevens van het resultaat in de geschiedenis van de gever. Verwijder die ingang. Geen van beide verwijdert het dagboek van het spel of oudere opslagen. |

Een geweigerde wijziging wordt teruggestuurd `false`. Ondertekening van `QuestChanged` voor `created`, `updated`, `progress`, `completed`, `failed`, `timed_out`, `cancelled` en `removed`. `QuestProgressChanged` draagt alleen wijzigingen op een teller. Lees `change.Quest.Goals` en `change.Label`. Quest schrijft tijdens deze oproepen worden afgewezen. Scheduleer de volgende wijzigingen voor een later spel. Afmelden met dezelfde afgevaardigde. Volg met `Embodiment.GetBySource("quest:" + id)`. gekoppelde in fase gestelde scenario's.

### AIInfluenceApi.Embodiment

Voor een gestationeerd scenario dat door uw mod is gemaakt, gebruik de `Id` en de lokale `BeingDraft.Ref`. Controleer `Pending`, `Accepted` en `Problems` voordat u opdrachten aflegt. Een ontwerp kan gedeeltelijk worden aanvaard. De gestuurd scenario-ID blijft gescheiden van de quest-ID. Het voorbeeld creëert twee onafhankelijke records. Bel `RecordDelivery` pas na de verificatie van de geleverde hoeveelheid.

| Bel . | Gedrag |
|---|---|
| `Redirect(modId, id, reference, settlementId)` | Verandert de bestemming van de eerste open locatie en de overeenkomstige aankomsthorloges. Geef me een echte identificatie. |
| `SetOrder(modId, id, reference, order, settlementId)` | Vervang de huidige locatie op de volgende tik. Ondersteunde orders zijn `go_to`, `stay`, `patrol`, `defend`, `deliver`. Een voetling ondersteunt de eerste twee. Aflevering vereist vracht. |
| `SetCargo(modId, id, reference, itemId, amount)` | Een handel in goederen of voedsel in een absolute hoeveelheid. Gebruik een ID voor het spel. Een enkel gecreëerd konvooi moet in een nederzetting zijn met voldoende voorraad. Zero geeft de goederen terug. `Cargo` is het geregistreerde manifest, daadwerkelijke goederen kunnen worden verbruikt. |
| `RemoveBeing(modId, id, reference)` | Stopt de stappen van de deelnemer. Scene objecten en resident markers verlaten het gestuurd scenario. Permanente helden overleven. Gemaakte troepengroepen kunnen `Returning` vóór `Gone` zijn. Geen verwijdering van een campagnespel held. |
| `MoveNpc(modId, heroId, x, y, z)`, `StopNpc(modId, heroId)` | Gebruik een huidige, beschikbare AI-game held en een bereikbaar punt in de huidige nederzettingsscène. Coördinaten zijn coördinaten van scènes. De wandeling eindigt bij aankomst, onderbreking, plaatsverklaring of na 120 seconden. Alleen de beller kan zijn wandeling stoppen. |

Een echt resultaat betekent dat het bevel is aanvaard. Controleer de werkelijke resultaten `Events.RunEnded` met `Run.State == "done"` en de wachtnaam `arrives`, `destroyed`, `captured` of `dies`. In algemene kennisgevingen wordt `Events.Noticed` gebruikt met `captured` of `died`. Als je alleen een scenario annulert, blijft de zoektocht actief. Een wereldtijdschrift wordt apart beheerd via `World.PublishEvent` en `World.RemoveEvent`.

### C# voorbeeld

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

## ⚡ Kort voorbeeld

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

## 📖 Kennis van de AI opvragen

Er moet een campagne worden uitgevoerd: check `AIInfluenceApi.IsReady`, anders worden de oproepen gegooid `InvalidOperationException`. Bel uit de hoofdlijn van het spel. Alles wordt teruggestuurd als een kopie. Het veranderen doet niets aan de mod.

| Bel . | Terugkeer |
|---|---|
| `Npcs.Get(heroId)` | De spelhelden `NpcKnowledge`, of `null` wanneer AI Influence nog geen gegevens voor hen heeft (niemand sprak met hen, geen kennis werd gecreëerd). |
| `Npcs.GetRelations(heroId)` **(API 2)** | `NpcRelations`: Het vertrouwen en de romantiek van de spelhelde... met iedereen die ze hebben omgegaan... en hun stemming met de oorzaken. `null` Wanneer er geen gegevens zijn. |
| `Npcs.GetKnownWorldEvents(heroId)` | Wereldgebeurtenissen die deze spelhelde kent, het dichtstbijzijnde eerst. **Dezelfde selectie als in hun AI-prompt**: belangrijkheid 1–4, koninkrijk, afstand, verklaringen van heersers. |
| `World.GetEvents(includeExpired)` | Alle wereldgebeurtenissen (het tijdschrift World Events). |
| `World.GetRecentStatements(count)` | De laatste uitspraken van de heersers, nieuwste eerst. |
| `World.GetKingdomLaws(kingdomId)` **(API 2)** | Wetten die een AI-heerser in het koninkrijk heeft uitgevaardigd die van kracht zijn (`KingdomLawInfo`: `Id`, `KingdomId`, `Name`, `Description`). |
| `World.GetSettlementDiseases(settlementId)` **(API 2)** | Ziekten in een nederzetting (`SettlementDiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity`, `Quarantined`). |
| `AIInfluenceApi.Features` **(API 2)** | Welke systemen heeft de speler: `Enabled` (de mod), `Diplomacy`, `Diseases`, `WorldEvents`, `Voice`. Zonder AI Influence — alle `false`. |
| `AIInfluenceApi.ModVersion` | AI Influence versie, bijvoorbeeld `"7.0.0"`. |

`NpcKnowledge` velden:

- **Personeel (leeg tot de AI het creëert**: meestal na het eerste gesprek): `Personality`, `Backstory`, `SpeechQuirks`, `CognitiveStyle`, `Drives`, `Values`, `SocialBehavior`, `Religion`, `Naivety`, `Reputation`, `PersonalSecret` (het eigen geheim van het personage), `SampleLines`, `CharacterDescription` (beschrijving van de Content Editor of een add-on module).
- **Brieven (API 3)**: `AllowsLetters` — of de spelheld schrijft aan de speler van eigen kracht (het Content Editor-vak "Sendt de speler brieven"; de spelheroe kan het ook in gesprek veranderen).
- **Archetype en cijfers**: `Archetypes` (archetype-id's van `archetypes.json`), `Morality`, `Profanity`, `Piety`, `Voice`.
- **Kennis**: `KnownInformation` en `KnownSecrets` — lijsten van `KnownFact` (`Id`, `Text` — zoals de AI het leest, `Category` — informatiecategorie of geheime toegangsniveau).
- **geheugen**: `ConversationHistory` de opgeslagen geschiedenis van het gesprek precies zoals het gaat in de AI-prompt (lijnen, overheard speech, `[System: …]` en `[Event: …]` notities); `Memories` — pagina's van het geheugenboek; `RecentEvents` — campagnesgebeurtenissen die de spelheld opmerkte; `HeardWorldEventIds` — id's van wereldgebeurzen die ze hebben gehoord.
- **Andere**: `IsSick`, `Diseases`, `LastConversationDay` (campagnedag van de laatste toespraak, `-1` — nooit).

`NpcRelations` **(API 2)**: `HeroId`, `Bonds` (een lijst van `NpcBond`), `With(id)` — de band met één persoon, `Mood` en `MoodReason` (een korte samenvatting: `calm`, `grieving`, `mixed: proud and grieving`), `MoodCauses` (`Feeling`, `Reason`, `Lifts` — verhoogt de stemming of weegt erop, `Strength` 1–3, `StartDay`, `Days`).

`NpcBond`: `WithId` (de speler is `main_hero`), `Trust` (0–1), `Interactions`, `LastTalkDay`, `ClaimedName` (de naam die deze persoon gaf), `Romance` (0–100), `LastRomanceDay`, `LastIntimateDay`.

`WorldEventInfo`: `Id`, `Type`, `Title`, `Description`, `Importance` (1–4), `CreatedDay`, `ExpiresDay`, `IsExpired`, `PlayerInvolved`, `KingdomIds`, `HeroIds`, `SettlementIds`, `Updates` (hoe de gebeurtenis zich heeft ontwikkeld), `Statements` (verklaringen van de regeerders).

---

## ✍️ Gegevens schrijven

Hoofdstuk, campagne.

**NPCs**

| Bel . | Wat het doet |
|---|---|
| `Npcs.Initialize(modId, heroId)` **(API 7)** | Creëert de gegevens van de spelheld AI Influence (het JSON bestand) op dit moment — op dezelfde manier als de mod zelf doet wanneer de spelhelde dicht bij de speler komt (clanleden, nabijgelegen troepengroepen en legers): het dossier van de spelhelder, de informatie en geheimen die ze kennen, het bestand opgeslagen. Daarna `Npcs.Get` keert de spelheld terug, en de methoden die "gegevens voor de spelhelde" nodig hebben (`AddHistoryNote`, `AdjustTrust` en anderen) werken. Een spelhelde die al gegevens heeft, blijft zoals hij is. De AI schrijft de teksten van de personages in de eerste toespraak, zoals gewoonlijk. `false` — Er is geen levend spel held, anders is het de speler. Hoofd draad. |
| `Npcs.AddHistoryNote(modId, heroId, text)` | Bijgevoegd `[Event: text]` tot het einde van de geschiedenis van het spel held. De held van het spel zal het zich herinneren in elk later gesprek. `false` Als er nog geen gegevens zijn voor de held van het spel. |
| `Npcs.AdjustTrust(modId, heroId, withId, delta)` **(API 2)** | Verandert het vertrouwen van de spelhelde in een persoon (resultaat gehouden binnen 0–1; de speler is `main_hero`). De nieuwe waarde of `null`. |
| `Npcs.AdjustRomance(modId, heroId, withId, delta)` **(API 2)** | Verandert het romantische niveau van de held van het spel ten opzichte van een persoon (0–100). De nieuwe waarde of `null`. |
| `Npcs.AddMood(modId, heroId, mood)` **(API 2)** | Het geeft de spelhelde een oorzaak van stemming (`MoodDraft`: `Feeling` — een of twee woorden in het Engels, `Reason`, `Lifts`, `Strength` 1–3, `Days` 0.25 30). Het verdwijnt vanzelf na `Days` dagen; een spel held houdt maximaal vijf oorzaken, de zwakste gaan eerst. |
| `Npcs.SetCharacterDescription(modId, heroId, text)` **(API 2)** | De beschrijving van de spelhelde — hetzelfde veld dat de Content Editor schrijft; de AI bouwt en houdt het personage om zich heen. Voor canonische personages van jouw setting. Creëert de data van de spelhelden terwijl er nog geen zijn. |
| `Npcs.GrantInformation(modId, heroId, infoId)` **(API 2)** | De spelheld leert een inbreng van `world_info.json` door id. `false` wanneer er geen dergelijke toegang is. |
| `Npcs.GrantSecret(modId, heroId, secretId)` **(API 2)** | De spelhelde leert een geheim van `world_secrets.json` door id. |
| `Npcs.RegisterIdResolver(modId, oldId => newId)` **(API 2)** | Voor mods die helden omnamen of vervangen: wanneer het model een id noemt dat het spel niet meer kent, AI Influence vraagt het je om het huidige id (terugkeer `null` wanneer je het niet weet). Bel van elke draad: zoek het alleen in je eigen gegevens, snel. |
| `Npcs.RequestMeeting(modId, heroId, reason)` **(API 2)** | De spelhelde zoekt de speler uit voor jouw reden: komt praten wanneer hij in de buurt is, anders stuurt hij een boodschapper like AI Influence's eigen NPC initiatief. De reden wordt alleen in die toespraak verteld aan de held van het spel. `false` wanneer de spelheld niet kan (dode, gevangene, een ander verzoek wacht). (API 6) De overbelasting `RequestMeeting(modId, heroId, reason, out MeetingRefusal refusal)` vertelt waarom: `None` (opgepakt), `NoHero` (geen dergelijk spelheld, of de speler), `Dead`, `Prisoner`, `PlayerUnreachable` (de speler is een gevangene en de boodschapper van deze spelheld is al niet in staat om ze te vinden), `Busy` (een andere spelheld — any — is al onderweg naar de speler of wacht op het gesprek om te openen; het gaat voorbij, vraag later), `NoReason` (leeg reden). |
| `Npcs.HideDialogStats(modId, heroId, hidden = true)` **(API 6)** | Verbergt (of laat weer zien, `hidden = false`) de relatie / vertrouwen / romantiek meters naast de naam van deze spel held in het conversatievenster — voor een mod die zijn eigen paneel voor zijn helden toont. Verborgen terwijl minstens één mod het verbergt. Niet opgeslagen Het is na het laden opnieuw ingesteld. `Npcs.AreDialogStatsHidden(heroId)` zegt of het nu verborgen is. Iedere draad. |
| `Npcs.SendLetter(modId, heroId, text, delayHours)` **(API 2)** | Een brief met uw tekst van de spelhelde bereikt de speler na `delayHours` uur (0–240). De spelhelde herinnert zich dat hij het schreef. |
| `Npcs.SetAllowsLetters(modId, heroId, allow)` **(API 3)** | Draagt de eigen brieven van de held van dit spel aan of uit naar de speler — hetzelfde vakje "Send de speler brieven" als in de Content Editor (`NpcKnowledge.AllowsLetters`). Ik heb het in de beveiliging. De spelheld kan het in een later gesprek veranderen ("schrijf me" / "stop met schrijven"). Op de manier waarop de spelheld *moge* schrijven; hoe vaak is het tot de NPC initiatieve instellingen (en de spelhelde heeft meerdere gesprekken met de speler nodig). Het raakt niet aan letters die al onderweg zijn, antwoorden op de brieven van de speler, helden in de troepengroep of het leger van de speller (ze komen persoonlijk) of `SendLetter`. Creëert de data van de spelhelden terwijl er nog geen zijn. `false` Als er geen spelhelden zijn. Hoofd draad. |
| `Npcs.BlockLetters(modId, block)` **(API 3)** | Stopt alle NPCs van het schrijven aan de speler op eigen kracht terwijl uw mod het blok houdt, wat de eigen doos van elke spelhelde ook zegt: bijvoorbeeld terwijl de speler aan zee is of in uw dungeon. Een initiatief dat al op weg is naar een brief wordt afgewezen. Dezelfde uitzonderingen als `SetAllowsLetters`, en `RequestMeeting` gelden nog steeds. Niet opgeslagen Het is opnieuw ingesteld na het laden als u het nodig hebt. Meerdere mods kunnen tegelijkertijd blokkeren: brieven komen terug als er geen enkele is. `Npcs.LettersBlocked` zegt of iemand nu blokkeert. Iedere draad. |

Wereld

| Bel . | Wat het doet |
|---|---|
| `World.PublishEvent(modId, draft)` | Publiceert een wereld evenement (`WorldEventDraft`: `Title`, `Description`, `Type`, `Importance` 1–4, `KingdomIds`, `HeroIds`, `SettlementIds`, `PlayerInvolved`). Het komt in het tijdschrift en verspreidt zich naar NPCs per belangrijkheid, precies zoals gebeurtenissen die de mod zelf schrijft. De ID wordt teruggestuurd; de gebeurtenis wordt toegevoegd in de achtergrond, `Events.WorldEventAdded` wordt afgevuurd wanneer deze is opgenomen. |
| `World.ReportLocalNews(modId, news)` **(API 2)** | Lokaal nieuws: iets dat in een nederzetting is gebeurd (`LocalNewsDraft`: `Description`, `SettlementId`, `HeroId` — aan wie het is gebeurd) verspreidt zich naar de helden in de buurt als een van hun recente gebeurtenissen, zoals toernooien en bruiloften. Het gaat niet naar het dagboek. |
| `World.SetDefaultData(modId, file, text)` **(API 2)** | Uw eigen wereldgegevens voor nieuwe campagnes in plaats van de ingebouwde Calradia zie hieronder. |

Acties

| Bel . | Wat het doet |
|---|---|
| `Actions.QueueForNextReply(modId, speakerId, command)` **(API 2)** | Voegt een opdracht toe aan het volgende antwoord van dit NPC alsof het model het had geschreven: `romance:flirt,target:main_hero` of uw eigen `mod:bless,target:main_hero`. Het slaat dezelfde controles door als de acties van het model. Wacht tot 10 minuten, tot 4 commando's per luidspreker. Iedere draad. `Actions.ClearQueued(modId, speakerId)` annuleren. |

### Het terugnemen van wat u hebt toegevoegd (API 2)

Alles wat een add-on module kan toevoegen, kan worden teruggenomen. Hoofddraad, tenzij vermeld.

| Voeg toe | Neem het terug. |
|---|---|
| `Npcs.Initialize` **(API 7)** | Niet teruggenomen: het is dezelfde gegevens die de mod creëert voor elke spelhelde in de buurt van de speler, en de mod verwijdert het ook nooit. |
| `Npcs.AddHistoryNote` | `Npcs.RemoveHistoryNote(modId, heroId, text)` — verwijdert de `[Event: text]` lijnen met precies deze tekst; de spelhelde vergeet het. Het geeft terug hoeveel lijnen zijn verwijderd. De geschiedenis wordt opnieuw geschreven. |
| `Npcs.AddMood` | `Npcs.RemoveMood(modId, heroId, feeling, reason = null)` — Het is de reden waarom de stemmingsgevoelens (en de reden, wanneer gegeven) wegvallen voordat ze vanzelf verdwijnen. |
| `Npcs.SetCharacterDescription` | De beschrijving wordt door dezelfde oproep met `null` of met een lege string verwijderd. |
| `Npcs.GrantInformation` / `Npcs.GrantSecret` | `Npcs.RevokeInformation(modId, heroId, infoId)` / `Npcs.RevokeSecret(modId, heroId, secretId)` — de spelhelde vergeet de ingang of het geheim. `false` Toen zij het niet wisten. |
| `Npcs.AdjustTrust` / `Npcs.AdjustRomance` | Dezelfde oproep met het tegenovergestelde `delta`. |
| `Npcs.RequestMeeting` | `Npcs.CancelMeeting(modId, heroId)` — het verzoek terugtrekt terwijl het wacht. `false` Zodra het gesprek is begonnen. |
| `Npcs.SendLetter` | `Npcs.CancelLetters(modId, heroId)` — stopt de brieven van de add-on-modules van deze spelheld die nog niet zijn aangekomen; de spelheld herinnert zich ze niet meer te schrijven. Dat geeft terug hoeveel mensen zijn gestopt. |
| `Npcs.SetAllowsLetters` | Dezelfde oproep met de oude waarde (lees het eerst met `Npcs.Get(heroId).AllowsLetters`). |
| `Npcs.HideDialogStats` **(API 6)** | Dezelfde oproep met `hidden = false`, of `UnregisterAll`. |
| `Npcs.BlockLetters` | `Npcs.BlockLetters(modId, false)` of `UnregisterAll(modId)`. |
| `Npcs.RegisterIdResolver` | Dezelfde oproep met `null`. |
| `World.PublishEvent` | `World.RemoveEvent(modId, eventId)` — de gebeurtenis verlaat het tijdschrift, de economische effecten stoppen, iedereen NPC vergeet het. Werkt voor elk evenement, niet alleen voor jou. Een pas gepubliceerd kan nog steeds op weg zijn in — dan `false`. |
| `World.ReportLocalNews` | `World.RemoveLocalNews(modId, description)` — Het nieuws met deze tekst stopt te verspreiden en de helden die het hoorden vergeten het. Het geeft terug hoeveel helden het vergeten zijn. |
| `World.SetDefaultData` | Dezelfde oproep met `null` of met een lege string. De bestanden die een campagne al heeft gecreëerd worden niet aangeraakt. |
| `Prompt.SetWorldRules` / `RegisterCharacterNotes` / `RegisterTurnContext` | Dezelfde oproep met `null`. |
| `Actions.Register` | `Actions.Unregister(modId, name)`. |
| `Actions.QueueForNextReply` | `Actions.ClearQueued(modId, speakerId)` (elke draad). |
| `Diseases.StartOutbreak` / `Diseases.SpreadTo` | `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` — De uitbraak eindigt nu, alsof zijn tijd is verstreken: het stopt met zich uit te breiden en de quarantaine eindigt. De zieken blijven ziek totdat ze herstellen; met `cureEveryone = true` helden herstellen onmiddellijk en troepen bij de volgende dagelijkse controle. |
| `Diseases.InfectHero` | `Diseases.CureHero(modId, heroId, diseaseId = null)`. |
| `Diseases.InfectParty` | `Diseases.CureParty(modId, partyId, diseaseId = null)` — Zieke troepen en gevangenen herstellen bij de volgende dagelijkse controle, zoals gewoonlijk. |
| `Diseases.SetQuarantine(…, true)` | `Diseases.SetQuarantine(…, false)`. |
| `Hospitals.AddHerbs` **(API 4)** | `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` met dezelfde hoeveelheid. |
| `Hospitals.SetHospitalLevel` **(API 4)** | Dezelfde oproep met het oude niveau (lees het eerst: `Hospitals.GetMedicalLevel(…).HospitalLevel`). |
| `Diseases.StartTreatment` / `StartTroopTreatment` **(API 4)** | `Diseases.StopTreatment` / `StopTroopTreatment`. Gekoste kruiden en goud worden niet teruggestuurd: geef ze zelf terug met `AddHerbs` en het goud van de held van het spel als je dat nodig hebt. |
| `Diseases.GiveProtection` **(API 4)** | `Diseases.RemoveProtection(modId, heroId)`. |
| Event abonnement `+=` | `-=`. |
| Alles tegelijk . | `AIInfluenceApi.UnregisterAll(modId)` — verwijdert wereldregels, tekstproviders, acties, de wachtrij, wereldgegevens, de id resolver en de letters block (niet evenementenabonnementen, en niet wat al in het spel is geschreven). |

Lijnen en acties in een scène (`Scene.*`) gebeuren tegelijk — er is niets te annuleren daar.

### Wereldgegevens voor totale conversies — `World.SetDefaultData` (API 2)

`WorldDataFile`: `World` (`world.txt`, de wereldbeschrijving, plain text), `WorldInfo` (`world_info.json`), `WorldSecrets` (`world_secrets.json`), `Religions` (`religion.json`), `CulturalTraditions` (`cultural_traditions.json`), `Archetypes` (`archetypes.json`). Dit zijn dezelfde bestanden die de Content Editor redigeert.

- De tekst wordt alleen gebruikt wanneer een campagne het bestand creëert, dus bel het in `OnSubModuleLoad`. Een campagne die al haar bestanden heeft, bewaart ze; de eigen bewerkingen van de speler worden nooit overschreven.
- JSON moet dezelfde vorm hebben als die van AI Influence (gebruik de bestanden uit de opslagmap van elke campagne als voorbeeld).
- Wanneer verschillende mod's hetzelfde bestand geven, wint de tekst van de mod wiens ID eerst alfabetisch komt. In het log staat wiens tekst werd gebruikt.

---

## 🧠 Prompt en cache

De provider (Player2, OpenRouter, DeepSeek...) bedient vanuit zijn cache het begin van een AI-oproep die overeenkomt met het vorige verzoek. Elk verschil breekt de cache van dat punt tot het einde. Daarom staat alle tekst van het add-on-module waar het de cache niet aanraakt:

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

De aanwijzingen van gewone bewoners zijn op dezelfde manier gebouwd.

- Alles na de grens (karakternoots, de situatie van de beurt, acties) kan echter veranderen en hoe vaak je het ook wilt: dat deel is elk beurt nieuw, het raakt de cache toch niet aan.
- Wereldregels zijn de enige add-on-module-tekst in het opgeslagen deel. Het is een string, geen functie: de tekst verandert alleen wanneer je zelf `SetWorldRules` belt met een andere tekst. Hetzelfde tekst is niet veranderd. Stel het één keer in (op laden of aan het begin van het spel).
- Antwoordbewerking, vertrouwen, romantiek, geschiedenis en gebeurtenissen gebeuren na het antwoord van het model of in de staart; ze raken de cache niet aan.

Wanneer geen add-on module iets heeft geregistreerd, verandert de AI-oproep niet met een enkel karakter.

### 1. Wereldregels — `Prompt.SetWorldRules(modId, text)`

- Voor ieder NPC: helden en bewoners, in dialoog, in cirkels, in brieven en in gesprekken buiten het scherm. (API 2) De AI die wereldgebeurtenissen en verklaringen van heersers schrijft, krijgt ze ook.
- Geen lengte limiet, maar elke NPC krijgt deze tekst in elk verzoek: houd het kort. `null` Of leeg verwijdert het. Meerdere mods gaan in alfabetische volgorde van identiteit.

### 2. Feiten van karakter — `Prompt.RegisterCharacterNotes(modId, who => …)`

- De functie wordt elke keer opgeroepen wanneer een AI-oproep wordt gebouwd voor een bepaalde NPC. Terugtekst of `null`.
- `PromptSubject` is uitsluitend identiteit: `Id` (game hero id of `scene_agent_N` voor een inwoner), `Name`, `IsHero`, `CharacterId`, `CultureId`, `IsFemale`, `IsChild`.
- (API 2) Het staat na de geschiedenis, vóór de situatie van de beurt: de tekst kan alles zijn en elke beurt veranderen — de cache wordt niet aangeraakt. (In versie 1 stond de notitie in het geheugen van de spreker.)
- Geen lengte limiet.

### 3. De situatie van deze beurt — `Prompt.RegisterTurnContext(modId, turn => …)`

- Het staat achter de geschiedenis. Verander het zoals je wilt.
- `PromptTurn`: `Speaker` (zoals hierboven), `Kind` (`Conversation` — met de speler, `Background` — NPCs in een scène zonder de speler , `Remote` — buiten het scherm op de kaart, `Letter` — een letter), `InScene`, `PlayerPresent`, `SettlementId`, `ParticipantHeroIds` (de speler is `main_hero`).
- Geen lengte limiet.

### 4. Uw acties — `Actions.Register(modId, new ModAction { … })`

- Aangezien 7.1.0 add-on module acties het `mod` veld van de vorm van de beurt `deeds` zijn, na de geschiedenis: het tonen en verbergen van een actie (`IsAvailable`) raakt de cache niet aan. Het veld verschijnt alleen wanneer er ten minste één actie wordt aangeboden aan deze NPC deze beurt; elk wordt op zijn eigen lijn met uw `Description` gedrukt.
- Biedt in het dialoogvenster en in scencirkels (met en zonder de speler) aan helden en bewoners. Niet in brieven of gesprekken buiten het scherm: niemand zou ze daar meenemen.
- Het model selecteert de actie in de lijst `deeds.mod` als `mod:<Name>` met komma-separate parameters: `"deeds": {"mod": ["mod:cast_fire,target:lord_1_1"]}`. De naam is exact overeenkomend (case-insensitive); alles na het eerste komma bereikt `Execute` zoals geschreven.
- `Name` — 2–40 letters: kleine Latijnse letters, cijfers, `_`. Names worden gedeeld door alle mods: een naam die door een andere mod is genomen, wordt niet geregistreerd.
- `Usage` — hoe de parameters te schrijven (`target:<hero_id>`). `Description` — In het Engels, wat het doet en wanneer het past.
- `Execute(call)` loopt op de hoofddraad wanneer de lijn wordt geleverd. `ModActionCall`: `Action`, `Raw`, `Parameters` (kleine sleutel), `Get("target")`, `Line` (de lijn zelf).
- Het model kan fouten maken. Check de parameters in `Execute`. Een `mod:` actie die niemand heeft geregistreerd, wordt ingetrokken en geregistreerd.

### 5. Bewerking van de acties van een antwoord — `Events.ReplyReceived` (API 2)

Het antwoord van het model is aangekomen en zijn acties zijn nog niet gelezen. De beherer krijgt een `NpcReply` en kan de `Commands` lijst wijzigen: voeg een actie toe, verwijder een (een veto), fix een verouderde id. De lijst slaat vervolgens de gebruikelijke controles van AI Influence door, zodat een actie die niet toegestaan is, nog steeds wordt ingetrokken.

- Een keer per antwoord, voor elk soort gesprek: dialoogvenster, cirkels, brieven, NPC tot NPC gesprekken.
- Niet de belangrijkste draad (de die het antwoord heeft ontvangen). Lees alleen je eigen gegevens en redigeer de lijst; bel niet het spel. Ga snel.
- `NpcReply`: `SpeakerId`, `SpeakerName`, `SpeakerIsHero`, `AddressedId`, `Text` (alleen voor lezen) `Commands` Hulpfuncties voor opdrachten en ID’s zijn `Has("accept_marriage")`, `Remove("accept_marriage")`, `ReplaceId("old_id", "new_id")`, `NpcReply.VerbOf(command)`.
- Tot 16 opdrachten van welke lengte dan ook; lege opdrachten vallen. Elke bewerking is geregistreerd met `[MOD_API]`.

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

### Waarom niet ergens anders ?

- Het begin van de AI-prompt, Mission, JSON formaat, gedeelde regels. Dit zijn de eerste tekens voor elk NPC: elke wijziging resets de cache van de hele AI-prompt voor iedereen. Daarom staan wereldregels aan het einde van het gedeelde deel.
- Het eigen deel van de spreker (paspoort, briefing, kennis). Daarom staan de personage notities achter de geschiedenis.
- De geschiedenis groeit aan het einde en wordt uit de cache gelezen in stukken; het inzetten van het gesprek zou het venster verschuiven. Schrijven aan de geschiedenis is alleen toevoeging (`AddHistoryNote`).
- Het veld `response` en de beschrijvingen van het antwoordveld. Dat is het gedeelde gedeelte in de cache, en het veranderen van het antwoordformaat zou het eigen analyseren van AI Influence breken.
- Service-oproepen (keuze van de volgende luidspreker, geheugenopsommingen). Kleine cache en een strikt antwoordformaat; add-on modules hebben geen reden om er te zijn.

---

## 🎬 Scènes, opdrachten en livegesprekken (API 2)

`AIInfluenceApi.Scene` werken in een live scene (stad, kasteel, dorp, kaartpraat). Alleen de hoofddraad. Persoons-ID's: spelhelden-ID of `scene_agent_N`. Elke oproep keert terug `false` wanneer het niet kan worden gedaan (geen scène, de persoon is niet hier, een gevecht is aan).

| Bel . | Wat het doet |
|---|---|
| `Scene.ApproachPlayer(modId, personId, situation)` | De persoon loopt naar de speler en spreekt eerst over `situation` — waarvoor ze zijn gekomen, verteld aan hen als hun eigen reden (Engels). |
| `Scene.StartNpcTalk(modId, personId, otherId, purpose)` | De persoon gaat naar een ander en ze praten over `purpose`; de speler kan het horen. |
| `Scene.SubmitPlayerLine(modId, text)` | Een lijn voor de speler in de cirkel van de speler (bv. via steminvoer). |
| `Scene.SubmitPlayerAct(modId, act)` | Een zichtbare handeling van de speler zonder woorden in de cirkel van de speller: `bows deeply`, `winks at her`. |

---

## 🦠 Ziekten (API 2)

`AIInfluenceApi.Diseases` Het is de ziekte van de Mod: uitbraken in nederzettingen, zieke helden en troepen, quarantaine. Alleen de hoofddraad. Wanneer de speler het ziekte systeem uitgeschakeld heeft (`Features.Diseases == false`), leest hij retourloze lijsten en schrijft hij return `false`/`null`. Alles volgt de eigen regels van de mod: immuniteit, behandeling, verspreiding, dood vanwege de ernst 3+ (mogelijk door 80% vooruitgang, zeker bij 100%), blijvende effecten na de ernst 4–5. Ziekenhuizen, kruiden, cursussen en kracht van het effect: zie "Ziekenhuizen en kruiden en behandeling (API 4)".

Lezen

| Bel . | Wat het terugbrengt |
|---|---|
| `Diseases.GetActive()` | Alle actieve ziekten: uitbraken en seizoensgebonden ziekten (`DiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity` 1–5, `SettlementId` (`null` voor seizoensbonden), `SpreadRate`, `DurationDays`, `DaysLeft`, `Quarantined`). |
| `Diseases.Get(diseaseId)` | Een ziekte, of `null` wanneer het onbekend is of voorbij is. |
| `Diseases.GetHeroDiseases(heroId)` | Waar de spelhelde nu ziek van is (`HeroDiseaseInfo`: `DiseaseId`, `Name`, `Severity`, `Progress` 0–100, `Treated`, `InfectedDay`). |
| `Diseases.GetPartyDiseases(partyId)` | Zieke troepen en gevangenen van een troepengroep (`PartyDiseaseInfo`: `InfectedTroops`, `Progress`, `Prisoners`). |
| `Diseases.IsQuarantined(settlementId)` | Of de nederzetting in quarantaine is gesteld (vanwege een ziekte of op grond van een bevel). |

Schrijven

| Bel . | Wat het doet |
|---|---|
| `Diseases.StartOutbreak(modId, new DiseaseDraft { … })` | Een nieuwe uitbraak in een nederzetting; van daaruit verspreidt het zich naar mensen, troepengroepen en nabijgelegen plaatsen zoals alle andere. Bedrijven `Name`, `Description`, `SettlementId`; De rest is optioneel : `Type`, `Severity`, `DurationDays`, `SpreadRate`, Sancties (`PhysicalSkillPenalty`, `CombatDamageModifier`, `CombatDefenseModifier`, `CombatSpeedModifier`, `MapSpeedModifier`, `MoraleModifier`), `DeathChance`. De waarden zijn vastgelegd aan de MCM-limieten van de speler. Het geeft de ziekte-ID terug. Een uitbraak is niet nieuws op zich: als mensen het moeten weten, bel `World.ReportLocalNews` of `World.PublishEvent`. |
| `Diseases.SpreadTo(modId, diseaseId, settlementId)` | Een nieuwe, kortere uitbraak van dezelfde ziekte, zoals wanneer een caravan het brengt. `null` als de plek al een ziekte heeft. |
| `Diseases.InfectHero(modId, heroId, diseaseId)` | Infecteert een spelhelde. `false` Voor een kind, een spel held die het al heeft, eerder hersteld of immuun is tegen dezelfde controles als natuurlijke infectie. |
| `Diseases.InfectParty(modId, partyId, diseaseId, count)` | Infecteert tot `count` gezonde troepen van een troepengroep. |
| `Diseases.CureParty(modId, partyId, diseaseId = null)` | Zieke troepen en gevangenen van een groep troepen herstellen bij de volgende dagelijkse controle. |
| `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` | De uitbraak eindigt nu, alsof zijn tijd voorbij is; met `cureEveryone` worden ook de zieken hersteld. |
| `Diseases.ChangeProgress(modId, heroId, diseaseId, delta)` | De ziekte van een spelhelde verplaatst vooruitgang: negatieve helpt, positieve verslechtert. Bij 0 herstelt de spelheld bij de volgende dagelijkse controle; vanaf 80 kan een ziekte van 3+ ernstig zijn, bij 100 wel. `diseaseId = null` — al hun ziekten. Het geeft de nieuwe vooruitgang. |
| `Diseases.CureHero(modId, heroId, diseaseId = null)` | Geneest onmiddellijk, als een natuurlijk herstel: immuniteit tegen die ziekte, blijvende gevolgen van de ernst 4–5 blijven. |
| `Diseases.SetQuarantine(modId, settlementId, quarantined, days = 0)` | Quarantineert een nederzetting of verhuist het, wie het ook bezit (als op bevel van een heerser). `days = 0` — Totdat hij is opgeheven. |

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

## 🏥 Ziekenhuizen, kruiden en behandeling (API 4)

`AIInfluenceApi.Hospitals` en de nieuwe `AIInfluenceApi.Diseases` oproepen betrekking hebben op het geneesmiddel van de mod sinds AI Influence 7.0.5. Alleen de hoofddraad. Met het ziekte-systeem uitgeschakeld, zijn lezen leeg en schrijft terug `false`/`null`. Beschikbaarheid controleren met `Features.Hospitals`.

Hoe het werkt:
- Elke stad heeft een "Hospitaal" gebouw en elk kasteel een "Infirmary", niveaus 1–3. De speler en de AI bouwen ze. In een nieuw spel begint elke hoofdstad van het koninkrijk met een niveau 3 ziekenhuis.
- De behandeling in het ziekenhuis is behandeling met gewone kruiden, x1,0 overal (omdat 7,1 het niet langer afhankelijk is van het ziekenhuisniveau of een kapitaal). Geen kruiden, geen ziekenhuisbehandeling. Alleen voor de cursus gekochte kruiden genezen beter: zeldzame x1.3, waardevolle x1.6, uitzonderlijke x2.0, legendarische x2.5.
- Het ziekenhuisniveau bepaalt de arts (Medicine 30/80/140, een dorpsgenezer 30; de schone infrastructuur van de gouverneur en de goede accommodaties van de patiënt brengen hem een stap op, tot 200) en hoeveel en welke kruiden het maakt. Een hoofdstad maakt 25% meer kruiden en alleen maakt legendarische (met een niveau 3 ziekenhuis).
- Wat is genezen. ziekenhuisbehandeling geneest ernst 1–3. Graviteit 4 heeft zeldzame kruiden of sterker nodig, graviteit 5 is alleen uitzonderlijk of legendarisch. Een zwakkere koers houdt de ziekte alleen terug.
- De prijs van de ziekenhuisbehandeling volgt de welvaart van de plaats ten opzichte van de anderen van zijn soort (x 0.7–1.6; een dorp betaalt 80% van zijn stad) en de voorraad van gewone kruiden.
- Hospitalen maken elke dag kruiden in een voorraad. De dorpen krijgen van hun stad gewone, zeldzame en waardevolle kruiden: alle dorpen van de stad houden samen 20% van hun huidige voorraad, gelijk gedeeld. De voorraden vergaan met 5% per dag; stadsbewoners en dorpelingen gebruiken ze.
- Een spelheldencursus of een bescherming kost 1 bundel; troepen krijgen 0,2 bundel per zieke soldaat. De voorraad is fractioneel: een kruid treats terwijl het de baan dekt (0.9 bundel: vier soldaten, geen spelhelde).
- De AI behandelt elke ziekte en niemand wordt gratis behandeld: een spelhelde betaalt (een heer wordt geholpen door de clanleider), een karavaan uit zijn eigen tas, dorpelingen door het hoofd van hun dorp, een patrouille door de eigenaar van zijn nederzetting.
- **Identificaties van kruiden**: `herb_common`, `herb_rare`, `herb_valuable`, `herb_exceptional`, `herb_legendary`.

Lezen

| Bel . | Terugkeer |
|---|---|
| `Hospitals.GetMedicalLevel(settlementId)` | `MedicalLevelInfo`: `MedicalLevel` (altijd 1 sinds 7.1: hoe ver de ziekenhuisbehandeling bereikt), `HospitalLevel` 1–3 (0 voor een dorp), `HospitalBuildingId`, `IsCapital`, `DoctorMedicine` (de arts, gouverneur perk geteld), `CareQuality` (altijd 1.0 sinds 7.1), `CareShortOfHerbs` (onder 0.2 gemeenschappelijke kruiden: hier geen ziekenhuisbehandelling). |
| `Hospitals.GetHerbs()` | De vijf kruiden (`HerbInfo`): `Id`, `Name`, `Strength` 1–5, `TreatmentQuality`, `CuresUpToLevel` 1–3 (wat de ernst van een cursus met dit kruid geneest: 2 — ernst 4, 3 — pest), `ImmunityBonus`, `ProtectionDays`, basisprijzen, `MadeFromHospitalLevel`. |
| `Hospitals.GetHerbStock(settlementId)` | De voorraad van een stad, kasteel of dorp (`HerbStockInfo`): `Stock` in bundels, `DailyIncome`, `Normal` (de prijs is x1 daar: 10 productiedagen voor een stad of kasteel; voor een dorp het deel van de 20% van de voorraad van zijn stad), `Limit`, `PriceFactor` (x0,8–x1,75), `ProtectionPrice`. |
| `Diseases.GetProtection(heroId)` | Het kruid dat nu een spelhelde beschermt (`ProtectionInfo`: `HerbId`, `ImmunityBonus`, `DaysLeft`) of `null`. |
| `Diseases.GetHeroEffects(heroId)` | Wat alle ziekten van een spelheld nu wegnemen, samen (`DiseaseEffectsInfo`: schade, rust, slagsnelheid, nauwkeurigheid, kaartsnelheidsmultiplicatoren, moraal, fysieke vaardigheden). Elke ziekte is zo sterk als haar vooruitgang (half bij 0%, volledig bij 100%); de blijvende gevolgen van ernstige ziekten zijn inbegrepen. |

De bestaande gegevens kregen nieuwe velden:
- `DiseaseInfo.RequiredMedicalLevel` en `DiseaseInfo.Effects` (volle kracht);
- op `HeroDiseaseInfo` en `PartyDiseaseInfo`:
  - `RequiredMedicalLevel`;
  - `EffectStrength` 0.5–1;
  - `Course`: `none`, `curing`, `holding` (het houdt de ziekte alleen terug) of `aftercare`;
  - `CourseDaysLeft`, `CourseHerbId`;
- op een groep troepen, ook `Treated`.

Schrijven

| Bel . | Wat het doet |
|---|---|
| `Hospitals.AddHerbs(modId, settlementId, herbId, bundles)` | Brengt kruiden naar een plaats (een caravan, de zoektocht van een kruidenhandelaar), tot 10000 tegelijk, boven de productie limiet als u wilt. Het geeft de nieuwe voorraad terug. |
| `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` | Het neemt kruiden weg (een diefstal, een brand, een verwerving), nooit onder nul. |
| `Hospitals.SetHospitalLevel(modId, settlementId, level)` | Het stelt het ziekenhuis of ziekenhuis niveau 1–3, alsof het is opgebouwd of beschadigd. De bouwpunten worden bewaard. `false` Voor een dorp. |
| `Diseases.StartTreatment(modId, heroId, diseaseId, settlementId, herbId = null, payerId = null)` | Begint een cursus voor een ziekte van een spelhelde op een plek, zoals het ziekenhuis zou doen. `herbId = null` — ziekenhuisbehandeling (gemeenschappelijke kruiden, x1.0), anders een kruid uit zijn voorraad; de cursus neemt bundels van zijn kruid (`false` wanneer er geen zijn). `payerId` betaalt de gebruikelijke prijs (`false` wanneer er geen goud is), `null` — gratis. Een kruid te zwak voor de ziekte houdt het alleen. `false` terwijl een cursus of de naverzorging loopt. |
| `Diseases.StartTroopTreatment(modId, partyId, diseaseId, settlementId, herbId = null, payerId = null, prisoners = false)` | Hetzelfde geldt voor de zieke troepen (of gevangenen) van een troepengroep: een cursus voor de slechtste ongedekte golf van de ziekte (golven houden hun eigen vooruitgang en worden niet aangesloten), 0,2 bundel per zieke soldaat; `false` wanneer de voorraad de hele golf niet bedekt. |
| `Diseases.StopTreatment(modId, heroId, diseaseId = null)` / `StopTroopTreatment(modId, partyId, diseaseId = null, prisoners = false)` | Het einde van de cursus en de na-zorg nu (alles, niet alleen van jou). Niets wordt terugbetaald. |
| `Diseases.GiveProtection(modId, heroId, herbId, days = 0)` | Beschermt een spelheld met een kruid, gratis en niet van een voorraad (een cadeau, een drankje van je mod): zijn immuniteitsbonus voor `days` (0 = de eigen termijn van het kruid, max 365). Vervang de oude bescherming. |
| `Diseases.RemoveProtection(modId, heroId)` | Verwijdert de kruidenbescherming. |

```csharp
// A herbalist's caravan brings rare herbs to Pravend
AIInfluenceApi.Hospitals.AddHerbs("my_mod", "town_V1", "herb_rare", 20);

// A lord with a plague is treated with the legendary herb at his own cost, if the place has it
var plague = AIInfluenceApi.Diseases.GetHeroDiseases("lord_1_1").FirstOrDefault(d => d.Severity >= 5);
if (plague != null)
    AIInfluenceApi.Diseases.StartTreatment("my_mod", "lord_1_1", plague.DiseaseId, "town_V1", "herb_legendary", payerId: "lord_1_1");
```

---

## ⚔️ Veldslagen en troepen aanvoeren (API 6)

In veldgevechten (en in gewapende gevechten binnen nederzettingen) bevelen de heren hun troepen via de AI de instelling "Battle Tactics AI". `AIInfluenceApi.Battle` laat een add-on module het veld lezen, bevelen horen, zijn eigen bevelen geven en commandanten nieuwe bevelen leren.

Alles werkt hier alleen binnen een dergelijke strijd en alleen op de hoofddraad. Buiten leest het terugkeer `null` of een lege lijst en schrijft het terugkeer `false`. Of de speler het systeem heeft ingeschakeld: `AIInfluenceApi.Features.BattleTactics`.

Een samenstelling heeft overal één naam: `T<team index>F<slot>`, bijvoorbeeld `T1F2`. Het blijft de hele strijd hetzelfde. Het object van het spel: `Mission.Current.Teams.First(t => t.TeamIndex == info.TeamIndex).GetFormation((FormationClass)info.FormationIndex)`.

### Lezen

| Bel . | Geeft |
|---|---|
| `Battle.Get()` | `BattleInfo`: tijd, teams, elk met zijn commandant en formaties. |
| `Battle.GetFormation("T1F2")` | Eén samenstelling |
| `Battle.GetCommanders()` | Wie beveelt via de AI nu, welke formaties, zijn laatste plan |
| `Battle.IsActive` | Of er een gevecht met AI-commando aan de gang is |

`BattleFormationInfo`: `Kind` (infanterie, boogschutters...), `Men`, `Lost`, `LostLastMinute`, `Morale`, `Tier`, `X`/`Y`, `Bowshot`, `Movement` (laden, vooruitgang, bewegen, houden, terugvallen, volgen, terugtrekken), `MoveX`/`MoveY`, `TargetId`, `Arrangement`, `CustomOrder`, `HoldingFire`, `Dismounted`, `Combat` (loze, melee, onderrang, vechten, vluchten), `CaptainId`, `NearestEnemyId`, `NearestEnemyDistance`, `Word` (de staande orde van de kapitein in woorden).

`Control` — die nu beslist voor de formatie: `player`, `ai_commander` (de heer van de gastheer door middel van de AI), `ai_captain` (zijn eigen kapitein door middel van het AI), `native` (de slag AI van het spel), `mod` (gehandhaafd door de bestelling van een add-on module).

### Bestellingen

```csharp
// Cavalry T1F3 charges the enemy archers T0F2; for 60 seconds its own commander leaves the order alone.
bool ok = AIInfluenceApi.Battle.GiveOrder("my.mod",
    new BattleOrder { Formation = "T1F3", Movement = "charge", Target = "T0F2" },
    out string refusal, holdSeconds: 60);

// Give the formation back to its commander (or to the game's battle AI when it has none).
AIInfluenceApi.Battle.ReleaseFormation("my.mod", "T1F3");
```

De woorden zijn die AI commanders gebruiken: `Movement` — `charge`, `advance`, `move` (behoeften `X` en `Y`), `hold`, `fall_back`, `follow`, `retreat`, `auto` (terug naar de slag AI van het spel); `Arrangement` — `line`, `shield_wall`, `loose`, `circle`, `square`, `skein`, `column`, `scatter`; `Form` — `deep`, `wide`, `wider`; `Firing` — `fire_at_will`, `hold_fire`; `Mount` — `mount`, `dismount`. Alleen wat is ingesteld verandert.

- Iedere groep kan worden opgericht.
- `holdSeconds` Het is belangrijk voor een formatie die een eigen AI-commandant of kapitein heeft: hij laat de orde zo lang alleen. Een samenstelling zonder een houdt de orde totdat je hem vrijlaat.
- Wanneer de opdracht niet wordt uitgevoerd, `GiveOrder` geeft `false` en `refusal` zegt waarom (een punt buiten het veld, geen weg door, de vorming doet dat al, het veto van een andere add-on module).

| Bel . | Het is | Neem het terug met |
|---|---|---|
| `GiveOrder(modId, order, out refusal, holdSeconds)` | Een bevel aan een groep. | `ReleaseFormation` |
| `TellCaptain(modId, formationId, text, from)` | Een vaste orde in woorden: de kapitein voert het zelf uit tot de volgende. Hij heeft een training nodig met een denkende kapitein. | `ClearWord` |
| `SubmitPlayerCommand(modId, text)` | Een gesproken bevel namens de speler, zoals Alt+B | — |
| `RequestDecision(modId, heroId, reason)` | De commandant besluit nu in plaats van op zijn beurt; `reason` is wat hem wordt verteld ("versterkingen zijn aangekomen") | — |
| `Shout(modId, heroId, text)` | Een spelhelde op het veld roept deze woorden: berichtlog, tekst over zijn hoofd en stem volgen dezelfde gehoorregels | — |

### Wat de commandanten worden verteld

| Bel . | Waar het heen gaat | Verwijder met |
|---|---|---|
| `SetRules(modId, text)` | Regels van slag voor alle AI-commandanten (in het Engels, geen lengte limiet), na het eigen regelsbestand van de speler | `SetRules(modId, null)` |
| `SetCommanderNote(modId, heroId, text)` | Een briefje voor één commandant of kapitein, aangegeven bij elk van zijn beslissingen (geen lengtelimiet) | `SetCommanderNote(modId, heroId, null)` |

Regels zitten in het vaste deel van de AI-opdracht van een commandant: verander ze zelden, elke verandering zorgt ervoor dat commandanten het geheel opnieuw lezen. Noten zitten in het veranderende deel en breken niets.

### Wie is de baas?

| Bel . | Het is | Vernietigend |
|---|---|---|
| `SetTeamAiCommand(modId, teamIndex, false)` | Schakelt AI-commando uit voor een team: de strijd van het spel AI leidt zijn formaties, geen verzoeken | dezelfde oproep met `true` |
| `SetHeroAiCommand(modId, heroId, false)` | Hetzelfde voor één spel held, commandant of kapitein | dezelfde oproep met `true` |
| `SetCommander(modId, teamIndex, heroId)` | Names van de commandant van een team (een spelhelde die op het veld leeft in dat team) | `SetCommander(modId, teamIndex, null)` |

Dit duurt tot het einde van de strijd. Het bevel van de speler zelf kan niet worden genomen.

### Je eigen bevelen .

Een add-on module kan commandanten een nieuwe volgorde leren. Een manoeuvre, een formaat of iets anders. De volgorde staat naast de ingebouwde, een AI-commandant kiest het zelf wanneer hij het goed vindt, en je code voert het uit. De speler kan het ook gebruiken als hij opdracht geeft in woorden.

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

| `Kind` | Hoe de AI het schrijft | Voor |
|---|---|---|
| `Movement` | `"movement": "feigned_retreat"` | Een manier om te bewegen of te vechten; vervangt de huidige bewegingsorde |
| `Arrangement` | `"arrangement": "tortoise"` | Een vorm van de vorming |
| `Extra` | `"special": "war_cry"` | Alles anders, naast de gebruikelijke velden. |

- Naam: kleine letters, cijfers en `_`, 2 tot 40 karakters, anders dan ingebouwde orders en andere orders van add-on modules.
- `Description` is vereist: het model leert alleen uit wat de bestelling doet en wanneer zij past. Schrijf het in het Engels, één of twee zinnen.
- `Execute` ontvangt `FormationId`, `TeamIndex`, `FormationIndex`, `CommanderId`, `Argument`, en `TargetId` en `X`/`Y` wanneer de commandant deze heeft gegeven.
- Terugkeer `true` toen de troepen het bevel namen. Weigeren, terugkeren `false` en vullen `Refusal`: een AI-commandant wordt de reden verteld en besluit opnieuw.
- Je verplaatst de troepen zelf. Als de manoeuvre tijd in beslag neemt, rijd het vanuit uw eigen `MissionBehavior`; terwijl een `Movement` bevel wordt uitgevoerd, laat het veldrapport van de commandant zien dat de formatie "feigned_retreat" uitvoert en `BattleFormationInfo.CustomOrder` heeft zijn naam. Het volgende bewegingsbevel maakt het vrij.
- Verwijder een opdracht: `UnregisterOrder(modId, name)`.

### Gevechten

Ondertekening met `AIInfluenceApi.Battle.<Event> += ...`. Iedereen komt op de hoofddraad.

| Gebeurt | Wanneer ? |
|---|---|
| `Started` / `Ended` | Een strijd met AI-commando begon / eindigde |
| `OrderChecking` | Een opdracht is op het punt te worden uitgevoerd (een AI-commandant, een spoken player of een add-on module). `Cancel = true` het stopt; de commandant wordt op de hoogte gesteld `CancelReason` |
| `OrderGiven` | Een bevel is uitgevoerd; `Order` bevat alleen wat werkelijk is veranderd |
| `ShoutChecking` | Een commandant gaat schreeuwen: `Text` kan worden vervangen, `Cancel = true` houdt hem stil |
| `CommanderShouted` | Een commandant riep uit; `PlayerNear` — of de speler hoorde |
| `CommanderChanged` | De commandant van een team is veranderd. |
| `WordGiven` | Een kapitein kreeg een staande order in woorden (door de speler, een AI-commandant of een add-on module) |
| `PlayerCommanded` | De speler gaf een bevel in woorden (voordat de AI het in bevelen veranderde) |

```csharp
// The king forbade retreat: nobody leaves the field.
AIInfluenceApi.Battle.OrderChecking += info =>
{
    if (info.Order.Movement == "retreat") { info.Cancel = true; info.CancelReason = "the king forbade retreat"; }
};
```

## 👶 Geboorten en afstamming (API 6)

Het gedeelte `AIInfluenceApi.Family` Alleen de hoofddraad; de speler is `main_hero` in ids.

Hoe AI Influence het behandelt. De gegevens van het spel zijn wat mensen weten. De waarheid wordt apart gehouden en alleen aan de moeder verteld.

- Het kind van een getrouwde vrouw door een andere man wordt door haar man geschreven als de vader, het kind woont in hun clan. Alleen de moeder kent de echte vader.
- Een ongehuwde vrouw (die een clan heeft) — het kind heeft geen vader in het spel gegevens en woont in de moeder clan. Een vader verschijnt wanneer hij wordt genoemd: door het woord van de moeder en de toestemming van de man, door hem het kind te geven, of door de moeder te trouwen.
- De mod houdt een dagboek van intimiteit. Een man die met de vrouw in `ConceptionWindowDays` van de conceptie ligt, hoort van de geboorte als iemand die dicht bij haar is en weet dat het kind van hem kan zijn. Alleen een dergelijk man (of de echte vader) wordt door een NPC vanzelfsprekend genoemd.
- Een kind sterft in het spel alleen als doodgeboren: er bestaat geen spelhelde. De vader van een dergelijke geboorte kan ook worden genoemd, terwijl het record leeft (21 dagen).

### Lezen

| Bel . | Terugkeer |
|---|---|
| `Family.GetParentage(childId)` | `ParentageInfo`: `MotherId`, `FatherId` (de vader weten de mensen; `null` — niemand genoemd), `RealFatherId` (de vader alleen de moeder kent, wanneer anders), `MaybeFatherIds` (wie kan worden genoemd), `ClanId`, `IsAlive`, `IsMinor` |
| `Family.GetRecentBirths()` | Geborenen van de afgelopen 21 dagen en het nieuws "een vader is genoemd" (`IsNaming`), nieuwst eerst: `BirthInfo` met `MotherId`, `FatherId`, `RealFatherId`, `MaybeFatherIds`, `ChildIds`, `Stillborn`, `DaysAgo`, `SettlementId` |
| `Family.GetChildrenWithoutFather(motherId)` | Levende kinderen van deze moeder zonder vader genoemd voor de mensen |
| `Family.GetIntimacies(womanId)` | Het tijdschrift "wie met deze vrouw lag en wanneer" (`IntimacyRecord`: `ManId`, `DaysAgo`); bewaard gedurende ongeveer de lengte van een zwangerschap |
| `Family.ConceptionWindowDays` | Hoeveel dagen vanaf de conceptie kan een man denken dat het kind van hem is (3 met de gebruikelijke 36-daagse zwangerschap) |

### Schrijven

| Bel . | Wat het doet | Ik neem het terug. |
|---|---|---|
| `Family.NoteIntimacy(modId, womanId, manId, daysAgo = 0)` | Schrijft een intimacy in het tijdschrift: voor een add-on module met eigen intimiteit (tussen twee NPCs, bijvoorbeeld). Geen zwangerschap begint | `Family.ForgetIntimacy(modId, womanId, manId)` — geeft terug hoeveel vermeldingen zijn verwijderd |
| `Family.NameFather(modId, childId, manId)` | Noemt een man de vader voor de mensen: hij staat als de vader in het spel, het kind blijft waar het woont. Een extra module kan elke levende volwassen man noemen; als hij niet de echte vader is, blijft de echte bij de moeder. `false` wanneer een vader al is genoemd | `Family.UnnameFather(modId, childId)` |
| `Family.UnnameFather(modId, childId)` | De vader is niet meer bekend aan de mensen; de man die geschreven is blijft de echte vader, bekend aan de moeder. `false` voor een kind van de echtgenoot van de moeder | `Family.NameFather` |
| `Family.SetRealFather(modId, childId, manId)` | De vader is alleen de moeder bekend. Het verandert niets in wat mensen weten . | Dezelfde oproep met `null` |
| `Family.AddMaybeFather(modId, childId, manId)` | Voegt een man toe aan degenen die de vader van een kind zonder een kunnen worden genoemd | `Family.RemoveMaybeFather(modId, childId, manId)` |
| `Family.HandOver(modId, childId, toParentId)` | Verhuist een minderjarige kind naar de clan van zijn andere ouder volgens dezelfde regels als in een gesprek: zij zijn moeder en vader, niet getrouwd met elkaar, het kind woont in de clan van de schenker. Een vader die nog niet genoemd is, wordt hierdoor genoemd. | Geef het over de andere kant. |

### Gebeurzen

Ondertekening met `AIInfluenceApi.Family.Events.<Event> += ...`.

| Gebeurt | Wanneer ? |
|---|---|
| `PaternityDeciding` (`BirthDecision`) | Het spel heeft net een kind (of een doodgeboren kind) geboren en de mod heeft nog niets veranderd. `Handling` bevat wat de mod gaat doen: `Vanilla`, `HusbandAsFather` of `MotherAlone`. Set `Vanilla` om de vader en de clan te houden zoals het spel besloot. Het nieuws van de geboorte wordt op beide manieren geregistreerd |
| `ChildBorn` (`BirthInfo`) | Een geboorte werd geregistreerd: wie de mensen voor de vader nemen, wie hij werkelijk is, wie het kind misschien denkt dat hij zijn vader is. |
| `FatherNamed` (`FatherNamedInfo`) | Een vader werd voor de mensen genoemd. `By`: `Word` (woord van de moeder en toestemming van de man), `HandOver`, `Marriage`, `Mod`. Voor een doodgeboren kind `ChildId` is `null` en `Stillborn` is `true` |
| `ChildHandedOver` (`ChildHandOverInfo`) | Een kind verhuisd naar zijn andere ouder: `FromId`, `ToId`, `FatherNamed` |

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

## 🌍 Acties van de AI in de spelwereld (API 8)

Afdeling `AIInfluenceApi.Embodiment`. Alleen de hoofddraad; de speler is `main_hero` in ids.

> Het systeem is nieuw (AI Influence 8.0) en zal veranderen. Niet hardcoden van de namen van de mogelijkheden en hun velden `Embodiment.GetCapabilities()`.

Hoe het werkt in AI Influence. De tekst van een quest, een wereldgebeurtenis of de uitspraak van een regeerder wordt gelezen door een apart AI-verzoek dat bepaalt wat er in het spel verschijnt. Het resultaat is een gestapeld scenario:

- Wezens (`Beings`) — wie en waarover de tekst spreekt. Ofwel echte van het spel (een spel held, een clan, een koninkrijk, een nederzetting, een schuilplaats, een troepengroep) ofwel die gemaakt van een beschrijving: een troepsgroep op de kaart, een ding in een scène, een persoon, gemarkeerde bewoners van een scène.
- Handelingen (`Runs`, laag `does`) — wat een wezen doet: reizen, patrouilleren, goederen dragen, een leger verzamelen.
- Watches (`Runs`, laag `watch`) — wat het spel moet opmerken: een groep troepen vernietigd, een ding opgehaald, goederen verkocht, een gevangene vrij. Een horloge die in werkelijkheid is gekomen is "de stap is gedaan".
- Feiten (`Facts`) — wat al is gebeurd, lijnen geschreven door de code. Later gebeurtenissen en uitspraken worden erdoor geschreven en personages spreken erdoor.

Een gestuurd scenario leeft terwijl er iets in het gang is, en dan wint het af: echte heren gaan terug naar hun eigen zaken, troepengroepen worden aangesloten bij een garnizoen, dingen worden uit de scène genomen. De feiten blijven op de lijst staan.

Wat het systeem nooit doet, en ook niet het scenario dat je in het stadium hebt: het verklaart geen oorlog of vrede, verandert geen voorspoed, voedsel of loyaliteit van een nederzetting en bepaalt niet het resultaat van een strijd, gevangenschap of dood. De resultaten komen alleen uit het spel.

Of het systeem is ingeschakeld: `Features.WorldActions` (wereldgebeurtenissen, verklaringen en gestage scenario's van add-on modules) en `Features.AdvancedQuests` (quests).

### Lezen

| Bel . | Terugkeer |
|---|---|
| `Embodiment.GetActive()` | georganiseerde scenario's die in gang zijn of aflopen, oudst eerst (`StagingInfo`) |
| `Embodiment.GetAll()` | Het hele dossier, ook de afgeronde: hun feiten worden bewaard |
| `Embodiment.Get(stagingId)` | Eén in fase gestationeerd scenario volgens id (`stage_12`), afgerond of niet |
| `Embodiment.GetBySource(source)` | Actief gestationeerde scenario's van één bron: `quest:<quest id>`, `event:<event id>`, uw `mod:<modId>:<key>`. Een bron kan meerdere hebben: een quest wordt bij elke update opnieuw gelezen |
| `Embodiment.GetOwn(modId, key = null)` | Actieve in fase gestelde scenario's van uw add-on module; met een sleutel — alleen die onder het |
| `Embodiment.GetFor(gameId)` | Actief georganiseerde scenario's waarin deze spelhelde, troepengroep, nederzetting, clan of koninkrijk deelneemt |
| `Embodiment.IsCreatedParty(partyId)` | De troepengroep is gemaakt door een gestapeld scenario en is nog steeds bezig met haar zaken. |
| `Embodiment.IsLedParty(partyId)` | De troepengroep (een echte heer of een gemaakt) wordt nu geleid door een gestapeld scenario: haar orders zijn niet van haar eigen. Laat de AI met rust, of stop het scenario eerst. |
| `Embodiment.GetCapabilities()` | Alles wat de motor kan draaien (`does`) en opmerken (`watch`), met velden en betekenissen |
| `Embodiment.SourceOf(modId, key = null)` | De bron van uw georganiseerde scenario's: `mod:<modId>` of `mod:<modId>:<key>` |

`StagingInfo`: `Id`, `Source`, `SourceKind` (`quest`, `event`, `statement`, `mod`), `SourceId` (id van de zoekopdracht of gebeurtenis; de sleutel van een add-on module), `ModId`, `Key`, `AuthorId`, `What`, `Words` (de tekst zelf), `Beings`, `Runs`, `Facts`, `CreatedDay`, `Closing`, `Done`, `Description` (het in een Engelse lijn gestelde scenario — de manier waarop gebeurtenissen, verklaringen en karakters erover worden verteld). Het is een snapshot: het verandert niet nadat je het hebt gekregen.

`StagedBeingInfo`: `Ref` (een korte naam binnen het gestuurd scenario), `Kind` (`StagedBeingKinds`), `GameId` (de id in het spel; komma gescheiden voor een clan met verschillende troepengroepen; `null` voor een ding en voor bewoners), `Created` (gemaakt door het gestuurde scenario, of echt), `Name`, `Count`, `SettlementId` en `Inside` (waar een ding ligt of bewoners staan), `GoodsItemId` (het spel item een ding wordt in de handen van de speler), `Gone`.

`StagedRunInfo`: `Layer` (`does` / `watch`), `Name` (het vermogen), `Who` (het van een wezen `Ref`), `Label` (het etiket van een horloge), `State` (`waiting`, `running`, `done`, `failed`), `FailReason`, `Fields` (de velden van de vermelding als tekst), `Target` en `Progress` (een horloge: hoeveel eenheden wacht op en hoeveel er gedaan zijn ∙ stukken van een ding, munten, mannen; 1 voor een gewone horloge).

### Weigering en annulering

| Bel . | Wat het doet |
|---|---|
| `Embodiment.Events.Checking` (`StagingCheck`) | Een gestationeerd scenario wordt nu geaccepteerd. De mod of een add-on-module; er is nog niets gemaakt. `check.Refuse("reason")` houdt het allemaal op: de zoektocht, het evenement of de verklaring blijft eenvoudig |
| `Embodiment.Cancel(modId, stagingId)` | Een scenario wordt afgeblazen: de handelingen stoppen, de heren gaan terug naar hun eigen zaken, troepengroepen naar huis lopen, dingen worden verwijderd. De opnames blijven. De zoektocht of het evenement waarvan het scenario dat je hebt geannuleerd, gaat door als gewone tekst. |
| `Embodiment.CancelOwn(modId, key = null)` | Verwijdert de in fase gestelde scenario's van uw add-on module; geeft terug hoeveel |

### Je eigen scenario.

Twee wegen naar binnen. Beide werken terwijl de instelling "AI Acts in the World" is ingeschakeld; als deze later wordt uitgeschakeld, loopt het in fase gestelde scenario net als alle andere af.

Klaar gemaakt, geen AI — `Embodiment.Stage(modId, draft)`. Je noemt wie er is, wat ze doen en waar je op moet letten. De motor controleert het ontwerp zoals het de in fase gestelde scenario's van de AI controleert: het vindt wat echt is, maakt de rest en laat vallen wat het niet kan draaien, met een reden. Returns `StagingResult`: `Id` en `Accepted`, `Problems` (wat is afgevallen en waarom; een gestuurd scenario kan gedeeltelijk worden aanvaard), `Pending` (het ontwerp heeft een nieuwe persoon, wiens karakter de AI eerst schrijft — het resultaat komt als `Accepted` of `NotStaged`).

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

Regels van een ontwerp:

- `Real` is een echt wezen van het spel; dan is niets anders nodig. Zonder `Real` maakt de motor het: `party`, `thing`, `person`, `resident`. Een nederzetting, een clan en een koninkrijk kunnen niet worden gemaakt.
- Woorden in `Looks`, `Goods`, `Carries` zijn eenvoudig Engels: de motor zoekt ze in de eigen catalogi van het spel (truppen, het model van een ding, goederen). Eerst het meest opvallende woord.
- Een groep troepen van een partij die eigen heren heeft (`Of` is een clan-id) wordt uitgevoerd door een echte vrije heer; een nieuwe groep troeven wordt alleen opgezet wanneer er geen is.
- Een ding genaamd een maat van goederen (`Goods`) wordt dat spelstuk in de handen van de speler. Een echt object wordt gebruikt wanneer de scène er al een heeft.
- `Commands = true` (behoeften `AuthorId`): de auteur geeft orders aan zijn eigen volk, zoals een heerser in een verklaring. Alleen zijn volk kan dan bewegen.
- De namen van capaciteiten en velden zijn afkomstig van `GetCapabilities()`. Een veld dat een wezen noemt neemt een `Ref` van dezelfde tekening of een echte id. Elke handeling kan ook `days` (het eindigt na die lange tijd) en `until` (het etiket van een horloge: het eindigt wanneer dat waar wordt). `whom` neemt `caravans`, `villagers`, `bandits`, `lords`, `main_hero`, een clan- of koninkrijks-id, of een `Ref`.
- Wereldgebeurtenissen, verklaringen en de deelnemers weten van uw scenario: zij lezen `What`, `Words` en de feiten.

Uit een tekst, via de AI — `Embodiment.StageText(modId, key, text, authorId = null, what = null, commands = false, knownIds = null)`. Een tekst in elke taal gaat op dezelfde manier als een wereld evenement: de AI bepaalt wat er in het spel verschijnt. Het kost één korte aanvraag (twee wanneer de tekst namen bevat die niet in `knownIds` zijn opgenomen). `true` — de tekst is genomen; hoe het eindigt komt als `Accepted` of `NotStaged` met uw bron.

```csharp
AIInfluenceApi.Embodiment.StageText("my_mod", "rumour_17",
    "They say a gang has turned up near Savent and robs the grain carts.",
    what: "A rumour spread by the mod My Mod", knownIds: new[] { "village_V3_2" });
```

Een feit van je eigen — `Embodiment.AddFact(modId, stagingId, text)`: Een lijn over wat er echt gebeurd is. De personages spreken later uit feiten en de gebeurtenissen worden geschreven van hen, dus zet daar geen plannen of gokken op. Neem het terug met `Embodiment.RemoveFact(modId, stagingId, text)`.

| Gevoegd | Hoe kan ik het terugnemen ? |
|---|---|
| `Embodiment.Stage`, `Embodiment.StageText` | `Embodiment.Cancel(modId, stagingId)` of `Embodiment.CancelOwn(modId, key)` |
| `Embodiment.AddFact` | `Embodiment.RemoveFact(modId, stagingId, text)` |

### Gebeurzen

Ondertekening: `AIInfluenceApi.Embodiment.Events.<Event> += ...`.

| Gebeurt | Wanneer ? |
|---|---|
| `Checking` (`StagingCheck`) | Voordat een gestage scenario wordt geaccepteerd; deze kan worden geweigerd (zie hierboven). `Staging.Id` is nog `null`, identiteiten van te maken wezens zijn nog niet bekend |
| `Accepted` (`StagingInfo`) | Het is een scenario dat is geaccepteerd: zijn wezens bestaan, zijn daden staan in de rij, zijn horloges zijn ingesteld. |
| `NotStaged` (`StagingRefusal`) | Er werd een tekst gelezen en er kwam niets uit: niets om in te zetten, de motor liet het allemaal vallen, een add-on-module weigerde het, of het AI-verzoek mislukte. `Reasons` zijn in het Engels (kan leeg zijn) |
| `FactRecorded` (`StagingFactInfo`) | Er is een feit opgenomen: er is echt iets gebeurd in het spel . |
| `RunEnded` (`StagingRunEvent`) | Een vermelding eindigde: een uurwerk werd waar of een daad werd uitgevoerd (`done`), of het mislukte (`failed`, de reden is in `FailReason`). In het kader van de procedure worden de gegevens van de in de tabel vermelde posten niet één voor één gerapporteerd — `Closed` komt in plaats daarvan |
| `Closed` (`StagingInfo`) | Een gestapeld scenario begon af te winden: op zichzelf, met het einde van zijn zoektocht of gebeurtenis, door de instellingen, of via `Cancel` |
| `Noticed` (`WorldNotice`) | Het spel meldde iets of er een gestuurd scenario ernaar kijkt |

`WorldNotice` is de eigenlijke stroom van de rapporten van het spel waar de horloges werken, verzameld op één plaats: `Kind` (`WorldNoticeKinds`), `HeroId`, `PartyId`, `SettlementId`, `ItemId`, `Amount`, `What`, `Text`.

| `Kind` | Wat is er gebeurd ? |
|---|---|
| `sold`, `bought` | De speler heeft goederen verkocht of gekocht op de markt van een afwikkeling (`ItemId`, `Amount`, `SettlementId`) |
| `given`, `received` | De speler gaf of ontving goud (`ItemId` = `null`) of goederen: een spelheld, een troepengroep, een nederzetting, een inwoner |
| `prisoners_handed`, `recruited` | De speler gaf gevangenen of rekruteerde mannen over in een nederzetting (`Amount`) |
| `tournament_won`, `entered` | De speler won een toernooi; nam een afspraak in |
| `captured`, `freed`, `died` | Een spelhelde werd gevangen genomen, is weer vrij (hoe — in `Text`), stierf |
| `built`, `cleared` | Een gebouw werd afgerond in een stad (`What`); een schuilplaats voor buitensporigen werd vrijgemaakt |
| `talked`, `settled` | De speler sprak met een inwoner die werd gemarkeerd voor een zaak; iemand deed wat een zaak van hen vroeg |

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

## 🔔 Gebeurtenissen

Handlers lopen op de hoofddraad (met uitzondering van `ReplyReceived` en `DiplomacyChecking`, zie hieronder). Een uitzondering in één handleiding heeft geen invloed op de anderen of op de mod (het wordt geregistreerd, eerst 3 keer).

| Gebeurt | Wanneer ? |
|---|---|
| `Events.NpcSpoke` (`NpcLine`) | Een NPC lijn werd geleverd: een dialoogvenster of een scenencirkel (inclusief NPCs onderling praten). |
| `Events.PlayerSpoke` (`PlayerLine`) | De speler zei iets tegen NPCs in het raam of in een cirkel. |
| `Events.WorldEventAdded` (`WorldEventInfo`) | Een wereld evenement werd toegevoegd (door de mod of een add-on module). |
| `Events.ReplyReceived` (`NpcReply`) **(API 2)** | Het antwoord van het model is aangekomen, zijn acties zijn nog niet gelezen; de commandolijst kan worden bewerkt. Niet de belangrijkste draad. |
| `Events.NpcLineApplied` (`NpcLine`) **(API 2)** | De effecten van een lijn worden toegepast: relaties, overdrachten, beslissingen, ingebouwde en add-on modulacties. |
| `Events.IntimacyHappened` (`IntimacyInfo`) **(API 2)** | Een intieme interactie van de speler met een NPC vond plaats; de conceptie is al beslist (romance geschreven). Twee NPC’s samen genereren geen gebeurtenis. Leg hun ontmoeting zelf vast in het logboek met `Family.NoteIntimacy`. In het dialoogvenster komt het na de add-on-module-acties van de lijn en vóór `NpcLineApplied`. |
| `Events.MarriageHappened` (`MarriageInfo`) **(API 2)** | AI Influence Hij trouwde met twee helden. |
| `Events.RequestStarted` / `Events.RequestFinished` (`AiRequestInfo`) **(API 2)** | Een tekstverzoek aan de AI werd gestuurd / beëindigd: praatlijnen, wereldgebeurtenissen, verklaringen, brieven, uitspraken en de rest. |
| `Events.HeroDied` (`DeathInfo`) **(API 2)** | Een spelhelde is gestorven. |
| `Events.BecameHero` (`PromotionInfo`) **(API 2)** | Een inwoner of een soldaat werd een spelheld: hun id veranderde van `scene_agent_N` naar een spelhelde id. |
| `Events.StatementMade` (`KingdomStatementInfo`) **(API 2)** | Een heerser maakte een publieke verklaring. |
| `Events.DiplomacyChecking` (`DiplomacyActionInfo`) **(API 2)** | De AI van een heerser is op het punt een diplomatieke actie te ondernemen; ingesteld `Cancel = true` om het te stoppen. **Misschien is het niet de belangrijkste vraag**: besluit uit eigen gegevens. |
| `Events.DiplomacyTaken` (`DiplomacyActionInfo`) **(API 2)** | De AI van een heerser nam een diplomatieke actie. |
| `Events.LawsChanged` (`LawChangeInfo`) **(API 2)** | Een heerser AI veranderde de wetten van een koninkrijk. |
| `Events.LetterDelivered` (`LetterInfo`) **(API 2)** | Een brief van een NPC bereikte de speler. |
| `Events.DiseaseAppeared` (`DiseaseInfo`) **(API 2)** | Een ziekte verscheen; `Origin`: `event` (een uitbraak van een wereld evenement), `seasonal`, `spread` (gevoerd naar een nieuwe plaats), `mod`. |
| `Events.HeroFellIll` / `Events.HeroRecovered` (`HeroDiseaseChange`) **(API 2)** | Een spel held werd ziek / hersteld. Een dood aan ziekte komt als `HeroDied` met `Kind = "Disease"`. |
| `Events.QuarantineChanged` (`QuarantineInfo`) **(API 2)** | Een quarantaine werd ingesteld, opgeheven of uitgeput (`Quarantined`, `EndDay`). |
| `Events.HerbsBought` (`HerbPurchaseInfo`) **(API 4)** | Iemand kocht kruiden: de speler of een AI-spelhelde, een heer, een opmerkelijke of een hoofdman voor zijn dorpelingen (`ByAi`), voor bescherming of een cursus (`Purpose`: `protection`/`treatment`), waar, wat, hoeveel bundels (afgerond voor troepen) en voor hoeveel, wie wordt behandeld (`PatientId`). Een karavaan die uit haar portemonnee betaalt, neemt er geen mee. |
| `Events.TreatmentStarted` (`TreatmentStartInfo`) **(API 4)** | Een cursus begon: een spelheld of de troepen/gevangenen van een troepengroep, waar, zorg of kruid, genezing of alleen houden (`HoldsOnly`), dagen, prijs, wie het begon (`Origin`: `player`, `ai`, `mod`). |
| `Events.HospitalLevelChanged` (`HospitalLevelInfo`) **(API 4)** | Een ziekenhuis of ziekenhuis veranderde zijn niveau: opgebouwd, beschadigd tijdens een belegering, ingesteld door een mod. |
| `Events.HerbsRanOut` (`HerbShortageInfo`) **(API 4)** | Een plek die een kruid heeft opgebruikt: minder dan 0,2 bundel over, niet eens de koers van een soldaat. Voor gewone kruiden (`Strength` 1) is er geen ziekenhuisbehandeling totdat er nieuwe komen. |

`NpcLine`: `SpeakerId` (game hero id; voor een inwoner — `scene_agent_N`), `SpeakerName`, `SpeakerIsHero`, `Text`, `AddressedId`, `ListenerHeroIds`, `Place` (`DialogueWindow` / `SceneCircle`), `PlayerPresent`, `SettlementId`, `Actions` (de aanvaarde acties van de lijn als commando's, bijvoorbeeld `attack:main_hero`, `mod:` inbegrepen).

`PlayerLine`: `Text`, `AddressedId`, `ListenerHeroIds`, `Place`, `SettlementId`.

`IntimacyInfo`: `NpcId`, `PartnerId` (de speler is `main_hero`), `Conceived` (of een zwangerschap is begonnen), `MotherId`, `FatherId` (`null` voor een par van hetzelfde geslacht), `SettlementId` (waar de speler is; `null` op de kaart), (API 6) `Id` (elke interactie eigen, ook twee van één paar op één dag; hetzelfde in elke handler), `Day` (campagne tijd in dagen, met de fractie).

`MarriageInfo`: `FirstId`, `SecondId`, `PlayerInvolved`.

`AiRequestInfo`: `Id` (hetzelfde aan het begin en aan het einde), `Kind` (`dialogue` — een praatlijn, anders de taaknaam: `dynamic_event_generation`, `npc_letter_response`, `settlement_verdict`...; `raw` — onnamed), `Subject` (voor `dialogue`: de naam van de spreker), `Success`, `Seconds`, `ReplyText` (het ruwe antwoord van het model; alleen in `RequestFinished` en alleen op succes). De AI-opdracht zelf wordt nooit uitgebracht. Beelden, video's en spraakverzoeken zijn niet opgenomen.

`DeathInfo`: `HeroId`, `Kind` (`OldAge`, `Childbirth`, `Disease`, `Battle`, `Execution`, `Murder`, `Roleplay`...), `KillerId` (de moordenaar zoals de mensen het kennen; een verborgen moordenaar wordt niet onthuld), `SettlementId`, `WasRuler`, `CampaignDay`.

`PromotionInfo`: `OldId`, `HeroId`, `Name`, `SettlementId`.

`DiplomacyActionInfo`: `Action` (`DeclareWar`, `ProposePeace`, `AcceptPeace`, `ProposeAlliance`, `DemandTribute`, `ExpelClan`, `GrantFief`…), `KingdomId`, `TargetKingdomId`, `TargetClanId`, `SettlementId`, `Reason`, `Cancel`.

`LawChangeInfo`: `KingdomId`, `Changes` (`Kind`, `LawId`, `Name`). `LetterInfo`: `FromId`, `Text`.

Reihenfolge van gebeurtenissen voor één lijn. `RequestStarted` → `RequestFinished` → `ReplyReceived` → `NpcSpoke` → `NpcLineApplied`. In het dialoogvenster `NpcSpoke` komt het effect van de lijn voor en `NpcLineApplied` na. Een bruiloft of een ruzie die begint wanneer het raam dicht is, gebeurt nog later: voor een bruiloft is er `MarriageHappened`. In cirkels `NpcSpoke` en `NpcLineApplied` komen de een na de ander, beide na de effecten.

"Wait voor antwoord": opstart `RequestStarted`, stop `RequestFinished` met hetzelfde `Id`.

---

## ⚠️ Regels

- **`modId` — 1–60 letters**: Latijnse letters, cijfers, `_ . -`. Hetzelfde bij elke oproep van je mod. `AIInfluenceApi.UnregisterAll(modId)` verwijdert alles van jou (regels, functies, acties, wachtrij, wereldgegevens, id resolver, letters block) behalve event-abonnementen.
- U kunt zich te allen tijde registreren, met inbegrip van in `OnSubModuleLoad` voor een campagne. Data-oproepen (`Npcs`, `World`, `Scene`) hebben een campagne nodig. De inschrijvingen zijn voor de gehele spelperiode van kracht; de inschrijving met dezelfde naam vervangt de oude.
- Evenementen zijn gewoon C# `event`s. Subscribe eens (bv. in `OnSubModuleLoad`). Met `+=` in `OnSessionLaunched` loopt de handelaar twee keer na een tweede campagnebelasting; `UnregisterAll` verwijdert geen abonnementen.
- Acties worden aangeboden in twee soorten gesprekken: `Conversation` (de speler neemt deel) en `Background` (NPCs praten onder elkaar in een scène, de speler is niet in de buurt). Een actie over de speler checks `turn.PlayerPresent` in `IsAvailable`. Brieven en gesprekken op afstand krijgen geen acties; notities en draaiende context gaan naar alle soorten (zie `turn.Kind`).
- Niet plaatsen `AIInfluence.Modding.dll` in de map van je mod (`Private = false`). Een tweede geladen kopie heeft haar eigen lege opslagplaats: niets bereikt de AI-prompt, zonder fouten.
- AI promptfuncties (`RegisterCharacterNotes`, `RegisterTurnContext`, `IsAvailable`) en id-resolvers kunnen worden uitgeschakeld van de hoofddraad. Alleen lezen, snel, geen spelveranderingen. Een uitzondering in deze teksten laat de tekst gewoon buiten en wordt opgeslagen.
- Schrijf AI-opdrachtstekst in het Engels, net als de rest van de AI-oproep van AI Influence: de AI reageert op zichzelf in de taal van het spel.
- Lijnbrekingen zijn verenigd met `\n`. AI-prompt-tekst (wereldregels, karakternotities, draaicontext, strijdregels en notities) wordt nooit gesneden, noch zijn er korte velden (beschrijvingen, redenen, lokale nieuws en dergelijke): geen tekstlengte is nergens beperkt. Hou het kort en lang tekst kost de speler tijd en geld.
- In het mod log (`logs/mod_log.txt`) wordt alles met betrekking tot API getagged `[MOD_API]`.

---

## 🧪 Korte test in het spel

1. Registreer een wereldregering en start een campagne.
2. Vraag iemand NPC over wat de regel zegt — ze moeten het weten als deel van de wereld.
3. Abonneer op `Events.NpcSpoke` en laat `line.Text` zien met `InformationManager.DisplayMessage` — een bericht verschijnt bij elke rij.

---

## 📜 Wijzigingsgeschiedenis van de API

Eerst het nieuwste. Het getal in parenthèse is `AIInfluenceApi.Version`.

API 9 · Quest levenscyclus- en progressie-evenementen, deelnemercontroles, bewegings-, vracht- en runtimeversiecontroles.

**AI Influence 8.0.1 (API 8)**
- "AI Acts in the World" sectie `AIInfluenceApi.Embodiment` (eerste versie): het lezen van gestuurd scenario's, gebeurtenissen (`Accepted`, `NotStaged`, `FactRecorded`, `RunEnded`, `Closed`), de rapporten van het spel als één stream (`Noticed`), weigeren (`Checking`) en annuleren (`Cancel`), een gestuurd scenario van uw eigen uit een klaar ontwerp (`Stage`) of uit een tekst via de AI (`StageText`), feiten van uw eigen.
- `Features.WorldActions`, `Features.AdvancedQuests`.

**AI Influence 7.1.4 (API 7)**
- API - De versie is onveranderd. Alle tekstlengtelimits in de API zijn verdwenen. De 300-tekens-cap per opdracht (`Actions.QueueForNextReply` en de laatste opdrachtlijst van een antwoord na `ReplyReceived`): voorheen werd een lang opdracht (bijvoorbeeld met een lang `reason`) stilletjes geheel afgeworpen. Geschiedenisbrieven, beschrijvingen van spelhelden, brieven, ontmoetingsredenen, stemmingen, lokale nieuws en gebeurtenissen, ziekten, de lijnen en acties van de speler in een scène, woorden aan een kapitein en slagredenen, actie- en volgordebeschrijvingen worden niet langer gesneden. `Actions.Register` niet meer op een lange `Description`/`Usage` werpt, noch `World.SetDefaultData` op gegevens van meer dan 200000 chars. Naam en `modId` formaten zijn onveranderd.

**AI Influence 7.1.3 (API 7)**
- `Npcs.Initialize(modId, heroId)` — creëer de gegevens van een spelhelde AI Influence wanneer de add-on-module het nodig heeft, zonder te wachten tot de spelhelde de speler nadert.

**AI Influence 7.1.2 (API 6)**
- De versie API is niet veranderd (nog `6`): er zijn geen nieuwe leden, alleen het gedrag van bestaande leden is veranderd.
- De lengte limieten op AI-prompt-tekst van add-on-modules zijn verdwenen: `Prompt.SetWorldRules` (was 3000 chars), `Prompt.RegisterCharacterNotes` en `Prompt.RegisterTurnContext` (was 1500), `Battle.SetRules` (was 3000) en `Battle.SetCommanderNote` (was 1500). De tekst is niet meer gesneden. Elke NPC krijgt de wereldregels in elk verzoek, dus lange tekst kost de speler tijd en geld: houd het kort.
- De grenzen op korte velden (beschrijvingen, redenen, lokale nieuwsberichten, beschrijving van de held van het spel, letters en dergelijke) zijn onveranderd.

**AI Influence 7.1.1 (API 6)**
- Slag: bevelvoerende troepen, de `AIInfluenceApi.Battle` sectie.
- Geborenen en ouderschap.
- `Npcs.RequestMeeting` met een weigeringsgrondslag (`MeetingRefusal`), `Npcs.HideDialogStats`.
- `IntimacyInfo`: `Id` en `Day`.

**AI Influence 7.1.0 (API 5)**
- `NpcBond.Escalation` De mod heeft geen escalatie meer.
- Het model selecteert add-on moduleacties in het veld `mod` van het formulier `deeds`.

**AI Influence 7.0.5 (API 4)**
- Ziekenhuizen, kruiden en behandeling: `Hospitals`, cursussen en bescherming in `Diseases`.
- Evenementen `HerbsBought`, `TreatmentStarted`, `HospitalLevelChanged`, `HerbsRanOut`.

**AI Influence 7.0.3 (API 3)**
- Brieven: `Npcs.SetAllowsLetters`, `Npcs.BlockLetters`, `NpcKnowledge.AllowsLetters`.

**API 2**
- Alles gemarkeerd (API 2) in de tekst: relaties en stemming, het schrijven van vertrouwen, romantiek en de beschrijving van een spelhelde, ontmoetingen en brieven van een spelheld, wereldgelegenheden en lokale nieuws, wereldgegevens voor conversie, de scène, ziekten, het bewerken van de acties van een antwoord, de meeste gebeurtenissen.
- Charakter notities verplaatst na de gespreksgeschiedenis: ze raken de cache niet meer aan.

**API 1 (AI Influence 7.0)**
- Eerste versie: lezen NPC en wereldgegevens, wereldregels, karakternotities, draaicontext, eigen acties, lijngebeurtenissen.


## Signaturen en gegevenstypen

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
