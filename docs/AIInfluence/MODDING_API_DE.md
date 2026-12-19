# 🧩 AI Influence · API 9

[Русский](MODDING_API.md) · [English](MODDING_API_EN.md) · [简体中文](MODDING_API_ZH.md) · [Deutsch](MODDING_API_DE.md) · [Français](MODDING_API_FR.md) · [Italiano](MODDING_API_IT.md) · [Español](MODDING_API_ES.md) · [Português do Brasil](MODDING_API_PT.md) · [日本語](MODDING_API_JA.md) · [한국어](MODDING_API_KO.md) · [Türkçe](MODDING_API_TR.md) · [Polski](MODDING_API_PL.md) · [Українська](MODDING_API_UK.md) · [Nederlands](MODDING_API_NL.md) · [العربية](MODDING_API_AR.md) · [हिन्दी](MODDING_API_HI.md) · [Bahasa Indonesia](MODDING_API_ID.md) · [Tiếng Việt](MODDING_API_VI.md) · [ไทย](MODDING_API_TH.md) · [繁體中文](MODDING_API_ZH_TW.md)


Über die API von AI Influence können andere Mods auf Persönlichkeit, Erinnerungen, Beziehungen und Wissen der NPCs sowie auf Weltereignisse und Dialoge zugreifen. Submods können Weltregeln, Figureninformationen, Situationen und Aktionen ergänzen, Aktionen in Antworten ändern und NPCs einen Anlass geben, den Spieler anzusprechen oder ihm zu schreiben. Die zusätzlichen Texte werden so eingefügt, dass der Prompt-Cache des Anbieters erhalten bleibt.

Backends (Player2, OpenRouter, usw.), Schlüssel und die Anfragen selbst sind nicht Teil der API.

---

## 📦 Einrichtung

1. Referenz `Modules/AIInfluence/bin/Win64_Shipping_Client/AIInfluence.Modding.dll` in Ihrem Projekt. Sie müssen den DLL nicht in Ihr Mod kopieren: AI Influence lädt ihn.
2. In deinem Mod `SubModule.xml`:

```xml
<DependedModules>
  <DependedModule Id="AIInfluence" />
</DependedModules>
```

3. Namespace `AIInfluence.Modding`, Eintrittspunkt — die statische Klasse `AIInfluenceApi`.

`AIInfluence.Modding.dll` ist nicht verschleiert und hat keine Spielreferenzen: Sie können es in jedem Dekompiler öffnen und ohne Bannerlord darauf aufbauen. `AIInfluence.dll` Sie ist selbst geschützt, sie wird nicht direkt verwiesen oder ihre Arten durch Reflexion genannt: Namen ändern sich von Bau zu Bau.

Vertragsversion: `AIInfluenceApi.Version` (jetzt `9`). Neue Mitglieder werden nur hinzugefügt. Die Ausnahme ist 7.1.0 (API 5): `NpcBond.Escalation` wurde entfernt (das Model hat keine Eskalation mehr), und das Modell wählt Add-on-Modul-Aktionen im Feld `mod` des Formulars `deeds` (siehe Abschnitt 4). Alles Neue in Version 2 ist unten (API 2) gekennzeichnet, in Version 3 (AI Influence 7.0.3) (API 3), in Version 4 (AI Influence 7.0.5) (API 4).

---

## API 9 · Quests, Bewegung in Szenen und Konvois

Rufen Sie nach dem Laden einer Kampagne auf API im Spielthread an. Hinweis auf die DLL mit AI Influence. verschifft. Bei einer Baugründung API 9 überprüfen `AIInfluenceApi.RuntimeVersion` und `IsReady`. Wenn Sie ältere Installationen unterstützen, überprüfen Sie `typeof(AIInfluenceApi).GetNestedType("Quests") != null` bevor Sie eine separate Methode einfügen, die auf API 9 Arten verweist. Der Kompilator enthält die Konstante `Version`.

### AIInfluenceApi.Quests

Die API funktioniert mit aktiven AI Influence Quests, einschließlich derer, die von anderen Mods erstellt wurden. Speichere die von `CreateQuest` zurückgegebene ID. Eine gültige `modId` identifiziert den Anrufer und verleiht kein ausschließliches Eigentum an einer Suche. Verwende 1–60 ASCII-Zeichen aus Buchstaben, Ziffern, Punkten, Unterstrichen oder Bindestrichen. Bei ungültigen Kennungen wird eine Ausnahme vom Typ `ArgumentException` ausgelöst.

| Aufruf | Verhalten |
|---|---|
| `CreateQuest(modId, draft)` | Erfordert `Features.AdvancedQuests`, einen lebenden NPC als Auftraggeber, einen Titel und eine Beschreibung. Die optionalen IDs der Zielpersonen und des Empfängers des Abschlussberichts müssen lebenden NPCs gehören. Belohnung: 0–50000. Ziele haben einzigartige Kennzeichen und positive Ziele. Gibt eine ID oder null zurück. |
| `GetActiveQuests()`, `GetQuest(id)` | Ein Snapshot von aktiven Quests oder ein einziger Snapshot. Leere Liste oder Null, wenn nicht verfügbar. Der Schnappschuss enthält die Beschreibung und die Zähler, nicht das gesamte Tagebuch. |
| `UpdateQuest(modId, id, message)` | Fügt ein Tagebuch ein. Erstellung und Text-Updates verwenden die bestehende Quest-Pipeline und können ein KI-Szenario anfordern. |
| `SetQuestProgress(modId, id, label, current)` | Setzt den absoluten Wert eines benannten Ziels von Null über sein Ziel. Das Ziel zu erreichen, ist nicht die Absicht. |
| `CompleteQuest`, `FailQuest` | Verwenden Sie das übliche Ergebnis der Suche. Pass-Mod-Id, Quest-Id und ein optionaler Grund. Erfolg füllt die restlichen Zähler. |
| `CancelQuest`, `RemoveQuest` | Beenden Sie eine aktive Suche über die Stornierung Bannerlord und schließen Sie ihre verknüpften inszenierten Szenarien. Das Ergebnis in der Geschichte des Spenders aufgezeichnet. Entfernen Sie diese Eingabe. Weder löscht das Spielbuch noch ältere Spare. |

Eine abgelehnte Änderung wird zurückgegeben `false`. Abonnieren Sie `QuestChanged` für `created`, `updated`, `progress`, `completed`, `failed`, `timed_out`, `cancelled` und `removed`. `QuestProgressChanged` nur Änderungen an einem Zähler trägt. Lesen `change.Quest.Goals` und `change.Label`. Quest schreibt während dieser Rückrufe abgelehnt. Planen Sie weitere Änderungen für eine spätere Spielzeit. Abmelden Sie sich mit demselben Delegierten. Verfolgen Sie mit `Embodiment.GetBySource("quest:" + id)`. verknüpfte inszenierte Szenarien.

### AIInfluenceApi.Embodiment

Für ein von Ihrem Mod erstelltes inszeniertes Szenario verwenden Sie seine `Id` und die lokale `BeingDraft.Ref`. Überprüfen `Pending`, `Accepted` und `Problems` vor der Ausstellung von Befehlen. Ein Entwurf kann teilweise angenommen werden. Die inszenierte Szenario-ID getrennt von der Quest-ID festhalten. Das Beispiel erzeugt zwei unabhängige Aufzeichnungen. Rufen Sie `RecordDelivery` erst nach Überprüfung der gelieferten Menge.

| Aufruf | Verhalten |
|---|---|
| `Redirect(modId, id, reference, settlementId)` | Ändert den Bestimmungsort der ersten offenen Standortordnung und die entsprechenden Ankunftsuhren. Geben Sie mir eine tatsächliche Siedlungsanweisung. |
| `SetOrder(modId, id, reference, order, settlementId)` | Ersetzt die aktuelle Standortordnung beim nächsten Tick. Unterstützte Aufträge sind `go_to`, `stay`, `patrol`, `defend`, `deliver`. Ein Fußgänger unterstützt die ersten beiden. Die Lieferung erfordert Fracht. |
| `SetCargo(modId, id, reference, itemId, amount)` | Es setzt einen Handel mit Gütern oder Lebensmitteln auf eine absolute Menge. Verwenden Sie eine Spiel-Id. Ein einziger Konvoi muss in einer Siedlung mit genügend Bewahrung sein. Zero gibt die Ware zurück. `Cargo` ist das aufgezeichnete Manifest, können tatsächliche Waren verbraucht werden. |
| `RemoveBeing(modId, id, reference)` | Stoppt die Schritte des Teilnehmers. Szenenobjekte und Resident-Marker verlassen das inszenierte Szenario. Permanente Helden überleben. Erstellte Truppengruppen können `Returning` vor `Gone` sein. Keine Löschung eines Kampagnenspielhelden. |
| `MoveNpc(modId, heroId, x, y, z)`, `StopNpc(modId, heroId)` | Verwenden Sie einen gegenwärtigen, verfügbaren KI-Spielhelden und einen erreichbaren Punkt in der aktuellen Siedlungsszene. Koordinaten sind Szenenkoordinaten. Der Spaziergang endet mit der Ankunft, Unterbrechung, Reinigung oder nach 120 Sekunden. Nur der Anrufer kann seinen Lauf stoppen. |

Ein richtiges Ergebnis bedeutet, dass der Befehl angenommen wurde. Für die tatsächlichen Ergebnisse überprüfen `Events.RunEnded` mit `Run.State == "done"` und den Beobachtungsnamen `arrives`, `destroyed`, `captured` oder `dies`. In den allgemeinen Mitteilungen wird `Events.Noticed` mit `captured` oder `died` verwendet. Das Löschen eines inszenierten Szenarios allein lässt seine Suche aktiv. Ein Eintritt in eine Weltzeitschrift wird separat über `World.PublishEvent` und `World.RemoveEvent` verwaltet.

### Beispiel C#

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

## ⚡ Kurzbeispiel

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

## 📖 Wissen der KI abfragen

Eine Kampagne muss laufen: Überprüfen `AIInfluenceApi.IsReady`, sonst werden die Anrufe abgeworfen `InvalidOperationException`. Ein Anruf vom Haupthread des Spiels. Alles wird als Kopie zurückgegeben, wenn man es ändert, geht es dem Mod nichts an.

| Aufruf | Rückkehr |
|---|---|
| `Npcs.Get(heroId)` | Der Spieler des Spiels `NpcKnowledge` oder `null` wenn AI Influence noch keine Daten für sie hat (niemand hat mit ihnen gesprochen, kein Wissen wurde erstellt). |
| `Npcs.GetRelations(heroId)` **(API 2)** | `NpcRelations`: Das Vertrauen und die Romantik des Helden gegenüber allen, mit denen sie zu tun hatten, und ihre Stimmung mit ihren Ursachen. `null` wenn es keine Daten gibt. |
| `Npcs.GetKnownWorldEvents(heroId)` | Weltereignisse, von denen dieser Held weiß, am nächsten. **Die gleiche Auswahl wie in ihrem KI-Problem**: Wichtigkeit 1–4, Königreich, Entfernung, Aussagen der Herrscher. |
| `World.GetEvents(includeExpired)` | Alle Weltveranstaltungen (die Zeitschrift World Events). |
| `World.GetRecentStatements(count)` | Die jüngsten Aussagen der Herrscher, die neuesten zuerst. |
| `World.GetKingdomLaws(kingdomId)` **(API 2)** | Gesetze, die ein KI-Herrscher im Königreich erlassen hat, sind in Kraft (`KingdomLawInfo`: `Id`, `KingdomId`, `Name`, `Description`). |
| `World.GetSettlementDiseases(settlementId)` **(API 2)** | Krankheiten in einer Siedlung (`SettlementDiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity`, `Quarantined`). |
| `AIInfluenceApi.Features` **(API 2)** | Welche Systeme der Spieler hat: `Enabled` (die Mod), `Diplomacy`, `Diseases`, `WorldEvents`, `Voice`. Ohne AI Influence — alle `false`. |
| `AIInfluenceApi.ModVersion` | AI Influence Version, z.B. `"7.0.0"`. |

`NpcKnowledge` Felder:

- Charakter (leer, bis die KI sie erstellt ]] normalerweise nach dem ersten Gespräch): `Personality`, `Backstory`, `SpeechQuirks`, `CognitiveStyle`, `Drives`, `Values`, `SocialBehavior`, `Religion`, `Naivety`, `Reputation`, `PersonalSecret` (das eigene Geheimnis des Charakters), `SampleLines`, `CharacterDescription` (Beschreibung aus dem Content Editor oder einem Add-on-Modul).
- **Briefe (API 3)**: `AllowsLetters` — ob der Spielheld selbstständig an den Spieler schreibt (das Inhaltseditor-Fenster "Sendet die Spielerbriefe"; der Spielhelt kann es auch im Gespräch ändern).
- **Archetypen und Zifferblätter**: `Archetypes` (Archetypen-IDs von `archetypes.json`), `Morality`, `Profanity`, `Piety`, `Voice`.
- **Kenntnisse**: `KnownInformation` und `KnownSecrets` — Listen von `KnownFact` (`Id`, `Text` — wie die KI es liest, `Category` — Informationskategorie oder geheime Zugriffsniveau).
- **Gedächtnis**: `ConversationHistory` — die gespeicherte Gesprächsgeschichte genau so, wie sie in den KI-Anruf geht (Linien, überhöre Rede, `[System: …]` und `[Event: …]` Notizen); `Memories` — Memory Book Seiten; `RecentEvents` — Kampagnenereignisse, die der Spielheld bemerkt hat; `HeardWorldEventIds` — Ids von Weltereignissen, die sie gehört haben.
- **Andere**: `IsSick`, `Diseases`, `LastConversationDay` (Kampagnentag des letzten Vortrags, `-1` — nie).

