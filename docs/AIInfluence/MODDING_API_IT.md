# 🧩 AI Influence · API 9

[Русский](MODDING_API.md) · [English](MODDING_API_EN.md) · [简体中文](MODDING_API_ZH.md) · [Deutsch](MODDING_API_DE.md) · [Français](MODDING_API_FR.md) · [Italiano](MODDING_API_IT.md) · [Español](MODDING_API_ES.md) · [Português do Brasil](MODDING_API_PT.md) · [日本語](MODDING_API_JA.md) · [한국어](MODDING_API_KO.md) · [Türkçe](MODDING_API_TR.md) · [Polski](MODDING_API_PL.md) · [Українська](MODDING_API_UK.md) · [Nederlands](MODDING_API_NL.md) · [العربية](MODDING_API_AR.md) · [हिन्दी](MODDING_API_HI.md) · [Bahasa Indonesia](MODDING_API_ID.md) · [Tiếng Việt](MODDING_API_VI.md) · [ไทย](MODDING_API_TH.md) · [繁體中文](MODDING_API_ZH_TW.md)


L’API di AI Influence consente alle altre mod di leggere personalità, ricordi, relazioni e conoscenze dei PNG, oltre agli eventi del mondo e ai dialoghi. Una mod aggiuntiva può fornire regole, dettagli sui personaggi, contesto e azioni, modificare le azioni di una risposta e dare ai PNG un motivo per avvicinarsi al giocatore o scrivergli. Il testo aggiuntivo viene inserito senza invalidare la cache dei prompt del fornitore.

I backend (Player2, OpenRouter, ecc.), le chiavi e le richieste stesse non fanno parte del API.

---

## 📦 Configurazione

1. Referenza `Modules/AIInfluence/bin/Win64_Shipping_Client/AIInfluence.Modding.dll` nel tuo progetto. Non è necessario copiare DLL nel mod: AI Influence lo carica.
2. Nel tuo mod `SubModule.xml`:

```xml
<DependedModules>
  <DependedModule Id="AIInfluence" />
</DependedModules>
```

3. Spazio di nome `AIInfluence.Modding`, punto di ingresso — classe statica `AIInfluenceApi`.

`AIInfluence.Modding.dll` non è oscurato e non ha riferimenti di gioco: è possibile aprirlo in qualsiasi decompillatore e costruirlo contro senza Bannerlord. `AIInfluence.dll` non si riferisce direttamente o si chiama i suoi tipi attraverso la riflessione: i nomi cambiano da costruzione a costruzione.

Versione contrattuale: `AIInfluenceApi.Version` (ora `9`). I nuovi membri sono solo aggiunti. L'eccezione è 7.1.0 (API 5): `NpcBond.Escalation` è stato rimosso (il mod non ha più alcuna escalation), e il modello sceglie le azioni del modulo aggiuntivo nel campo `mod` del modulo `deeds` (vedere sezione 4). Tutto ciò che è nuovo nella versione 2 è segnato (API 2) di seguito, nella versione 3 (AI Influence 7.0.3) (API 3), nella versione 4 (AI Influence 7.0.5) (API 4).

---

## API 9 · Missioni, movimento nelle scene e convogli

Chiamare il API del thread del gioco dopo aver caricato una campagna. Riferimento al DLL spedito con AI Influence. Per un obiettivo di costruzione API 9, verificare `AIInfluenceApi.RuntimeVersion` e `IsReady`. Se supporti installazioni più vecchie, controlla `typeof(AIInfluenceApi).GetNestedType("Quests") != null` prima di inserire un metodo separato che faccia riferimento API ai 9 tipi. Il compilatore inserisce la costante `Version`.

### AIInfluenceApi.Quests

Il API funziona con missioni attive AI Influence, comprese quelle create da altri mod. Conserva l’ID restituito da `CreateQuest`. Un documento valido `modId` identifica il richiamatore e non conferisce la proprietà esclusiva di una ricerca. Usa 1–60 caratteri ASCII tra lettere, cifre, punti, trattini bassi e trattini. I dati di identificazione non validi sono lanciati `ArgumentException`.

| Chiamata | Comportamento |
|---|---|
| `CreateQuest(modId, draft)` | Richiede `Features.AdvancedQuests`, un PNG vivo come committente, un titolo e una descrizione. Gli ID facoltativi dei destinatari e di chi riceve il rapporto finale devono corrispondere a PNG vivi. Ricompensa 0–50000. Gli obiettivi hanno etichette uniche e obiettivi positivi. Restituisce un ID oppure null. |
| `GetActiveQuests()`, `GetQuest(id)` | Un'istantanea di missioni attive o una singola istantanea. Lista vuota o nulla quando non è disponibile. L'istantanea contiene la descrizione e i contatori, non l'intero diario. |
| `UpdateQuest(modId, id, message)` | Aggiunge un articolo di diario. Gli aggiornamenti di creazione e di testo utilizzano il pipeline di quest esistente e possono richiedere uno scenario di AI. |
| `SetQuestProgress(modId, id, label, current)` | Stabilire il valore assoluto di un obiettivo nominato da zero fino al suo obiettivo. Arrivare al bersaglio non completa la missione. |
| `CompleteQuest`, `FailQuest` | Applica il solito risultato della ricerca. Pass ID mod, quest ID e un motivo facoltativo. Il successo riempie i contatori rimanenti. |
| `CancelQuest`, `RemoveQuest` | Terminare una ricerca attiva tramite l'annullamento Bannerlord e chiudere i suoi scenari in fase collegati. Cancellare i registri del risultato nella storia del donatore. Rimuovi quella voce. Non cancella né il diario del gioco né i vecchi salvataggi. |

Una modifica rifiutata viene restituita `false`. Abbonarsi a `QuestChanged` per `created`, `updated`, `progress`, `completed`, `failed`, `timed_out`, `cancelled` e `removed`. `QuestProgressChanged` porta solo modifiche al contatore. Leggi `change.Quest.Goals` e `change.Label`. Quest scrive durante queste richieste sono respinte. Programma le modifiche di follow-up per una partita successiva. Scarica l'iscrizione con lo stesso delegato. Segui gli scenari in fase collegati con `Embodiment.GetBySource("quest:" + id)`.

### AIInfluenceApi.Embodiment

Per uno scenario in fase creato dal mod utilizzare il suo `Id` e il locale `BeingDraft.Ref`. Controllare `Pending`, `Accepted` e `Problems` prima di emettere ordini. Un progetto può essere accettato in parte. Persiste l'ID dello scenario in fase separata dall'ID della ricerca. L'esempio crea due record indipendenti. Chiamare `RecordDelivery` solo dopo aver verificato la quantità consegnata.

| Chiamata | Comportamento |
|---|---|
| `Redirect(modId, id, reference, settlementId)` | Modifica la destinazione del primo ordine di posizione aperta e gli orologi di arrivo corrispondenti. Passate un'identificazione di insediamento. |
| `SetOrder(modId, id, reference, order, settlementId)` | Sostituisce l'ordine di localizzazione attuale al prossimo tic. Gli ordini supportati sono `go_to`, `stay`, `patrol`, `defend`, `deliver`. Una persona a piedi sostiene le prime due. La consegna richiede carico. |
| `SetCargo(modId, id, reference, itemId, amount)` | Stabilire un commercio di beni o di cibo a una quantità assoluta. Utilizzare un documento di identificazione. Un solo convoglio creato deve essere all'interno di un insediamento con sufficiente scorta. Zero restituisce la merce. `Cargo` è il manifesto registrato, possono essere consumati beni effettivi. |
| `RemoveBeing(modId, id, reference)` | Ferma i passi del partecipante. Gli oggetti della scena e i marcatori residenti lasciano lo scenario in scena. Gli eroi permanenti sopravvivono. I gruppi di truppe creati possono essere `Returning` prima di `Gone`. Nessuna cancellazione di un eroe di campagna. |
| `MoveNpc(modId, heroId, x, y, z)`, `StopNpc(modId, heroId)` | Utilizzare un eroe di gioco di IA presente e disponibile e un punto raggiungibile nella scena di insediamento attuale. Le coordinate sono coordinate di scena. La passeggiata finisce all'arrivo, interruzione, pulizia della scena o dopo 120 secondi. Solo chi chiama può fermare la sua camminata. |

Un vero risultato significa che il comando è stato accettato. Per i risultati effettivi verificare `Events.RunEnded` con `Run.State == "done"` e il nome di osservazione `arrives`, `destroyed`, `captured` o `dies`. Le notifiche generali utilizzano `Events.Noticed` con `captured` o `died`. L'annullamento di uno scenario in scena da solo lascia la sua ricerca attiva. L'entrata in un giornale mondiale è gestita separatamente attraverso `World.PublishEvent` e `World.RemoveEvent`.

### C# esempio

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

## ⚡ Esempio rapido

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

## 📖 Leggere le conoscenze dell’IA

Una campagna deve essere in corso: controllare `AIInfluenceApi.IsReady`, altrimenti le chiamate lanciano `InvalidOperationException`. Chiama dal filo principale del gioco. Tutto viene restituito come copia, cambiandolo non fa nulla al mod.

| Chiamata | Ritorno |
|---|---|
| `Npcs.Get(heroId)` | L'eroe del gioco `NpcKnowledge`, o `null` quando AI Influence non ha ancora dati per loro (nessuno ha parlato con loro, nessuna conoscenza è stata creata). |
| `Npcs.GetRelations(heroId)` **(API 2)** | `NpcRelations`: la fiducia e l'amore dell'eroe di gioco verso tutti coloro con cui hanno avuto a che fare, e il loro umore con le sue cause. `null` quando non ci sono dati. |
| `Npcs.GetKnownWorldEvents(heroId)` | Eventi mondiali che questo eroe del gioco conosce, prima di tutto. **La stessa selezione come nel loro prompt AI**: importanza 1–4, regno, distanza, dichiarazioni dei governanti. |
| `World.GetEvents(includeExpired)` | Tutti gli eventi mondiali (la rivista World Events). |
| `World.GetRecentStatements(count)` | Le ultime dichiarazioni dei governanti, le ultime prima. |
| `World.GetKingdomLaws(kingdomId)` **(API 2)** | Leggi che un sovrano di AI ha promulgato nel regno sono in vigore (`KingdomLawInfo`: `Id`, `KingdomId`, `Name`, `Description`). |
| `World.GetSettlementDiseases(settlementId)` **(API 2)** | Malattie in un insediamento (`SettlementDiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity`, `Quarantined`). |
| `AIInfluenceApi.Features` **(API 2)** | Quali sistemi il giocatore ha: `Enabled` (il mod), `Diplomacy`, `Diseases`, `WorldEvents`, `Voice`. Senza AI Influence — tutti `false`. |
| `AIInfluenceApi.ModVersion` | AI Influence versione, ad esempio `"7.0.0"`. |

`NpcKnowledge` campi:

- Personaggio (vuoto fino a quando l'IA non lo crea: di solito dopo la prima conversazione): `Personality`, `Backstory`, `SpeechQuirks`, `CognitiveStyle`, `Drives`, `Values`, `SocialBehavior`, `Religion`, `Naivety`, `Reputation`, `PersonalSecret` (il segreto del personaggio), `SampleLines`, `CharacterDescription` (descrizione dal Content Editor o un modulo aggiuntivo).
- **Lettere (API 3)**: `AllowsLetters` — se l'eroe del gioco scrive al giocatore di propria volontà (la casella Editor di contenuti "Invia le lettere al giocatore"; l'eroe di gioco può anche cambiare in conversazione).
- **Archetipo e quadranti**: `Archetypes` (identificazione archetipo da `archetypes.json`), `Morality`, `Profanity`, `Piety`, `Voice`.
- **Conoscenza**: `KnownInformation` e `KnownSecrets` elenchi di `KnownFact` (`Id`, `Text` — come lo legge l'IA, `Category` — categoria di informazioni o livello di accesso segreto).
- **Memoria**: `ConversationHistory` — la storia della conversazione memorizzata esattamente mentre entra nel prompt AI (linee, discorsi ascoltati, `[System: …]` e `[Event: …]` note); `Memories` — pagine del Memory Book; `RecentEvents` — eventi della campagna notati dall'eroe del gioco; `HeardWorldEventIds` — id degli eventi mondiali che hanno sentito.
- **Altri**: `IsSick`, `Diseases`, `LastConversationDay` (giorno della campagna dell'ultimo discorso, `-1` — mai).

`NpcRelations` **(API 2)**: `HeroId`, `Bonds` (un elenco di `NpcBond`), `With(id)` — il legame con una persona, `Mood` e `MoodReason` (una breve sintesi: `calm`, `grieving`, `mixed: proud and grieving`), `MoodCauses` (`Feeling`, `Reason`, `Lifts` — solleva l'umore o pesa su di esso, `Strength` 1–3, `StartDay`, `Days` .

`NpcBond`: `WithId` (il giocatore è `main_hero`), `Trust` (0–1), `Interactions`, `LastTalkDay`, `ClaimedName` (il nome dato da questa persona), `Romance` (0–100), `LastRomanceDay`, `LastIntimateDay`.

`WorldEventInfo`: `Id`, `Type`, `Title`, `Description`, `Importance` (1–4), `CreatedDay`, `ExpiresDay`, `IsExpired`, `PlayerInvolved`, `KingdomIds`, `HeroIds`, `SettlementIds`, `Updates` (come si è sviluppato l'evento), `Statements` (dichiarazioni dei governanti in merito).

---

## ✍️ Modificare i dati

Il filo principale, la campagna.

**NPCs**

| Chiamata | Che cosa fa |
|---|---|
| `Npcs.Initialize(modId, heroId)` **(API 7)** | Crea i dati dell'eroe del gioco AI Influence (il loro file JSON) proprio ora — nello stesso modo in cui il mod fa da solo quando l'eroe del game si avvicina al giocatore (membri del clan, gruppi di truppe vicini e eserciti): il registro dell'eroe di gioco, le informazioni e i segreti che conoscono, il file salvato. Dopo questo `Npcs.Get` restituisce l'eroe del gioco, e funzionano i metodi che necessitano di "dati per l'eroe di gioco" (`AddHistoryNote`, `AdjustTrust` e altri). Un eroe del gioco che ha già i dati rimane come è. L'IA scrive i testi dei personaggi nel primo discorso, come al solito. `false` — Nessun tale eroe di gioco vivente, o è il giocatore. Il filo principale. |
| `Npcs.AddHistoryNote(modId, heroId, text)` | Appendice `[Event: text]` alla fine della storia dell'eroe del gioco. L'eroe del gioco lo ricorderà in ogni conversazione successiva. `false` Quando non ci sono dati per l'eroe del gioco. |
| `Npcs.AdjustTrust(modId, heroId, withId, delta)` **(API 2)** | Cambia la fiducia dell'eroe di gioco in una persona (il risultato è mantenuto all'interno 0–1; il giocatore è `main_hero`). Ritorna il nuovo valore o `null`. |
| `Npcs.AdjustRomance(modId, heroId, withId, delta)` **(API 2)** | Cambia il livello di romanticismo dell'eroe del gioco verso una persona (0–100). Ritorna il nuovo valore o `null`. |
| `Npcs.AddMood(modId, heroId, mood)` **(API 2)** | Fornisce all'eroe del gioco una causa di umore (`MoodDraft`: `Feeling` — una o due parole in inglese, `Reason`, `Lifts`, `Strength` 1–3, `Days` 0.25–30). Svanisce da solo dopo `Days` giorni; un eroe del gioco mantiene al massimo cinque cause, la più debole va prima. |
| `Npcs.SetCharacterDescription(modId, heroId, text)` **(API 2)** | Descrizione dell'eroe del gioco: lo stesso campo che scrive l'editore di contenuti; l'IA costruisce e mantiene il personaggio intorno a sé. Per i personaggi canonici del tuo ambiente. Crea i dati dell'eroe del gioco quando non ce ne sono ancora. |
| `Npcs.GrantInformation(modId, heroId, infoId)` **(API 2)** | L'eroe del gioco impara un'entrata di `world_info.json` con l'id. `false` quando non esiste tale ingresso. |
| `Npcs.GrantSecret(modId, heroId, secretId)` **(API 2)** | L'eroe del gioco impara un segreto di `world_secrets.json` da id. |
| `Npcs.RegisterIdResolver(modId, oldId => newId)` **(API 2)** | Per i mod che rinominano o sostituiscono gli eroi: quando il modello nomina un id che il gioco non conosce più, AI Influence ti chiede l'id corrente (ritorna `null` quando non lo sai). Chiama da qualsiasi filo: cerca solo nei tuoi dati, velocemente. |
| `Npcs.RequestMeeting(modId, heroId, reason)` **(API 2)** | L'eroe del gioco cerca il giocatore per la sua ragione: viene a parlare quando è vicino, altrimenti invia un messaggero come l'iniziativa di AI Influence NPC. La ragione (in inglese) viene raccontata all'eroe del gioco solo in quel discorso. `false` quando l'eroe del gioco non può (morto, prigioniero, un'altra richiesta è in attesa). (API 6) Il sovraccarico `RequestMeeting(modId, heroId, reason, out MeetingRefusal refusal)` spiega perché: `None` (preso), `NoHero` (nessun tale eroe del gioco, o il giocatore), `Dead` `Prisoner`, `PlayerUnreachable` (il giocatore è un prigioniero e il messaggero di questo eroe del game non è già riuscito a trovarli), `Busy` (un altro eroe del gioco — qualsiasi — è già in viaggio verso il giocatore o aspetta che la conversazione si aprisca; passa, chiedi dopo), `NoReason` (ragione vuota). |
| `Npcs.HideDialogStats(modId, heroId, hidden = true)` **(API 6)** | Nasconde (o mostra di nuovo, `hidden = false`) la relazione / fiducia / romantica misura accanto al nome di questo eroe di gioco nella finestra di conversazione — per un mod che mostra il proprio pannello per i suoi eroi. Nascosto mentre almeno un mod lo nasconde. Non salvato Setto di nuovo dopo il caricamento. `Npcs.AreDialogStatsHidden(heroId)` dice se e' nascosto ora. Qualsiasi filo. |
| `Npcs.SendLetter(modId, heroId, text, delayHours)` **(API 2)** | Una lettera con il tuo testo dall'eroe del gioco raggiunge il giocatore dopo `delayHours` ore (0–240). L'eroe del gioco ricorda di averlo scritto. |
| `Npcs.SetAllowsLetters(modId, heroId, allow)` **(API 3)** | Trasforma le proprie lettere dell'eroe di questo gioco al giocatore, accendendo o disattivando la stessa casella "Invia le lettere del giocatore" come nel Content Editor (`NpcKnowledge.AllowsLetters`). Ho tenuto il salvataggio. L'eroe del gioco può cambiare in un discorso successivo ("scriviti a me" / "mettila di scrivere"). In media l'eroe del gioco * può * scrivere; quanto spesso è fino alle impostazioni di iniziativa NPC (e l'eroe di gioco ha bisogno di diverse conversazioni con il giocatore). Non tocca lettere già in viaggio, risposte alle lettere del giocatore, eroi nel gruppo o nell'esercito del giocatore (arrivano personalmente) o `SendLetter`. Crea i dati dell'eroe del gioco quando non ce ne sono ancora. `false` quando non esiste un tale eroe di gioco. Il filo principale. |
| `Npcs.BlockLetters(modId, block)` **(API 3)** | Ferma a tutti NPCs di scrivere al giocatore di propria iniziativa mentre il tuo mod mantiene il blocco, qualunque cosa dica la casella di ciascun eroe del gioco: ad esempio, mentre il giocatore è in mare o nella sua mazziera. Anche un'iniziativa che è già in corso di pubblicazione è respinta. Le stesse eccezioni di `SetAllowsLetters`, e `RequestMeeting` sono ancora valide. Non salvato Setto di nuovo dopo il caricamento, se necessario. Molti mod possono bloccare contemporaneamente: le lettere ritornano quando nessuna. `Npcs.LettersBlocked` dice se qualcuno blocca ora. Qualsiasi filo. |

Il mondo

| Chiamata | Che cosa fa |
|---|---|
| `World.PublishEvent(modId, draft)` | Pubblica un evento mondiale (`WorldEventDraft`: `Title`, `Description`, `Type`, `Importance` 1–4, `KingdomIds`, `HeroIds`, `SettlementIds`, `PlayerInvolved`). Esso entra nel giornale e si diffonde a NPCs per importanza, esattamente come gli eventi che il mod scrive se stesso. Ritorna l'id; l'evento viene aggiunto in background, `Events.WorldEventAdded` si accende quando è presente. |
| `World.ReportLocalNews(modId, news)` **(API 2)** | Notizie locali: qualcosa che è accaduto in un insediamento (`LocalNewsDraft`: `Description`, `SettlementId`, `HeroId` — a chi è accaduto) si diffonde agli eroi vicini come uno dei loro recenti eventi, come tornei e matrimoni. Non va al diario. |
| `World.SetDefaultData(modId, file, text)` **(API 2)** | I tuoi dati del mondo per le nuove campagne invece che la Calradia integrata vedi sotto. |

Azioni

| Chiamata | Che cosa fa |
|---|---|
| `Actions.QueueForNextReply(modId, speakerId, command)` **(API 2)** | Aggiunge un comando alla prossima risposta di questo NPC, come se il modello l'avesse scritto: `romance:flirt,target:main_hero` o il tuo `mod:bless,target:main_hero`. Passa gli stessi controlli delle azioni del modello. Aspetta fino a 10 minuti, fino a 4 comandi per altoparlante. Qualsiasi filo. `Actions.ClearQueued(modId, speakerId)` - Cancella. |

### Riprendere ciò che hai aggiunto (API 2)

Tutto quello che un modulo aggiuntivo può aggiungere può essere ritirato. Filo principale, a meno che non sia indicato.

| Aggiungere | Riprendi. |
|---|---|
| `Npcs.Initialize` **(API 7)** | Non ripreso: sono gli stessi dati che il mod crea per ogni eroe di gioco vicino al giocatore, e il mod non li elimina nemmeno. |
| `Npcs.AddHistoryNote` | `Npcs.RemoveHistoryNote(modId, heroId, text)` — rimuove le righe `[Event: text]` con esattamente questo testo; l'eroe del gioco lo dimentica. Ritorna quante righe sono state rimosse. La storia è riscritta. Facciamolo raramente. |
| `Npcs.AddMood` | `Npcs.RemoveMood(modId, heroId, feeling, reason = null)` — elimina le cause dell'umore con questo sentimento (e questa ragione, quando viene data) prima che svaniscano da soli. |
| `Npcs.SetCharacterDescription` | La stessa chiamata con `null` o una stringa vuota cancella la descrizione. |
| `Npcs.GrantInformation` / `Npcs.GrantSecret` | `Npcs.RevokeInformation(modId, heroId, infoId)` / `Npcs.RevokeSecret(modId, heroId, secretId)` — l'eroe del gioco dimentica l'entrata o il segreto. `false` quando non lo sapevano. |
| `Npcs.AdjustTrust` / `Npcs.AdjustRomance` | La stessa chiamata con l'opposto `delta`. |
| `Npcs.RequestMeeting` | `Npcs.CancelMeeting(modId, heroId)` — ritira la richiesta in attesa. `false` una volta iniziata la conversazione. |
| `Npcs.SendLetter` | `Npcs.CancelLetters(modId, heroId)` — ferma le lettere dei moduli aggiuntivi di questo eroe del gioco che non sono arrivati; l'eroe del gioco non ricorda più di scriverle. Ritorna quante sono state fermate. |
| `Npcs.SetAllowsLetters` | Lo stesso invito con il vecchio valore (leggilo prima con `Npcs.Get(heroId).AllowsLetters`). |
| `Npcs.HideDialogStats` **(API 6)** | Lo stesso invito con `hidden = false`, o `UnregisterAll`. |
| `Npcs.BlockLetters` | `Npcs.BlockLetters(modId, false)` o `UnregisterAll(modId)`. |
| `Npcs.RegisterIdResolver` | La stessa chiamata con `null`. |
| `World.PublishEvent` | `World.RemoveEvent(modId, eventId)` — l'evento lascia la rivista, i suoi effetti economici cessano, ogni NPC la dimentica. Funziona per qualsiasi evento, non solo per il tuo. Uno appena pubblicato potrebbe essere ancora in viaggio in — allora `false`. |
| `World.ReportLocalNews` | `World.RemoveLocalNews(modId, description)` — Le notizie con questo testo smettono di diffondersi e gli eroi che l'hanno udita la dimenticano. Ritorna quanti eroi l'hanno dimenticato. |
| `World.SetDefaultData` | La stessa chiamata con `null` o una stringa vuota. I file già creati dalla campagna non vengono toccati. |
| `Prompt.SetWorldRules` / `RegisterCharacterNotes` / `RegisterTurnContext` | La stessa chiamata con `null`. |
| `Actions.Register` | `Actions.Unregister(modId, name)`. |
| `Actions.QueueForNextReply` | `Actions.ClearQueued(modId, speakerId)` (qualsiasi filo). |
| `Diseases.StartOutbreak` / `Diseases.SpreadTo` | `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` — l'epidemia finisce ora, come se il suo tempo fosse finito: smette di diffondersi e la sua quarantena finisce. I malati rimangono malati fino a quando non si riprendono; con `cureEveryone = true` eroi che si riprendano subito e truppe al prossimo controllo giornaliero. |
| `Diseases.InfectHero` | `Diseases.CureHero(modId, heroId, diseaseId = null)`. |
| `Diseases.InfectParty` | `Diseases.CureParty(modId, partyId, diseaseId = null)` — Le truppe malate e i prigionieri si riprendono al prossimo controllo giornaliero, come al solito. |
| `Diseases.SetQuarantine(…, true)` | `Diseases.SetQuarantine(…, false)`. |
| `Hospitals.AddHerbs` **(API 4)** | `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` con la stessa quantità. |
| `Hospitals.SetHospitalLevel` **(API 4)** | La stessa chiamata con il vecchio livello (lettelo prima: `Hospitals.GetMedicalLevel(…).HospitalLevel`). |
| `Diseases.StartTreatment` / `StartTroopTreatment` **(API 4)** | `Diseases.StopTreatment` / `StopTroopTreatment`. Le erbe e l'oro speso non vengono restituiti: restituirli tu stesso con `AddHerbs` e l' oro dell'eroe del gioco se necessario. |
| `Diseases.GiveProtection` **(API 4)** | `Diseases.RemoveProtection(modId, heroId)`. |
| Abbonamento all'evento `+=` | `-=`. |
| Tutto in una volta. | `AIInfluenceApi.UnregisterAll(modId)` — rimuove le regole del mondo, i fornitori di testo, le azioni, la coda, i dati del mondo, l'id resolver e il blocco delle lettere (non gli abbonamenti agli eventi e non ciò che è già scritto nel gioco). |

Le linee e gli atti in una scena (`Scene.*`) accadono contemporaneamente. Non c'è nulla da cancellare.

### Dati mondiali per le conversioni totali — `World.SetDefaultData` (API 2)

`WorldDataFile`: `World` (`world.txt`, la descrizione del mondo, testo semplice), `WorldInfo` (`world_info.json`), `WorldSecrets` (`world_secrets.json`), `Religions` (`religion.json`), `CulturalTraditions` (`cultural_traditions.json`), `Archetypes` (`archetypes.json`). Questi sono gli stessi file che l'editore di contenuti modifica.

- Il testo viene utilizzato solo quando una campagna crea il file, quindi richiamalo `OnSubModuleLoad`. Una campagna che ha già i suoi file li conserva; le modifiche del giocatore non vengono mai sovrascritte.
- JSON deve avere la stessa forma di quella di AI Influence (utilizza i file della cartella di salvataggio di qualsiasi campagna come campione).
- Quando diversi mod danno lo stesso file, il testo del mod il cui ID viene prima alfabeticamente vince. Il registro dice di chi è stato usato il testo.

---

## 🧠 Prompt e cache

Il provider (Player2, OpenRouter, DeepSeek...) serve dalla sua cache l'inizio di un prompt AI che corrisponde alla richiesta precedente. Qualsiasi differenza rompe la cache da quel punto alla fine. Ecco perché tutto il testo del modulo aggiuntivo sta dove non tocca la cache:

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

Le indicazioni dei residenti comuni sono costruite allo stesso modo.

- Tutto dopo il confine (noti di carattere, situazione del turno, azioni) può cambiare comunque e quantunque spesso ti piaccia: quella parte è nuova ogni turno comunque, non tocca la cache.
- Le regole mondiali sono l'unico testo di modulo aggiuntivo nella parte in cache. Si tratta di una stringa, non di una funzione: il testo cambia solo quando chiami `SetWorldRules` con un testo diverso. Il testo stesso non cambia. Imposta una volta (a carico o all'inizio del gioco).
- Risposte di modifica, fiducia, romanzo, storia e eventi accadono dopo la risposta del modello o nella coda; non toccano la cache.

Quando nessun modulo aggiuntivo ha registrato nulla, il prompt AI non cambia di un singolo carattere.

### 1. Regole mondiali `Prompt.SetWorldRules(modId, text)`

- Per ogni NPC: eroi e residenti, nel dialogo, nei circoli, nelle lettere e nei colloqui fuori schermo. (API 2) L'IA che scrive gli eventi mondiali e le dichiarazioni dei governanti li ottiene anche.
- Nessun limite di lunghezza, ma ogni NPC riceve questo testo in ogni richiesta: mantenetela breve. `null` o il vuoto lo rimuove. Molti mod vanno in ordine alfabetico di identificazione.

### 2. Fatti di carattere — `Prompt.RegisterCharacterNotes(modId, who => …)`

- La funzione viene chiamata ogni volta che viene costruito un prompt AI per qualsiasi NPC. Ritorno di testo o `null`.
- `PromptSubject` è solo identità: `Id` (id eroe del gioco o `scene_agent_N` per un residente), `Name`, `IsHero`, `CharacterId`, `CultureId`, `IsFemale`, `IsChild`.
- (API 2) Si trova dopo la storia, prima della situazione del turno: il testo può essere qualsiasi cosa e cambiare ogni turno — la cache non è toccata. (Nella versione 1 le note erano nella parte memorizzata dell'oratore.)
- Nessun limite di lunghezza.

### 3. Situazione di questa curva — `Prompt.RegisterTurnContext(modId, turn => …)`

- Si sta dietro alla storia. Cambia come vuoi.
- `PromptTurn`: `Speaker` (come sopra), `Kind` (`Conversation` — con il giocatore, `Background` — NPCs in una scena senza il giocatore , `Remote` — fuori schermo sulla mappa, `Letter` — una lettera), `InScene`, `PlayerPresent`, `SettlementId`, `ParticipantHeroIds` (il giocatore è `main_hero`).
- Nessun limite di lunghezza.

### 4. Le vostre azioni `Actions.Register(modId, new ModAction { … })`

- Dal momento che le azioni del modulo aggiuntivo 7.1.0 sono il campo `mod` del modulo `deeds` del turno, dopo la cronologia: mostrare e nascondere un'azione (`IsAvailable`) non tocca la cache. Il campo appare solo quando viene offerta almeno una azione a questo NPC questo turno; ciascuna è stampata sulla propria linea con il tuo `Description`.
- Offerto nella finestra di dialogo e nei cerchi di scena (con e senza il giocatore) ✓ agli eroi e ai residenti. Non in lettere o in conversazioni fuori schermo: nessuno li avrebbe portati là fuori.
- Il modello seleziona l'azione nell'elenco `deeds.mod` come `mod:<Name>` con parametri separati dalla virgola: `"deeds": {"mod": ["mod:cast_fire,target:lord_1_1"]}`. Il nome è corrispondente esattamente (insensibile al caso); tutto dopo la prima virgola raggiunge `Execute` come scritto.
- `Name` — 2–40 caratteri: lettere latine minori, cifre, `_`. I nomi sono condivisi da tutti i mod: un nome preso da un altro mod non si registrerà.
- `Usage` — come scrivere i parametri (`target:<hero_id>`). `Description` — in inglese, cosa fa e quando si adatta.
- `Execute(call)` il filo principale quando viene consegnato. `ModActionCall`: `Action`, `Raw`, `Parameters` (chiavi di carattere inferiore), `Get("target")`, `Line` (la riga stessa).
- Il modello può commettere errori. Verificare i parametri in `Execute`. Un'azione `mod:` che nessuno ha registrato viene eliminata e registrata.

### 5. Modifica delle azioni di una risposta — `Events.ReplyReceived` (API 2)

La risposta del modello è arrivata e le sue azioni non sono ancora state lette. Il gestore ottiene un `NpcReply` e può modificare l'elenco `Commands`: aggiungere un'azione, rimuovere una (un veto), fissare un ID obsoleto. L'elenco passa quindi i soliti controlli di AI Influence , quindi un'azione che non è consentita viene comunque eliminata.

- Chiamato una volta per risposta, per ogni tipo di conversazione: finestra di dialogo, cerchi, lettere, NPC-a-NPC conversazioni.
- Non il filo principale (quello che ha ricevuto la risposta). Leggi solo i tuoi dati e modifica la lista; non chiamare il gioco. Fate in fretta.
- `NpcReply`: `SpeakerId`, `SpeakerName`, `SpeakerIsHero`, `AddressedId`, `Text` (solo per lettura), `Commands`. Aiutanti: `Has("accept_marriage")`, `Remove("accept_marriage")`, `ReplaceId("old_id", "new_id")`, `NpcReply.VerbOf(command)`.
- Fino a 16 comandi di qualsiasi lunghezza; quelli vuoti vengono lasciati cadere. Ogni modifica è registrata con `[MOD_API]`.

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

### Perché non altrove?

- L'inizio del prompt AI, Mission, JSON formato, regole condivise. Questi sono i primi caratteri per ogni NPC: ogni modifica ripristina la cache dell'intero prompt AI per tutti. Ecco perché le regole mondiali si trovano alla fine della parte condivisa.
- La parte del relatore (passaporto, briefing, conoscenze) che viene inserita riscrivere tutto fino al limite di ogni modifica. Ecco perché le note dei personaggi seguono la storia.
- All'interno della cronologia della conversazione. La cronologia cresce alla fine e viene letta dalla cache in pezzi; inserire dentro sposterebbe la finestra. La scrittura alla storia è solo aggiunta (`AddHistoryNote`).
- Il campo `response` e le descrizioni del campo di risposta. Questa è la parte condivisa in cache, e cambiare il formato della risposta avrebbe rotto la propria parsimonia del AI Influence.
- Prompti di servizio (selezione del prossimo altoparlante, riassunti della memoria). Una piccola cache e un formato di risposta rigoroso; i moduli aggiuntivi non hanno motivo di esserci.

---

## 🎬 Scene, missioni e conversazioni in tempo reale (API 2)

`AIInfluenceApi.Scene` opera in scena dal vivo (città, castello, villaggio, mappa). Solo il filo principale. Identificazioni di persona: identificazione dell'eroe del gioco o `scene_agent_N`. Ogni chiamata ritorna `false` quando non può essere fatta (nessuna scena, la persona non è qui, c'è una lotta).

| Chiamata | Che cosa fa |
|---|---|
| `Scene.ApproachPlayer(modId, personId, situation)` | La persona si avvicina al giocatore e prima parla di `situation` — che cosa sono venuti per, detto loro come la loro ragione (in inglese). |
| `Scene.StartNpcTalk(modId, personId, otherId, purpose)` | La persona va ad un'altra e ne parlano `purpose`; il giocatore può ascoltare. |
| `Scene.SubmitPlayerLine(modId, text)` | Indica una linea per il giocatore nel cerchio del giocatore (ad esempio da input vocali). |
| `Scene.SubmitPlayerAct(modId, act)` | Un atto visibile del giocatore senza parole nel cerchio del giocatore: `bows deeply`, `winks at her`. |

---

## 🦠 Malattie (API 2)

`AIInfluenceApi.Diseases` E' il sistema di malattie del mod: focolai negli insediamenti, eroi e truppe malati, quarantena. Solo il filo principale. Quando il giocatore ha disattivato il sistema malattia (`Features.Diseases == false`), legge restituire liste vuote e scrive restituire `false`/`null`. Tutto segue le proprie regole del mod: immunità, trattamento, diffusione, morte per gravità 3+ (possibile da 80% progresso, certo a 100%), effetti duraturi dopo gravità 4–5. Ospedali, erbe, corsi e forza dell'effetto: vedere "Ospedali, Erbe e trattamento (API 4)".

Leggere

| Chiamata | Che cosa restituisce |
|---|---|
| `Diseases.GetActive()` | Tutte le malattie attive: focolai e quelli stagionali (`DiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity` 1–5, `SettlementId` (`null` per stagionali), `SpreadRate`, `DurationDays`, `DaysLeft`, `Quarantined`). |
| `Diseases.Get(diseaseId)` | Una malattia, o `null` quando non è nota o è finita. |
| `Diseases.GetHeroDiseases(heroId)` | Che cosa il eroe del gioco è malato di ora (`HeroDiseaseInfo`: `DiseaseId`, `Name`, `Severity`, `Progress` 0–100, `Treated`, `InfectedDay`). |
| `Diseases.GetPartyDiseases(partyId)` | Soldati malati e prigionieri di un gruppo di truppe (`PartyDiseaseInfo`: `InfectedTroops`, `Progress`, `Prisoners`). |
| `Diseases.IsQuarantined(settlementId)` | Se l'insediamento è in quarantena (a causa di una malattia o per ordine). |

Scrittura

| Chiamata | Che cosa fa |
|---|---|
| `Diseases.StartOutbreak(modId, new DiseaseDraft { … })` | Un nuovo focolaio in un insediamento; da lì si diffonde a persone, gruppi di truppe e luoghi vicini come qualsiasi altro. Necessità `Name`, `Description`, `SettlementId`; il resto è facoltativo: `Type`, `Severity`, `DurationDays`, `SpreadRate`, sanzioni (`PhysicalSkillPenalty`, `CombatDamageModifier`, `CombatDefenseModifier`, `CombatSpeedModifier`, `MapSpeedModifier`, `MoraleModifier`), `DeathChance`. I valori sono fissati ai limiti MCM del giocatore. Ritorna l'identificazione della malattia. Un focolaio non è una notizia da sola: se la gente dovrebbe saperlo, chiama `World.ReportLocalNews` o `World.PublishEvent`. |
| `Diseases.SpreadTo(modId, diseaseId, settlementId)` | Porta una malattia in un altro insediamento (un focolaio nuovo e più breve della stessa malattia, come quando una caravana la porta). `null` quando il posto ha già una malattia. |
| `Diseases.InfectHero(modId, heroId, diseaseId)` | Infeziona un eroe del gioco. `false` per un bambino, un eroe di gioco che lo ha già, si è ripreso prima o è immunizzato, gli stessi controlli di infezione naturale. |
| `Diseases.InfectParty(modId, partyId, diseaseId, count)` | Infecta fino a `count` truppe sane di un gruppo di truppe. |
| `Diseases.CureParty(modId, partyId, diseaseId = null)` | Le truppe malate e i prigionieri di un gruppo di truppe si riprendono al prossimo controllo giornaliero. |
| `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` | L'epidemia finisce ora, come se il suo tempo fosse scaduto; con `cureEveryone` anche i malati si riprendono. |
| `Diseases.ChangeProgress(modId, heroId, diseaseId, delta)` | Si muove la malattia di un eroe del gioco: aiuta negativamente, peggiora positivamente. A 0 l'eroe del gioco si riprende al prossimo controllo giornaliero; da 80 una malattia di gravità 3+ può uccidere, a 100 lo fa. `diseaseId = null` — tutte le loro malattie. Ritorna il nuovo progresso. |
| `Diseases.CureHero(modId, heroId, diseaseId = null)` | Cura immediatamente, come recupero naturale: immunità a tale malattia, effetti duraturi della gravità 4–5 rimanere. |
| `Diseases.SetQuarantine(modId, settlementId, quarantined, days = 0)` | Quarantena un insediamento o lo solleva, chiunque lo possieda (come un ordine di un sovrano). `days = 0` — finche' non viene sollevato. |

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

## 🏥 Ospedali, erbe e cure (API 4)

`AIInfluenceApi.Hospitals` e le nuove chiamate `AIInfluenceApi.Diseases` coprono la medicina del mod dal AI Influence 7.0.5. Solo il filo principale. Con il sistema di malattia spento, le letture sono vuote e scrive ritorno `false`/`null`. Bandiera caratteristica: `Features.Hospitals`.

Come funziona:
- Ogni città ha un edificio "ospedale" e ogni castello un "infermeria", livelli 1–3. Il giocatore e l'IA li costruiscono. In un nuovo gioco ogni capitale del regno inizia con un ospedale di livello 3.
- Il trattamento ospedaliero è un trattamento con erbe comuni, x1.0 ovunque (dal 7.1 non dipende più dal livello ospedaliere o dal capitale). Niente erbe comuni, nessun trattamento ospedaliero. Solo le erbe acquistate per il corso guariscono meglio: rare x1.3, preziose x1.6, eccezionali x2.0, leggendarie x2.5.
- Il livello dell'ospedale determina il medico (Medicina 30/80/140, un guaritore di villaggio 30; l'infrastruttura pulita del governatore e il buon alloggio del paziente lo elevano un passo, fino a 200) e quante e quali erbe produce. Una capitale produce il 25% in più di erbe e da sola fa quelle leggendarie (con un ospedale di livello 3).
- Il trattamento ospedaliero cura la gravità 1–3. La gravità 4 ha bisogno di erbe rare o più forti, la gravità 5 eccezionale o leggendaria. Un percorso più debole sostiene solo la malattia.
- Il prezzo del trattamento ospedaliero segue la prosperità del luogo rispetto agli altri del suo genere (x 0.7–1.6; un villaggio paga 80% della sua città) e lo stock di erbe comuni.
- Gli ospedali trasformano le erbe in un magazzino. I villaggi ottengono le erbe comuni, rare e preziose dalla loro città: tutti i villaggi della città insieme mantengono il 20% del suo stock attuale, condiviso in modo uguale. Le scorte si rovinano del 5% al giorno; gli abitanti delle città e dei villaggi le usano.
- Utilizzare. Un corso di un eroe di gioco o una protezione prende 1 bundle; le truppe prendono 0.2 bundle per soldato malato. La scorta è frazionaria: un'erba fa le cure mentre copre il percorso (0,9 bundle: quattro soldati, non un eroe di gioco).
- L'IA cura ogni malattia e nessuno viene curato gratuitamente: un eroe paga (un signore viene aiutato dal capo del clan), una caravana dalla sua borsa, i villaggieri attraverso il capo del loro villaggio, una pattuglia attraverso il proprietario del suo insediamento.
- **Identificazione delle erbe**: `herb_common`, `herb_rare`, `herb_valuable`, `herb_exceptional`, `herb_legendary`.

Leggere

| Chiamata | Ritorno |
|---|---|
| `Hospitals.GetMedicalLevel(settlementId)` | `MedicalLevelInfo`: `MedicalLevel` (sempre 1 dal 7.1: quanto si raggiunge il trattamento ospedaliero), `HospitalLevel` 1–3 (0 per un villaggio), `HospitalBuildingId`, `IsCapital`, `DoctorMedicine` (il medico, il governatore perck contato), `CareQuality` (sempre 1.0 dal 7.1), `CareShortOfHerbs` (sotto 0,2 erbe comuni: nessun trattamento ospedale qui). |
| `Hospitals.GetHerbs()` | Le cinque erbe (`HerbInfo`): `Id`, `Name`, `Strength` 1–5, `TreatmentQuality`, `CuresUpToLevel` 1–3 (che gravità un corso con questa erba cura: 2 — gravità 4, 3 — una piaga), `ImmunityBonus`, `ProtectionDays`, prezzi di base, `MadeFromHospitalLevel`. |
| `Hospitals.GetHerbStock(settlementId)` | Lo stock di una città, un castello o un villaggio (`HerbStockInfo`): `Stock` in bundle, `DailyIncome`, `Normal` (il prezzo è x1 lì: 10 giorni di produzione per una città o un castello; per un villaggio la sua parte del 20% dello stock della sua città), `Limit`, `PriceFactor` (x0.8–x1.75), `ProtectionPrice`. |
| `Diseases.GetProtection(heroId)` | L'erba che protegge un eroe di gioco ora (`ProtectionInfo`: `HerbId`, `ImmunityBonus`, `DaysLeft`) o `null`. |
| `Diseases.GetHeroEffects(heroId)` | Ciò che tutte le malattie di un eroe di gioco portano via ora, insieme (`DiseaseEffectsInfo`: danni, armature, velocità di battaglia, precisione, moltiplicatori di velocità della mappa, morale, abilità fisiche). Ogni malattia è forte quanto il suo progresso (metà a 0%, piena a 100%); sono inclusi gli effetti duraturi delle malattie gravi. |

I dati esistenti hanno ottenuto nuovi campi:
- `DiseaseInfo.RequiredMedicalLevel` e `DiseaseInfo.Effects` (piena forza);
- su `HeroDiseaseInfo` e `PartyDiseaseInfo`:
  - `RequiredMedicalLevel`;
  - `EffectStrength` 0.5–1;
  - `Course`: `none`, `curing`, `holding` (solo impedisce la malattia) o `aftercare`;
  - `CourseDaysLeft`, `CourseHerbId`;
- su un gruppo di truppe, anche `Treated`.

Scrittura

| Chiamata | Che cosa fa |
|---|---|
| `Hospitals.AddHerbs(modId, settlementId, herbId, bundles)` | Porta le erbe in un luogo (una caravana, la ricerca di un erborista), fino a 10000 in una volta, al di sopra del limite di produzione se si desidera. Ritorna il nuovo stock. |
| `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` | Toglie le erbe (un furto, un incendio, una ricquisizione), mai sotto lo zero. |
| `Hospitals.SetHospitalLevel(modId, settlementId, level)` | Si impone il livello dell'ospedale o dell'infermeria 1–3, come se fosse stato costruito o danneggiato. I punti di costruzione sono tenuti. `false` per un villaggio. |
| `Diseases.StartTreatment(modId, heroId, diseaseId, settlementId, herbId = null, payerId = null)` | Inizia un corso per una malattia di un eroe di gioco in un luogo, come farebbe l'ospedale. `herbId = null` — Trattamento ospedaliero (erba comuni, x1.0), altrimenti un'erba dal suo stock; il corso prende fascicoli della sua erba (`false` quando non ci sono). `payerId` paga il prezzo abituale (`false` quando manca l'oro), `null` free. Un'erba troppo debole per la malattia lo tiene solo. `false` mentre si svolge un corso o una sua assistenza post-terapia. |
| `Diseases.StartTroopTreatment(modId, partyId, diseaseId, settlementId, herbId = null, payerId = null, prisoners = false)` | Lo stesso per le truppe malate di un gruppo di truppe (o prigionieri): un corso per la peggiore ondata non trattata della malattia (le onde mantengono il proprio progresso e non si uniscono), 0,2 fascio per soldato malato; `false` quando lo stock non copre l'intera ondata. |
| `Diseases.StopTreatment(modId, heroId, diseaseId = null)` / `StopTroopTreatment(modId, partyId, diseaseId = null, prisoners = false)` | Finisce il corso e le cure posteriori ora (qualsiasi, non solo la tua). Niente viene rimborsato. |
| `Diseases.GiveProtection(modId, heroId, herbId, days = 0)` | Protegge un eroe del gioco con un'erba, libera e non da una scorta (un regalo, una pozione del tuo mod): il suo bonus di immunità per `days` (0 = il termine della stessa erba, massimo 365). Sostituisce l'antica protezione. |
| `Diseases.RemoveProtection(modId, heroId)` | Toglie la protezione delle erbe. |

```csharp
// A herbalist's caravan brings rare herbs to Pravend
AIInfluenceApi.Hospitals.AddHerbs("my_mod", "town_V1", "herb_rare", 20);

// A lord with a plague is treated with the legendary herb at his own cost, if the place has it
var plague = AIInfluenceApi.Diseases.GetHeroDiseases("lord_1_1").FirstOrDefault(d => d.Severity >= 5);
if (plague != null)
    AIInfluenceApi.Diseases.StartTreatment("my_mod", "lord_1_1", plague.DiseaseId, "town_V1", "herb_legendary", payerId: "lord_1_1");
```

---

## ⚔️ Battaglie e comando delle truppe (API 6)

Nelle battaglie di campo (e nelle battaglie armate all'interno degli insediamenti) i signori comandano le loro truppe attraverso l'AI — l'impostazione "Battle Tactics AI". `AIInfluenceApi.Battle` permette ad un modulo aggiuntivo di leggere il campo, ascoltare gli ordini, dare i propri e insegnare ai comandanti nuovi ordini.

Tutto qui funziona solo all'interno di una battaglia del genere e solo sul filo principale. Al di fuori si legge ritorno `null` o una lista vuota e si scrive ritorno `false`. Se il giocatore ha il sistema acceso: `AIInfluenceApi.Features.BattleTactics`.

Una formazione ha un nome ovunque: `T<team index>F<slot>`, ad esempio `T1F2`. Resta lo stesso per tutta la battaglia. L'oggetto del gioco: `Mission.Current.Teams.First(t => t.TeamIndex == info.TeamIndex).GetFormation((FormationClass)info.FormationIndex)`.

### Leggere

| Chiamata | Dati |
|---|---|
| `Battle.Get()` | `BattleInfo`: tempo, squadre, ciascuna con il suo comandante e le sue formazioni |
| `Battle.GetFormation("T1F2")` | Una formazione |
| `Battle.GetCommanders()` | Chi comanda attraverso l'IA ora, quali formazioni, il suo ultimo piano |
| `Battle.IsActive` | Se una battaglia con il comando AI sta andando avanti |

`BattleFormationInfo`: `Kind` (infanteria, archeri...), `Men`, `Lost`, `LostLastMinute`, `Morale`, `Tier`, `X`/`Y`, `Bowshot`, `Movement` (carga, avanzamento, movimento, tenuta, caduta, ritiro), `MoveX`/`MoveY`, `TargetId`, `Arrangement`, `CustomOrder`, `HoldingFire`, `Dismounted`, `Combat` (idle, melee, under_ranged, combattimento, fuga), `CaptainId`, `NearestEnemyId`, `NearestEnemyDistance`, `Word` (ordine permanente del capitano nelle parole).

`Control` — che decide la formazione ora: `player`, `ai_commander` (il signore dell'ospite attraverso l'IA), `ai_captain` (il suo capitano attraverso l'AI), `native` (l'IA di battaglia del gioco), `mod` (tenuto dall'ordine di un modulo aggiuntivo).

### Ordini

```csharp
// Cavalry T1F3 charges the enemy archers T0F2; for 60 seconds its own commander leaves the order alone.
bool ok = AIInfluenceApi.Battle.GiveOrder("my.mod",
    new BattleOrder { Formation = "T1F3", Movement = "charge", Target = "T0F2" },
    out string refusal, holdSeconds: 60);

// Give the formation back to its commander (or to the game's battle AI when it has none).
AIInfluenceApi.Battle.ReleaseFormation("my.mod", "T1F3");
```

Le parole sono quelle che i comandanti di AI utilizzano: `Movement` — `charge`, `advance`, `move` (needs `X` e `Y`), `hold`, `fall_back`, `follow`, `retreat`, `auto` (ritorno alla battaglia AI del gioco); `Arrangement` — `line`, `shield_wall`, `loose`, `circle`, `square`, `skein`, `column`, `scatter`; `Form` — `deep`, `wide`, `wider`; `Firing` — `fire_at_will`, `hold_fire`; `Mount` — `mount`, `dismount`. Solo ciò che è impostato cambia.

- Può essere ordinata la formazione di qualsiasi squadra.
- `holdSeconds` per una formazione che ha il proprio comandante o capitano di IA: lascia l'ordine da solo per così tanto tempo. Una formazione senza uno mantiene l'ordine finché non lo rilasci.
- Quando l'ordine non viene eseguito, `GiveOrder` restituisce `false` e `refusal` dice perché (un punto al di fuori del campo, nessuna via di passaggio, la formazione lo fa già, il veto di un altro modulo aggiuntivo).

| Chiamata | È | Ritorna con |
|---|---|---|
| `GiveOrder(modId, order, out refusal, holdSeconds)` | Un ordine a una formazione | `ReleaseFormation` |
| `TellCaptain(modId, formationId, text, from)` | Un ordine permanente in parole: il capitano lo svolge da solo fino al prossimo. Ha bisogno di una formazione con un capitano pensante | `ClearWord` |
| `SubmitPlayerCommand(modId, text)` | Un ordine parlato per conto del giocatore, come Alt+B | — |
| `RequestDecision(modId, heroId, reason)` | Il comandante decide ora invece che al suo turno; `reason` è quello che gli viene detto ("i rinforzi sono arrivati") | — |
| `Shout(modId, heroId, text)` | Un eroe del gioco sul campo grida queste parole: registro dei messaggi, testo sopra la testa e voce seguono le stesse regole di ascolto | — |

### Cosa dicono ai comandanti

| Chiamata | Dove va | Rimuovere con |
|---|---|---|
| `SetRules(modId, text)` | Regole di battaglia per tutti i comandanti di IA (in inglese, senza limite di lunghezza), dopo il file di regole del giocatore | `SetRules(modId, null)` |
| `SetCommanderNote(modId, heroId, text)` | Nota per un comandante o un capitano, indicata in ciascuna delle sue decisioni (senza limite di lunghezza) | `SetCommanderNote(modId, heroId, null)` |

Le regole si trovano nella parte fissa dell'intelligenza artificiale di un comandante: cambiarle raramente, ogni cambiamento rende i comandanti rileggere l'intero. Le note si trovano nella parte che cambia e non si rompono nulla.

### Chi comanda?

| Chiamata | È | Invalidato con |
|---|---|---|
| `SetTeamAiCommand(modId, teamIndex, false)` | Spegna il comando AI per una squadra: l'AI della battaglia del gioco guida le sue formazioni, nessuna richiesta | la stessa chiamata con `true` |
| `SetHeroAiCommand(modId, heroId, false)` | Lo stesso per un eroe di gioco, comandante o capitano. | la stessa chiamata con `true` |
| `SetCommander(modId, teamIndex, heroId)` | Nomi del comandante di una squadra (eroe di gioco vivo sul campo in quella squadra) | `SetCommander(modId, teamIndex, null)` |

Tutto questo dura fino alla fine della battaglia. Non si può prendere il comando del giocatore.

### I tuoi ordini.

Un modulo aggiuntivo può insegnare ai comandanti un nuovo ordine, una manovra, una formazione o qualsiasi altra cosa. L'ordine è elencato accanto a quelli incorporati, un comandante di IA lo sceglie se stesso quando lo ritiene opportuno, e il tuo codice lo esegue. Anche il giocatore può usarlo quando comanda in parole.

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

| `Kind` | Come lo scrive l'IA | Per |
|---|---|---|
| `Movement` | `"movement": "feigned_retreat"` | Un modo di muoversi o di combattere; sostituisce l'attuale ordine di movimento |
| `Arrangement` | `"arrangement": "tortoise"` | Forma della formazione |
| `Extra` | `"special": "war_cry"` | Qualsiasi altra cosa, accanto ai soliti campi |

- Nome: lettere minori, cifre e `_`, da 2 a 40 caratteri, diversi dagli ordini integrati e dagli ordini di altri moduli aggiuntivi.
- `Description` è richiesto: il modello impara da solo cosa fa l'ordine e quando si adatta. Scrivetela in inglese, una o due frasi.
- `Execute` riceve `FormationId`, `TeamIndex`, `FormationIndex`, `CommanderId`, `Argument`, e `TargetId` e `X`/`Y` quando il comandante le ha date.
- Tornare `true` quando le truppe hanno preso l'ordine. Per rifiutare, restituire `false` e riempire `Refusal`: un comandante di IA viene detto il motivo e decide di nuovo.
- Tu trasferi le truppe da solo. Se la manovra richiede tempo, guidala dal tuo `MissionBehavior`; mentre un ordine `Movement` è in esecuzione, il rapporto sul campo del comandante mostra la formazione come eseguendo "falso_retiro" e `BattleFormationInfo.CustomOrder` conserva il suo nome. Il prossimo ordine di movimento la ripudiera'.
- Rimuovere un ordine: `UnregisterOrder(modId, name)`.

### Eventi di battaglia

Subscrivere con `AIInfluenceApi.Battle.<Event> += ...`. Arrivano tutti sul filo principale.

| Evento | Quando |
|---|---|
| `Started` / `Ended` | Una battaglia con il comando dell' AI è iniziata / terminata |
| `OrderChecking` | Un ordine è in procinto di essere eseguito (di un comandante di IA, di un giocatore o di un modulo aggiuntivo). `Cancel = true` si ferma; il comandante viene informato `CancelReason` |
| `OrderGiven` | Un ordine è stato eseguito; `Order` contiene solo ciò che è realmente cambiato |
| `ShoutChecking` | Un comandante sta per gridare: `Text` può essere sostituito, `Cancel = true` lo tiene zitto |
| `CommanderShouted` | Un comandante gridò; `PlayerNear` — se il giocatore avesse sentito |
| `CommanderChanged` | Il comandante di una squadra è cambiato . |
| `WordGiven` | Un capitano riceveva un ordine permanente in parole (dal giocatore, da un comandante di IA o da un modulo aggiuntivo) |
| `PlayerCommanded` | Il giocatore ha dato un ordine con parole (prima che l'IA lo trasformasse in ordini) |

```csharp
// The king forbade retreat: nobody leaves the field.
AIInfluenceApi.Battle.OrderChecking += info =>
{
    if (info.Order.Movement == "retreat") { info.Cancel = true; info.CancelReason = "the king forbade retreat"; }
};
```

## 👶 Nascite e genitorialità (API 6)

La sezione `AIInfluenceApi.Family`. Solo filo principale; il giocatore è `main_hero` in ID.

Come AI Influence I dati del gioco sono ciò che la gente sa. La verità viene tenuta a parte e raccontata alla madre da sola.

- Il figlio di una donna sposata da un altro uomo è scritto come il padre, il figlio vive nel loro clan. Solo la madre conosce il vero padre.
- Una donna non sposata (che ha un clan) il bambino non ha un padre nei dati del gioco e vive nel clan della madre. Un padre appare quando viene chiamato: per la parola della madre e con il consenso dell'uomo, dandogli il figlio, o sposando la madre.
- Il mod tiene un diario di intimità. L'uomo che si è letto con la donna all'interno `ConceptionWindowDays` del concepimento sente la nascita come qualcuno vicino a lei e sa che il bambino può essere suo. Solo un tale uomo (o il vero padre) sarà nominato da un NPC di sua spontanea volontà.
- **Un bambino muore nel gioco solo nato morto**: non esiste un eroe del gioco. Anche il padre di tale nascita può essere nominato, mentre la sua registrazione dura (21 giorni).

### Leggere

| Chiamata | Ritorno |
|---|---|
| `Family.GetParentage(childId)` | `ParentageInfo`: `MotherId`, `FatherId` (il padre conosce la gente; `null` — nessuno nominato), `RealFatherId` (il padre solo la madre conosce, quando diverso), `MaybeFatherIds` (chi può essere nominato), `ClanId`, `IsAlive`, `IsMinor` |
| `Family.GetRecentBirths()` | Nascite degli ultimi 21 giorni e notizie "un padre è stato chiamato" (`IsNaming`), più recente prima: `BirthInfo` con `MotherId`, `FatherId`, `RealFatherId`, `MaybeFatherIds`, `ChildIds`, `Stillborn`, `DaysAgo`, `SettlementId` |
| `Family.GetChildrenWithoutFather(motherId)` | Figli vivi di questa madre senza padre che non ha nome davanti alla gente |
| `Family.GetIntimacies(womanId)` | Il diario "chi ha letto con questa donna e quando" (`IntimacyRecord`: `ManId`, `DaysAgo`); conservato per circa la durata di una gravidanza |
| `Family.ConceptionWindowDays` | Quanti giorni dopo il concepimento un uomo può pensare che il bambino sia suo (3 con la solita gravidanza di 36 giorni) |

### Scrittura

| Chiamata | Che cosa fa | Riprendo . |
|---|---|---|
| `Family.NoteIntimacy(modId, womanId, manId, daysAgo = 0)` | Scrive un'intimità nella rivista: per un modulo aggiuntivo con intimità propria (tra due NPCs, ad esempio). Non inizia la gravidanza | `Family.ForgetIntimacy(modId, womanId, manId)` — Ritorna quante voci sono state rimosse |
| `Family.NameFather(modId, childId, manId)` | Chiama un uomo il padre davanti alle persone: è scritto come il padre nel gioco, il bambino rimane dove vive. Un modulo aggiuntivo può indicare il nome di qualsiasi uomo adulto vivente; se non è il vero padre, il vero rimane con la madre. `false` quando un padre è già nominato | `Family.UnnameFather(modId, childId)` |
| `Family.UnnameFather(modId, childId)` | Il padre è sconosciuto alle persone di nuovo; l'uomo che è stato scritto rimane come il vero padre, conosciuto alla madre. `false` per un figlio del marito della madre | `Family.NameFather` |
| `Family.SetRealFather(modId, childId, manId)` | Sta mettendo il padre solo la madre sa di. Non cambia nulla in quello che la gente sa | La stessa chiamata con `null` |
| `Family.AddMaybeFather(modId, childId, manId)` | Aggiunge un uomo a quelli che possono essere chiamati il padre di un bambino senza uno | `Family.RemoveMaybeFather(modId, childId, manId)` |
| `Family.HandOver(modId, childId, toParentId)` | Trasporta un bambino minore nel clan dell'altro genitore secondo le stesse regole di un discorso: sono la madre e il padre, non sposati tra loro, il bambino vive nel clan del donatore. Un padre non ancora nominato viene chiamato da questo | Passalo dall'altra parte . |

### Eventi

Subscrivere con `AIInfluenceApi.Family.Events.<Event> += ...`.

| Evento | Quando |
|---|---|
| `PaternityDeciding` (`BirthDecision`) | Il gioco ha appena partorito un bambino (o un nati morto) e il mod non ha ancora cambiato nulla. `Handling` contiene ciò che il mod sta per fare: `Vanilla`, `HusbandAsFather` o `MotherAlone`. Set `Vanilla` per mantenere il padre e il clan come decise il gioco. La notizia della nascita è registrata in entrambi i casi. |
| `ChildBorn` (`BirthInfo`) | Una nascita è stata registrata: chi la gente prende per il padre, chi è veramente, chi può pensare che il bambino sia il suo |
| `FatherNamed` (`FatherNamedInfo`) | Un padre veniva nominato davanti alla gente. `By`: `Word` (la parola della madre e il consenso dell'uomo), `HandOver`, `Marriage`, `Mod`. Per un bambino nato morto `ChildId` è `null` e `Stillborn` è `true` |
| `ChildHandedOver` (`ChildHandOverInfo`) | Un bambino trasferito all'altro genitore: `FromId`, `ToId`, `FatherNamed` |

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

## 🌍 Azioni dell’IA nel mondo di gioco (API 8)

Sezione `AIInfluenceApi.Embodiment`. Solo filo principale; il giocatore è `main_hero` in ID.

> La versione iniziale. Il sistema è nuovo (AI Influence 8.0) e cambierà. Non codificare i nomi delle capacità e i loro campi `Embodiment.GetCapabilities()`.

Come funziona in AI Influence. Il testo di una ricerca, un evento mondiale o una dichiarazione di un governante viene letto da una richiesta separata di AI che decide cosa appare nel gioco. Il risultato è uno scenario in fase:

- Esseri (`Beings`) — di chi e di cosa parla il testo. O quelli reali del gioco (un eroe del gioco, un clan, un regno, un insediamento, un nascondiglio, un gruppo di truppe) o quelli fatti da una descrizione: un gruppo di troppe sulla mappa, una cosa in una scena, una persona, segnalati residenti di una scena.
- Atti (`Runs`, strato `does`) — cosa fa un essere: viaggia, pattuglia, porta merci, raccoglie un esercito.
- Orologi (`Runs`, strato `watch`) — che il gioco deve notare: un gruppo di truppe distrutto, una cosa raccolta, beni venduti, un prigioniero libero. Un orologio che si è realizzato è "il passo è fatto".
- Fatti (`Facts`) — cosa è già successo, linee scritte dal codice. Gli eventi e le dichiarazioni successive vengono scritte da loro, e i personaggi parlano da loro.

Uno scenario in scena vive mentre qualcosa è in corso, poi si conclude: i veri signori tornano ai loro affari, fanno unire gruppi di truppe a una guarnigione, le cose vengono tolte dalle scene. I fatti restano registrati.

Ciò che il sistema non fa mai e nemmeno il tuo scenario in scena: non dichiara guerra o pace, non cambia la prosperità, il cibo o la lealtà di un insediamento, e non decide l'esito di una battaglia, la prigionia o la morte. I risultati arrivano solo dal gioco.

Se il sistema è in funzione: `Features.WorldActions` (eventi mondiali, dichiarazioni e scenari in fase di moduli aggiuntivi) e `Features.AdvancedQuests` (quests).

### Leggere

| Chiamata | Ritorno |
|---|---|
| `Embodiment.GetActive()` | scenari in fase che sono in corso o che si concludono, più antichi in primo luogo (`StagingInfo`) |
| `Embodiment.GetAll()` | L'intero registro, anche quelli finiti: i loro fatti sono conservati |
| `Embodiment.Get(stagingId)` | Uno scenario in fase per id (`stage_12`), finito o meno |
| `Embodiment.GetBySource(source)` | Scenari in fase attiva di una fonte: `quest:<quest id>`, `event:<event id>`, il tuo `mod:<modId>:<key>`. Una fonte può avere più: una ricerca viene rilegata a ciascuna delle sue aggiornamenti |
| `Embodiment.GetOwn(modId, key = null)` | Scenari in fase attiva del modulo aggiuntivo; con una chiave only those under it |
| `Embodiment.GetFor(gameId)` | Scenari in scena attivi in cui questo eroe di gioco, gruppo di truppe, insediamento, clan o regno partecipa |
| `Embodiment.IsCreatedParty(partyId)` | Il gruppo di truppe è stato creato da uno scenario in scena e continua a fare affari . |
| `Embodiment.IsLedParty(partyId)` | Il gruppo di truppe (un vero signore o un fatto) è guidato da uno scenario in scena in questo momento: i suoi ordini non sono suoi. Lascia stare l'intelligenza artificiale, o cancelli prima lo scenario in scena. |
| `Embodiment.GetCapabilities()` | Tutto ciò che il motore può eseguire (`does`) e notare (`watch`), con campi e significati — l'elenco stesso l'IA è dato |
| `Embodiment.SourceOf(modId, key = null)` | La fonte dei scenari in scena: `mod:<modId>` o `mod:<modId>:<key>` |

`StagingInfo`: `Id`, `Source`, `SourceKind` (`quest`, `event`, `statement`, `mod`), `SourceId` (id della ricerca o dell'evento; chiave di un modulo aggiuntivo), `ModId`, `Key`, `AuthorId`, `What`, `Words` (il testo stesso), `Beings`, `Runs`, `Facts`, `CreatedDay`, `Closing`, `Done`, `Description` (lo scenario in scena in una riga inglese — il modo in cui gli eventi, le dichiarazioni e i personaggi vengono raccontati di esso). E' un'istantanea: non cambia dopo averla presa.

`StagedBeingInfo`: `Ref` (un nome breve all'interno dello scenario in scena), `Kind` (`StagedBeingKinds`), `GameId` (l'id nel gioco; separato dalla virgola per un clan con diversi gruppi di truppe; `null` per una cosa e per i residenti), `Created` (fatto dallo scenario in scena, o reale), `Name`, `Count`, `SettlementId` e `Inside` (dove una cosa giace o i residenti si trovano), `GoodsItemId` (l'oggetto del gioco una cosa diventa nelle mani del giocatore), `Gone`.

`StagedRunInfo`: `Layer` (`does` / `watch`), `Name` (la capacità), `Who` (un essere `Ref`), `Label` (etichetta di un orologio), `State` (`waiting`, `running`, `done`, `failed`), `FailReason`, `Fields` (i campi dell'entrata come testo), `Target` e `Progress` (un orologio: quante unità attende e quante sono fatte ̇ pezzi di una cosa, monete, uomini; 1 per un semplice orologio).

### Rifiuto e cancellazione

| Chiamata | Che cosa fa |
|---|---|
| `Embodiment.Events.Checking` (`StagingCheck`) | Un scenario in fase sta per essere accettato: il mod o un modulo aggiuntivo; non è ancora stato realizzato nulla. `check.Refuse("reason")` la ricerca, l'evento o la dichiarazione rimangono parole semplici |
| `Embodiment.Cancel(modId, stagingId)` | Sconfigge ogni scenario in scena: le azioni si fermano, i signori tornano ai loro affari, i gruppi di truppe tornano a casa, le cose vengono rimosse. I fatti registrati rimangono. La ricerca o l'evento il cui scenario stagionale hai cancellato continua come testo semplice |
| `Embodiment.CancelOwn(modId, key = null)` | Riduce gli scenari in scena del modulo aggiuntivo; restituisce quanti |

### Il tuo scenario in scena

Due vie di ingresso. Entrambi funzionano mentre l'impostazione "AI Acts in the World" è acceso; se viene spento più tardi, lo scenario in fase si conclude come qualsiasi altro.

Pronto fabbricato, senza AI — `Embodiment.Stage(modId, draft)`. Chi esiste, cosa fa e cosa deve essere guardato. Il motore controlla la bozza come controlla gli scenari in scena dell'IA: trova ciò che è reale, fa il resto e lascia cadere ciò che non può eseguire, con una ragione. Ritorna `StagingResult`: `Id` e `Accepted`, `Problems` (cosa è stato abbandonato e perché; uno scenario in fase può essere accettato in parte), `Pending` (il progetto ha una nuova persona, il cui carattere l'IA scrive prima — il risultato viene come `Accepted` o `NotStaged`).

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

Regole di progetto:

- `Real` E' un vero essere del gioco, non c'è bisogno di altro. Senza `Real` il motore è: `party`, `thing`, `person`, `resident`. Non si può fare un accordo, un clan e un regno.
- Le parole in `Looks`, `Goods`, `Carries` sono in inglese semplice: il motore le cerca nei cataloghi del gioco (truppe, modello di una cosa, merci). Prima la parola più rivelatrice.
- Un gruppo di truppe di una parte che ha i propri signori (`Of` è un nome di clan) viene eseguito da un vero e proprio signore libero; un nuovo gruppo di truppa viene sollevato solo quando non c'è nessuno.
- Una cosa chiamata misura di beni (`Goods`) diventa quell'oggetto di gioco nelle mani del giocatore. Un oggetto reale viene utilizzato quando la scena ne ha già uno.
- `Commands = true` (necessità `AuthorId`): l'autore dà ordini al proprio popolo, come un sovrano in una dichiarazione. Solo il suo popolo può essere spostato allora.
- I nomi delle capacità e dei campi provengono da `GetCapabilities()`. Un campo che nome di un essere prende un `Ref` dello stesso disegno o un vero id. Qualsiasi atto può anche contenere `days` (si termina dopo quel lungo tempo) e `until` (l'etichetta di un orologio: si termina quando ciò si verifica). `whom` prende `caravans`, `villagers`, `bandits`, `lords`, `main_hero`, un nome di clan o di regno, o un `Ref`.
- Gli eventi mondiali, le dichiarazioni e coloro che partecipano conoscono il tuo scenario in scena: leggono `What`, `Words` e i fatti.

Da un testo, attraverso l'IA — `Embodiment.StageText(modId, key, text, authorId = null, what = null, commands = false, knownIds = null)`. Un testo in qualsiasi lingua va nello stesso modo di un evento mondiale: l'IA decide cosa ne appare nel gioco. Costi una richiesta breve (due quando il testo contiene nomi che non figurano in `knownIds`). `true` — il testo è stato preso; come è finito viene come `Accepted` o `NotStaged` con la fonte.

```csharp
AIInfluenceApi.Embodiment.StageText("my_mod", "rumour_17",
    "They say a gang has turned up near Savent and robs the grain carts.",
    what: "A rumour spread by the mod My Mod", knownIds: new[] { "village_V3_2" });
```

Un fatto tuo — `Embodiment.AddFact(modId, stagingId, text)`: Una linea su ciò che è realmente accaduto. I personaggi parlano più tardi da fatti e gli eventi sono scritti da loro, quindi non mettete piani o ipotesi lì. Ritorna con `Embodiment.RemoveFact(modId, stagingId, text)`.

| Aggiunto | Come riprenderla |
|---|---|
| `Embodiment.Stage`, `Embodiment.StageText` | `Embodiment.Cancel(modId, stagingId)` o `Embodiment.CancelOwn(modId, key)` |
| `Embodiment.AddFact` | `Embodiment.RemoveFact(modId, stagingId, text)` |

### Eventi

Abbonamento: `AIInfluenceApi.Embodiment.Events.<Event> += ...`.

| Evento | Quando |
|---|---|
| `Checking` (`StagingCheck`) | Prima di accettare uno scenario in fase; può essere rifiutato (vedere sopra). `Staging.Id` è ancora `null`, non sono ancora noti le identità degli esseri da realizzare |
| `Accepted` (`StagingInfo`) | È stato accettato uno scenario in fase: i suoi esseri esistono, le sue azioni sono in coda, i suoi orologi sono impostati |
| `NotStaged` (`StagingRefusal`) | Un testo è stato letto e non ne è emerso nulla: niente da mettere in scena, il motore l'ha abbandonato tutto, un modulo aggiuntivo l'ha rifiutato, o la richiesta di IA ha fallito. `Reasons` sono in inglese (potrebbero essere vuoti) |
| `FactRecorded` (`StagingFactInfo`) | Un fatto è stato registrato: qualcosa è realmente successo nel gioco |
| `RunEnded` (`StagingRunEvent`) | Una voce è terminata: un orologio è diventato realtà o un atto è stato eseguito (`done`), o è fallito (`failed`, la ragione è in `FailReason`). Le voci interrotte entro la fine dello scenario in fase non sono segnalate una per una — `Closed` viene invece |
| `Closed` (`StagingInfo`) | Uno scenario in fase inizia a declinare: da solo, con la fine della sua ricerca o evento, dalle impostazioni, o attraverso `Cancel` |
| `Noticed` (`WorldNotice`) | Il gioco ha riportato qualcosa se o non uno scenario in scena guarda per esso |

`WorldNotice` è lo stesso flusso dei rapporti del gioco da cui i orologi lavorano, raccolti in un unico luogo: `Kind` (`WorldNoticeKinds`), `HeroId`, `PartyId`, `SettlementId`, `ItemId`, `Amount`, `What`, `Text`.

| `Kind` | Cosa è successo? |
|---|---|
| `sold`, `bought` | Il giocatore ha venduto o acquistato beni al mercato di un regolamento (`ItemId`, `Amount`, `SettlementId`) |
| `given`, `received` | Il giocatore ha dato o ricevuto oro (`ItemId` = `null`) o beni: un eroe di gioco, un gruppo di truppe, un insediamento, un residente |
| `prisoners_handed`, `recruited` | Il giocatore consegnava prigionieri o uomini reclutati in un insediamento`Amount` |
| `tournament_won`, `entered` | Il giocatore ha vinto un torneo; è entrato in accordo |
| `captured`, `freed`, `died` | Un eroe di gioco è stato preso prigioniero, è libero di nuovo (come — in `Text`), è morto |
| `built`, `cleared` | Un edificio è stato completato in una città`What`; un nascondiglio di fuorilegge è stato liberato |
| `talked`, `settled` | Il giocatore ha parlato con un residente segnato per un problema; qualcuno ha fatto ciò che un problema ha chiesto loro |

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

## 🔔 Eventi

I manipolatori funzionano sul filo principale (ad eccezione di `ReplyReceived` e `DiplomacyChecking`, vedi sotto). Un'eccezione in un gestore non influisce sugli altri o sul mod (è registrato, prima 3 volte).

| Evento | Quando |
|---|---|
| `Events.NpcSpoke` (`NpcLine`) | Una linea NPC è stata consegnata: finestra di dialogo o un cerchio di scena (compresa NPCs la conversazione tra loro). |
| `Events.PlayerSpoke` (`PlayerLine`) | Il giocatore ha detto qualcosa a NPCs nella finestra o in un cerchio. |
| `Events.WorldEventAdded` (`WorldEventInfo`) | Un evento mondiale è stato aggiunto (dal mod o da un modulo aggiuntivo). |
| `Events.ReplyReceived` (`NpcReply`) **(API 2)** | La risposta del modello è arrivata, le sue azioni non sono ancora state lette; la lista dei comandi può essere modificata. Non il filo principale. |
| `Events.NpcLineApplied` (`NpcLine`) **(API 2)** | Gli effetti di una linea sono applicati: relazioni, trasferimenti, decisioni, azioni integrate e complementari del modulo. |
| `Events.IntimacyHappened` (`IntimacyInfo`) **(API 2)** | Si è svolta un'interazione intima del giocatore con un NPC; la concezione è già stata decisa (romance scritta). Un incontro tra due PNG non genera alcun evento. Registralo nel diario con `Family.NoteIntimacy`. Nella finestra di dialogo viene effettuata dopo le azioni del modulo aggiuntivo della riga e prima `NpcLineApplied`. |
| `Events.MarriageHappened` (`MarriageInfo`) **(API 2)** | AI Influence sposò due eroi. |
| `Events.RequestStarted` / `Events.RequestFinished` (`AiRequestInfo`) **(API 2)** | Una richiesta di testo all'IA è stata inviata / terminata: linee di conversazione, eventi mondiali, dichiarazioni, lettere, verdetti e il resto. |
| `Events.HeroDied` (`DeathInfo`) **(API 2)** | E' morto un eroe del gioco. |
| `Events.BecameHero` (`PromotionInfo`) **(API 2)** | Un residente o un soldato divenne un eroe di gioco: il loro ID cambiò da `scene_agent_N` a un eroe del gioco. |
| `Events.StatementMade` (`KingdomStatementInfo`) **(API 2)** | Un governante fece una dichiarazione pubblica. |
| `Events.DiplomacyChecking` (`DiplomacyActionInfo`) **(API 2)** | L'IA di un governante sta per intraprendere un'azione diplomatica; impostata `Cancel = true` per fermarla. **Potrebbe essere fuori dal filo principale**: decidere dai tuoi dati. |
| `Events.DiplomacyTaken` (`DiplomacyActionInfo`) **(API 2)** | L'intelligenza artificiale di un governante ha intrapreso un'azione diplomatica. |
| `Events.LawsChanged` (`LawChangeInfo`) **(API 2)** | L'intelligenza artificiale di un sovrano ha cambiato le leggi di un regno. |
| `Events.LetterDelivered` (`LetterInfo`) **(API 2)** | Una lettera di un NPC arrivò al giocatore. |
| `Events.DiseaseAppeared` (`DiseaseInfo`) **(API 2)** | È emersa una malattia `Origin`: `event` (un focolaio da un evento mondiale), `seasonal`, `spread` (portata in un nuovo luogo), `mod`. |
| `Events.HeroFellIll` / `Events.HeroRecovered` (`HeroDiseaseChange`) **(API 2)** | Un eroe del gioco si è ammalato. Una morte per malattia arriva come `HeroDied` con `Kind = "Disease"`. |
| `Events.QuarantineChanged` (`QuarantineInfo`) **(API 2)** | Una quarantena è stata imposta, sollevata o esaurita (`Quarantined`, `EndDay`). |
| `Events.HerbsBought` (`HerbPurchaseInfo`) **(API 4)** | Qualcuno ha acquistato erbe: il giocatore o un eroe di gioco AI, un signore, un notabile o un capo per i suoi abitanti del villaggio (`ByAi`), per protezione o un corso (`Purpose`: `protection`/`treatment`), dove, quale, quanti fascicoli (arrotondati per le truppe) e per quanto, chi è trattato (`PatientId`). Una caravana che paga dalla sua borsa non ne solleva nessuno: non ha un eroe da gioco. |
| `Events.TreatmentStarted` (`TreatmentStartInfo`) **(API 4)** | Un corso è iniziato: un eroe di gioco o le truppe/prigionieri di un gruppo di truppe, dove, cura o erba, cura o solo tenuta (`HoldsOnly`), giorni, prezzo, chi ha iniziato (`Origin`: `player`, `ai`, `mod`). |
| `Events.HospitalLevelChanged` (`HospitalLevelInfo`) **(API 4)** | Un ospedale o un infermeria ha cambiato il suo livello: costruito, danneggiato in un assedio, impostato da un mod. |
| `Events.HerbsRanOut` (`HerbShortageInfo`) **(API 4)** | Un posto che ha consumato un'erba: meno di 0,2 bundle rimasto, nemmeno il corso di un soldato. Per le erbe comuni (`Strength` 1) non vi è alcun trattamento ospedaliero finché non arrivano nuove. |

`NpcLine`: `SpeakerId` (Identificazione dei eroi del gioco; per un residente — `scene_agent_N`), `SpeakerName`, `SpeakerIsHero`, `Text`, `AddressedId`, `ListenerHeroIds`, `Place` (`DialogueWindow` / `SceneCircle`), `PlayerPresent`, `SettlementId`, `Actions` (le azioni accettate della linea come comandi, ad esempio. `attack:main_hero`, `mod:` compreso).

`PlayerLine`: `Text`, `AddressedId`, `ListenerHeroIds`, `Place`, `SettlementId`.

`IntimacyInfo`: `NpcId`, `PartnerId` (il giocatore è `main_hero`), `Conceived` (se è iniziata una gravidanza), `MotherId`, `FatherId` (`null` per una coppia dello stesso sesso), `SettlementId` (dove si trova il giocatore; `null` sulla mappa), (API 6) `Id` (ogni interazione è propria, anche due di una coppia in un giorno; lo stesso in ogni gestore), `Day` (tempo della campagna in giorni, con la frazione).

`MarriageInfo`: `FirstId`, `SecondId`, `PlayerInvolved`.

`AiRequestInfo`: `Id` (lo stesso all'inizio e alla fine), `Kind` (`dialogue` — una linea di conversazione, altrimenti il nome del compito: `dynamic_event_generation`, `npc_letter_response`, `settlement_verdict`...; `raw` — non nominato), `Subject` (per `dialogue`: il nome dell'altoparlante), `Success`, `Seconds`, `ReplyText` (risposta grezza del modello; solo in `RequestFinished` e solo sul successo). L'IA non viene mai rilasciata. Le richieste di immagine, video e voce non sono incluse.

`DeathInfo`: `HeroId`, `Kind` (`OldAge`, `Childbirth`, `Disease`, `Battle`, `Execution`, `Murder`, `Roleplay`...), `KillerId` (il killer come la gente lo conosce; un killer nascosto non viene rivelato), `SettlementId`, `WasRuler`, `CampaignDay`.

`PromotionInfo`: `OldId`, `HeroId`, `Name`, `SettlementId`.

`DiplomacyActionInfo`: `Action` (`DeclareWar`, `ProposePeace`, `AcceptPeace`, `ProposeAlliance`, `DemandTribute`, `ExpelClan`, `GrantFief`…), `KingdomId`, `TargetKingdomId`, `TargetClanId`, `SettlementId`, `Reason`, `Cancel`.

`LawChangeInfo`: `KingdomId`, `Changes` (`Kind`, `LawId`, `Name`). `LetterInfo`: `FromId`, `Text`.

Ordine degli eventi per una riga. `RequestStarted` → `RequestFinished` → `ReplyReceived` → `NpcSpoke` → `NpcLineApplied`. Nella finestra di dialogo `NpcSpoke` si trova prima degli effetti della riga e `NpcLineApplied` dopo di essi. Un matrimonio o una lotta che inizia quando la finestra si chiude avviene ancora più tardi: per un matrimonio c'è `MarriageHappened`. Nei cerchi `NpcSpoke` e `NpcLineApplied` si trovano uno dopo l'altro, entrambi dopo gli effetti.

Il timer "Aspettando la risposta": accendilo `RequestStarted`, accendilo `RequestFinished` con lo stesso `Id`.

---

## ⚠️ Regole

- **`modId` — 1–60 caratteri**: lettere latine, cifre, `_ . -`. Lo stesso in ogni chiamata del tuo mod. `AIInfluenceApi.UnregisterAll(modId)` rimuove tutto il tuo (regole, funzioni, azioni, coda, dati del mondo, ID resolver, blocco di lettere) tranne gli abbonamenti all'evento.
- È possibile registrarsi in qualsiasi momento, anche in `OnSubModuleLoad` — prima di una campagna. Le chiamate di dati (`Npcs`, `World`, `Scene`) richiedono una campagna in corso. Le registrazioni sono valide per l'intera sessione di gioco; la registrazione dello stesso nome sostituisce di nuovo quella vecchia.
- Gli eventi sono semplici C# `event`s. Abbonati una volta (ad esempio in `OnSubModuleLoad`). Con `+=` in `OnSessionLaunched` il gestore viene eseguito due volte dopo un secondo carico di campagna; `UnregisterAll` non rimuove gli abbonamenti.
- Le azioni sono offerte in due tipi di conversazione: `Conversation` (il giocatore partecipa) e `Background` (NPCs parlare tra loro in una scena, il giocatore non è vicino). Un'azione relativa ai controlli del giocatore `turn.PlayerPresent` in `IsAvailable`. Le lettere e le conversazioni a distanza non ottengono azioni; le note e il contesto di turno vanno a tutti i tipi (vedere `turn.Kind`).
- Non mettere `AIInfluence.Modding.dll` nella cartella del mod (`Private = false`). Una seconda copia caricata ha il proprio spazio di archiviazione vuoto: nulla raggiunge l'intelligenza artificiale senza errori.
- Le funzioni di prompt AI (`RegisterCharacterNotes`, `RegisterTurnContext`, `IsAvailable`) e i resolvers di id possono essere cancellati dal filo principale. Solo lettura, veloce, nessun cambiamento di gioco. Un'eccezione in essi lascia semplicemente fuori il testo e viene registrato.
- Scrivi il testo in inglese, come il resto del prompt AI di AI Influence: l'AI risponde nel linguaggio del gioco da sola.
- Le interruzioni di linea sono unificate a `\n`. Il testo istantaneo AI (regole mondiali, note di carattere, contesto di turno, regole di battaglia e note) non viene mai tagliato, né sono campi brevi (descrizioni, ragioni, notizie locali e simili): nessuna lunghezza di testo è limitata da nessuna parte. Mantenere il testo corto e lungo costa al giocatore tempo e denaro.
- Nel mod log (`logs/mod_log.txt`) tutto ciò che riguarda API è etichettato `[MOD_API]`.

---

## 🧪 Controllo rapido in gioco

1. Registra un governo mondiale e inizia una campagna.
2. Chiedete a chiunque NPC cosa dice la regola. Dovrebbero saperlo come parte del mondo.
3. Subscriviti a `Events.NpcSpoke` e mostrare `line.Text` con `InformationManager.DisplayMessage` — apparirà un messaggio con ogni riga.

---

## 📜 Cronologia dell’API

Prima il nuovo. Il numero in parentesi è `AIInfluenceApi.Version`.

API 9 · Eventi del ciclo di vita e del progresso della ricerca, controlli dei partecipanti, controlli di movimento, carico e versione in tempo di esecuzione.

**AI Influence 8.0.1 (API 8)**
- "AI Acts in the World" sezione `AIInfluenceApi.Embodiment` (versione iniziale): lettura di scenari in scena, eventi (`Accepted`, `NotStaged`, `FactRecorded`, `RunEnded`, `Closed`), rapporti del gioco come un flusso (`Noticed`), rifiuto (`Checking`) e cancellazione (`Cancel`), uno scenario in scena da un progetto pronto (`Stage`) o da un testo attraverso l'AI (`StageText`), fatti tuoi.
- `Features.WorldActions`, `Features.AdvancedQuests`.

**AI Influence 7.1.4 (API 7)**
- API versione invariata. Tutti i limiti di lunghezza del testo nel API sono scomparsi. Il limite di 300 caratteri per comando (`Actions.QueueForNextReply` e l'ultima lista di comandi di una risposta dopo `ReplyReceived`): prima, un comando lungo (per esempio, con un lungo `reason`) veniva silenziosamente abbandonato intero. Le note di storia, le descrizioni degli eroi del gioco, le lettere, le ragioni dell'incontro, gli stati d'animo, le notizie e gli eventi locali, le malattie, le linee e gli atti del giocatore in una scena, le parole a un capitano e le ragioni della battaglia, le descrizione dell'azione e dell'ordine non sono più tagliate. `Actions.Register` non lancia più su un lungo `Description`/`Usage`, né `World.SetDefaultData` su dati superiori a 200000 chars. Il nome e i formati `modId` sono invariati.

**AI Influence 7.1.3 (API 7)**
- `Npcs.Initialize(modId, heroId)` — creare i dati di un eroe del gioco AI Influence ogni volta che il modulo aggiuntivo ne ha bisogno, senza aspettare che l'eroe del gioco si avvicini al giocatore.

**AI Influence 7.1.2 (API 6)**
- La versione API non è cambiata (ancora `6`): non ci sono nuovi membri, solo il comportamento dei membri esistenti è cambiato.
- I limiti di lunghezza sul testo prompt AI dei moduli aggiuntivi sono scomparsi: `Prompt.SetWorldRules` (era 3000 car), `Prompt.RegisterCharacterNotes` e `Prompt.RegisterTurnContext` (era 1500), `Battle.SetRules` (era 3000) e `Battle.SetCommanderNote` (era 1500). Il testo non è più tagliato. Ogni NPC ottiene le regole del mondo in ogni richiesta, quindi il testo lungo costa al giocatore tempo e denaro: tenerlo breve.
- I limiti dei campi brevi (descrizioni, ragioni, notizie locali, descrizione dell'eroe del gioco, lettere e simili) sono invariati.

**AI Influence 7.1.1 (API 6)**
- Battaglia: truppe di comando, sezione `AIInfluenceApi.Battle`.
- Nascite e discendenza.
- `Npcs.RequestMeeting` con motivo di rifiuto (`MeetingRefusal`), `Npcs.HideDialogStats`.
- `IntimacyInfo`: `Id` e `Day`.

**AI Influence 7.1.0 (API 5)**
- `NpcBond.Escalation` Il mod non ha più alcuna escalation.
- Il modello seleziona le azioni del modulo aggiuntivo nel campo `mod` del modulo `deeds`.

**AI Influence 7.0.5 (API 4)**
- Ospedali, erbe e trattamento: `Hospitals`, corsi e protezione in `Diseases`.
- Eventi `HerbsBought`, `TreatmentStarted`, `HospitalLevelChanged`, `HerbsRanOut`.

**AI Influence 7.0.3 (API 3)**
- Lettere: `Npcs.SetAllowsLetters`, `Npcs.BlockLetters`, `NpcKnowledge.AllowsLetters`.

**API 2**
- Tutto segnato (API 2) nel testo: relazioni e umore, scrittura di fiducia, romanzo e descrizione di un eroe di gioco, incontri e lettere da un eroe del gioco, eventi mondiali e notizie locali, dati mondiali per le conversioni, la scena, le malattie, la modifica delle azioni di una risposta, la maggior parte degli eventi.
- Le note di caratteri si spostano dopo la storia della conversazione: non toccano più la cache.

**API 1 (AI Influence 7.0)**
- Prima versione: lettura NPC e dati del mondo, regole del mondo, note dei caratteri, contesto di turno, azioni proprie, eventi di linea.


## Firme e tipi di dati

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