`NpcRelations` **(API 2)**: `HeroId`, `Bonds` (Liste von `NpcBond`), `With(id)` — die Bindung zu einer Person, `Mood` und `MoodReason` (kurze Zusammenfassung: `calm`, `grieving`, `mixed: proud and grieving`), `MoodCauses` (`Feeling`, `Reason`, `Lifts` — erhöht die Stimmung oder wiegt darauf, `Strength` 1–3, `StartDay`, `Days`).

`NpcBond`: `WithId` (der Spieler ist `main_hero`), `Trust` (0–1), `Interactions`, `LastTalkDay`, `ClaimedName` (der Name dieser Person), `Romance` (0–100), `LastRomanceDay`, `LastIntimateDay`.

`WorldEventInfo`: `Id`, `Type`, `Title`, `Description`, `Importance` (1–4), `CreatedDay`, `ExpiresDay`, `IsExpired`, `PlayerInvolved`, `KingdomIds`, `HeroIds`, `SettlementIds`, `Updates` (wie sich das Ereignis entwickelte), `Statements` (Behauptungen der Regierungschefs darüber).

---

## ✍️ Daten ändern

Hauptthread, Kampagne läuft.

**NPCs**

| Aufruf | Was es tut |
|---|---|
| `Npcs.Initialize(modId, heroId)` **(API 7)** | Erstellt die AI Influence Daten des Spielheldes (ihre JSON Datei) gerade jetzt — auf die gleiche Weise, wie das Mod selbst tut, wenn der Spielheld in die Nähe des Spielers kommt (Klanmitglieder, nahegelegene Truppengruppen und Armeen): die Aufzeichnung des Spielhelden, die Informationen und Geheimnisse, die sie kennen, die gespeicherte Datei. Danach `Npcs.Get` kehrt der Spielheld zurück, und die Methoden, die "Daten für den Spielheld" (`AddHistoryNote`, `AdjustTrust` und andere) benötigen, funktionieren. Ein Spielheld, der bereits Daten hat, bleibt wie er ist. Die KI schreibt die Charakterexte in der ersten Rede, wie üblich. `false` — Es gibt keinen so lebenden Spielhelden, oder es ist der Spieler. Der Haupthread. |
| `Npcs.AddHistoryNote(modId, heroId, text)` | Befindet sich `[Event: text]` am Ende der Geschichte des Helden des Spiels. Der Held des Spiels wird sich das in jedem späteren Gespräch erinnern. `false` Wenn es noch keine Daten für den Spielhelden gibt. |
| `Npcs.AdjustTrust(modId, heroId, withId, delta)` **(API 2)** | Ändert das Vertrauen des Spielhelds in eine Person (Ergebnis innerhalb von 0–1; der Spieler ist `main_hero`). Gibt den neuen Wert zurück oder `null`. |
| `Npcs.AdjustRomance(modId, heroId, withId, delta)` **(API 2)** | Ändert das Romanze-Niveau des Spielerhelden gegenüber einer Person (0–100). Gibt den neuen Wert zurück oder `null`. |
| `Npcs.AddMood(modId, heroId, mood)` **(API 2)** | Gibt dem Spielhelden eine Ursache für die Stimmung (`MoodDraft`: `Feeling` — ein oder zwei Wörter auf Englisch, `Reason`, `Lifts`, `Strength` 1–3, `Days` 0.25–30). Es verblasst nach `Days` Tagen; ein Spielheld hält höchstens fünf Ursachen, die schwächsten gehen zuerst. |
| `Npcs.SetCharacterDescription(modId, heroId, text)` **(API 2)** | Die Beschreibung des Helden des Spiels — das gleiche Feld, das der Content Editor schreibt; die KI baut und hält den Charakter um sich herum. Für kanonische Charaktere Ihrer Einstellung. Erstellt die Daten des Spielfelds, wenn es noch keine gibt. |
| `Npcs.GrantInformation(modId, heroId, infoId)` **(API 2)** | Der Spielheld lernt einen Eintrag von `world_info.json` durch id. `false` wenn es keinen solchen Eintritt gibt. |
| `Npcs.GrantSecret(modId, heroId, secretId)` **(API 2)** | Der Spielheld lernt ein Geheimnis von `world_secrets.json` durch id. |
| `Npcs.RegisterIdResolver(modId, oldId => newId)` **(API 2)** | Für Mods, die Helden umbenennen oder ersetzen: Wenn das Modell eine Identität benennt, die das Spiel nicht mehr kennt, AI Influence fordert es Sie nach der aktuellen Identität (wiedergabe `null` wenn Sie sie nicht kennen). Aufruf aus jedem Thread: Suchen Sie es nur in Ihren eigenen Daten, schnell. |
| `Npcs.RequestMeeting(modId, heroId, reason)` **(API 2)** | Der Held sucht den Spieler aus Ihrem Grund: kommt, um zu sprechen, wenn in der Nähe, sonst sendet er einen Boten wie AI Influence- Das eigene NPC Initiative. Der Grund (englisch) wird dem Spielhelden nur in diesem Gespräch erzählt. `false` wenn der Held des Spiels nicht kann (tot, Gefangener, eine weitere Anfrage wartet). (API 6) Die Überlastung `RequestMeeting(modId, heroId, reason, out MeetingRefusal refusal)` sagt, warum: `None` (aufgenommen), `NoHero` (kein solcher Spielheld oder der Spieler), `Dead` `Prisoner`, `PlayerUnreachable` (der Spieler ist ein Gefangener und der Botschafter dieses Spielhelds konnte sie bereits nicht finden), `Busy` (ein anderer Spielheld — jeder — ist bereits auf dem Weg zum Spieler oder wartet auf die Eröffnung des Gesprächs; es geht vorbei, fragen Sie später), `NoReason` (leer Grund). |
| `Npcs.HideDialogStats(modId, heroId, hidden = true)` **(API 6)** | Verbirgt (oder zeigt erneut `hidden = false`) die Beziehung / Vertrauen / Romantik Messgeräte neben dem Namen des Helden dieses Spiels im Gesprächsfenster für ein Mod, das sein eigenes Panel für seine Helden zeigt. Versteckt, während mindestens ein Mod es versteckt. Nicht gespeichert — Setzen Sie es nach dem Laden wieder. `Npcs.AreDialogStatsHidden(heroId)` sagt, ob es jetzt versteckt ist. Jeder Faden. |
| `Npcs.SendLetter(modId, heroId, text, delayHours)` **(API 2)** | Ein Brief mit Ihrem Text vom Spielheld erreicht den Spieler nach `delayHours` Stunden (0–240). Der Held erinnert sich daran, es geschrieben zu haben. |
| `Npcs.SetAllowsLetters(modId, heroId, allow)` **(API 3)** | Dreht die eigenen Briefe des Helden des Spiels an oder aus dem Spieler — das gleiche "Sendet die Spielerbriefe" Feld wie im Content Editor (`NpcKnowledge.AllowsLetters`). Ich hab's in der Rettung gehalten. Der Helden des Spiels kann es in einem späteren Vortrag ändern ("schreiben Sie mir" / "Hören Sie auf zu schreiben"). Auf bedeutet der Spielheld *may* schreiben; wie oft ist es bis zu den NPC Initiativ-Einstellungen (und der Spielhelt braucht mehrere Gespräche mit dem Spieler). Es berührt keine Briefe, die bereits unterwegs sind, antwortet auf die Briefe des Spielers, Helden in der Truppengruppe oder Armee des Spielers (sie kommen persönlich) oder `SendLetter`. Erstellt die Daten des Spielfelds, wenn es noch keine gibt. `false` Wenn es keinen solchen Helden gibt. Der Haupthread. |
| `Npcs.BlockLetters(modId, block)` **(API 3)** | Haltet alle NPCs davon ab, dem Spieler von selbst zu schreiben, während Ihr Mod den Block behält, was auch immer die eigene Box jedes Spielhelden sagt: z.B. während der Spieler auf See oder in Ihrem Dungeon ist. Eine Initiative, die bereits auf dem Weg zu einem Brief ist, wird ebenfalls fallen gelassen. Die gleichen Ausnahmen wie `SetAllowsLetters`, und `RequestMeeting` gelten immer noch. Nicht gespeichert — Setzen Sie es nach dem Laden erneut, wenn Sie es benötigen. Mehrere Mods können gleichzeitig blockieren: Briefe kehren zurück, wenn keine. `Npcs.LettersBlocked` sagt, ob jemand jetzt blockiert. Jeder Faden. |

Welt

| Aufruf | Was es tut |
|---|---|
| `World.PublishEvent(modId, draft)` | Veröffentlicht ein Weltereignis (`WorldEventDraft`: `Title`, `Description`, `Type`, `Importance` 1–4, `KingdomIds`, `HeroIds`, `SettlementIds`, `PlayerInvolved`). Es tritt in die Zeitschrift und verbreitet sich nach Bedeutung zu NPCs, genau wie Ereignisse, die der Mod selbst schreibt. Gibt die Identifikation zurück; das Ereignis wird im Hintergrund hinzugefügt, `Events.WorldEventAdded` brennt, wenn es eingesetzt ist. |
| `World.ReportLocalNews(modId, news)` **(API 2)** | Lokale Nachrichten: etwas, was in einer Siedlung geschehen ist (`LocalNewsDraft`: `Description`, `SettlementId`, `HeroId` — wem es passiert ist) verbreitet sich zu den Helden in der Nähe als eines ihrer jüngsten Ereignisse, wie Turniere und Hochzeiten. Es geht nicht ins Tagebuch. |
| `World.SetDefaultData(modId, file, text)` **(API 2)** | Ihre eigenen Weltdaten für neue Kampagnen anstelle der eingebauten Calradia — siehe unten. |

Aktionen

| Aufruf | Was es tut |
|---|---|
| `Actions.QueueForNextReply(modId, speakerId, command)` **(API 2)** | Fügt eine Befehl zu der nächsten Antwort von NPC hinzu, als hätte das Modell sie geschrieben: `romance:flirt,target:main_hero` oder Ihre eigene `mod:bless,target:main_hero`. Es geht durch die gleichen Kontrollen wie die Handlungen des Modells. Er wartet bis zu 10 Minuten, bis zu 4 Befehle pro Lautsprecher. Jeder Faden. `Actions.ClearQueued(modId, speakerId)` - Wir haben das abgesagt. |

### Zurücknahme des hinzugefügten (API 2)

Alles, was ein Add-on-Modul hinzufügen kann, kann zurückgenommen werden. Haupthread, sofern nicht erwähnt.

| Hinzufügen | Nehmen Sie es zurück. |
|---|---|
| `Npcs.Initialize` **(API 7)** | Nicht zurückgenommen: Es sind die gleichen Daten, die das Mod für jeden Spielhelden in der Nähe des Spielers erstellt, und das Mod löscht es auch nie. |
| `Npcs.AddHistoryNote` | `Npcs.RemoveHistoryNote(modId, heroId, text)` — entfernt die `[Event: text]` Zeilen mit genau diesem Text; der Spielheld vergisst es. Gibt zurück, wie viele Zeilen entfernt wurden. Die Geschichte wird neu geschrieben. |
| `Npcs.AddMood` | `Npcs.RemoveMood(modId, heroId, feeling, reason = null)` — Wird die Stimmung mit diesem Gefühl (und diesem Grund, wenn gegeben) verursacht, bevor sie von selbst verblassen. |
| `Npcs.SetCharacterDescription` | Der gleiche Anruf mit `null` oder einer leeren Zeichenfolge löscht die Beschreibung. |
| `Npcs.GrantInformation` / `Npcs.GrantSecret` | `Npcs.RevokeInformation(modId, heroId, infoId)` / `Npcs.RevokeSecret(modId, heroId, secretId)` — Der Held vergisst den Eintrag oder das Geheimnis. `false` als sie es nicht wussten. |
| `Npcs.AdjustTrust` / `Npcs.AdjustRomance` | Der gleiche Anruf mit dem Gegenteil `delta`. |
| `Npcs.RequestMeeting` | `Npcs.CancelMeeting(modId, heroId)` — die Anfrage während der Wartezeit zurückzieht. `false` Sobald das Gespräch begonnen hat. |
| `Npcs.SendLetter` | `Npcs.CancelLetters(modId, heroId)` — Haltet die Briefe der Add-on-Module von diesem Spielheld, die noch nicht angekommen sind; der Spielheld erinnert sich nicht mehr daran, sie zu schreiben. Es zeigt, wie viele gestoppt wurden. |
| `Npcs.SetAllowsLetters` | Der gleiche Anruf mit dem alten Wert (lesen Sie ihn zuerst mit `Npcs.Get(heroId).AllowsLetters`). |
| `Npcs.HideDialogStats` **(API 6)** | Der gleiche Anruf mit `hidden = false`, oder `UnregisterAll`. |
| `Npcs.BlockLetters` | `Npcs.BlockLetters(modId, false)` oder `UnregisterAll(modId)`. |
| `Npcs.RegisterIdResolver` | Der gleiche Anruf mit `null`. |
| `World.PublishEvent` | `World.RemoveEvent(modId, eventId)` — die Veranstaltung verlässt die Zeitschrift, ihre wirtschaftlichen Auswirkungen hören auf, jeder NPC vergisst sie. Wirkt für jede Veranstaltung, nicht nur für deine. Ein erst erschienener könnte noch auf dem Weg sein `false`. |
| `World.ReportLocalNews` | `World.RemoveLocalNews(modId, description)` — Nachrichten mit diesem Text hören auf zu verbreiten und die Helden, die es gehört haben, vergessen es. Es zeigt, wie viele Helden es vergessen haben. |
| `World.SetDefaultData` | Der gleiche Anruf mit `null` oder einer leeren Zeichenfolge. Dateien, die eine Kampagne bereits erstellt hat, werden nicht berührt. |
| `Prompt.SetWorldRules` / `RegisterCharacterNotes` / `RegisterTurnContext` | Der gleiche Anruf mit `null`. |
| `Actions.Register` | `Actions.Unregister(modId, name)`. |
| `Actions.QueueForNextReply` | `Actions.ClearQueued(modId, speakerId)` (irgendein Faden). |
| `Diseases.StartOutbreak` / `Diseases.SpreadTo` | `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` — Der Ausbruch endet jetzt, als ob seine Zeit ausgelaufen wäre: es hört auf sich zu verbreiten und seine Quarantäne endet. Die Kranken bleiben krank, bis sie sich erholen; mit `cureEveryone = true` Helden erholen sich sofort und Truppen bei der nächsten täglichen Kontrolle. |
| `Diseases.InfectHero` | `Diseases.CureHero(modId, heroId, diseaseId = null)`. |
| `Diseases.InfectParty` | `Diseases.CureParty(modId, partyId, diseaseId = null)` — Kranken Truppen und Gefangene erholen sich bei der nächsten täglichen Prüfung, wie üblich. |
| `Diseases.SetQuarantine(…, true)` | `Diseases.SetQuarantine(…, false)`. |
| `Hospitals.AddHerbs` **(API 4)** | `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` mit der gleichen Menge. |
| `Hospitals.SetHospitalLevel` **(API 4)** | Der gleiche Anruf mit der alten Ebene (lesen Sie es zuerst: `Hospitals.GetMedicalLevel(…).HospitalLevel`). |
| `Diseases.StartTreatment` / `StartTroopTreatment` **(API 4)** | `Diseases.StopTreatment` / `StopTroopTreatment`. Kräuter und ausgegebene Gold werden nicht zurückgegeben: Gib sie selbst zurück mit `AddHerbs` und dem Gold des Spielhelds, wenn du es brauchst. |
| `Diseases.GiveProtection` **(API 4)** | `Diseases.RemoveProtection(modId, heroId)`. |
| Veranstaltungsabonnement `+=` | `-=`. |
| Alles auf einmal. | `AIInfluenceApi.UnregisterAll(modId)` — Entfernt Weltregeln, Textanbieter, Aktionen, die Schlange, Weltdaten, den ID-Resolver und den Buchstabenblock (nicht Event-Abonnements und nicht das, was bereits in das Spiel geschrieben ist). |

Linien und Akte in einer Szene (`Scene.*`) passieren auf einmal — es gibt dort nichts zu stornieren.

### Weltdaten für die Gesamtumwandlungen — `World.SetDefaultData` (API 2)

`WorldDataFile`: `World` (`world.txt`, die Weltbeschreibung, einfacher Text), `WorldInfo` (`world_info.json`), `WorldSecrets` (`world_secrets.json`), `Religions` (`religion.json`), `CulturalTraditions` (`cultural_traditions.json`), `Archetypes` (`archetypes.json`). Dies sind dieselben Dateien, die der Content Editor bearbeitet.

- Der Text wird nur verwendet, wenn eine Kampagne die Datei erstellt, also rufen Sie sie an `OnSubModuleLoad`. Eine Kampagne, die ihre Dateien bereits hat, behält sie; die eigenen Bearbeitungen des Spielers werden nie überschrieben.
- JSON müssen die gleiche Form wie die eigene von AI Influence haben (die Dateien aus dem Speicherordner einer Kampagne als Probe verwenden).
- Wenn mehrere Mods die gleiche Datei geben, gewinnt der Text des Mods, dessen ID alphabetisch zuerst kommt. Das Protokoll sagt, wessen Text verwendet wurde.

---

## 🧠 Prompt und Zwischenspeicher

Der Anbieter (Player2, OpenRouter, DeepSeek...) bedient aus seinem Cache den Anfang eines KI-Propotes, der der vorherigen Anfrage entspricht. Jeder Unterschied brecht den Cache von diesem Punkt bis zum Ende. Deshalb steht der Text des Add-on-Modules dort, wo er den Cache nicht berührt:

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

Die Anweisungen der gewöhnlichen Bewohner sind auf die gleiche Weise aufgebaut.

- Alles nach der Grenze (Charakternoten, die Situation der Wende, die Aktionen) kann sich jedoch und wie oft Sie möchten ändern: Dieser Teil ist jeden Wenden neu, er berührt den Cache nicht.
- Weltregeln sind der einzige Text des Moduls im Cache. Es ist eine Zeichenfolge, keine Funktion: Der Text ändert sich nur, wenn Sie `SetWorldRules` mit einem anderen Text selbst anrufen. Der gleiche Text wiederholt keine Veränderung. Setzen Sie es einmal ein (aufgeladen oder beim Spielbeginn).
- Antwortbearbeitung, Vertrauen, Romantik, Geschichte und Ereignisse geschehen nach der Antwort des Modells oder im Schwanz; sie berühren den Cache nicht.

Wenn kein Add-on-Modul etwas registriert hat, ändert sich die KI-Anforderung nicht um ein einziges Zeichen.

### 1. Weltregeln — `Prompt.SetWorldRules(modId, text)`

- Für jeden NPC: Helden und Bewohner, im Dialog, in Kreisen, in Briefen und in Off-Screen-Gesprächen. (API 2) Die KI, die Weltereignisse und Aussagen von Herrschern schreibt, bekommt sie auch.
- Keine Längebeschränkung, aber jeder NPC bekommt diesen Text in jeder Anfrage: Halten Sie ihn kurz. `null` oder das leere entfernt es. Einige Mods gehen in alphabetischer Reihenfolge.

### 2. Charaktereignisse — `Prompt.RegisterCharacterNotes(modId, who => …)`

- Die Funktion wird jedes Mal angerufen, wenn eine KI-Anforderung für eine beliebige NPC erstellt wird. Rückgabe von Text oder `null`.
- `PromptSubject` ist nur Identität: `Id` (Spielheld-Id oder `scene_agent_N` für einen Bewohner), `Name`, `IsHero`, `CharacterId`, `CultureId`, `IsFemale`, `IsChild`.
- (API 2) Es steht nach der Geschichte, vor der Situation der Wende: Der Text kann alles sein und jede Wende ändern — der Cache wird nicht berührt. (In Version 1 standen die Notizen im Spezialisten-Cache-Teil.)
- Keine Längebegrenzung.

### 3. Die Situation dieser Kurve — `Prompt.RegisterTurnContext(modId, turn => …)`

- Das steht hinter der Geschichte. Ändern Sie es, wie Sie wollen.
- `PromptTurn`: `Speaker` (wie oben), `Kind` (`Conversation` — mit dem Spieler, `Background` — NPCs in einer Szene ohne den Spieler, `Remote` — außerhalb des Bildschirms auf der Karte, `Letter` — ein Buchstaben), `InScene`, `PlayerPresent`, `SettlementId`, `ParticipantHeroIds` (der Spieler ist `main_hero`).
- Keine Längebegrenzung.

### 4. Deine Handlungen — `Actions.Register(modId, new ModAction { … })`

- Da die Aktionen des Add-on-Modules 7.1.0 das Feld `mod` der Form des Turns `deeds` sind, berührt nach der Geschichte: eine Aktion (`IsAvailable`) zu zeigen und zu verbergen nicht den Cache. Das Feld wird nur angezeigt, wenn mindestens eine Aktion dieser NPC dieser Wende angeboten wird; jedes wird auf seiner eigenen Linie mit Ihrer `Description` gedruckt.
- Angeboten im Dialogfenster und in Szenenkreisen (mit und ohne Spieler) — an Helden und Bewohner. Nicht in Briefen oder Gesprächen außerhalb des Bildschirms: Niemand würde sie dort ausführen.
- Das Modell wählt die Aktion in der Liste `deeds.mod` als `mod:<Name>` mit kommaspezifischen Parametern aus: `"deeds": {"mod": ["mod:cast_fire,target:lord_1_1"]}`. Der Name entspricht genau (fallunempfindlich); alles nach dem ersten Komma erreicht `Execute` wie geschrieben.
- `Name` — 2–40 Buchstaben: Kleinbuchstaben, Zahlen, `_` Namen werden von allen Mods geteilt: Ein Name, der von einem anderen Mod genommen wird, wird nicht registriert.
- `Usage` — wie man die Parameter schreibt (`target:<hero_id>`). `Description` — in Englisch, was es tut und wann es passt.
- `Execute(call)` auf dem Hauptdraht läuft, wenn die Linie geliefert wird. `ModActionCall`: `Action`, `Raw`, `Parameters` (kleine Schlüssel), `Get("target")`, `Line` (die Zeile selbst).
- Das Modell kann Fehler machen — Überprüfen Sie die Parameter in `Execute`. Eine `mod:` Aktion, bei der niemand registriert ist, wird fallen gelassen und registriert.

### 5. Bearbeitung der Aktionen einer Antwort — `Events.ReplyReceived` (API 2)

Die Antwort des Modells ist eingetroffen und seine Handlungen sind noch nicht gelesen worden. Der Handler erhält eine `NpcReply` und kann die `Commands` Liste ändern: eine Aktion hinzufügen, eine entfernen (ein Veto), eine veraltete ID fixieren. Die Liste überlässt dann die üblichen Kontrollen von AI Influence, so dass eine nicht zulässige Aktion immer noch fallen gelassen wird.

- Einmal pro Antwort für jede Art von Gespräch: Dialogfenster, Kreise, Briefe, NPC-zu-NPC Gespräche.
- Nicht der Hauptthread (derjenige, der die Antwort erhielt). Lesen Sie nur Ihre eigenen Daten und bearbeiten Sie die Liste; rufen Sie das Spiel nicht an. Seien Sie schnell.
- `NpcReply`: `SpeakerId`, `SpeakerName`, `SpeakerIsHero`, `AddressedId`, `Text` (allein für Lesungen), `Commands`. Hilfspersonen: `Has("accept_marriage")`, `Remove("accept_marriage")`, `ReplaceId("old_id", "new_id")`, `NpcReply.VerbOf(command)`.
- Bis zu 16 Befehle jeder Länge; leere fallen. Jede Bearbeitung ist mit `[MOD_API]`.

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

### Warum nicht anderswo?

- Der Beginn des KI-Prompt, Mission, JSON Format, geteilte Regeln. Dies sind die ersten Zeichen für jedes NPC: jede Änderung setzt den Cache des gesamten KI-Propt für alle zurück. Deshalb stehen die Weltregeln am Ende des gemeinsamen Teils.
- Der Teil des Sprechers selbst (Pass, Briefing, Kenntnisse) würde, wenn man dort einfügt, alles bis zur Grenze jeder Änderung neu schreiben. Aus diesem Grund stehen die Charakternotizen hinter der Geschichte.
- Innerhalb der Gesprächsgeschichte. Die Geschichte wächst am Ende und wird aus dem Cache in Stückchen gelesen; Einfügen innerhalb würde das Fenster verschieben. Das Schreiben in die Geschichte ist nur als Ergänzung (`AddHistoryNote`).
- Das Feld `response` und die Beschreibung des Antwortfeldes. Das ist der cached-geteilte Teil, und die Änderung des Antwortformats würde das eigene Parsieren von AI Influence brechen.
- Service-Anfragen (Auswahl des nächsten Lautsprechers, Speicherüberschriften). Kleine Cache und ein strenges Antwortformat; Zusatzmodule haben keinen Grund, da zu sein.

---

## 🎬 Szenen, Quests und direkte Gespräche (API 2)

`AIInfluenceApi.Scene` Arbeiten in einer Live-Szene (Stadt, Schloss, Dorf, Kartengespräch). Nur den Haupthread. Personen-Id: Spielhelden-Id oder `scene_agent_N`. Jeder Anruf kehrt zurück `false` wenn er nicht durchgeführt werden kann (keine Szene, die Person ist nicht hier, ein Kampf ist an).

| Aufruf | Was es tut |
|---|---|
| `Scene.ApproachPlayer(modId, personId, situation)` | Die Person geht zum Spieler und spricht zuerst über `situation` — was sie gekommen ist, erzählt ihnen als ihren eigenen Grund (Englisch). |
| `Scene.StartNpcTalk(modId, personId, otherId, purpose)` | Die Person geht zu einem anderen und sie reden über `purpose`; der Spieler kann hören. |
| `Scene.SubmitPlayerLine(modId, text)` | Spricht eine Zeile für den Spieler im Kreis des Spielers (z.B. aus Stimmeinträgen). |
| `Scene.SubmitPlayerAct(modId, act)` | Ein sichtbarer Akt des Spielers ohne Worte im Kreis des Spielers: `bows deeply`, `winks at her`. |

---

## 🦠 Krankheiten (API 2)

`AIInfluenceApi.Diseases` Es ist das Krankheitssystem des Mod: Ausbrüche in Siedlungen, kranke Helden und Truppen, Quarantäne. Nur den Haupthread. Wenn der Spieler das Krankheitssystem ausgeschaltet hat (`Features.Diseases == false`), liest er leere Listen zurück und schreibt zurück `false`/`null`. Alles folgt den eigenen Regeln des Mods: Immunität, Behandlung, Ausbreitung, Tod durch Schwere 3+ (möglich von 80% Fortschritt, sicher bei 100%), nachhaltige Wirkungen nach Schwere 4–5. Krankenhäuser, Kräuter, Kurse und Wirkungsstärke: siehe "Krankenhäuser, Pflanzen und Behandlung (API 4)".

Lesen

| Aufruf | Was es zurück gibt |
|---|---|
| `Diseases.GetActive()` | Alle aktiven Krankheiten: Ausbrüche und saisonale (`DiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity` 1–5, `SettlementId` (`null` für saisonale), `SpreadRate`, `DurationDays`, `DaysLeft`, `Quarantined`). |
| `Diseases.Get(diseaseId)` | Eine Krankheit, oder `null` wenn sie unbekannt ist oder abgelaufen ist. |
| `Diseases.GetHeroDiseases(heroId)` | Was der Spielheld jetzt krank ist (`HeroDiseaseInfo`: `DiseaseId`, `Name`, `Severity`, `Progress` 0–100, `Treated`, `InfectedDay`). |
| `Diseases.GetPartyDiseases(partyId)` | Kranke Truppen und Gefangene einer Truppengruppe (`PartyDiseaseInfo`: `InfectedTroops`, `Progress`, `Prisoners`). |
| `Diseases.IsQuarantined(settlementId)` | Ob die Siedlung in Quarantäne gestellt wird (aufgrund einer Krankheit oder auf Grund eines Auftrags). |

Schreiben

| Aufruf | Was es tut |
|---|---|
| `Diseases.StartOutbreak(modId, new DiseaseDraft { … })` | Ein neuer Ausbruch in einer Siedlung; von dort aus verbreitet er sich auf Menschen, Truppengruppen und nahegelegene Orte wie jede andere. Bedürfnisse `Name`, `Description`, `SettlementId`; der Rest ist optional: `Type`, `Severity`, `DurationDays`, `SpreadRate`, Strafen (`PhysicalSkillPenalty`, `CombatDamageModifier`, `CombatDefenseModifier`, `CombatSpeedModifier`, `MapSpeedModifier`, `MoraleModifier`), `DeathChance`. Die Werte sind an die MCM-Grenzen des Spielers festgehalten. Er gibt die Erkrankungsnummer zurück. Ein Ausbruch ist keine Neuigkeit: Wenn die Leute es wissen sollten, rufen Sie `World.ReportLocalNews` oder `World.PublishEvent`. |
| `Diseases.SpreadTo(modId, diseaseId, settlementId)` | Eine Krankheit in eine andere Siedlung (ein neuer, kürzerer Ausbruch derselben Krankheit, wie bei einer Karawane). `null` wenn der Ort bereits eine Krankheit hat. |
| `Diseases.InfectHero(modId, heroId, diseaseId)` | Infiziert einen Helden des Spiels. `false` Für ein Kind, ein Spielheld, der es bereits hat, sich früher erholt hat oder immun ist, die gleichen Kontrollen wie eine natürliche Infektion. |
| `Diseases.InfectParty(modId, partyId, diseaseId, count)` | Infiziert bis zu `count` gesunde Truppen einer Truppengruppe. |
| `Diseases.CureParty(modId, partyId, diseaseId = null)` | Kranke Soldaten und Gefangene einer Truppengruppe erholen sich bei der nächsten täglichen Prüfung. |
| `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` | Der Ausbruch endet jetzt, als wäre seine Zeit ausgegangen; mit `cureEveryone` erholen sich auch die Kranken. |
| `Diseases.ChangeProgress(modId, heroId, diseaseId, delta)` | Bewegt eine Spielhelds Krankheit Fortschritt: negative hilft, positive verschlimmert. Bei 0 erholt sich der Held beim nächsten täglichen Check; bei 80 kann eine Krankheit mit Schwere von 3+ töten, bei 100 tut es. `diseaseId = null` — all ihre Krankheiten. Das bringt den neuen Fortschritt zurück. |
| `Diseases.CureHero(modId, heroId, diseaseId = null)` | Behandelt sofort als natürliche Genesung: Immunität gegen diese Krankheit, dauerhafte Auswirkungen der Schwere 4–5 bleiben. |
| `Diseases.SetQuarantine(modId, settlementId, quarantined, days = 0)` | Eine Siedlung wird von dem, der sie besitzt, in Quarantäne gestellt oder aufgenommen. `days = 0` — bis er aufgehoben wird. |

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

## 🏥 Krankenhäuser, Kräuter und Behandlungen (API 4)

`AIInfluenceApi.Hospitals` und die neuen `AIInfluenceApi.Diseases` Anrufe decken die Medizin des Mods ab AI Influence 7.0.5. Nur den Haupthread. Wenn das Krankheitssystem ausgeschaltet ist, sind die Lesungen leer und schreibt die Rückkehr `false`/`null`. Merkmal Flagge: `Features.Hospitals`.

Wie es funktioniert:
- Krankenhäuser. Jede Stadt hat ein "Krankenhaus" Gebäude und jedes Schloss eine "Krankheit", Stufen 1–3. Der Spieler und die KI bauen sie. In einem neuen Spiel beginnt jede Hauptstadt eines Königreichs mit einem Level-3-Krankenhaus.
- Die Krankenhausbehandlung ist eine Behandlung mit gewöhnlichen Kräutern, x1.0 überall (da 7.1 es nicht mehr von der Krankenhausstufe oder einem Kapital abhängt). Keine Kräuter, keine Krankenhausbehandlung. Nur für den Kurs gekaufte Kräuter heilen besser: selten x1.3, wertvoll x1.6, außergewöhnlich x2.0, legendär x2.5.
- Die Krankenhausstufe legt den Arzt fest (Medicine 30/80/140, ein Dorfheiler 30; die saubere Infrastruktur des Gouverneurs und die gute Unterkunft des Patienten erhöhen ihn einen Schritt, bis zu 200) und wie viele und welche Kräuter er macht. Eine Hauptstadt produziert 25% mehr Kräuter und macht alleine legendäre (mit einem Level-3-Krankenhaus).
- Was ist geheilt. Krankenhausbehandlung heilt Schwere 1–3. Schwerheit 4 benötigt seltene Kräuter oder stärkere, Schwerheit 5 nur außergewöhnliche oder legendäre. Ein schwächerer Kurs hält die Krankheit nur zurück.
- Der Preis der Krankenhausbehandlung folgt dem Wohlstand des Ortes gegenüber anderen seiner Art (x 0.7–1.6; ein Dorf zahlt 80% seiner Stadt) und dem Bestand an gewöhnlichen Kräutern.
- Kräuter, Krankenhäuser machen Kräuter jeden Tag zu einer Bestand. Die Dörfer erhalten aus ihrer Stadt häufige, seltene und wertvolle Kräuter: Alle Dörfer der Stadt behalten 20% ihres aktuellen Bestands zusammen, die gleichmäßig geteilt werden. Die Lagerbestände verschlechtern sich um 5% pro Tag; Städte und Dorfbewohner verwenden sie.
- Ein Spielheldenkurs oder ein Schutz erfordert 1 Bundel; Truppen nehmen 0,2 Bundel pro kranken Soldaten. Der Bestand ist fractional: ein Kraut behandelt, während es den Kurs abdeckt (0,9 Bundel: vier Soldaten, kein Spielheld).
- Die KI behandelt jede Krankheit und niemand wird kostenlos behandelt: ein Held bezahlt (ein Lord wird vom Clanführer geholfen), eine Karawane aus seiner eigenen Tasche, Dorfbewohner durch den Kopf ihres Dorfes, eine Patrouille durch den Besitzer ihrer Siedlung.
- **Pflanzen-Id**: `herb_common`, `herb_rare`, `herb_valuable`, `herb_exceptional`, `herb_legendary`.

Lesen

| Aufruf | Rückkehr |
|---|---|
| `Hospitals.GetMedicalLevel(settlementId)` | `MedicalLevelInfo`: `MedicalLevel` (stets 1 seit 7,1: wie weit die Krankenhausbehandlung erreicht wird), `HospitalLevel` 1–3 (0 für ein Dorf), `HospitalBuildingId`, `IsCapital`, `DoctorMedicine` (der Arzt, Gouverneur perk gezählt), `CareQuality` (stets 1,0 seit 7,1), `CareShortOfHerbs` (unter 0,2 häufigen Kräutern: hier keine Krankenhausbehandlungen). |
| `Hospitals.GetHerbs()` | Die fünf Kräuter (`HerbInfo`): `Id`, `Name`, `Strength` 1–5, `TreatmentQuality`, `CuresUpToLevel` 1–3 (die Schwere eines Kurses mit diesem Kräuter heilt: 2 — Schwere 4, 3 — eine Pest), `ImmunityBonus`, `ProtectionDays`, Basispreise, `MadeFromHospitalLevel`. |
| `Hospitals.GetHerbStock(settlementId)` | Die Lagerbestände einer Stadt, eines Schlosses oder eines Dorfes (`HerbStockInfo`): `Stock` in Bündeln, `DailyIncome`, `Normal` (der Preis ist x1 dort: 10 Produktionstage für eine Stadt oder ein Schloss; für ein Dorf seinen Anteil an den 20% der Lagerbestände seiner Stadt), `Limit` `PriceFactor` (x0,8–x1,75), `ProtectionPrice`. |
| `Diseases.GetProtection(heroId)` | Das Kraut, das jetzt einen Helden schützt (`ProtectionInfo`: `HerbId`, `ImmunityBonus`, `DaysLeft`) oder `null`. |
| `Diseases.GetHeroEffects(heroId)` | Was alle Krankheiten eines Spielhelden jetzt wegnehmen, zusammen (`DiseaseEffectsInfo`: Schäden, Rüstung, Schlachtgeschwindigkeit, Genauigkeit, Kartengeschwindigkeitsmultiplikatoren, Moral, körperliche Fähigkeiten). Jede Krankheit ist so stark wie ihr Fortschritt (halve bei 0%, voll bei 100%); Dazu gehören die dauerhaften Auswirkungen schwerer Krankheiten. |

Die vorhandenen Daten erhielten neue Felder:
- `DiseaseInfo.RequiredMedicalLevel` und `DiseaseInfo.Effects` (vollständige Stärke);
- auf `HeroDiseaseInfo` und `PartyDiseaseInfo`:
  - `RequiredMedicalLevel`;
  - `EffectStrength` 0.5–1;
  - `Course`: `none`, `curing`, `holding` (es hält die Krankheit nur zurück) oder `aftercare`;
  - `CourseDaysLeft`, `CourseHerbId`;
- auf einer Truppengruppe, ebenfalls `Treated`.

Schreiben

| Aufruf | Was es tut |
|---|---|
| `Hospitals.AddHerbs(modId, settlementId, herbId, bundles)` | Bringt Kräuter an einen Ort (eine Karawane, die Suche eines Kräuterherstellers), bis zu 10000 auf einmal, über dem Produktionslimit, wenn Sie möchten. Er gibt die neue Aktie zurück. |
| `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` | Sie nimmt Kräuter weg (ein Diebstahl, ein Feuer, eine Requisition), nie unter Null. |
| `Hospitals.SetHospitalLevel(modId, settlementId, level)` | Setzt die Ebene des Krankenhauses oder Krankenhauses 1–3, als wäre es aufgebaut oder beschädigt worden. Die Baupunkte werden bewahrt. `false` Für ein Dorf. |
| `Diseases.StartTreatment(modId, heroId, diseaseId, settlementId, herbId = null, payerId = null)` | Beginnt ein Kurs für eine Krankheit eines Spielhelden an einem Ort, wie das Krankenhaus es tun würde. `herbId = null` — Krankenhausbehandlung (gemeinsame Kräuter, x1.0), sonst ein Kraut aus seinem Bestand; der Kurs nimmt Bündel seiner Kräuter (`false` wenn es keine gibt). `payerId` bezahlt den üblichen Preis (`false` wenn es nicht mehr Gold gibt), `null` — kostenlos. Ein Kraut, das zu schwach für die Krankheit ist, hält es nur. `false` während ein Kurs oder seine Nachsorge läuft. |
| `Diseases.StartTroopTreatment(modId, partyId, diseaseId, settlementId, herbId = null, payerId = null, prisoners = false)` | Das gleiche gilt für die kranken Truppen (oder Gefangenen) einer Truppengruppe: eine Kurs für die schlimmste unbehandelte Welle der Krankheit (Wellen halten ihren eigenen Fortschritt und sind nicht verbunden), 0,2 Bundel pro kranke Soldat; `false` wenn der Bestand nicht die gesamte Welle abdeckt. |
| `Diseases.StopTreatment(modId, heroId, diseaseId = null)` / `StopTroopTreatment(modId, partyId, diseaseId = null, prisoners = false)` | Jetzt endet der Kurs und die Nachsorge. Nichts wird zurückerstattet. |
| `Diseases.GiveProtection(modId, heroId, herbId, days = 0)` | Schützt einen Spielheld mit einem Kraut, frei und nicht von einer Bestand (ein Geschenk, ein Getränk Ihres Mod): sein Immunitätsbonus für `days` (0 = die eigene Zeit des Krauts, max. 365). Ersetzt den alten Schutz. |
| `Diseases.RemoveProtection(modId, heroId)` | Das nimmt den Kräuterschutz weg. |

```csharp
// A herbalist's caravan brings rare herbs to Pravend
AIInfluenceApi.Hospitals.AddHerbs("my_mod", "town_V1", "herb_rare", 20);

// A lord with a plague is treated with the legendary herb at his own cost, if the place has it
var plague = AIInfluenceApi.Diseases.GetHeroDiseases("lord_1_1").FirstOrDefault(d => d.Severity >= 5);
if (plague != null)
    AIInfluenceApi.Diseases.StartTreatment("my_mod", "lord_1_1", plague.DiseaseId, "town_V1", "herb_legendary", payerId: "lord_1_1");
```

---

## ⚔️ Schlachten und Truppenführung (API 6)

In Feldschlachten (und in bewaffneten Kämpfen innerhalb von Siedlungen) befehlen die Herren ihre Truppen durch die AI die Einstellung "Battle Tactics AI". `AIInfluenceApi.Battle` Er lässt ein Modul das Feld lesen, Befehle hören, eigene Befehle geben und Kommandanten neue Befehle beibringen.

Alles hier funktioniert nur in einer solchen Schlacht und nur auf dem Hauptdraht. Außerhalb wird eine Rückkehr `null` oder eine leere Liste gelesen und eine Rückkehr `false` geschrieben. Ob der Spieler das System eingeschaltet hat: `AIInfluenceApi.Features.BattleTactics`.

Eine Formation hat überall einen Namen: `T<team index>F<slot>`, z.B. `T1F2`. Es bleibt die ganze Schlacht gleich. Das Spielobjekt: `Mission.Current.Teams.First(t => t.TeamIndex == info.TeamIndex).GetFormation((FormationClass)info.FormationIndex)`.

### Lesen

| Aufruf | Gibt |
|---|---|
| `Battle.Get()` | `BattleInfo`: Zeit, Teams, jeder mit seinem Kommandeur und seinen Formationen. |
| `Battle.GetFormation("T1F2")` | Eine Formation |
| `Battle.GetCommanders()` | Wer befehlt jetzt durch die KI, welche Formationen, sein letzter Plan |
| `Battle.IsActive` | Ob eine Schlacht mit dem KI-Kommando stattfindet |

`BattleFormationInfo`: `Kind` (Infanterie, Bogenschützen...), `Men`, `Lost`, `LostLastMinute`, `Morale`, `Tier`, `X`/`Y`, `Bowshot`, `Movement` (Lade, Vorwärts, Bewegung, Halte, Fall_Back, Folge, Rückzug), `MoveX`/`MoveY`, `TargetId`, `Arrangement`, `CustomOrder`, `HoldingFire`, `Dismounted`, `Combat` (Stelllos, zusammen, unterrangig, kämpfen, fliehen), `CaptainId`, `NearestEnemyId`, `NearestEnemyDistance`, `Word` (die ständige Ordnung des Kapitäns in Worten).

`Control` — der jetzt für die Formation entscheidet: `player`, `ai_commander` (der Herr des Hosts durch die KI), `ai_captain` (ihr eigener Kapitän durch die KI) `native` (die Kampf-AI des Spiels), `mod` (auf Befehl eines Add-on-Moduls gehalten).

### Aufträge

```csharp
// Cavalry T1F3 charges the enemy archers T0F2; for 60 seconds its own commander leaves the order alone.
bool ok = AIInfluenceApi.Battle.GiveOrder("my.mod",
    new BattleOrder { Formation = "T1F3", Movement = "charge", Target = "T0F2" },
    out string refusal, holdSeconds: 60);

// Give the formation back to its commander (or to the game's battle AI when it has none).
AIInfluenceApi.Battle.ReleaseFormation("my.mod", "T1F3");
```

Die Wörter sind diejenigen, die KI-Kommandanten verwenden: `Movement` — `charge`, `advance`, `move` (Bedürfnisse `X` und `Y`), `hold`, `fall_back`, `follow`, `retreat`, `auto` (zurück zur Kampf-AI des Spiels); `Arrangement` — `line`, `shield_wall`, `loose`, `circle`, `square`, `skein`, `column`, `scatter`; `Form` — `deep`, `wide`, `wider`; `Firing` — `fire_at_will`, `hold_fire`; `Mount` — `mount`, `dismount`. Nur das, was festgelegt ist, ändert sich.

- Jede Formation eines Teams kann angeordnet werden.
- `holdSeconds` Es ist wichtig für eine Formation, die ihren eigenen KI-Kommandanten oder Kapitän hat: Er lässt die Ordnung so lange allein. Eine Formation ohne einen hält die Ordnung, bis Sie sie freilassen.
- Wenn der Auftrag nicht ausgeführt wird, `GiveOrder` gibt `false` und `refusal` erklärt warum (ein Punkt außerhalb des Feldes, kein Weg durch, die Formation tut das bereits, ein anderes Veto eines Add-on-Moduls).

| Aufruf | Wird | Nehmen Sie mit |
|---|---|---|
| `GiveOrder(modId, order, out refusal, holdSeconds)` | Ein Befehl an eine Formation | `ReleaseFormation` |
| `TellCaptain(modId, formationId, text, from)` | Eine ständige Befehl in Worten: Der Kapitän führt sie selbst bis zum nächsten durch. Es braucht eine Ausbildung mit einem denkenden Kapitän. | `ClearWord` |
| `SubmitPlayerCommand(modId, text)` | Eine gesprochene Bestellung im Namen des Spielers, wie Alt+B | — |
| `RequestDecision(modId, heroId, reason)` | Der Kommandant entscheidet jetzt anstatt auf seine Reihe; `reason` ist, was ihm gesagt wird ("Verstärkung ist gekommen") | — |
| `Shout(modId, heroId, text)` | Ein Held auf dem Spielfeld schreit diese Worte: Nachrichtenlog, Text über seinem Kopf und Stimme folgen den gleichen Hörregeln | — |

### Was den Kommandanten gesagt wird

| Aufruf | Wohin es geht. | Entfernen mit |
|---|---|---|
| `SetRules(modId, text)` | Schlachtregeln für alle KI-Kommandanten (in Englisch, keine Längebegrenzung), nach der eigenen Regeln des Spielers Datei | `SetRules(modId, null)` |
| `SetCommanderNote(modId, heroId, text)` | An jeder Entscheidung eines Kommandanten oder eines Kapitäns angegebene Nachricht (ohne Länge) | `SetCommanderNote(modId, heroId, null)` |

Regeln sind im festen Teil des KI-Propotes eines Kommandanten: Ändern Sie sie selten, jede Änderung lässt Kommandanten sie vollständig lesen. Die Notizen sitzen im wechselnden Teil und brechen nichts.

### Wer befiehlt?

| Aufruf | Wird | Abgeschafft mit |
|---|---|---|
| `SetTeamAiCommand(modId, teamIndex, false)` | Schaltet die KI-Kommando für ein Team aus: Die Kampf-AI des Spiels führt seine Formationen, keine Anfragen | derselbe Anruf mit `true` |
| `SetHeroAiCommand(modId, heroId, false)` | Das gleiche gilt für einen Helden, Kommandanten oder Kapitän. | derselbe Anruf mit `true` |
| `SetCommander(modId, teamIndex, heroId)` | Namen des Kommandeurs eines Teams (ein auf dem Feld lebender Spielheld in diesem Team) | `SetCommander(modId, teamIndex, null)` |

All das dauert bis zum Ende der Schlacht. Der Kommando des Spielers kann nicht übernommen werden.

### Du hast es dir selbst befohlen.

Ein Add-on-Modul kann Kommandanten eine neue Ordnung, einen Manöver, eine Formationsform oder etwas anderes beibringen. Die Reihenfolge ist neben den integrierten aufgeführt, ein KI-Kommandant wählt sie selbst aus, wenn er es für richtig hält, und Ihr Code führt sie durch. Der Spieler kann es auch benutzen, wenn er ordentlich befiehlt.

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

| `Kind` | Wie die KI es schreibt | Für |
|---|---|---|
| `Movement` | `"movement": "feigned_retreat"` | Eine Bewegungs- oder Kampfweise; ersetzt die aktuelle Bewegungsordnung |
| `Arrangement` | `"arrangement": "tortoise"` | Eine Form der Formation |
| `Extra` | `"special": "war_cry"` | Alles andere, neben den üblichen Feldern. |

- Name: Kleinbuchstaben, Ziffern und `_`, 2 bis 40 Karten, die sich von den integrierten Ordnungen und den Ordnungen anderer Zusatzmodule unterscheiden.
- `Description` ist erforderlich: das Modell lernt, was die Bestellung tut und wann sie allein daraus passt. Schreibe es auf Englisch, ein oder zwei Sätze.
- `Execute` erhält `FormationId`, `TeamIndex`, `FormationIndex`, `CommanderId`, `Argument`, und `TargetId` und `X`/`Y` wenn der Kommandant sie erteilt hat.
- Zurück `true` als die Truppen den Befehl übernahmen. Zur Ablehnung, Zurückgabe `false` und Füllung `Refusal`: einem KI-Kommandanten wird der Grund erzählt und entscheidet erneut.
- Sie bewegen die Truppen selbst. Wenn der Manöver Zeit braucht, fahren Sie ihn von Ihrem eigenen `MissionBehavior`; während ein `Movement` Befehl läuft, zeigt der Feldbericht des Kommandanten, dass die Formation einen "falschen_Rückzug" durchführt und `BattleFormationInfo.CustomOrder` ihren Namen trägt. Die nächste Bewegung befreit es.
- Entfernen Sie eine Anordnung: `UnregisterOrder(modId, name)`.

### Schlachtveranstaltungen

Unterzeichnen Sie mit `AIInfluenceApi.Battle.<Event> += ...`. Alle kommen auf dem Hauptdraht an.

| Ereignis | Wenn |
|---|---|
| `Started` / `Ended` | Eine Schlacht mit AI-Kommando begann / endete |
| `OrderChecking` | Ein Auftrag wird gerade ausgeführt (der eines KI-Kommandanten, der gesprochenen des Spielers oder eines Add-on-Moduls). `Cancel = true` hält es auf; dem Kommandanten wird mitgeteilt `CancelReason` |
| `OrderGiven` | Eine Anordnung wurde ausgeführt; `Order` enthält nur das, was sich wirklich geändert hat |
| `ShoutChecking` | Ein Kommandant ist dabei zu schreien: `Text` kann ersetzt werden, `Cancel = true` hält ihn schweigend |
| `CommanderShouted` | Ein Kommandant schrie; `PlayerNear` — ob der Spieler hörte |
| `CommanderChanged` | Der Kommandeur eines Teams hat sich geändert. |
| `WordGiven` | Ein Kapitän erhielt eine ständige Befehl in Worten (von dem Spieler, einem KI-Kommandanten oder einem Add-on-Modul) |
| `PlayerCommanded` | Der Spieler gab einen Befehl in Worten (bevor die KI ihn in Befehle verwandelte) |

```csharp
// The king forbade retreat: nobody leaves the field.
AIInfluenceApi.Battle.OrderChecking += info =>
{
    if (info.Order.Movement == "retreat") { info.Cancel = true; info.CancelReason = "the king forbade retreat"; }
};
```

## 👶 Geburten und Abstammung (API 6)

Abschnitt `AIInfluenceApi.Family` Nur Hauptthread; der Spieler ist `main_hero` in IDs.

Wie AI Influence es behandelt. Die Daten des Spiels sind das, was die Leute wissen. Die Wahrheit wird getrennt gehalten und der Mutter allein erzählt.

- Das Kind einer verheirateten Frau durch einen anderen Mann wird von ihrem Mann als Vater geschrieben, das Kind lebt in ihrem Clan. Nur die Mutter kennt den wahren Vater.
- Eine unverheiratete Frau (die einen Clan hat) — das Kind hat in den Spieldaten keinen Vater und lebt im Clan der Mutter. Ein Vater erscheint, wenn er benannt wird: durch das Wort der Mutter und die Zustimmung des Mannes, indem er ihm das Kind gibt, oder indem er die Mutter heiratet.
- Der Mod hält ein Tagebuch der Intimität. Ein Mann, der mit der Frau im `ConceptionWindowDays` der Empfängnis zusammen ist, hört von der Geburt als jemand, der ihr nahe ist und weiß, dass das Kind sein könnte. Nur ein solcher Mann (oder der wahre Vater) wird von einem NPC selbstverständlich benannt.
- **Ein Kind stirbt im Spiel nur als Totgeborener**: Es gibt keinen Helden des Spiels. Der Vater einer solchen Geburt kann auch genannt werden, während die Aufzeichnung lebt (21 Tage).

### Lesen

| Aufruf | Rückkehr |
|---|---|
| `Family.GetParentage(childId)` | `ParentageInfo`: `MotherId`, `FatherId` (der Vater kennt die Leute; `null` — niemand genannt), `RealFatherId` (der Vater nur die Mutter kennt, wenn es anders ist), `MaybeFatherIds` (wer genannt werden kann), `ClanId`, `IsAlive`, `IsMinor` |
| `Family.GetRecentBirths()` | Geburten der letzten 21 Tage und die Nachricht "ein Vater wurde genannt" (`IsNaming`), neueste erste: `BirthInfo` mit `MotherId`, `FatherId`, `RealFatherId`, `MaybeFatherIds`, `ChildIds`, `Stillborn`, `DaysAgo`, `SettlementId` |
| `Family.GetChildrenWithoutFather(motherId)` | Lebende Kinder dieser Mutter ohne Vater vor den Leuten |
| `Family.GetIntimacies(womanId)` | Das Tagebuch "Wer und wann mit dieser Frau lag" (`IntimacyRecord`: `ManId`, `DaysAgo`); etwa die Dauer einer Schwangerschaft gehalten |
| `Family.ConceptionWindowDays` | Wie viele Tage nach der Empfängnis kann ein Mann denken, dass das Kind sein eigenes ist (3 bei der üblichen 36-tägigen Schwangerschaft) |

### Schreiben

| Aufruf | Was es tut | Ich nehme sie zurück. |
|---|---|---|
| `Family.NoteIntimacy(modId, womanId, manId, daysAgo = 0)` | Schreibt eine Intimität in das Journal: für ein Add-on-Modul mit eigener Intimität (zwischen zwei NPCs, sagen wir). Keine Schwangerschaft beginnt | `Family.ForgetIntimacy(modId, womanId, manId)` — Hinweise auf die Anzahl der Entnahmen |
| `Family.NameFather(modId, childId, manId)` | Nennt einen Mann den Vater vor den Leuten: Er wird als Vater im Spiel geschrieben, das Kind bleibt, wo es lebt. Ein Add-on-Modul kann jeden lebenden erwachsenen Mann benennen; wenn er nicht der wahre Vater ist, bleibt der wahre bei der Mutter. `false` wenn ein Vater bereits benannt ist | `Family.UnnameFather(modId, childId)` |
| `Family.UnnameFather(modId, childId)` | Der Vater ist wieder unbekannt für die Menschen; der Mann, der geschrieben ist, bleibt als der wahre Vater, bekannt für die Mutter. `false` für ein Kind des Mannes der Mutter | `Family.NameFather` |
| `Family.SetRealFather(modId, childId, manId)` | Setzt den Vater, von dem nur die Mutter weiß. Es ändert nichts, was die Leute wissen. | Der gleiche Anruf mit `null` |
| `Family.AddMaybeFather(modId, childId, manId)` | Hinzufügt einen Mann zu denen, die der Vater eines Kindes ohne einen genannt werden können | `Family.RemoveMaybeFather(modId, childId, manId)` |
| `Family.HandOver(modId, childId, toParentId)` | Wenn ein minderjähriges Kind nach denselben Regeln wie in einem Gespräch in den Clan des anderen Elternteils verlegt: Sie sind seine Mutter und sein Vater, nicht miteinander verheiratet, lebt das Kind im Clan des Geber. Ein Vater, der noch nicht genannt wurde, wird hier genannt. | Geben Sie es mir auf die andere Seite. |

### Ereignisse

Unterzeichnen Sie mit `AIInfluenceApi.Family.Events.<Event> += ...`.

| Ereignis | Wenn |
|---|---|
| `PaternityDeciding` (`BirthDecision`) | Das Spiel hat gerade ein Kind (oder eine Totgeburt) geboren und das Mod hat sich noch nichts geändert. `Handling` enthält, was der Mod tun wird: `Vanilla`, `HusbandAsFather` oder `MotherAlone`. Set `Vanilla` um den Vater und den Clan zu behalten, wie das Spiel entschieden hat. Die Nachricht über die Geburt wird so oder so aufgezeichnet. |
| `ChildBorn` (`BirthInfo`) | Eine Geburt wurde aufgezeichnet: wer die Leute für den Vater nehmen, wer er wirklich ist, wer das Kind vielleicht für seinen Vater hält. |
| `FatherNamed` (`FatherNamedInfo`) | Ein Vater wurde vor den Leuten benannt. `By`: `Word` (Wurde der Mutter und Zustimmung des Mannes), `HandOver`, `Marriage`, `Mod`. Für ein totgeborenes Kind `ChildId` ist `null` und `Stillborn` ist `true` |
| `ChildHandedOver` (`ChildHandOverInfo`) | Ein Kind, das zu seinem anderen Elternteil verlegt wurde: `FromId`, `ToId`, `FatherNamed` |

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

## 🌍 Aktionen der KI in der Spielwelt (API 8)

Abschnitt `AIInfluenceApi.Embodiment`. Nur Hauptthread; der Spieler ist `main_hero` in IDs.

> Das System ist neu (AI Influence 8.0) und wird sich ändern. Lies die verfügbaren Fähigkeiten und ihre Felder über `Embodiment.GetCapabilities()` aus, statt die Namen fest im Code zu hinterlegen.

Wie es in AI Influence. Der Text einer Quest, eines Weltereignisses oder einer Aussage eines Herrschers wird durch eine separate KI-Anfrage gelesen, die entscheidet, was davon im Spiel erscheint. Das Ergebnis ist ein inszeniertes Szenario:

- Wesen (`Beings`) — wer und wovon der Text spricht. Entweder echte aus dem Spiel (ein Spielheld, ein Clan, ein Königreich, eine Siedlung, ein Versteck, eine Truppengruppe) oder solche aus einer Beschreibung: eine Truppegruppe auf der Karte, ein Ding in einer Szene, eine Person, markierte Bewohner einer Szene.
- Taten (`Runs`, Schicht `does`) — Was ein Wesen tut: Reisen, Patrouillen, Güter tragen, eine Armee sammeln.
- Uhren (`Runs`, Schicht `watch`) — Was das Spiel beachten muss: eine Truppengruppe zerstört, eine Sache abgeholt, Waren verkauft, ein Gefangener frei. Eine Uhr, die sich erfüllt hat, ist "der Schritt gemacht".
- Fakten (`Facts`) — was bereits passiert ist, Zeilen, die vom Code geschrieben wurden. Spätere Ereignisse und Aussagen werden von ihnen geschrieben, und die Charaktere sprechen von ihnen.

Ein inszeniertes Szenario lebt, während etwas in ihm läuft, dann windet es sich ab: echte Herren gehen zurück zu ihren eigenen Geschäften, machen Truppengruppen zu einer Garnison, die Dinge werden aus der Szene genommen. Die Tatsachen bleiben in der Aufzeichnung.

Was das System nie tut und auch nicht Ihr inszeniertes Szenario: Es erklärt keinen Krieg oder Frieden, verändert keinen Wohlstand, keine Nahrung oder Loyalität einer Siedlung und entscheidet nicht über das Ergebnis einer Schlacht, Gefangenschaft oder Tod. Die Ergebnisse kommen nur aus dem Spiel.

Ob das System eingeschaltet ist: `Features.WorldActions` (Weltereignisse, Aussagen und inszenierte Szenarien der Add-on-Module) und `Features.AdvancedQuests` (Quests).

### Lesen

| Aufruf | Rückkehr |
|---|---|
| `Embodiment.GetActive()` | inszenierte Szenarien, die im Gange sind oder ablaufen, die ältesten sind (`StagingInfo`) |
| `Embodiment.GetAll()` | Die gesamte Aufzeichnung, auch die abgeschlossenen: ihre Tatsachen werden bewahrt |
| `Embodiment.Get(stagingId)` | Ein inszeniertes Szenario nach id (`stage_12`), fertig oder nicht |
| `Embodiment.GetBySource(source)` | Aktive inszenierte Szenarien aus einer Quelle: `quest:<quest id>`, `event:<event id>`, Ihr `mod:<modId>:<key>`. Eine Quelle kann mehrere haben: bei jeder Aktualisierung wird eine Suche erneut gelesen |
| `Embodiment.GetOwn(modId, key = null)` | Aktive inszenierte Szenarien Ihres Add-on-Modules; mit einem Schlüssel nur diejenigen unter ihm |
| `Embodiment.GetFor(gameId)` | Aktive inszenierte Szenarien, an denen dieser Spielheld, Truppengruppe, Siedlung, Clan oder Königreich teilnimmt |
| `Embodiment.IsCreatedParty(partyId)` | Die Truppengruppe wurde von einem inszenierten Szenario gemacht und ist immer noch in ihrem Geschäft. |
| `Embodiment.IsLedParty(partyId)` | Die Truppengruppe (eine echte Lords oder eine gemacht) wird gerade von einem inszenierten Szenario geführt: ihre Befehle sind nicht ihre eigenen. Lassen Sie seine KI in Ruhe, oder kündigen Sie das inszenierte Szenario zuerst ab. |
| `Embodiment.GetCapabilities()` | Alles, was die Maschine ausführen kann (`does`) und beachten kann (`watch`), mit Feldern und Bedeutungen — die Liste der KI ist gegeben |
| `Embodiment.SourceOf(modId, key = null)` | Die Quelle Ihrer inszenierten Szenarien: `mod:<modId>` oder `mod:<modId>:<key>` |

`StagingInfo`: `Id`, `Source`, `SourceKind` (`quest`, `event`, `statement`, `mod`), `SourceId` (Id der Suche oder des Ereignisses; der Schlüssel eines Add-on-Moduls), `ModId`, `Key`, `AuthorId`, `What`, `Words` (der Text selbst), `Beings`, `Runs`, `Facts`, `CreatedDay`, `Closing`, `Done`, `Description` (das in einer englischen Zeile inszenierte Szenario — die Art und Weise, wie Ereignisse, Aussagen und Charaktere davon erzählt werden). Es ist nur ein Schnappschuss: Es ändert sich nicht, nachdem man es bekommen hat.

`StagedBeingInfo`: `Ref` (ein kurzer Name innerhalb des inszenierten Szenarios), `Kind` (`StagedBeingKinds`), `GameId` (die ID im Spiel; für einen Clan mit mehreren Truppengruppen mit einem Komma getrennt; `null` für ein Ding und für Bewohner), `Created` (erstellt durch das inszenierte Szenario oder real), `Name`, `Count`, `SettlementId` und `Inside` (wo ein Ding liegt oder Bewohner stehen), `GoodsItemId` (das Spielstück ein Ding wird in den Händen des Spielers), `Gone`.

`StagedRunInfo`: `Layer` (`does` / `watch`), `Name` (die Fähigkeit), `Who` (eines Wesens `Ref`), `Label` (Etikette einer Uhr), `State` (`waiting`, `running`, `done`, `failed`), `FailReason`, `Fields` (Felder des Eintrags als Text), `Target` und `Progress` (eine Uhr: wie viele Einheiten wartet und wie viele sind fertig — Stücke eines Dinges, Münzen, Männer; 1 für eine einfache Uhr).

### Verweigerung und Stornierung

| Aufruf | Was es tut |
|---|---|
| `Embodiment.Events.Checking` (`StagingCheck`) | Ein inszeniertes Szenario wird kurz davor akzeptiert ̇ das Mod oder ein Add-on-Modul; noch ist nichts hergestellt. `check.Refuse("reason")` das alles aufhört: die Suche, das Ereignis oder die Aussage bleibt einfach |
| `Embodiment.Cancel(modId, stagingId)` | Ein Szenario wird verhindert. Die Taten hören auf, die Lords gehen zurück zu ihren eigenen Geschäften, die Truppen werden nach Hause gehen lassen, die Dinge werden entfernt. Die Aufzeichnungen bleiben. Die Suche oder das Ereignis, dessen inszeniertes Szenario Sie abgesagt haben, geht weiter als einfacher Text |
| `Embodiment.CancelOwn(modId, key = null)` | Wirft die inszenierten Szenarien Ihres Add-on-Modules ab; gibt zurück, wie viele |

### Ihr eigenes Szenario

Zwei Wege. Beide funktionieren, solange die Einstellung "AI Acts in the World" eingeschaltet ist; wenn sie später ausgeschaltet wird, läuft das inszenierte Szenario wie jedes andere ab.

Bereitgefertigt, ohne KI — `Embodiment.Stage(modId, draft)`. Sie nennen, wer existiert, was sie tun und wofür sie achten sollen. Der Motor überprüft den Entwurf so, wie er die inszenierten Szenarien der KI überprüft: Er findet, was real ist, macht den Rest und lässt, was er nicht laufen kann, mit einem Grund. Rückkehr `StagingResult`: `Id` und `Accepted`, `Problems` (was fallen gelassen wurde und warum; ein inszeniertes Szenario kann teilweise akzeptiert werden), `Pending` (der Entwurf hat eine neue Person, deren Charakter die KI zuerst schreibt — das Ergebnis kommt als `Accepted` oder `NotStaged`).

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

Regeln eines Entwurfs:

- `Real` ist ein echtes Wesen des Spiels; sonst ist nichts mehr nötig. Ohne `Real` ist der Motor: `party`, `thing`, `person`, `resident`. Eine Siedlung, ein Clan und ein Königreich können nicht gemacht werden.
- Die Wörter in `Looks`, `Goods`, `Carries` sind einfach englisch: die Maschine sucht sie in den eigenen Katalogen des Spiels (Truppen, Modell eines Dinges, Waren). Das aussagekräftigste Wort zuerst.
- Eine Truppengruppe einer Seite, die ihre eigenen Herren hat (`Of` ist eine Clan-Id), wird von einem echten freien Herrn durchgeführt; eine neue Truppen Gruppe wird nur aufgebaut, wenn es keine gibt.
- Eine Sache, die als Maß für Güter bezeichnet wird (`Goods`) wird das Spielstück in der Hand des Spielers. Ein echtes Objekt wird verwendet, wenn die Szene bereits ein Objekt hat.
- `Commands = true` (Bedürfnisse `AuthorId`): der Autor gibt seinen eigenen Leuten Befehle, wie ein Herrscher in einer Erklärung. Nur sein Volk kann dann bewegt werden.
- Namen von Fähigkeiten und Feldern stammen von `GetCapabilities()`. Ein Feld, das ein Wesen benennt, nimmt eine `Ref` des gleichen Entwurfs oder eine echte Identität. Jede Aktion kann auch `days` (es endet nach dieser langen Zeit) und `until` (das Etikett einer Uhr: es endet, wenn dies wahr wird). `whom` nimmt `caravans`, `villagers`, `bandits`, `lords`, `main_hero`, eine Klan- oder Königreichs-Id oder eine `Ref`.
- Weltveranstaltungen, Aussagen und die Teilnehmer kennen Ihr inszeniertes Szenario: sie lesen `What`, `Words` und die Fakten.

Von einem Text, durch die KI — `Embodiment.StageText(modId, key, text, authorId = null, what = null, commands = false, knownIds = null)`. Ein Text in jeder Sprache geht auf den gleichen Weg wie ein Weltereignis: Die KI entscheidet, was in dem Spiel erscheint. Kosten einer kurzen Anfrage (zwei, wenn der Text Namen enthält, die nicht in `knownIds` enthalten sind). `true` — der Text entnommen wurde; wie er endete, kommt als `Accepted` oder `NotStaged` mit Ihrer Quelle.

```csharp
AIInfluenceApi.Embodiment.StageText("my_mod", "rumour_17",
    "They say a gang has turned up near Savent and robs the grain carts.",
    what: "A rumour spread by the mod My Mod", knownIds: new[] { "village_V3_2" });
```

Eine eigene Tatsache — `Embodiment.AddFact(modId, stagingId, text)`: Eine Zeile über das, was wirklich passiert ist. Die Charaktere sprechen später aus Fakten und Ereignisse werden von ihnen geschrieben, also setzen Sie keine Pläne oder Vermutungen. Nehmen Sie es mit `Embodiment.RemoveFact(modId, stagingId, text)`.

| Hinzugefügt | Wie kann ich es zurücknehmen? |
|---|---|
| `Embodiment.Stage`, `Embodiment.StageText` | `Embodiment.Cancel(modId, stagingId)` oder `Embodiment.CancelOwn(modId, key)` |
| `Embodiment.AddFact` | `Embodiment.RemoveFact(modId, stagingId, text)` |

### Ereignisse

Abonnieren: `AIInfluenceApi.Embodiment.Events.<Event> += ...`.

| Ereignis | Wenn |
|---|---|
| `Checking` (`StagingCheck`) | Vor der Annahme eines geleisteten Szenarios kann es abgelehnt werden (siehe oben). `Staging.Id` ist noch `null`, die zu erstellenden Wesen-Identifikationen sind noch nicht bekannt |
| `Accepted` (`StagingInfo`) | Ein inszeniertes Szenario wurde akzeptiert: seine Wesen existieren, seine Taten stehen in der Schlange, seine Uhren sind eingestellt. |
| `NotStaged` (`StagingRefusal`) | Ein Text wurde gelesen und nichts daraus kam: nichts zu inszenieren, die Maschine fiel alles, ein Add-on-Modul lehnte es ab, oder die KI-Anfrage scheiterte. `Reasons` sind auf Englisch (kann leer sein) |
| `FactRecorded` (`StagingFactInfo`) | Es wurde eine Tatsache aufgezeichnet: etwas ist wirklich im Spiel passiert . |
| `RunEnded` (`StagingRunEvent`) | Ein Eintrag endete: eine Uhr wurde wahr oder eine Tat wurde durchgeführt (`done`), oder es scheiterte (`failed`, der Grund ist in `FailReason`). Entwürfe, die bis zum Ende des in Stufen gestellten Szenarios abgeschnitten sind, werden nicht einzeln gemeldet — `Closed` kommt stattdessen |
| `Closed` (`StagingInfo`) | Ein inszeniertes Szenario begann sich abzuwickeln: von selbst, mit dem Ende seiner Suche oder Veranstaltung, durch die Einstellungen oder durch `Cancel` |
| `Noticed` (`WorldNotice`) | Das Spiel berichtete etwas, ob ein inszeniertes Szenario darauf wartet. |

`WorldNotice` ist der Strom der Spielerberichte, aus denen die Uhren arbeiten, an einem Ort versammelt: `Kind` (`WorldNoticeKinds`), `HeroId`, `PartyId`, `SettlementId`, `ItemId`, `Amount`, `What`, `Text`.

| `Kind` | Was ist passiert? |
|---|---|
| `sold`, `bought` | Der Spieler verkauft oder kauft Waren auf dem Markt einer Abwicklung (`ItemId`, `Amount`, `SettlementId`) |
| `given`, `received` | Der Spieler gab oder erhielt Gold (`ItemId` = `null`) oder Güter: ein Spielheld, eine Truppengruppe, eine Siedlung, ein Bewohner |
| `prisoners_handed`, `recruited` | Der Spieler übergab Gefangene oder Rekrutierte in einer Siedlung`Amount` |
| `tournament_won`, `entered` | Der Spieler gewann ein Turnier; ein Vergleich eingegangen |
| `captured`, `freed`, `died` | Ein Spielheld wurde gefangen genommen, ist wieder frei (wie — in `Text`), starb |
| `built`, `cleared` | Ein Gebäude wurde in einer Stadt fertiggestellt`What`; ein Versteck für Gesetzlose wurde gelöscht |
| `talked`, `settled` | Der Spieler sprach mit einem Bewohner, der für eine Angelegenheit gekennzeichnet war; jemand tat, was eine Angelegenheit von ihnen verlangte |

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

## 🔔 Ereignisse

Die Handler laufen auf dem Haupthread (außer `ReplyReceived` und `DiplomacyChecking`, siehe unten). Eine Ausnahme in einem Handler beeinflusst die anderen oder das Mod (es wird zuerst 3 Mal protokolliert).

| Ereignis | Wenn |
|---|---|
| `Events.NpcSpoke` (`NpcLine`) | Es wurde eine Linie NPC geliefert: ein Dialogfenster oder ein Szenenkreis (einschließlich NPCs miteinander sprechen). |
| `Events.PlayerSpoke` (`PlayerLine`) | Der Spieler sagte etwas zu NPCs im Fenster oder in einem Kreis. |
| `Events.WorldEventAdded` (`WorldEventInfo`) | Eine Weltveranstaltung wurde hinzugefügt (durch Mod oder ein Add-on-Modul). |
| `Events.ReplyReceived` (`NpcReply`) **(API 2)** | Die Antwort des Modells ist eingetroffen, seine Aktionen sind noch nicht gelesen worden; die Kommandoliste kann bearbeitet werden. Nicht der Haupthread. |
| `Events.NpcLineApplied` (`NpcLine`) **(API 2)** | Die Auswirkungen einer Linie werden angewendet: Beziehungen, Übertragungen, Entscheidungen, integrierte und zusätzliche Modulmaßnahmen. |
| `Events.IntimacyHappened` (`IntimacyInfo`) **(API 2)** | Eine intime Interaktion des Spielers mit einem NPC fand statt; die Konzeption ist bereits beschlossen (Romanze geschrieben). Zwei NPCs zusammen erheben keine — schreiben Sie Ihr eigenes in das Tagebuch mit `Family.NoteIntimacy`. Im Dialogfenster kommt es nach den Add-on-Modul-Aktionen der Zeile und vor `NpcLineApplied`. |
| `Events.MarriageHappened` (`MarriageInfo`) **(API 2)** | AI Influence Ich habe zwei Helden geheiratet. |
| `Events.RequestStarted` / `Events.RequestFinished` (`AiRequestInfo`) **(API 2)** | Eine Textanfrage an die KI wurde geschickt / beendet: Gesprächslinien, Weltveranstaltungen, Aussagen, Briefe, Urteile und das andere. |
| `Events.HeroDied` (`DeathInfo`) **(API 2)** | Ein Spielheld starb. |
| `Events.BecameHero` (`PromotionInfo`) **(API 2)** | Ein Bewohner oder ein Soldat wurde ein Spielheld: Ihre ID wechselte von `scene_agent_N` zu einem Spielheld-ID. |
| `Events.StatementMade` (`KingdomStatementInfo`) **(API 2)** | Ein Herrscher machte eine öffentliche Erklärung. |
| `Events.DiplomacyChecking` (`DiplomacyActionInfo`) **(API 2)** | Die KI eines Herrschers ist dabei, eine diplomatische Aktion zu unternehmen; eingestellt `Cancel = true` um sie zu stoppen. **Vielleicht ist das nicht der Hauptthread**: Entscheiden Sie aus Ihren eigenen Daten. |
| `Events.DiplomacyTaken` (`DiplomacyActionInfo`) **(API 2)** | Die KI eines Herrschers hat diplomatische Maßnahmen ergriffen. |
| `Events.LawsChanged` (`LawChangeInfo`) **(API 2)** | Die KI eines Herrschers hat die Gesetze eines Königreichs verändert. |
| `Events.LetterDelivered` (`LetterInfo`) **(API 2)** | Ein Brief von einem NPC erreichte den Spieler. |
| `Events.DiseaseAppeared` (`DiseaseInfo`) **(API 2)** | Eine Krankheit erschien; `Origin`: `event` (ein Ausbruch eines Weltereignisses), `seasonal`, `spread` (zu einem neuen Ort gebracht), `mod`. |
| `Events.HeroFellIll` / `Events.HeroRecovered` (`HeroDiseaseChange`) **(API 2)** | Ein Spielheld wurde krank / erholt. Ein Tod durch Krankheit kommt als `HeroDied` mit `Kind = "Disease"`. |
| `Events.QuarantineChanged` (`QuarantineInfo`) **(API 2)** | Eine Quarantäne wurde eingerichtet, aufgehoben oder ausgelaufen (`Quarantined`, `EndDay`). |
| `Events.HerbsBought` (`HerbPurchaseInfo`) **(API 4)** | Jemand kaufte Kräuter: den Spieler oder einen KI-Spielhelden, einen Lord, einen bemerkenswerten oder einen Leiter für seine Dorfbewohner (`ByAi`), zum Schutz oder für einen Kurs (`Purpose`: `protection`/`treatment`), wo, was, wie viele Bündel (für Truppen abgerundet) und für wie viel, wer behandelt wird (`PatientId`). Eine Karawane, die aus ihrer Handtasche bezahlt, zieht keine. |
| `Events.TreatmentStarted` (`TreatmentStartInfo`) **(API 4)** | Ein Kurs begann: ein Spielheld oder Truppen/Gefangene einer Truppengruppe, wo, Pflege oder Kräuter, Heilung oder nur Halten (`HoldsOnly`), Tage, Preis, wer es begann (`Origin`: `player`, `ai`, `mod`). |
| `Events.HospitalLevelChanged` (`HospitalLevelInfo`) **(API 4)** | Ein Krankenhaus oder eine Krankenstation verändert ihr Niveau: erbaut, beschädigt bei einer Belagerung, durch einen Mod eingerichtet. |
| `Events.HerbsRanOut` (`HerbShortageInfo`) **(API 4)** | Ein Ort verbraucht ein Kraut: weniger als 0,2 Bündel übrig, nicht einmal den Kurs eines Soldaten. Für gewöhnliche Kräuter (`Strength` 1) gibt es dort keine Krankenhausbehandlung, bis neue kommen. |

`NpcLine`: `SpeakerId` (Spiel-Held-Id; für einen Bewohner — `scene_agent_N`), `SpeakerName`, `SpeakerIsHero`, `Text`, `AddressedId`, `ListenerHeroIds`, `Place` (`DialogueWindow` / `SceneCircle`), `PlayerPresent`, `SettlementId`, `Actions` (die akzeptierten Aktionen der Linie als Befehle, z. B. `attack:main_hero`, `mod:` enthalten).

`PlayerLine`: `Text`, `AddressedId`, `ListenerHeroIds`, `Place`, `SettlementId`.

`IntimacyInfo`: `NpcId`, `PartnerId` (der Spieler ist `main_hero`), `Conceived` (ob eine Schwangerschaft begonnen hat), `MotherId`, `FatherId` (`null` für ein gleichgeschlechtliches Paar), `SettlementId` (wo sich der Spieler befindet; `null` auf der Karte), (API 6) `Id` (jede Interaktion eigene, auch zwei von einem Paar an einem Tag; das gleiche in jedem Handler), `Day` (Kampagnenzeit in Tagen, mit dem Bruchteil).

`MarriageInfo`: `FirstId`, `SecondId`, `PlayerInvolved`.

`AiRequestInfo`: `Id` (das gleiche am Anfang und am Ende), `Kind` (`dialogue` — eine Gesprächslinie, ansonsten der Aufgabenname: `dynamic_event_generation`, `npc_letter_response`, `settlement_verdict`...; `raw` — unbenannt), `Subject` (für `dialogue`: den Namen des Sprechers), `Success`, `Seconds`, `ReplyText` (die rohe Antwort des Modells; nur in `RequestFinished` und nur auf Erfolg). Die KI-Anforderung selbst wird nie ausgegeben. Die Anfragen nach Bildern, Videos und Sprachen sind nicht enthalten.

`DeathInfo`: `HeroId`, `Kind` (`OldAge`, `Childbirth`, `Disease`, `Battle`, `Execution`, `Murder`, `Roleplay`...), `KillerId` (der Mörder, wie die Leute ihn kennen; ein versteckter Mörder wird nicht enthüllt), `SettlementId`, `WasRuler`, `CampaignDay`.

`PromotionInfo`: `OldId`, `HeroId`, `Name`, `SettlementId`.

`DiplomacyActionInfo`: `Action` (`DeclareWar`, `ProposePeace`, `AcceptPeace`, `ProposeAlliance`, `DemandTribute`, `ExpelClan`, `GrantFief`…), `KingdomId`, `TargetKingdomId`, `TargetClanId`, `SettlementId`, `Reason`, `Cancel`.

`LawChangeInfo`: `KingdomId`, `Changes` (`Kind`, `LawId`, `Name`). `LetterInfo`: `FromId`, `Text`.

Ereignisfolge für eine Zeile. `RequestStarted` → `RequestFinished` → `ReplyReceived` → `NpcSpoke` → `NpcLineApplied`. Im Dialogfenster `NpcSpoke` steht vor und `NpcLineApplied` nach den Effekten der Zeile. Eine Hochzeit oder ein Streit, der mit dem Schließen des Fensters beginnt, geschieht noch später: für eine Hochzeit gibt es `MarriageHappened`. In Kreisen `NpcSpoke` und `NpcLineApplied` kommen die einen nach dem anderen, beide nach den Effekten.

"Wartet auf eine Antwort" - Timer: `RequestStarted`, Hör auf `RequestFinished` mit der gleichen `Id`.

---

## ⚠️ Regeln

- **`modId` — 1–60 Karten**: Lateinische Buchstaben, Ziffern, `_ . -`. Das gleiche bei jedem Anruf deines Mods. `AIInfluenceApi.UnregisterAll(modId)` Entfernt alles von Ihnen (Regeln, Funktionen, Aktionen, Warteschlange, Weltdaten, ID-Resolver, Buchstabenblock) außer den Abonnements zu Ereignissen.
- Sie können sich jederzeit registrieren, auch in `OnSubModuleLoad` — vor einer Kampagne. Datenanrufe (`Npcs`, `World`, `Scene`) benötigen eine laufende Kampagne. Die Registrierung dauert die gesamte Spielzeit; die Registrierung mit demselben Namen ersetzt die alte.
- Ereignisse sind einfache C# `event`s. Abonnieren Sie einmal (z.B. in `OnSubModuleLoad`). Bei `+=` in `OnSessionLaunched` läuft der Handler zweimal nach einer zweiten Kampagnenlast; `UnregisterAll` entfernt keine Abonnements.
- Aktionen werden in zwei Arten von Gesprächen angeboten: `Conversation` (der Spieler nimmt teil) und `Background` (NPCs Gespräche unter sich in einer Szene, der Spieler ist nicht in der Nähe). Eine Aktion über den Spieler checks `turn.PlayerPresent` in `IsAvailable`. Briefe und Ferngespräche erhalten keine Aktionen; Notizen und Umschaltkontext gehen auf alle Arten (siehe `turn.Kind`).
- Setzen Sie `AIInfluence.Modding.dll` nicht in den Ordner Ihres Mods Referenz nur (`Private = false`). Eine zweite geladene Kopie hat ihren eigenen leeren Speicher: Nichts erreicht die KI-Anforderung, ohne Fehler.
- KI-Prompt-Funktionen (`RegisterCharacterNotes`, `RegisterTurnContext`, `IsAvailable`) und ID-Resolver können vom Hauptthread abgerufen werden. Nur zu lesen, schnell, kein Spielwechsel. Eine Ausnahme in ihnen lässt den Text einfach aus und wird verzeichnet.
- Schreiben Sie KI-Prompt-Text auf Englisch, wie der Rest von AI-Promt von AI Influence: Die KI antwortet in der Sprache des Spiels selbst.
- Liniebrechene sind auf `\n` vereint. KI-Schnelltext (Weltregeln, Charakternoten, Turn-Kontext, Schlachtregeln und Noten) wird nie geschnitten, noch sind kurze Felder (Beschreibungen, Gründe, lokale Nachrichten und ähnlich): Keine Textlänge ist irgendwo begrenzt. Kurz zu halten — Langer Text kostet den Spieler Zeit und Geld.
- Im Mod-Log (`logs/mod_log.txt`) ist alles API-bezogene gekennzeichnet `[MOD_API]`.

---

## 🧪 Kurztest im Spiel

1. Registrieren Sie eine Weltherrschaft und starten Sie eine Kampagne.
2. Fragen Sie alle NPC nach der Regel — sie sollten es als Teil der Welt wissen.
3. Abonnieren Sie `Events.NpcSpoke` und zeigen Sie `line.Text` mit `InformationManager.DisplayMessage` — eine Nachricht wird mit jeder Zeile angezeigt.

---

## 📜 Änderungsprotokoll der API

Das Neue zuerst. Die Zahl in Klammern ist `AIInfluenceApi.Version`.

API 9 · Quest-Lebenszyklus- und Fortschrittsereignisse, Teilnehmerkontrollen, Bewegungs-, Ladungs- und Laufzeitversionskontrollen.

**AI Influence 8.0.1 (API 8)**
- "AI Handlungen in der Welt" Abschnitt `AIInfluenceApi.Embodiment` (frühzeitige Version): Lesen von inszenierten Szenarien, Ereignissen (`Accepted`, `NotStaged`, `FactRecorded`, `RunEnded`, `Closed`), den Spielerbericht als ein Strom (`Noticed`), Ablehnen (`Checking`) und Stornieren (`Cancel`), ein inszeniertes Szenario aus einem fertigen Entwurf (`Stage`) oder aus einem Text durch die KI (`StageText`), Fakten von Ihnen selbst.
- `Features.WorldActions`, `Features.AdvancedQuests`.

**AI Influence 7.1.4 (API 7)**
- API Version unverändert. Alle Textlängenlimits in der API sind verschwunden. Die 300-Zeichen-Capit pro Befehl (`Actions.QueueForNextReply` und die letzte Befehlsliste einer Antwort nach `ReplyReceived`): vorher wurde ein langes Befehl, z. B. mit einem langen `reason`, leise komplett fallen gelassen. Die Geschichte, die Beschreibungen der Spieler, die Briefe, die Begegnungen, die Stimmungen, die lokalen Nachrichten und Ereignisse, die Krankheiten, die Linien und Handlungen des Spielers in einer Szene, die Worte an einen Kapitän und die Schlachtgründe, die Beschlüsselung von Aktion und Ordnung werden nicht mehr geschnitten. `Actions.Register` nicht mehr auf eine lange `Description`/`Usage` oder `World.SetDefaultData` auf Daten über 200000 Chars wirft. Name und `modId`-Formate sind unverändert.

**AI Influence 7.1.3 (API 7)**
- `Npcs.Initialize(modId, heroId)` — Erstellen Sie die Daten eines Spielhelds AI Influence wann immer das Add-on-Modul sie benötigt, ohne darauf zu warten, dass der Spielheld sich dem Spieler nähert.

**AI Influence 7.1.2 (API 6)**
- Die Version API änderte sich nicht (noch `6`): es gibt keine neuen Mitglieder, nur das Verhalten der bestehenden Mitglieder änderte.
- Die Längenbeschränkungen für den AI-Prompttext der Add-On-Module sind verschwunden: `Prompt.SetWorldRules` (war 3000 Chars), `Prompt.RegisterCharacterNotes` und `Prompt.RegisterTurnContext` (war 1500), `Battle.SetRules` (war 3000) und `Battle.SetCommanderNote` (war 1500). Der Text ist nicht mehr geschnitten. Jeder NPC bekommt die Weltregeln in jeder Anfrage, so lange Text kostet den Spieler Zeit und Geld: halten Sie es kurz.
- Die Grenzen für kurze Felder (Beschreibungen, Gründe, lokale Nachrichten, Beschreibung des Spielerhelds, Buchstaben usw.) bleiben unverändert.

**AI Influence 7.1.1 (API 6)**
- Schlacht: Kommandant der Truppen, die `AIInfluenceApi.Battle` Sektion.
- Geburten und Eltern.
- `Npcs.RequestMeeting` mit einem Ablehnungsgrund (`MeetingRefusal`), `Npcs.HideDialogStats`.
- `IntimacyInfo`: `Id` und `Day`.

**AI Influence 7.1.0 (API 5)**
- `NpcBond.Escalation` Der Mod hat keine Eskalation mehr.
- Das Modell wählt die Add-on-Modul-Aktionen im Feld `mod` des Formulars `deeds`.

**AI Influence 7.0.5 (API 4)**
- Krankenhäuser, Kräuter und Behandlung: `Hospitals` Kurse und Schutz in `Diseases`.
- Ereignisse `HerbsBought`, `TreatmentStarted`, `HospitalLevelChanged`, `HerbsRanOut`.

**AI Influence 7.0.3 (API 3)**
- Schreiben: `Npcs.SetAllowsLetters`, `Npcs.BlockLetters`, `NpcKnowledge.AllowsLetters`.

**API 2**
- Alles ist gekennzeichnet (API 2) in dem Text: Beziehungen und Stimmung, Schreiben Vertrauen, Romantik und Beschreibung eines Spielhelden, Treffen und Briefe eines Spielheldes, Weltveranstaltungen und lokale Nachrichten, Weltdaten für Konversionen, Szene, Krankheiten, Bearbeitung einer Antwort, die meisten Ereignisse.
- Charakternotizen bewegen sich nach der Gesprächsgeschichte: Sie berühren den Cache nicht mehr.

**API 1 (AI Influence 7.0)**
- Erste Version: Lesen NPC und Weltdaten, Weltregeln, Charakternoten, Wende-Kontext, eigene Handlungen, Linieereignisse.


## Signaturen und Datentypen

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
