# 🧩 AI Influence · API 9

[Русский](MODDING_API.md) · [English](MODDING_API_EN.md) · [简体中文](MODDING_API_ZH.md) · [Deutsch](MODDING_API_DE.md) · [Français](MODDING_API_FR.md) · [Italiano](MODDING_API_IT.md) · [Español](MODDING_API_ES.md) · [Português do Brasil](MODDING_API_PT.md) · [日本語](MODDING_API_JA.md) · [한국어](MODDING_API_KO.md) · [Türkçe](MODDING_API_TR.md) · [Polski](MODDING_API_PL.md) · [Українська](MODDING_API_UK.md) · [Nederlands](MODDING_API_NL.md) · [العربية](MODDING_API_AR.md) · [हिन्दी](MODDING_API_HI.md) · [Bahasa Indonesia](MODDING_API_ID.md) · [Tiếng Việt](MODDING_API_VI.md) · [ไทย](MODDING_API_TH.md) · [繁體中文](MODDING_API_ZH_TW.md)


L’API d’AI Influence donne aux autres mods accès à la personnalité, aux souvenirs, aux relations et aux connaissances des PNJ, ainsi qu’aux événements et aux répliques. Un sous-mod peut ajouter des règles, des renseignements sur les personnages, du contexte et des actions. Il peut aussi modifier les actions d’une réponse ou donner à un PNJ une raison d’aborder le joueur ou de lui écrire. Ces ajouts préservent le cache des instructions du fournisseur.

Les arrière-plans (Player2, OpenRouter, etc.), les touches et les instructions elles-mêmes ne font pas partie du API.

---

## 📦 Installation

1. Référence `Modules/AIInfluence/bin/Win64_Shipping_Client/AIInfluence.Modding.dll` dans votre projet. Vous n'avez pas besoin de copier le DLL dans votre mod: AI Influence le charge.
2. Dans votre mod `SubModule.xml`:

```xml
<DependedModules>
  <DependedModule Id="AIInfluence" />
</DependedModules>
```

3. espace de noms `AIInfluence.Modding`, point d'entrée — la classe statique `AIInfluenceApi`.

`AIInfluence.Modding.dll` n'est pas obscurci et n'a pas de références de jeu: vous pouvez l'ouvrir dans n'importe quel décompiler et construire contre lui sans Bannerlord. `AIInfluence.dll` elle-même est protégée — ne se réfère pas directement à elle ou n'appelle pas ses types par réflexion: les noms changent d'une construction à l'autre.

Version du contrat: `AIInfluenceApi.Version` (maintenant `9`). Les nouveaux membres ne sont ajoutés que. L'exception est 7.1.0 (API 5): `NpcBond.Escalation` a été supprimé (le mod n'a plus d'escalade), et le modèle choisit des actions de module add-on dans le champ `mod` du formulaire `deeds` (voir rubrique 4). Tout ce qui est nouveau dans la version 2 est marqué (API 2) ci-dessous, dans la version 3 (AI Influence 7.0.3) (API 3), dans la version 4 (AI Influence 7.0.5) (API 4).

---

## API 9 · Quêtes, déplacements et convois

Appelez API sur le fil de jeu après avoir chargé une campagne. Référence à la DLL expédiée avec AI Influence. Pour une cible de construction API 9, vérifier `AIInfluenceApi.RuntimeVersion` et `IsReady`. Si vous soutenez des installations plus anciennes, vérifiez `typeof(AIInfluenceApi).GetNestedType("Quests") != null` avant d'entrer une méthode distincte qui renvoie API 9 types. Le compilateur intègre la constante `Version`.

### AIInfluenceApi.Quests

L’API permet de gérer les quêtes actives d’AI Influence, y compris celles créées par d’autres mods. Conservez l’identifiant renvoyé par `CreateQuest`. Un `modId` valide identifie le mod appelant sans lui réserver le contrôle de la quête. Utilisez 1–60 caractères ASCII parmi les lettres, chiffres, points, traits de soulignement et traits d’union. Un identifiant invalide déclenche une exception `ArgumentException`.

| Appel | Comportement |
|---|---|
| `CreateQuest(modId, draft)` | Activez `Features.AdvancedQuests` et indiquez un PNJ vivant comme donneur de quête, un titre et une description. Les identifiants facultatifs des cibles et du personnage qui reçoit le rapport doivent désigner des PNJ vivants. Récompense de 0–50000. Chaque objectif doit avoir un libellé unique et une valeur cible positive. Renvoie un identifiant ou null. |
| `GetActiveQuests()`, `GetQuest(id)` | Une capture d'instant de quêtes actives ou une seule capture d. Liste vide ou nulle lorsqu'elle n'est pas disponible. L'instantané contient la description et les compteurs, pas l'intégralité du journal. |
| `UpdateQuest(modId, id, message)` | Il ajoute une entrée dans le journal. Les mises à jour de création et de texte utilisent le pipeline de quêtes existant et peuvent demander un scénario de mise en scène par IA. |
| `SetQuestProgress(modId, id, label, current)` | Définit la valeur absolue d'un objectif nommé à partir de zéro à travers sa cible. L'atteinte de la cible ne complète pas la quête. |
| `CompleteQuest`, `FailQuest` | Appliquez le résultat habituel. Passer l'identifiant mod, l'identifier de la quête et une raison facultative. Le succès remplit les comptoirs restants. |
| `CancelQuest`, `RemoveQuest` | Cesser une quête active via l'annulation Bannerlord et fermer ses scénarios en scène liés. Annuler les enregistrements du résultat dans l'historique du donneur. Enlevez les sauts de cette entrée. Ni supprime le journal du jeu ni les sauvegardes plus anciennes. |

Un changement refusé est renvoyé `false`. S'abonner à `QuestChanged` pour `created`, `updated`, `progress`, `completed`, `failed`, `timed_out`, `cancelled` et `removed`. `QuestProgressChanged` n'apporte que des modifications à un compteur. Lire `change.Quest.Goals` et `change.Label`. Quest écrit pendant ces rappels sont rejetés. Planifiez les changements de suivi pour un match ultérieur. Désabonnement avec le même délégué. Suivre les scénarios en scène liés à `Embodiment.GetBySource("quest:" + id)`.

### AIInfluenceApi.Embodiment

Pour un scénario stagé créé par votre mod, utilisez son `Id` et le local `BeingDraft.Ref`. Vérifiez `Pending`, `Accepted` et `Problems` avant d'émettre des commandes. Un projet peut être accepté en partie. Persistez l'identifiant du scénario en phase séparément de l'identification de la quête. L'exemple crée deux enregistrements indépendants. Appeler `RecordDelivery` uniquement après vérification de la quantité livrée.

| Appel | Comportement |
|---|---|
| `Redirect(modId, id, reference, settlementId)` | Modifie la destination du premier ordre de localisation ouverte et les montres d'arrivée correspondantes. Passez-moi une identifiant réelle. |
| `SetOrder(modId, id, reference, order, settlementId)` | Remplace l'ordre de localisation actuel à la prochaine tique. Les commandes soutenues sont `go_to`, `stay`, `patrol`, `defend`, `deliver`. Une personne à pied soutient les deux premiers. La livraison nécessite une cargaison. |
| `SetCargo(modId, id, reference, itemId, amount)` | Il fixe une quantité absolue d'un produit ou d'une nourriture. Utilisez une identifiant. Un seul convoi créé doit être à l'intérieur d'une colonie avec suffisamment de stock. Zéro retourne les marchandises. `Cargo` est le manifeste enregistré, les marchandises réelles peuvent être consommées. |
| `RemoveBeing(modId, id, reference)` | Arrête les pas du participant. Les objets de scène et les marqueurs résidents quittent le scénario en scène. Les héros permanents survivent. Les groupes de troupes créés peuvent être `Returning` avant `Gone`. Aucune suppression d'un héros de campagne. |
| `MoveNpc(modId, heroId, x, y, z)`, `StopNpc(modId, heroId)` | Utilisez un héros de jeu d'IA présent et disponible et un point accessible dans la scène de règlement actuelle. Les coordonnées sont des coordonnées de scène. La marche se termine à l'arrivée, l'interruption, le nettoyage de la scène ou après 120 secondes. Seul l'appelant peut arrêter sa marche. |

Un vrai résultat signifie que le commandement a été accepté. Pour les résultats réels, vérifiez `Events.RunEnded` avec `Run.State == "done"` et le nom de l'observation `arrives`, `destroyed`, `captured` ou `dies`. Les notifications générales utilisent `Events.Noticed` avec `captured` ou `died`. L'annulation d'un seul scénario en scène laisse sa quête active. Une entrée dans un journal mondial est gérée séparément par `World.PublishEvent` et `World.RemoveEvent`.

### Exemple C#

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

## ⚡ Exemple rapide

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

## 📖 Consulter les connaissances de l’IA

Une campagne doit être en cours: vérifiez `AIInfluenceApi.IsReady`, sinon les appels lancent `InvalidOperationException`. Appelez du fil principal du jeu. Tout est renvoyé en copie. Le changement ne fait rien au mod.

| Appel | Retour |
|---|---|
| `Npcs.Get(heroId)` | Le héros du jeu `NpcKnowledge`, ou `null` lorsque AI Influence n'a pas encore de données pour eux (personne ne leur a parlé, aucune connaissance n'a été créée). |
| `Npcs.GetRelations(heroId)` **(API 2)** | `NpcRelations`: La confiance et l'amour du héros de jeu envers tous ceux avec qui il a eu affaire, et leur humeur avec ses causes. `null` quand il n'y a pas de données. |
| `Npcs.GetKnownWorldEvents(heroId)` | Les événements mondiaux que ce héros de jeu connaît, le plus proche d'abord. **La même sélection que dans leur demande d'IA**: importance 1–4, royaume, distance, déclarations des dirigeants. |
| `World.GetEvents(includeExpired)` | Tous les événements mondiaux (le journal World Events). |
| `World.GetRecentStatements(count)` | Les dernières déclarations des dirigeants, les dernières d'abord. |
| `World.GetKingdomLaws(kingdomId)` **(API 2)** | Les lois adoptées par un dirigeant de l'IA dans le royaume sont en vigueur (`KingdomLawInfo`: `Id`, `KingdomId`, `Name`, `Description`). |
| `World.GetSettlementDiseases(settlementId)` **(API 2)** | Les maladies dans un établissement (`SettlementDiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity`, `Quarantined`). |
| `AIInfluenceApi.Features` **(API 2)** | Quels sont les systèmes utilisés par le joueur: `Enabled` (la mod), `Diplomacy`, `Diseases`, `WorldEvents`, `Voice`. Sans AI Influence — tous `false`. |
| `AIInfluenceApi.ModVersion` | AI Influence version, par exemple `"7.0.0"`. |

`NpcKnowledge` champs:

- Caractère (vacu jusqu'à ce que l'IA le crée généralement après la première conversation): `Personality`, `Backstory`, `SpeechQuirks`, `CognitiveStyle`, `Drives`, `Values`, `SocialBehavior`, `Religion`, `Naivety`, `Reputation`, `PersonalSecret` (le secret propre du personnage), `SampleLines`, `CharacterDescription` (description de l'éditeur de contenu ou un module add-on).
- **Lettres (API 3)**: `AllowsLetters` — si le héros du jeu écrit au joueur de son propre accord (la boîte de rédaction de contenu "Envoie les lettres du joueur"; le héros de jeu peut également le changer en conversation).
- **Archétype et cadran**: `Archetypes` (identifiants d'archétype de `archetypes.json`), `Morality`, `Profanity`, `Piety`, `Voice`.
- **Connaissance**: `KnownInformation` et `KnownSecrets` — listes de `KnownFact` (`Id`, `Text` — comme l'intelligence artificielle le lit, `Category` — catégorie d'information ou niveau d'accès secret).
- **La mémoire**: `ConversationHistory` l'historique de la conversation stockée exactement comme elle entre dans l'interrogatoire de l'IA (lignes, discours entendus, `[System: …]` et `[Event: …]` notes); `Memories` — pages du Livre de mémoire; `RecentEvents` — événements de campagne remarqués par le héros du jeu; `HeardWorldEventIds` — ids des événements mondiaux qu'ils ont entendus.
- **Autres**: `IsSick`, `Diseases`, `LastConversationDay` (jour de campagne de la dernière conférence, `-1` — jamais).

`NpcRelations` **(API 2)**: `HeroId`, `Bonds` (une liste de `NpcBond`), `With(id)` — le lien avec une personne, `Mood` et `MoodReason` (un bref résumé: `calm`, `grieving`, `mixed: proud and grieving`), `MoodCauses` (`Feeling`, `Reason`, `Lifts` — soulève l'humeur ou y pèse, `Strength` 1–3, `StartDay`, `Days`).

`NpcBond`: `WithId` (le joueur est `main_hero`), `Trust` (0–1), `Interactions`, `LastTalkDay`, `ClaimedName` (le nom donné par cette personne), `Romance` (0–100), `LastRomanceDay`, `LastIntimateDay`.

`WorldEventInfo`: `Id`, `Type`, `Title`, `Description`, `Importance` (1–4), `CreatedDay`, `ExpiresDay`, `IsExpired`, `PlayerInvolved`, `KingdomIds`, `HeroIds`, `SettlementIds`, `Updates` (comme s'est développé l'événement), `Statements` (déclarations des dirigeants à ce sujet).

---

## ✍️ Modifier les données

Le thème principal, la campagne en cours.

**NPCs**

| Appel | Ce qu'il fait |
|---|---|
| `Npcs.Initialize(modId, heroId)` **(API 7)** | Crée les données AI Influence du héros du jeu (leur JSON fichier) en ce moment — de la même manière que le mod le fait lui-même lorsque le héros du game arrive près du joueur (membres de clan, groupes de troupes et armées à proximité): le dossier du héros, les informations et les secrets qu'ils connaissent, le fichier enregistré. Après cela `Npcs.Get` renvoie le héros du jeu, et les méthodes qui nécessitent "des données pour le héros de jeu" (`AddHistoryNote`, `AdjustTrust` et autres) fonctionnent. Un héros de jeu qui a déjà des données est laissé tel qu'il est. L'IA écrit les textes des personnages dans le premier discours, comme d'habitude. `false` — Il n'y a pas de tel héros vivant, ou c'est le joueur. Le fil principal. |
| `Npcs.AddHistoryNote(modId, heroId, text)` | Applique `[Event: text]` à la fin de l'histoire du héros du jeu. Le héros du jeu s'en souviendra à chaque entrée. `false` quand il n'y a pas encore de données pour le héros du jeu. |
| `Npcs.AdjustTrust(modId, heroId, withId, delta)` **(API 2)** | Modifie la confiance du héros du jeu dans une personne (résultat conservé à l'intérieur de 0–1; le joueur est `main_hero`). Retourne la nouvelle valeur ou `null`. |
| `Npcs.AdjustRomance(modId, heroId, withId, delta)` **(API 2)** | Modifie le niveau de romance de l'héroïne du jeu envers une personne (0–100). Retourne la nouvelle valeur ou `null`. |
| `Npcs.AddMood(modId, heroId, mood)` **(API 2)** | Donne au héros du jeu une cause d'humeur (`MoodDraft`: `Feeling` — un ou deux mots en anglais, `Reason`, `Lifts`, `Strength` 1–3, `Days` 0.25–30). Il s'évanouit par lui-même après `Days` jours; un héros de jeu garde au plus cinq causes, les plus faibles vont en premier. |
| `Npcs.SetCharacterDescription(modId, heroId, text)` **(API 2)** | La description du héros du jeu est le même champ que celui de l'éditeur de contenu; l'IA construit et maintient le personnage autour de lui. Pour les personnages canoniques de votre cadre. Crée les données du héros du jeu quand il n'y en a pas encore. |
| `Npcs.GrantInformation(modId, heroId, infoId)` **(API 2)** | Le héros du jeu apprend une entrée de `world_info.json` par id. `false` quand il n'y a pas une telle entrée. |
| `Npcs.GrantSecret(modId, heroId, secretId)` **(API 2)** | Le héros du jeu apprend un secret de `world_secrets.json` par id. |
| `Npcs.RegisterIdResolver(modId, oldId => newId)` **(API 2)** | Pour les mods qui renomment ou remplacent les héros: lorsque le modèle nomme un id que le jeu ne connaît plus, AI Influence il vous demande l'id actuel (retour `null` lorsque vous ne le connaissez pas). Appelez à partir de n'importe quel fil: recherchez-le dans vos propres données, rapidement. |
| `Npcs.RequestMeeting(modId, heroId, reason)` **(API 2)** | Le héros du jeu cherche le joueur pour votre raison: vient parler quand il est à proximité, sinon envoie un messager — comme à l'initiative propre AI Influence NPC. La raison (en anglais) est racontée au héros du jeu uniquement dans cette conversation. `false` lorsque le héros du jeu ne peut pas (mort, prisonnier, une autre demande attend). (API 6) La surcharge `RequestMeeting(modId, heroId, reason, out MeetingRefusal refusal)` explique pourquoi: `None` (prise), `NoHero` (aucun tel héros de jeu, ou le joueur), `Dead` `Prisoner`, `PlayerUnreachable` (le joueur est un prisonnier et le messager de ce héros de jeux n'a pas déjà réussi à les trouver), `Busy` (un autre héros de game — n'est déjà en route vers le joueur ou attend la conversation pour ouvrir; il passe, demandez plus tard), `NoReason` (motivation vide). |
| `Npcs.HideDialogStats(modId, heroId, hidden = true)` **(API 6)** | Cache (ou montre à nouveau, `hidden = false`) les mesures de relation / confiance / romance à côté du nom du héros de ce jeu dans la fenêtre de conversation — pour un mod qui montre son propre panneau pour ses héros. Caché pendant qu'au moins un mod le cache. Ne pas enregistré — réinitialiser après le chargement. `Npcs.AreDialogStatsHidden(heroId)` Ça nous indique si c'est caché. Tout le fil. |
| `Npcs.SendLetter(modId, heroId, text, delayHours)` **(API 2)** | Une lettre avec votre texte du héros du jeu atteint le joueur après `delayHours` heures (0–240). Le héros du jeu se souvient de l'avoir écrit. |
| `Npcs.SetAllowsLetters(modId, heroId, allow)` **(API 3)** | Tourne les lettres du héros de ce jeu vers le joueur en activant ou en désactivant la même boîte "Envoie les lettres au joueur" que dans l'éditeur de contenu (`NpcKnowledge.AllowsLetters`). J'ai gardé dans le sauvetage. Le héros du jeu peut le changer dans un discours ultérieur ("écrivez-moi" / "arrêtez d'écrire"). Sur le moyen le héros du jeu * peut * écrire; combien de fois est jusqu'à NPC les paramètres d'initiative (et le héros de jeu a besoin de plusieurs conversations avec le joueur). Il ne touche pas les lettres déjà en cours de route, répond aux lettres du joueur, aux héros du groupe de troupes ou de l'armée du joueur (ils viennent en personne) ou `SendLetter`. Crée les données du héros du jeu quand il n'y en a pas encore. `false` quand il n'y a pas un tel héros. Le fil principal. |
| `Npcs.BlockLetters(modId, block)` **(API 3)** | Cela empêche tous NPCs d'écrire au joueur de leur propre gré pendant que votre mod garde le bloc, peu importe ce que dit la boîte de chaque héros de jeu: par exemple, pendant que le joueur est en mer ou dans votre donjon. Une initiative déjà en voie d'obtention d'une lettre est également abandonnée. Les mêmes exceptions que `SetAllowsLetters`, et `RequestMeeting` sont toujours valides. Ne pas enregistré — réinitialiser après le chargement si vous en avez besoin. Plusieurs mod peuvent bloquer à la fois: les lettres reviennent quand aucune ne le fait. `Npcs.LettersBlocked` indique si quelqu'un bloque maintenant. Tout le fil. |

Le monde

| Appel | Ce qu'il fait |
|---|---|
| `World.PublishEvent(modId, draft)` | Publie un événement mondial (`WorldEventDraft`: `Title`, `Description`, `Type`, `Importance` 1–4, `KingdomIds`, `HeroIds`, `SettlementIds`, `PlayerInvolved`). Il entre dans le journal et se propage à NPCs par importance, exactement comme les événements que le mod écrit lui-même. Retourne l'identifiant; l'événement est ajouté en arrière-plan, `Events.WorldEventAdded` se déclenche lorsqu'il est dans. |
| `World.ReportLocalNews(modId, news)` **(API 2)** | Nouvelles locales: quelque chose qui s'est passé dans une colonie (`LocalNewsDraft`: `Description`, `SettlementId`, `HeroId` — à qui cela s'est produit) se propage aux héros à proximité comme l'un de leurs événements récents, comme des tournois et des mariages. Ça ne va pas dans le journal. |
| `World.SetDefaultData(modId, file, text)` **(API 2)** | Vos propres données mondiales pour de nouvelles campagnes au lieu de la Calradia intégrée voir ci-dessous |

Les actions

| Appel | Ce qu'il fait |
|---|---|
| `Actions.QueueForNextReply(modId, speakerId, command)` **(API 2)** | Ajout d'une commande à la réponse suivante de ceci NPC, comme si le modèle l'avait écrite: `romance:flirt,target:main_hero` ou votre propre `mod:bless,target:main_hero`. Il passe les mêmes contrôles que les actions du modèle. Il attend jusqu'à 10 minutes, jusqu'à 4 commandes par haut-parleur. Tout le fil. `Actions.ClearQueued(modId, speakerId)` annuler. |

### Retirer ce que vous avez ajouté (API 2)

Tout ce qu'un module add-on peut ajouter peut être retiré. Le fil principal, sauf mention.

| Ajouter | Retourne . |
|---|---|
| `Npcs.Initialize` **(API 7)** | Non retraitée: ce sont les mêmes données que le mod crée pour chaque héros de jeu près du joueur, et le mod ne les supprime jamais non plus. |
| `Npcs.AddHistoryNote` | `Npcs.RemoveHistoryNote(modId, heroId, text)` — supprime les lignes `[Event: text]` avec exactement ce texte; le héros du jeu l'oublie. Retourne combien de lignes ont été supprimées. L'histoire est réécrite. On le fait rarement. |
| `Npcs.AddMood` | `Npcs.RemoveMood(modId, heroId, feeling, reason = null)` — supprime les causes de l'humeur avec ce sentiment (et cette raison, quand donné) avant qu'ils disparaissent par eux-mêmes. |
| `Npcs.SetCharacterDescription` | Le même appel avec `null` ou une chaîne vide efface la description. |
| `Npcs.GrantInformation` / `Npcs.GrantSecret` | `Npcs.RevokeInformation(modId, heroId, infoId)` / `Npcs.RevokeSecret(modId, heroId, secretId)` — Le héros du jeu oublie l'entrée ou le secret. `false` alors qu'ils ne le savaient pas. |
| `Npcs.AdjustTrust` / `Npcs.AdjustRomance` | Le même appel avec l'inverse `delta`. |
| `Npcs.RequestMeeting` | `Npcs.CancelMeeting(modId, heroId)` — retire la demande pendant qu'elle attend. `false` une fois que la conversation a commencé. |
| `Npcs.SendLetter` | `Npcs.CancelLetters(modId, heroId)` — Arrête les lettres des modules complémentaires de ce héros de jeu qui n'ont pas encore été envoyées; le héros de jeux ne se souvient plus de les avoir écrites. Il indique combien ont été arrêtés. |
| `Npcs.SetAllowsLetters` | Le même appel avec l'ancienne valeur (lire d'abord avec `Npcs.Get(heroId).AllowsLetters`). |
| `Npcs.HideDialogStats` **(API 6)** | Le même appel avec `hidden = false`, ou `UnregisterAll`. |
| `Npcs.BlockLetters` | `Npcs.BlockLetters(modId, false)` ou `UnregisterAll(modId)`. |
| `Npcs.RegisterIdResolver` | Le même appel avec `null`. |
| `World.PublishEvent` | `World.RemoveEvent(modId, eventId)` — l'événement quitte le journal, ses effets économiques s'arrêtent, chacun NPC l'oublie. Fonctionne pour n'importe quel événement, pas seulement le vôtre. Une récemment publiée peut encore être en route en — alors `false`. |
| `World.ReportLocalNews` | `World.RemoveLocalNews(modId, description)` — La nouvelle avec ce texte cesse de se répandre et les héros qui l'ont entendu l'oublient. C'est le nombre de héros qui l'ont oublié. |
| `World.SetDefaultData` | Le même appel avec `null` ou une chaîne vide. Les fichiers déjà créés par une campagne ne sont pas touchés. |
| `Prompt.SetWorldRules` / `RegisterCharacterNotes` / `RegisterTurnContext` | Le même appel avec `null`. |
| `Actions.Register` | `Actions.Unregister(modId, name)`. |
| `Actions.QueueForNextReply` | `Actions.ClearQueued(modId, speakerId)` (tous les fils). |
| `Diseases.StartOutbreak` / `Diseases.SpreadTo` | `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` — L'épidémie se termine maintenant, comme si son temps s'était écoulé: elle cesse de se propager et sa quarantaine prend fin. Les malades restent malades jusqu'à leur guérison; avec `cureEveryone = true` les héros se guérissent immédiatement et les troupes à la vérification quotidienne suivante. |
| `Diseases.InfectHero` | `Diseases.CureHero(modId, heroId, diseaseId = null)`. |
| `Diseases.InfectParty` | `Diseases.CureParty(modId, partyId, diseaseId = null)` — Les soldats malades et les prisonniers se rétablissent à la prochaine vérification quotidienne, comme d'habitude. |
| `Diseases.SetQuarantine(…, true)` | `Diseases.SetQuarantine(…, false)`. |
| `Hospitals.AddHerbs` **(API 4)** | `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` avec la même quantité. |
| `Hospitals.SetHospitalLevel` **(API 4)** | Le même appel avec l'ancien niveau (lire d'abord: `Hospitals.GetMedicalLevel(…).HospitalLevel`). |
| `Diseases.StartTreatment` / `StartTroopTreatment` **(API 4)** | `Diseases.StopTreatment` / `StopTroopTreatment`. Les herbes et l'or dépensés ne sont pas retournés: remettez-les vous-même avec `AddHerbs` et l'argent du héros du jeu si vous en avez besoin. |
| `Diseases.GiveProtection` **(API 4)** | `Diseases.RemoveProtection(modId, heroId)`. |
| Abonnement à l'événement `+=` | `-=`. |
| Tout à la fois. | `AIInfluenceApi.UnregisterAll(modId)` — supprime les règles du monde, les fournisseurs de texte, les actions, la file d'attente, les données du monde, le résolveur d'identité et le bloc des lettres (pas les abonnements à l'événement, et pas ce qui est déjà écrit dans le jeu). |

Les lignes et les actes d'une scène (`Scene.*`) se produisent à la fois — il n'y a rien à annuler là-bas.

### Données mondiales pour les conversions totales — `World.SetDefaultData` (API 2)

`WorldDataFile`: `World` (`world.txt`, la description du monde, texte simple), `WorldInfo` (`world_info.json`), `WorldSecrets` (`world_secrets.json`), `Religions` (`religion.json`), `CulturalTraditions` (`cultural_traditions.json`), `Archetypes` (`archetypes.json`). Ce sont les mêmes fichiers que l'éditeur de contenu.

- Le texte n'est utilisé que lorsqu'une campagne crée le fichier, alors appelez-le `OnSubModuleLoad`. Une campagne qui a déjà ses fichiers les garde; les modifications du joueur ne sont jamais écrasées.
- JSON doit avoir la même forme que celle de AI Influence (utilisez les fichiers du dossier de sauvegarde de toute campagne comme échantillon).
- Lorsque plusieurs mod donnent le même fichier, le texte du mod dont l'identifiant vient en premier par ordre alphabétique gagne. Le journal indique de qui le texte a été utilisé.

---

## 🧠 Instructions de l’IA et cache

Le fournisseur (Player2, OpenRouter, DeepSeek...) sert à partir de son cache le début d'une demande d'IA qui correspond à la demande précédente. Toute différence brise le cache de ce point à la fin. C'est pourquoi tout le texte du module add-on se trouve là où il ne touche pas le cache:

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

Les prompts des résidents ordinaires sont construits de la même manière.

- Tout après la limite (notes de caractères, situation du tour, actions) peut changer cependant et aussi souvent que vous le souhaitez: cette partie est nouvelle à chaque tour de toute façon, elle ne touche pas le cache.
- Les règles mondiales sont le seul texte add-on du module dans la partie caché. C'est une chaîne, pas une fonction: le texte ne change que lorsque vous appelez `SetWorldRules` avec un texte différent vous-même. Le même texte ne change pas. Réglez-le une fois (à chargement ou au début du jeu).
- Les réponses, la confiance, la romance, l'histoire et les événements se produisent après la réponse du modèle ou dans la queue; ils ne touchent pas le cache.

Lorsqu'aucun module add-on n'a enregistré quoi que ce soit, la demande d'IA ne change pas d'un seul caractère.

### 1. Règles mondiales `Prompt.SetWorldRules(modId, text)`

- Pour chaque NPC: héros et résidents, dans le dialogue, dans les cercles, dans les lettres et dans les entretiens hors écran. (API 2) L'IA qui écrit les événements mondiaux et les déclarations des dirigeants les obtient également.
- Aucune limite de longueur, mais chaque NPC obtient ce texte dans chaque demande: gardez-le court. `null` ou le vide le retire. Plusieurs mods vont dans l'ordre alphabétique de l'identifiant.

### 2. Les faits de caractère — `Prompt.RegisterCharacterNotes(modId, who => …)`

- La fonction est appelée à chaque fois qu'une demande d'IA est construite pour n'importe quelle NPC. Retour au texte ou `null`.
- `PromptSubject` est uniquement une identité: `Id` (identification du héros du jeu ou `scene_agent_N` pour un résident), `Name`, `IsHero`, `CharacterId`, `CultureId`, `IsFemale`, `IsChild`.
- (API 2) Il se situe après l'histoire, avant la situation du tour: le texte peut être n'importe quoi et changer à chaque tour. (Dans la version 1, les notes étaient dans la partie caché de l'orateur.)
- Pas de limite de longueur.

### 3. La situation de ce virage `Prompt.RegisterTurnContext(modId, turn => …)`

- C'est le cas de l'histoire. Changez comme vous voulez.
- `PromptTurn`: `Speaker` (comme ci-dessus), `Kind` (`Conversation` — avec le joueur, `Background` — NPCs dans une scène sans le joueur , `Remote` — hors écran sur la carte , `Letter` — une lettre), `InScene`, `PlayerPresent`, `SettlementId`, `ParticipantHeroIds` (le joueur est `main_hero`).
- Pas de limite de longueur.

### 4. Vos actions — `Actions.Register(modId, new ModAction { … })`

- Étant donné que les actions du module add-on 7.1.0 sont le champ `mod` de la forme du tour `deeds`, après l'historique: afficher et cacher une action (`IsAvailable`) ne touche pas le cache. Le champ n'apparaît que lorsqu'au moins une action est proposée à ce tour NPC; chacune est imprimée sur sa propre ligne avec votre `Description`.
- Offert dans la fenêtre de dialogue et dans les cercles de scène (avec et sans le joueur) ✓ aux héros et résidents. Pas dans des lettres ou des discussions hors écran: personne ne les portait là-bas.
- Le modèle choisit l'action dans la liste `deeds.mod` comme `mod:<Name>` avec des paramètres séparés par la virgule: `"deeds": {"mod": ["mod:cast_fire,target:lord_1_1"]}`. Le nom correspond exactement (case-insensible); tout après la première virgule atteint `Execute` comme écrit.
- `Name` — 2–40 caractères: lettres latines minuscules, chiffres, `_`. Les noms sont partagés par tous les mod: un nom pris par un autre mod ne sera pas enregistré.
- `Usage` — comment écrire les paramètres (`target:<hero_id>`). `Description` — en anglais, ce qu'il fait et quand il convient.
- `Execute(call)` fonctionne sur le fil principal lorsque la ligne est livrée. `ModActionCall`: `Action`, `Raw`, `Parameters` (clés en minuscules), `Get("target")`, `Line` (la ligne elle-même).
- Le modèle peut commettre des erreurs — vérifier les paramètres dans `Execute`. Une `mod:` action qui n'a pas été enregistrée est supprimée et enregistrée.

### 5. Modification des actions d'une réponse — `Events.ReplyReceived` (API 2)

La réponse du modèle est arrivée et ses actions ne sont pas encore lues. Le gestionnaire obtient un `NpcReply` et peut modifier la liste `Commands`: ajouter une action, en supprimer une (un veto), corriger un id obsolète. La liste passe ensuite les contrôles habituels de AI Influence, de sorte qu'une action qui n'est pas autorisée est toujours abandonnée.

- Appelé une fois par réponse, pour tous les types de discussions: fenêtre de dialogue, cercles, lettres, NPC à NPC discussions.
- Pas le fil principal (celui qui a reçu la réponse). Ne lisez que vos propres données et éditez la liste; n'appellez pas le jeu. Fais vite.
- `NpcReply`: `SpeakerId`, `SpeakerName`, `SpeakerIsHero`, `AddressedId`, `Text` (seulement en lecture), `Commands`. Auxiliaires: `Has("accept_marriage")`, `Remove("accept_marriage")`, `ReplaceId("old_id", "new_id")`, `NpcReply.VerbOf(command)`.
- Jusqu'à 16 commandes de toute longueur; les commandes vides sont lâchées. Chaque modification est enregistrée avec `[MOD_API]`.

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

### Pourquoi pas ailleurs ?

- Le début du prompt d'IA, Mission, JSON format, règles partagées. Ce sont les premiers caractères pour chaque NPC: tout changement réinitialise le cache de tout le prompt d'AI pour tous. C'est pourquoi les règles mondiales sont à la fin de la partie partagée.
- L'insert de la partie de l'orateur (passage, briefing, connaissance) réécrivait tout jusqu'à la limite de chaque changement. C'est pourquoi les notes des personnages sont derrière l'histoire.
- À l'intérieur de l'historique de la conversation. L'historiques grandit à sa fin et est lu à partir du cache en morceaux; insérer à l'intérieur déplacerait la fenêtre. L'écriture à l'histoire est uniquement ajoutée (`AddHistoryNote`).
- Le champ `response` et les descriptions du champ de réponse. C'est la partie partagée en cache, et le changement du format de réponse briserait le partage propre de AI Influence.
- Prompts de service (choix du prochain haut-parleur, résumés de mémoire). Petit cache et format de réponse strict; les modules complémentaires n'ont aucune raison d'y être.

---

## 🎬 Scènes, quêtes et dialogues en direct (API 2)

`AIInfluenceApi.Scene` Les œuvres sont réalisées en direct (ville, château, village, carte de discussion). Seulement le fil principal. Identification de la personne: identité du héros du jeu ou `scene_agent_N`. Chaque appel revient `false` quand il ne peut pas être fait (aucune scène, la personne n'est pas là, un combat est en cours).

| Appel | Ce qu'il fait |
|---|---|
| `Scene.ApproachPlayer(modId, personId, situation)` | La personne s'approche du joueur et parle d'abord `situation` — ce qu'ils sont venus pour, leur dit comme leur propre raison (anglais). |
| `Scene.StartNpcTalk(modId, personId, otherId, purpose)` | La personne va à un autre et ils parlent `purpose`; le joueur peut entendre. |
| `Scene.SubmitPlayerLine(modId, text)` | Indique une ligne pour le joueur dans le cercle du joueur (par exemple à partir de l'entrée vocale). |
| `Scene.SubmitPlayerAct(modId, act)` | Un acte visible du joueur sans mots dans le cercle du joueur: `bows deeply`, `winks at her`. |

---

## 🦠 Maladies (API 2)

`AIInfluenceApi.Diseases` C'est le système de maladies de la mode: épidémies dans les colonies, héros et troupes malades, quarantaine. Seulement le fil principal. Lorsque le joueur a désactivé le système de maladie (`Features.Diseases == false`), il lit les listes vides de retour et écrit retour `false`/`null`. Tout suit les règles du modèle: immunité, traitement, propagation, décès par gravité 3+ (possible à partir de 80% de progression, certain à 100%), effets durables après gravité 4–5. Hôpitaux, herbes, cours et force de l'effet: voir "Hôpitaux et herbes et traitement (API 4)".

La lecture

| Appel | Ce qu'il retourne |
|---|---|
| `Diseases.GetActive()` | Toutes les maladies actives: épidémies et maladies saisonnières (`DiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity` 1–5, `SettlementId` (`null` pour la saison), `SpreadRate`, `DurationDays`, `DaysLeft`, `Quarantined`). |
| `Diseases.Get(diseaseId)` | Une maladie, ou `null` lorsqu'elle est inconnue ou terminée. |
| `Diseases.GetHeroDiseases(heroId)` | Ce dont le héros du jeu est malade maintenant (`HeroDiseaseInfo`: `DiseaseId`, `Name`, `Severity`, `Progress` 0–100, `Treated`, `InfectedDay`). |
| `Diseases.GetPartyDiseases(partyId)` | Les soldats malades et les prisonniers d'un groupe de troupes (`PartyDiseaseInfo`: `InfectedTroops`, `Progress`, `Prisoners`). |
| `Diseases.IsQuarantined(settlementId)` | Si l'établissement est mis en quarantaine (à cause d'une maladie ou par ordre). |

Écriture

| Appel | Ce qu'il fait |
|---|---|
| `Diseases.StartOutbreak(modId, new DiseaseDraft { … })` | Une nouvelle épidémie dans une colonie; de là, elle se propage aux gens, aux groupes de troupes et aux endroits voisins comme les autres. Les besoins `Name`, `Description`, `SettlementId`; le reste est facultatif: `Type`, `Severity`, `DurationDays`, `SpreadRate`, pénalités (`PhysicalSkillPenalty`, `CombatDamageModifier`, `CombatDefenseModifier`, `CombatSpeedModifier`, `MapSpeedModifier`, `MoraleModifier`), `DeathChance`. Les valeurs sont fixées aux limites MCM du joueur. Retourne l'identifiant de la maladie. Une épidémie n'est pas une nouvelle en soi: si les gens le savent, appelez `World.ReportLocalNews` ou `World.PublishEvent`. |
| `Diseases.SpreadTo(modId, diseaseId, settlementId)` | Transporte une maladie dans une autre colonie (une nouvelle épidémie plus courte de la même maladie, comme lorsqu'une caravane la transporte). `null` quand l'endroit a déjà une maladie. |
| `Diseases.InfectHero(modId, heroId, diseaseId)` | Infecte un héros de jeu. `false` Pour un enfant, un héros de jeu qui l'a déjà, qui s'en est remis avant ou qui est immunisé, les mêmes contrôles que l'infection naturelle. |
| `Diseases.InfectParty(modId, partyId, diseaseId, count)` | Infecte jusqu'à `count` des troupes en bonne santé d'un groupe de troupes. |
| `Diseases.CureParty(modId, partyId, diseaseId = null)` | Les soldats malades et les prisonniers d'un groupe de soldats se rétablissent à la prochaine vérification quotidienne. |
| `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` | L'épidémie se termine maintenant, comme si son temps s'était écoulé; avec `cureEveryone` les malades se remettent aussi. |
| `Diseases.ChangeProgress(modId, heroId, diseaseId, delta)` | Le progrès de la maladie d'un héros de jeu: aide négative, aggravation positive. À 0 le héros du jeu se rétablit à la prochaine vérification quotidienne; à partir de 80 une maladie de gravité 3+ peut tuer, à 100 il le fait. `diseaseId = null` — toutes leurs maladies. Retourne le nouveau progrès. |
| `Diseases.CureHero(modId, heroId, diseaseId = null)` | Guérit immédiatement, en guérison naturelle: immunité à cette maladie, effets durables de la gravité 4–5 rester. |
| `Diseases.SetQuarantine(modId, settlementId, quarantined, days = 0)` | Quarantaine une colonie ou la relève, qui que ce soit qui la possède (comme un ordre d'un dirigeant). `days = 0` — jusqu'à ce qu'il soit levé. |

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

## 🏥 Hôpitaux, plantes et traitements (API 4)

`AIInfluenceApi.Hospitals` et les nouveaux appels `AIInfluenceApi.Diseases` couvrent la médecine du mod depuis AI Influence 7.0.5. Seulement le fil principal. Avec le système de maladie désactivé, les lectures sont vides et écrites retour `false`/`null`. Le drapeau de caractéristique: `Features.Hospitals`.

Comment ça fonctionne:
- Chaque ville possède un bâtiment "Hôpital" et chaque château un "Infirmerie", niveaux 1–3. Le joueur et l'IA les construisent. Dans un nouveau jeu, la capitale de chaque royaume commence par un hôpital de niveau 3.
- Le traitement hospitalier est un traitement à base d'herbes communes, x1,0 partout (à partir de 7,1 il ne dépend plus du niveau hospitalier ou d'un capital). Pas d'herbes communes, pas de traitement hospitalier. Seules les herbes achetées pour le cours guérissent mieux: rares x1.3, précieuses x1.6, exceptionnelles x2.0, légendaires x2.5.
- Le niveau de l'hôpital détermine le médecin (Médecine 30/80/140, un guérisseur villageois 30; l'Infrastructure propre du gouverneur et les bons logements du patient l'élèvent un pas, jusqu'à 200) et combien et quelles herbes il produit. Une capitale produit 25% plus d'herbes et seule fait des légendaires (avec un hôpital de niveau 3).
- Le traitement hospitalier guérit la sévérité 1–3. La gravité 4 a besoin d'herbes rares ou plus fortes, la gravité 5 exceptionnelle ou légendaire seulement. Une course plus faible ne fait que retenir la maladie.
- Le prix du traitement hospitalier suit la prospérité de l'endroit par rapport aux autres de son genre (x 0.7–1.6; un village paie 80% de sa ville) et le stock d'herbes communes.
- Les hôpitaux font de l'herbe un stock chaque jour. Les villages obtiennent des herbes communes, rares et précieuses de leur ville: tous les villages de la ville conservent ensemble 20% de leur stock actuel, partagé de manière égale. Les stocks se détériorent de 5% par jour; les citadins et les villageois les utilisent.
- Le cours d'un héros de jeu ou une protection prend 1 lot; les troupes prennent 0,2 lot par soldat malade. Le stock est fractionné: une herbe traite pendant qu'elle couvre le parcours (0,9 paquets: quatre soldats, pas un héros de jeu).
- L'IA traite toutes les maladies et personne n'est traité gratuitement: un héros de jeu paie (un seigneur est aidé par le chef du clan), une caravane à partir de son propre portefeuille, les villageois par le chef de leur village, une patrouille par le propriétaire de son établissement.
- **Identification des herbes**: `herb_common`, `herb_rare`, `herb_valuable`, `herb_exceptional`, `herb_legendary`.

La lecture

| Appel | Retour |
|---|---|
| `Hospitals.GetMedicalLevel(settlementId)` | `MedicalLevelInfo`: `MedicalLevel` (toujours 1 depuis 7.1: jusqu'à quel point le traitement hospitalier atteint), `HospitalLevel` 1–3 (0 pour un village), `HospitalBuildingId`, `IsCapital`, `DoctorMedicine` (le médecin, le gouverneur perk compté), `CareQuality` (toujours 1,0 depuis 7.1), `CareShortOfHerbs` (moins de 0,2 herbes communes: aucun traitement hospitaliers ici). |
| `Hospitals.GetHerbs()` | Les cinq herbes (`HerbInfo`): `Id`, `Name`, `Strength` 1–5, `TreatmentQuality`, `CuresUpToLevel` 1–3 (dont la sévérité un cours avec cette herbe guérit: 2 — sévérité 4, 3 — une peste), `ImmunityBonus`, `ProtectionDays`, prix de base, `MadeFromHospitalLevel`. |
| `Hospitals.GetHerbStock(settlementId)` | Le stock d'une ville, d'un château ou d'un village (`HerbStockInfo`): `Stock` en paquets, `DailyIncome`, `Normal` (le prix est x1 là: 10 jours de production pour une ville ou un château; pour un village sa part de 20% du stock de sa ville), `Limit`, `PriceFactor` (x0,8–x1,75), `ProtectionPrice`. |
| `Diseases.GetProtection(heroId)` | L'herbe protégeant un héros de jeu maintenant (`ProtectionInfo`: `HerbId`, `ImmunityBonus`, `DaysLeft`) ou `null`. |
| `Diseases.GetHeroEffects(heroId)` | Ce que toutes les maladies d'un héros de jeu enlèvent maintenant, ensemble (`DiseaseEffectsInfo`: dommages, armure, vitesse de bataille, précision, multiplicateurs de vitesse de carte, moral, compétences physiques). Chaque maladie est aussi forte que son avancement (la moitié à 0%, la totalité à 100%); les effets durables des maladies graves sont inclus. |

Les données existantes ont obtenu de nouveaux champs:
- `DiseaseInfo.RequiredMedicalLevel` et `DiseaseInfo.Effects` (force totale);
- sur `HeroDiseaseInfo` et `PartyDiseaseInfo`:
  - `RequiredMedicalLevel`;
  - `EffectStrength` 0.5–1;
  - `Course`: `none`, `curing`, `holding` (il ne retient que la maladie) ou `aftercare`;
  - `CourseDaysLeft`, `CourseHerbId`;
- sur un groupe de troupes, également `Treated`.

Écriture

| Appel | Ce qu'il fait |
|---|---|
| `Hospitals.AddHerbs(modId, settlementId, herbId, bundles)` | Amène des herbes à un endroit (une caravane, une quête d'herboriste), jusqu'à 10000 à la fois, au-dessus de la limite de production si vous le souhaitez. Retourne le nouveau stock. |
| `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` | Il enlève les herbes (vol, incendie, réquisition), jamais en dessous de zéro. |
| `Hospitals.SetHospitalLevel(modId, settlementId, level)` | Définit le niveau de l'hôpital ou de l'infirmerie 1–3, comme s'il avait été construit ou endommagé. Les points de construction sont maintenus. `false` Pour un village. |
| `Diseases.StartTreatment(modId, heroId, diseaseId, settlementId, herbId = null, payerId = null)` | Commence un cours pour une maladie d'un héros de jeu à un endroit, comme l'hôpital le ferait. `herbId = null` — traitement hospitalier (herbes communes, x1.0), autrement une herbe de son stock; le cours prend des paquets de son herbe (`false` quand il n'y en a pas). `payerId` paient le prix habituel (`false` lorsqu'il manque d'or), `null` — gratuitement. Une herbe trop faible pour la maladie ne la maintient que. `false` pendant qu'un cours ou ses soins ultérieurs se déroule. |
| `Diseases.StartTroopTreatment(modId, partyId, diseaseId, settlementId, herbId = null, payerId = null, prisoners = false)` | Il en va de même pour les soldats malades (ou les prisonniers) d'un groupe de troupes: un cours pour la pire vague non traitée de la maladie (les vagues gardent leur propre progression et ne sont pas rejointes), 0,2 paquets par soldat malade; `false` lorsque le stock ne couvre pas l'ensemble de la vague. |
| `Diseases.StopTreatment(modId, heroId, diseaseId = null)` / `StopTroopTreatment(modId, partyId, diseaseId = null, prisoners = false)` | C'est la fin du cours et des soins ultérieurs maintenant (tout, pas seulement le vôtre). Rien n'est remboursé. |
| `Diseases.GiveProtection(modId, heroId, herbId, days = 0)` | Protège un héros de jeu avec une herbe, libre et non d'un stock (un cadeau, une potion de votre mod): son bonus d'immunité pour `days` (0 = terme propre de l'herbe, max 365). Il remplace l'ancienne protection. |
| `Diseases.RemoveProtection(modId, heroId)` | Il enlève la protection à l'herbe. |

```csharp
// A herbalist's caravan brings rare herbs to Pravend
AIInfluenceApi.Hospitals.AddHerbs("my_mod", "town_V1", "herb_rare", 20);

// A lord with a plague is treated with the legendary herb at his own cost, if the place has it
var plague = AIInfluenceApi.Diseases.GetHeroDiseases("lord_1_1").FirstOrDefault(d => d.Severity >= 5);
if (plague != null)
    AIInfluenceApi.Diseases.StartTreatment("my_mod", "lord_1_1", plague.DiseaseId, "town_V1", "herb_legendary", payerId: "lord_1_1");
```

---

## ⚔️ Batailles et commandement des troupes (API 6)

Dans les batailles de terrain (et dans les combats armés à l'intérieur des colonies), les seigneurs commandent leurs troupes par l'intermédiaire de l'IA — le "tactique de bataille AI" réglage. `AIInfluenceApi.Battle` permet à un module add-on de lire le champ, d'écouter les ordres, de donner les siens et d'enseigner aux commandants de nouveaux ordres.

Tout ici fonctionne uniquement dans une telle bataille et seulement sur le fil principal. À l'extérieur, il lit retour `null` ou une liste vide et écrit retour `false`. Si le joueur a le système activé: `AIInfluenceApi.Features.BattleTactics`.

Une formation a un nom partout: `T<team index>F<slot>`, par exemple `T1F2`. Il reste le même pendant toute la bataille. L'objet du jeu: `Mission.Current.Teams.First(t => t.TeamIndex == info.TeamIndex).GetFormation((FormationClass)info.FormationIndex)`.

### La lecture

| Appel | Il donne |
|---|---|
| `Battle.Get()` | `BattleInfo`: temps, équipes, chacune avec son commandant et ses formations |
| `Battle.GetFormation("T1F2")` | Une formation |
| `Battle.GetCommanders()` | Qui commande à travers l'IA maintenant, quelles formations, son dernier plan |
| `Battle.IsActive` | Si une bataille avec l'IA commande est en cours |

`BattleFormationInfo`: `Kind` (infanterie, archers...), `Men`, `Lost`, `LostLastMinute`, `Morale`, `Tier`, `X`/`Y`, `Bowshot`, `Movement` (chargement, avance, mouvement, retenue, rechute, suivi, retraite), `MoveX`/`MoveY`, `TargetId`, `Arrangement`, `CustomOrder`, `HoldingFire`, `Dismounted`, `Combat` (pas de travail, mêlée, sous rang, combat, fuite), `CaptainId`, `NearestEnemyId`, `NearestEnemyDistance`, `Word` (ordre permanent du capitaine dans les mots).

`Control` — qui décide de la formation maintenant: `player`, `ai_commander` (le seigneur de l'hôte par l'intermédiaire de l'IA), `ai_captain` (son propre capitaine par l'AI), `native` (l'IA de la bataille du jeu), `mod` (tenue par l'ordre d'un module add-on).

### Les commandes

```csharp
// Cavalry T1F3 charges the enemy archers T0F2; for 60 seconds its own commander leaves the order alone.
bool ok = AIInfluenceApi.Battle.GiveOrder("my.mod",
    new BattleOrder { Formation = "T1F3", Movement = "charge", Target = "T0F2" },
    out string refusal, holdSeconds: 60);

// Give the formation back to its commander (or to the game's battle AI when it has none).
AIInfluenceApi.Battle.ReleaseFormation("my.mod", "T1F3");
```

Les mots sont ceux que les commandants d'IA utilisent: `Movement` — `charge`, `advance`, `move` (needs `X` et `Y`), `hold`, `fall_back`, `follow`, `retreat`, `auto` (retour à l'IA de bataille du jeu); `Arrangement` — `line`, `shield_wall`, `loose`, `circle`, `square`, `skein`, `column`, `scatter`; `Form` — `deep`, `wide`, `wider`; `Firing` — `fire_at_will`, `hold_fire`; `Mount` — `mount`, `dismount`. Seul ce qui est fixé change.

- Toute formation d'équipe peut être ordonnée.
- `holdSeconds` Il est important pour une formation qui a son propre commandant ou capitaine d'IA: il laisse l'ordre seul pendant si longtemps. Une formation sans un garde l'ordre jusqu'à ce que vous le libériez.
- Lorsque l'ordre n'est pas exécuté, `GiveOrder` renvoie `false` et `refusal` dit pourquoi (un point en dehors du champ, aucun moyen de passer, la formation le fait déjà, le veto d'un autre module add-on).

| Appel | Le fait | Retourne avec |
|---|---|---|
| `GiveOrder(modId, order, out refusal, holdSeconds)` | Un ordre à une formation | `ReleaseFormation` |
| `TellCaptain(modId, formationId, text, from)` | Un ordre permanent en mots: le capitaine l'exécute lui-même jusqu'à la prochaine. Il faut une formation avec un capitaine réfléchi . | `ClearWord` |
| `SubmitPlayerCommand(modId, text)` | Une commande orale au nom du joueur, comme Alt+B | — |
| `RequestDecision(modId, heroId, reason)` | Le commandant décide maintenant plutôt que à son tour; `reason` c'est ce qu'on lui dit ("les renforts sont arrivés") | — |
| `Shout(modId, heroId, text)` | Un héros de jeu sur le terrain crie ces mots: journal de message, texte sur sa tête et voix suivent les mêmes règles d'audition | — |

### Ce qu'on dit aux commandants

| Appel | Où ça va | Retirer avec |
|---|---|---|
| `SetRules(modId, text)` | Règles de bataille pour tous les commandants d'IA (en anglais, pas de limite de longueur), après le fichier de règles du joueur | `SetRules(modId, null)` |
| `SetCommanderNote(modId, heroId, text)` | Une note pour un commandant ou un capitaine, indiquée à chacune de ses décisions (pas de limite de longueur) | `SetCommanderNote(modId, heroId, null)` |

Les règles sont dans la partie fixe de l'interrogatoire de l'IA d'un commandant: changez-les rarement, chaque changement fait que les commandants les lisent entièrement. Les notes sont dans la partie changeante et ne cassent rien.

### Qui commande ?

| Appel | Le fait | Retour à l'article |
|---|---|---|
| `SetTeamAiCommand(modId, teamIndex, false)` | Éteint la commande de l'IA pour une équipe: la bataille de l'AI du jeu conduit ses formations, pas de demandes | le même appel avec `true` |
| `SetHeroAiCommand(modId, heroId, false)` | C'est la même chose pour un héros de jeu, commandant ou capitaine. | le même appel avec `true` |
| `SetCommander(modId, teamIndex, heroId)` | Nom du commandant d'une équipe (héros de jeu vivant sur le terrain dans cette équipe) | `SetCommander(modId, teamIndex, null)` |

Tout cela dure jusqu'à la fin de la bataille. Le commandement du joueur ne peut être pris.

### C'est à vos ordres .

Un module add-on peut enseigner aux commandants un nouvel ordre, une manœuvre, une forme de formation ou autre chose. L'ordre est listé à côté des intégrés, un commandant d'IA le choisit lui-même quand il le juge approprié, et votre code le met en œuvre. Le joueur peut aussi l'utiliser lorsqu'il commande par des mots.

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

| `Kind` | Comment l'IA écrit ça | Pour |
|---|---|---|
| `Movement` | `"movement": "feigned_retreat"` | Une façon de se déplacer ou de se battre; remplace l'ordre de mouvement actuel |
| `Arrangement` | `"arrangement": "tortoise"` | Une forme de formation |
| `Extra` | `"special": "war_cry"` | Tout le reste, à côté des champs habituels. |

- Nom: lettres minuscules, chiffres et `_`, 2 à 40 caractères, différents des ordres intégrés et des ordres des autres modules additionnels.
- `Description` est nécessaire: le modèle apprend ce que fait l'ordre et quand il s'adapte à partir de lui seul. Écrivez-le en anglais, une ou deux phrases.
- `Execute` reçoit `FormationId`, `TeamIndex`, `FormationIndex`, `CommanderId`, `Argument`, et `TargetId` et `X`/ `Y` lorsque le commandant les a données.
- Retour `true` lorsque les troupes ont pris l'ordre. Pour refuser, retourner `false` et remplir `Refusal`: un commandant d'IA est informé de la raison et décide à nouveau.
- Vous déplacez les troupes vous-même. Si la manœuvre prend du temps, conduisez-la à partir de votre propre `MissionBehavior`; tandis qu'une `Movement` commande est en cours d'exécution, le rapport de terrain du commandant montre que la formation effectue un "faux_retrait" et `BattleFormationInfo.CustomOrder` porte son nom. Le prochain ordre de mouvement le débarrasse.
- Supprimer une ordonnance: `UnregisterOrder(modId, name)`.

### Événements de bataille

S'abonner avec `AIInfluenceApi.Battle.<Event> += ...`. Tout arrive sur le fil principal.

| Événement | Quand ? |
|---|---|
| `Started` / `Ended` | Une bataille avec le commandement de l' IA a commencé / terminé |
| `OrderChecking` | Une commande est sur le point d'être exécutée (d'un commandant d'IA, d'un joueur parlant ou d'un module add-on). `Cancel = true` l'arrête; le commandant est informé `CancelReason` |
| `OrderGiven` | Un ordre a été exécuté; `Order` ne contient que ce qui a réellement changé |
| `ShoutChecking` | Un commandant est sur le point de crier: `Text` peut être remplacé, `Cancel = true` le garde silencieux |
| `CommanderShouted` | Un commandant s'écria; `PlayerNear` — si le joueur avait entendu |
| `CommanderChanged` | Le commandant d'une équipe a changé . |
| `WordGiven` | Un capitaine a reçu un ordre permanent par des mots (par le joueur, un commandant d'IA ou un module add-on) |
| `PlayerCommanded` | Le joueur a donné un ordre par des mots (avant que l'IA ne le transforme en ordres) |

```csharp
// The king forbade retreat: nobody leaves the field.
AIInfluenceApi.Battle.OrderChecking += info =>
{
    if (info.Order.Movement == "retreat") { info.Cancel = true; info.CancelReason = "the king forbade retreat"; }
};
```

## 👶 Naissances et filiation (API 6)

La section `AIInfluenceApi.Family`. Seul fil principal; le joueur est `main_hero` dans les ids.

Comment AI Influence traite-t-il. Les données du jeu sont ce que les gens savent. La vérité est gardée à part et racontée à la mère seule.

- L'enfant d'une femme mariée par un autre homme, son mari est inscrit comme le père, l'enfant vit dans leur clan. Seule la mère connaît le vrai père.
- Une femme célibataire (qui a un clan) — l'enfant n'a pas de père dans les données du jeu et vit dans le clan de la mère. Un père apparaît quand il est nommé: par la parole de sa mère et le consentement de l'homme, en lui donnant l'enfant, ou en épousant sa mère.
- Le mod garde un journal d'intimité. Un homme qui couche avec la femme à l'intérieur `ConceptionWindowDays` de la conception entend la naissance comme quelqu'un proche d'elle et sait que l'enfant peut être le sien. Seul un tel homme (ou le vrai père) sera nommé par un NPC de sa propre initiative.
- **Un enfant ne meurt dans le jeu que mort-né**: il n'existe pas de héros de jeu. Le père d'une telle naissance peut également être nommé, alors que son enregistrement dure 21 jours.

### La lecture

| Appel | Retour |
|---|---|
| `Family.GetParentage(childId)` | `ParentageInfo`: `MotherId`, `FatherId` (le père les gens connaissent; `null` — aucun nom), `RealFatherId` (le père seul la mère connaît, quand différent), `MaybeFatherIds` (qui peut être nommé), `ClanId`, `IsAlive`, `IsMinor` |
| `Family.GetRecentBirths()` | Naissances des 21 derniers jours et la nouvelle "un père a été nommé" (`IsNaming`), le plus récent d'abord: `BirthInfo` avec `MotherId`, `FatherId`, `RealFatherId`, `MaybeFatherIds`, `ChildIds`, `Stillborn`, `DaysAgo`, `SettlementId` |
| `Family.GetChildrenWithoutFather(motherId)` | Les enfants vivants de cette mère sans père nommé devant les gens |
| `Family.GetIntimacies(womanId)` | Le journal "qui couchait avec cette femme et quand" (`IntimacyRecord`: `ManId`, `DaysAgo`); conservé pendant environ la durée d'une grossesse |
| `Family.ConceptionWindowDays` | Combien de jours après la conception un homme peut penser que l'enfant est le sien (3 avec la grossesse habituelle de 36 jours) |

### Écriture

| Appel | Ce qu'il fait | Je le reprends. |
|---|---|---|
| `Family.NoteIntimacy(modId, womanId, manId, daysAgo = 0)` | Écrit une intimité dans le journal: pour un module add-on avec une intimités propre (entre deux NPCs, disons). Ne commence pas la grossesse | `Family.ForgetIntimacy(modId, womanId, manId)` — indique le nombre d'entrées supprimées |
| `Family.NameFather(modId, childId, manId)` | Nomme un homme le père devant les gens: il est écrit comme le père dans le jeu, l'enfant reste où il vit. Un module supplémentaire peut nommer tout homme adulte vivant; s'il n'est pas le vrai père, le vrai reste avec la mère. `false` quand un père est déjà nommé | `Family.UnnameFather(modId, childId)` |
| `Family.UnnameFather(modId, childId)` | Le père est à nouveau inconnu des gens; l'homme qui est écrit reste le vrai père, connu de la mère. `false` pour un enfant du mari de la mère | `Family.NameFather` |
| `Family.SetRealFather(modId, childId, manId)` | Il met le père que seule la mère connaît. Rien ne change dans ce que les gens savent | Le même appel avec `null` |
| `Family.AddMaybeFather(modId, childId, manId)` | Ajout d' un homme à ceux qui peuvent être nommés le père d' un enfant sans un | `Family.RemoveMaybeFather(modId, childId, manId)` |
| `Family.HandOver(modId, childId, toParentId)` | Si un enfant mineur entre dans le clan de son autre parent selon les mêmes règles que dans une conversation: c'est sa mère et son père, ils ne sont pas mariés, l'enfant vit dans le clan du donneur. Un père qui n'a pas encore été nommé est nommé par ceci. | Donnez-le de l'autre côté. |

### Les événements

S'abonner avec `AIInfluenceApi.Family.Events.<Event> += ...`.

| Événement | Quand ? |
|---|---|
| `PaternityDeciding` (`BirthDecision`) | Le jeu vient d'accoucher d'un enfant (ou d'un mort-né) et le mod n'a pas encore changé. `Handling` détient ce que le mod est sur le point de faire: `Vanilla`, `HusbandAsFather` ou `MotherAlone`. S'installe `Vanilla` pour garder le père et le clan comme le jeu le décide. La nouvelle de la naissance est enregistrée de toutes les manières. |
| `ChildBorn` (`BirthInfo`) | Une naissance a été enregistrée: qui les gens prennent pour le père, qui il est vraiment, qui peut penser que l'enfant est son père. |
| `FatherNamed` (`FatherNamedInfo`) | Un père a été nommé devant les gens. `By`: `Word` (par la parole de la mère et par le consentement de l'homme), `HandOver`, `Marriage`, `Mod`. Pour un enfant né mort `ChildId` est `null` et `Stillborn` est `true` |
| `ChildHandedOver` (`ChildHandOverInfo`) | Un enfant déménagé chez son autre parent: `FromId`, `ToId`, `FatherNamed` |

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

## 🌍 Actions de l’IA dans le monde (API 8)

Consultez la section `AIInfluenceApi.Embodiment`. Seul fil principal; le joueur est `main_hero` dans les ids.

> Version précoce. Le système est nouveauAI Influence 8.0 et va changer. Ne codez pas dur les noms des capacités et leurs champs — lisez-les à partir de `Embodiment.GetCapabilities()`.

Comment cela fonctionne dans AI Influence. Le texte d'une quête, d'un événement mondial ou d'une déclaration d'un dirigeant est lu par une demande d'IA séparée qui décide de ce qui apparaît dans le jeu. Le résultat est un scénario par étapes — un enregistrement pour un texte:

- Les êtres (`Beings`) — qui et de quoi parle le texte. Qu'il s'agisse de véritables personnages du jeu (un héros de jeu, un clan, un royaume, une colonie, un lieu de refuge, un groupe de troupes) ou de ceux faits à partir d'une description: un groupe de troupeaux sur la carte, une chose dans une scène, une personne, des résidents marqués d'une scène.
- Actes (`Runs`, couche `does`) — ce qu'un être fait: voyage, patrouille, transporte des marchandises, rassemble une armée.
- Observe (`Runs`, couche `watch`) — ce que le jeu doit remarquer: un groupe de troupes détruit, une chose ramassée, des marchandises vendues, un prisonnier libre. Une montre qui s'est réalisée est "le pas est fait".
- Facts (`Facts`) — ce qui s'est déjà passé, lignes écrites par le code. Les événements et les déclarations ultérieurs sont écrits à partir d'eux, et les personnages en parlent.

Un scénario mis en scène vit pendant que quelque chose y est en cours, puis se termine: de vrais seigneurs retournent à leurs affaires, font rejoindre des groupes de troupes à une garnison, les choses sont retirées de la scène. Les faits restent enregistrés.

Ce que le système ne fait jamais et votre scénario en scène ne le fait pas non plus: il ne déclare pas la guerre ou la paix, ne change pas la prospérité, la nourriture ou la loyauté d'un établissement, et ne décide pas de l'issue d'une bataille, de la captivité ou de la mort. Les résultats ne viennent que du jeu.

Si le système est activé: `Features.WorldActions` (événements mondiaux, déclarations et scénarios en scène des modules complémentaires) et `Features.AdvancedQuests` (questions).

### La lecture

| Appel | Retour |
|---|---|
| `Embodiment.GetActive()` | scénarios en scène en cours ou en fin de phase, les plus anciens d'abord (`StagingInfo`) |
| `Embodiment.GetAll()` | L'ensemble du dossier, même terminé: leurs faits sont conservés |
| `Embodiment.Get(stagingId)` | Un scénario en étapes par id (`stage_12`), terminé ou non |
| `Embodiment.GetBySource(source)` | Scénarios stagnées actives d'une source: `quest:<quest id>`, `event:<event id>`, votre `mod:<modId>:<key>`. Une source peut avoir plusieurs: une quête est lue à chaque mise à jour |
| `Embodiment.GetOwn(modId, key = null)` | Scénarios stagnées actives de votre module add-on; avec une touche only those under it |
| `Embodiment.GetFor(gameId)` | Scenarios en scène actifs dans lesquels le héros du jeu, le groupe de troupes, l'établissement, le clan ou le royaume prend part |
| `Embodiment.IsCreatedParty(partyId)` | Le groupe de troupes a été créé par un scénario en scène et est toujours à propos de ses affaires |
| `Embodiment.IsLedParty(partyId)` | Le groupe de troupes (un vrai seigneur ou un fait) est dirigé par un scénario mis en scène en ce moment: ses ordres ne sont pas les siens. Laissez l'IA tranquille, ou annulez d'abord le scénario mis en scène |
| `Embodiment.GetCapabilities()` | Tout ce que le moteur peut exécuter (`does`) et remarquer (`watch`), avec des champs et des significations |
| `Embodiment.SourceOf(modId, key = null)` | La source de vos scénarios mis en scène: `mod:<modId>` ou `mod:<modId>:<key>` |

`StagingInfo`: `Id`, `Source`, `SourceKind` (`quest`, `event`, `statement`, `mod`), `SourceId` (id de la quête ou de l'événement; clé d'un module add-on), `ModId`, `Key`, `AuthorId`, `What`, `Words` (le texte lui-même), `Beings`, `Runs`, `Facts`, `CreatedDay`, `Closing`, `Done`, `Description` (le scénario en scène dans une ligne anglaise — la façon dont les événements, les déclarations et les personnages sont racontés à ce sujet). C'est un instantané: il ne change pas après l'avoir reçu.

`StagedBeingInfo`: `Ref` (un nom court à l'intérieur du scénario scénarisé), `Kind` (`StagedBeingKinds`), `GameId` (l'identifiant dans le jeu; séparé par la virgule pour un clan avec plusieurs groupes de troupes; `null` pour une chose et pour les résidents), `Created` (fait par le scénario en scène, ou réel), `Name`, `Count`, `SettlementId` et `Inside` (où une chose se trouve ou les résidents se tiennent), `GoodsItemId` (l'élément du jeu une chose devient dans les mains du joueur), `Gone`.

`StagedRunInfo`: `Layer` (`does` / `watch`), `Name` (la capacité), `Who` (un être `Ref`), `Label` (l'étiquette d'une montre), `State` (`waiting`, `running`, `done`, `failed`), `FailReason`, `Fields` (les champs de l'entrée en tant que texte), `Target` et `Progress` (une montre: combien d'unités attend et combien sont faites — pièces d'une chose, pièces de monnaie, hommes; 1 pour une montre ordinaire).

### Refus et annulation

| Appel | Ce qu'il fait |
|---|---|
| `Embodiment.Events.Checking` (`StagingCheck`) | Un scénario en scène est sur le point d'être accepté: le mod ou un module add-on; rien n'est encore fait. `check.Refuse("reason")` cesse tout: la quête, l'événement ou la déclaration reste des mots simples |
| `Embodiment.Cancel(modId, stagingId)` | Tout scénario en scène est annulé: les actions s'arrêtent, les seigneurs reprennent leurs affaires, les groupes de troupes rentrent chez elles, les choses sont retirées. Les faits enregistrés restent. La quête ou l'événement dont vous avez annulé le scénario en scène se poursuit comme texte simple |
| `Embodiment.CancelOwn(modId, key = null)` | Réduit les scénarios mis en scène de votre module add-on; renvoie combien |

### Votre propre scénario mis en scène

Il y a deux façons d'entrer. Les deux fonctionnent pendant que le réglage "Actes d'IA dans le monde" est activé; si on l'éteint plus tard, le scénario en scène se termine comme n'importe quel autre.

Prêt à l'emploi, sans IA — `Embodiment.Stage(modId, draft)`. Vous nommez qui existe, ce qu'ils font et à quoi faire attention. Le moteur vérifie le projet de la même manière qu'il vérifie les scénarios en scène de l'IA: il trouve ce qui est réel, fait le reste et laisse tomber ce qu'il ne peut pas exécuter, avec une raison. Retours `StagingResult`: `Id` et `Accepted`, `Problems` (ce qui a été abandonné et pourquoi; un scénario en scène peut être accepté en partie), `Pending` (le projet a une nouvelle personne, dont le caractère l'IA écrit d'abord — le résultat vient comme `Accepted` ou `NotStaged`).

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

Règles de projet:

- `Real` C'est un vrai être du jeu; alors rien d'autre n'est nécessaire. Sans `Real` le moteur fait: `party`, `thing`, `person`, `resident`. Un règlement, un clan et un royaume ne peuvent pas être faits.
- Les mots dans `Looks`, `Goods`, `Carries` sont en anglais simple: le moteur les recherche dans les catalogues du jeu (troupes, modèle d'une chose, marchandises). Le mot le plus révélateur en premier.
- Un groupe de troupes d'un côté qui a ses propres seigneurs (`Of` est un nom de clan) est effectué par un vrai seigneur libre; un nouveau groupe de troupe n'est élevé que lorsqu'il n'y en a pas.
- Une chose nommée mesure de biens (`Goods`) devient cet objet de jeu dans les mains du joueur. Un objet réel est utilisé lorsque la scène en a déjà un.
- `Commands = true` (needs `AuthorId`): l'auteur donne des ordres à son propre peuple, comme un dirigeant dans une déclaration. C'est alors que seul son peuple peut se déplacer.
- Les noms des capacités et des champs proviennent de `GetCapabilities()`. Un champ qui nomme un être prend un `Ref` du même dessin ou un id réel. Tout acte peut également contenir `days` (il se termine après cette longue période) et `until` (l'étiquette d'une montre: il se termine lorsque cela se réalise). `whom` prend `caravans`, `villagers`, `bandits`, `lords`, `main_hero`, un nom de clan ou de royaume, ou un `Ref`.
- Les événements mondiaux, les déclarations et les participants connaissent votre scénario mis en scène: ils lisent `What`, `Words` et les faits.

D'un texte, par l'intermédiaire de l'IA — `Embodiment.StageText(modId, key, text, authorId = null, what = null, commands = false, knownIds = null)`. Un texte dans n'importe quelle langue va de la même façon qu'un événement mondial: l'IA décide de ce qui apparaît dans le jeu. Coût d'une demande courte (deux lorsque le texte contient des noms qui ne figurent pas dans `knownIds`). `true` — le texte a été pris; comment il a pris fin vient comme `Accepted` ou `NotStaged` avec votre source.

```csharp
AIInfluenceApi.Embodiment.StageText("my_mod", "rumour_17",
    "They say a gang has turned up near Savent and robs the grain carts.",
    what: "A rumour spread by the mod My Mod", knownIds: new[] { "village_V3_2" });
```

Un fait de votre part `Embodiment.AddFact(modId, stagingId, text)`: une ligne sur ce qui s'est vraiment passé. Les personnages parlent plus tard à partir de faits et les événements sont écrits à partir d'eux, alors ne mettez pas de plans ou de suppositions là-bas. Retournez avec `Embodiment.RemoveFact(modId, stagingId, text)`.

| Ajout | Comment le récupérer ? |
|---|---|
| `Embodiment.Stage`, `Embodiment.StageText` | `Embodiment.Cancel(modId, stagingId)` ou `Embodiment.CancelOwn(modId, key)` |
| `Embodiment.AddFact` | `Embodiment.RemoveFact(modId, stagingId, text)` |

### Les événements

Abonnez-vous à: `AIInfluenceApi.Embodiment.Events.<Event> += ...`.

| Événement | Quand ? |
|---|---|
| `Checking` (`StagingCheck`) | Avant l'acceptation d'un scénario par étapes, il peut être refusé (voir ci-dessus). `Staging.Id` est encore `null`, les identifiants des êtres à faire ne sont pas encore connus |
| `Accepted` (`StagingInfo`) | Un scénario en scène a été accepté: ses êtres existent, ses actions sont en file d'attente, ses montres sont réglées |
| `NotStaged` (`StagingRefusal`) | Un texte a été lu et rien n'est sorti: rien à mettre en scène, le moteur a tout abandonné, un module add-on l'a refusé, ou la demande d'IA a échoué. `Reasons` sont en anglais (peut-être vides) |
| `FactRecorded` (`StagingFactInfo`) | Un fait a été enregistré: quelque chose est vraiment arrivé dans le jeu |
| `RunEnded` (`StagingRunEvent`) | Une entrée s'est terminée: une montre s'est réalisée ou un acte a été réalisé (`done`), ou il a échoué (`failed`, la raison est dans `FailReason`). Les entrées coupées à la fin du scénario en étapes ne sont pas signalées une par une — `Closed` vient à la place |
| `Closed` (`StagingInfo`) | Un scénario en scène a commencé à s'effondrer: par lui-même, avec la fin de sa quête ou de son événement, par les paramètres, ou à travers `Cancel` |
| `Noticed` (`WorldNotice`) | Le jeu a rapporté quelque chose, que le scénario soit en scène ou non. |

`WorldNotice` est le flux même des rapports du jeu dont les montres travaillent, rassemblés en un seul endroit: `Kind` (`WorldNoticeKinds`), `HeroId`, `PartyId`, `SettlementId`, `ItemId`, `Amount`, `What`, `Text`.

| `Kind` | Qu'est-ce qui est arrivé ? |
|---|---|
| `sold`, `bought` | Le joueur vend ou achète des biens sur le marché d'un règlement (`ItemId`, `Amount`, `SettlementId`) |
| `given`, `received` | Le joueur a donné ou reçu de l'or (`ItemId` = `null`) ou des biens: un héros de jeu, un groupe de troupes, un règlement, un résident |
| `prisoners_handed`, `recruited` | Le joueur remettait des prisonniers ou des hommes recrutés dans un règlement`Amount` |
| `tournament_won`, `entered` | Le joueur a gagné un tournoi; il a conclu un règlement. |
| `captured`, `freed`, `died` | Un héros du jeu a été prisonnier, est à nouveau libre (comment — en `Text`), est mort |
| `built`, `cleared` | Un bâtiment a été achevé dans une ville`What`; un abri de délinquants a été dégagé |
| `talked`, `settled` | Le joueur a parlé à un résident marqué pour une question; quelqu'un a fait ce qu'une question leur a demandé |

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

## 🔔 Événements

Les manipulateurs fonctionnent sur le fil principal (sauf `ReplyReceived` et `DiplomacyChecking`, voir ci-dessous). Une exception dans un gestionnaire n'affecte pas les autres ou le mod (il est enregistré, la première 3 fois).

| Événement | Quand ? |
|---|---|
| `Events.NpcSpoke` (`NpcLine`) | Une ligne NPC a été livrée: fenêtre de dialogue ou cercle de scène (y compris NPCs parler entre eux). |
| `Events.PlayerSpoke` (`PlayerLine`) | Le joueur dit quelque chose à NPCs dans la fenêtre ou dans un cercle. |
| `Events.WorldEventAdded` (`WorldEventInfo`) | Un événement mondial a été ajouté (par le mod ou un module add-on). |
| `Events.ReplyReceived` (`NpcReply`) **(API 2)** | La réponse du modèle est arrivée, ses actions ne sont pas encore lues; la liste de commandes peut être modifiée. Pas le fil principal. |
| `Events.NpcLineApplied` (`NpcLine`) **(API 2)** | Les effets d'une ligne sont appliqués: relations, transferts, décisions, actions intégrées et additionnelles du module. |
| `Events.IntimacyHappened` (`IntimacyInfo`) **(API 2)** | Une interaction intime du joueur avec un NPC a eu lieu; la conception est déjà décidée (romance écrite). Deux NPCs ensemble ne soulèvent aucun écrivez votre propre dans le journal avec `Family.NoteIntimacy`. Dans la fenêtre de dialogue, il arrive après les actions du module add-on de la ligne et avant `NpcLineApplied`. |
| `Events.MarriageHappened` (`MarriageInfo`) **(API 2)** | AI Influence Il a épousé deux héros. |
| `Events.RequestStarted` / `Events.RequestFinished` (`AiRequestInfo`) **(API 2)** | Une demande de texte à l'IA a été envoyée / terminée: lignes de discours, événements mondiaux, déclarations, lettres, verdicts et le reste. |
| `Events.HeroDied` (`DeathInfo`) **(API 2)** | Un héros du jeu est mort. |
| `Events.BecameHero` (`PromotionInfo`) **(API 2)** | Un résident ou un soldat devient un héros de jeu: leur identité est passée de `scene_agent_N` à une identité de héros de jeux. |
| `Events.StatementMade` (`KingdomStatementInfo`) **(API 2)** | Un dirigeant a fait une déclaration publique. |
| `Events.DiplomacyChecking` (`DiplomacyActionInfo`) **(API 2)** | L'IA d'un dirigeant est sur le point de prendre une action diplomatique; fixé `Cancel = true` pour l'arrêter. **Peut-être qu'il est hors de question**: décider à partir de vos propres données. |
| `Events.DiplomacyTaken` (`DiplomacyActionInfo`) **(API 2)** | L'IA d'un dirigeant a pris une action diplomatique. |
| `Events.LawsChanged` (`LawChangeInfo`) **(API 2)** | L'IA d'un dirigeant a changé les lois d'un royaume. |
| `Events.LetterDelivered` (`LetterInfo`) **(API 2)** | Une lettre d'un NPC est arrivée au joueur. |
| `Events.DiseaseAppeared` (`DiseaseInfo`) **(API 2)** | Une maladie est apparue; `Origin`: `event` (épidémie d'un événement mondial), `seasonal`, `spread` (portée à un nouvel endroit), `mod`. |
| `Events.HeroFellIll` / `Events.HeroRecovered` (`HeroDiseaseChange`) **(API 2)** | Un héros du jeu est tombé malade / guéri. Un décès par maladie survient comme `HeroDied` avec `Kind = "Disease"`. |
| `Events.QuarantineChanged` (`QuarantineInfo`) **(API 2)** | Une quarantaine a été mise en place, levée ou épuisée (`Quarantined`, `EndDay`). |
| `Events.HerbsBought` (`HerbPurchaseInfo`) **(API 4)** | Quelqu'un a acheté des herbes: le joueur ou un héros de jeu d'IA, un seigneur, un notable ou un chef pour ses villageois (`ByAi`), pour une protection ou un parcours (`Purpose`: `protection`/`treatment`), où, qui, combien de paquets (arrondis pour les troupes) et pour combien, qui est traité (`PatientId`). Une caravane qui paie de sa bourse n'en relève pas: elle n'a pas de héros de jeu. |
| `Events.TreatmentStarted` (`TreatmentStartInfo`) **(API 4)** | Un cours a commencé: un héros de jeu ou les troupes/prisonniers d'un groupe de troupes, où, soins ou herbes, guérison ou seulement tenir (`HoldsOnly`), jours, prix, qui l'a commencé (`Origin`: `player`, `ai`, `mod`). |
| `Events.HospitalLevelChanged` (`HospitalLevelInfo`) **(API 4)** | Un hôpital ou un infirmier a changé son niveau: construit, endommagé lors d'un siège, mis en place par un mod. |
| `Events.HerbsRanOut` (`HerbShortageInfo`) **(API 4)** | Un endroit a consommé une herbe: moins de 0,2 paquets restent, pas même le cours d'un soldat. Pour les herbes communes (`Strength` 1) il n'y a pas de traitement hospitalier là-bas jusqu'à l'arrivée de nouvelles. |

`NpcLine`: `SpeakerId` (id du héros du jeu; pour un résident — `scene_agent_N`), `SpeakerName`, `SpeakerIsHero`, `Text`, `AddressedId`, `ListenerHeroIds`, `Place` (`DialogueWindow` / `SceneCircle`), `PlayerPresent`, `SettlementId`, `Actions` (actions acceptées de la ligne en tant que commandes, par exemple `attack:main_hero`, `mod:` inclus).

`PlayerLine`: `Text`, `AddressedId`, `ListenerHeroIds`, `Place`, `SettlementId`.

`IntimacyInfo`: `NpcId`, `PartnerId` (le joueur est `main_hero`), `Conceived` (si une grossesse a commencé), `MotherId`, `FatherId` (`null` pour une paire de même sexe), `SettlementId` (où se trouve le joueur; `null` sur la carte), (API 6) `Id` (chaque interaction est propre, aussi deux d'une paire en un jour; le même dans chaque gestionnaire), `Day` (temps de campagne en jours, avec la fraction).

`MarriageInfo`: `FirstId`, `SecondId`, `PlayerInvolved`.

`AiRequestInfo`: `Id` (le même au début et à la fin), `Kind` (`dialogue` — une ligne de conversation, sinon le nom de la tâche: `dynamic_event_generation`, `npc_letter_response`, `settlement_verdict`...; `raw` — non nommé), `Subject` (pour `dialogue`: le nom de l'orateur), `Success`, `Seconds`, `ReplyText` (la réponse brute du modèle; seulement en `RequestFinished` et seulement sur le succès). L'interrupteur d'IA lui-même n'est jamais donné. Les demandes d'images, de vidéos et de voix ne sont pas incluses.

`DeathInfo`: `HeroId`, `Kind` (`OldAge`, `Childbirth`, `Disease`, `Battle`, `Execution`, `Murder`, `Roleplay`...), `KillerId` (le tueur tel que les gens le connaissent; un tueur caché n'est pas révélé), `SettlementId`, `WasRuler`, `CampaignDay`.

`PromotionInfo`: `OldId`, `HeroId`, `Name`, `SettlementId`.

`DiplomacyActionInfo`: `Action` (`DeclareWar`, `ProposePeace`, `AcceptPeace`, `ProposeAlliance`, `DemandTribute`, `ExpelClan`, `GrantFief`…), `KingdomId`, `TargetKingdomId`, `TargetClanId`, `SettlementId`, `Reason`, `Cancel`.

`LawChangeInfo`: `KingdomId`, `Changes` (`Kind`, `LawId`, `Name`). `LetterInfo`: `FromId`, `Text`.

Ordre des événements pour une ligne `RequestStarted` → `RequestFinished` → `ReplyReceived` → `NpcSpoke` → `NpcLineApplied`. Dans la fenêtre de dialogue `NpcSpoke` vient avant les effets de la ligne et `NpcLineApplied` après eux. Un mariage ou un combat qui commence lorsque la fenêtre se ferme se produit plus tard encore: pour un mariage il y a `MarriageHappened`. Dans les cercles `NpcSpoke` et `NpcLineApplied` viennent l'un après l'autre, les deux après les effets.

Timer "Attendre une réponse": démarrer `RequestStarted`, arrêter `RequestFinished` avec le même `Id`.

---

## ⚠️ Règles

- **`modId` — 1–60 caractères**: lettres latines, chiffres, `_ . -`. C'est la même chose à chaque appel de votre mod. `AIInfluenceApi.UnregisterAll(modId)` supprime tout ce qui vous appartient (règles, fonctions, actions, file d'attente, données du monde, résolveur d'identification, bloc de lettres) à l'exception des abonnements à l'événement.
- Vous pouvez vous inscrire à tout moment, y compris en `OnSubModuleLoad` before avant une campagne. Les appels à données (`Npcs`, `World`, `Scene`) ont besoin d'une campagne en cours. Les inscriptions sont en vigueur pour toute la session de jeu; l'enregistrement du même nom remplace l'ancien.
- Les événements sont simples C# `event`s. Abonnez-vous une fois (par exemple en `OnSubModuleLoad`). Avec `+=` dans `OnSessionLaunched`, le gestionnaire fonctionne deux fois après une deuxième charge de campagne; `UnregisterAll` ne supprime pas les abonnements.
- Les actions sont proposées en deux types de conversation: `Conversation` (le joueur participe) et `Background` (NPCs parler entre eux dans une scène, le joueur n'est pas près). Une action concernant les contrôles du joueur `turn.PlayerPresent` dans `IsAvailable`. Les lettres et les conférences à distance n'ont pas d'action; les notes et le contexte tournent à tous les types (voir `turn.Kind`).
- Ne mettez pas `AIInfluence.Modding.dll` dans le dossier de votre mod reference seulement (`Private = false`). Une deuxième copie chargée a son propre stockage vide: rien n'atteint l'interrupteur d'IA, sans erreur.
- Les fonctions de prompt d'IA (`RegisterCharacterNotes`, `RegisterTurnContext`, `IsAvailable`) et les résolvateurs d'id peuvent être désactivés du fil principal. Rien à lire, pas de changement de jeu. Une exception dans ces deux cas laisse simplement le texte et est enregistrée.
- Écrivez du texte en anglais, comme le reste de l'interrogatoire d'IA de AI Influence: l'IA répond dans le langage du jeu par elle-même.
- Les interruptions de ligne sont unifiées à `\n`. Le texte instantané de l'IA (règles mondiales, notes de caractères, contexte de tour, règles de bataille et notes) n'est jamais coupé, ni les champs courts (descriptions, raisons, nouvelles locales et autres): aucune longueur de texte n'est limitée nulle part. Le texte long coûte au joueur du temps et de l'argent.
- Dans le journal mod (`logs/mod_log.txt`), tout ce qui est lié à API est marqué `[MOD_API]`.

---

## 🧪 Vérification en jeu

1. Inscrivez une règle mondiale et lancez une campagne.
2. Demandez à n'importe qui NPC ce que dit la règle ils devraient le savoir comme faisant partie du monde.
3. S'abonner à `Events.NpcSpoke` et afficher `line.Text` avec `InformationManager.DisplayMessage` — un message apparaîtra avec chaque ligne.

---

## 📜 Historique de l’API

Le plus récent. Le nombre dans les parenthèses est `AIInfluenceApi.Version`.

API 9 · Événements du cycle de vie et des progrès de la quête, contrôles des participants, contrôles de mouvement, de charge et de version en temps d'exécution.

**AI Influence 8.0.1 (API 8)**
- "Actes de l'IA dans le monde" section `AIInfluenceApi.Embodiment` (version précoce): lecture de scénarios en scène, d'événements (`Accepted`, `NotStaged`, `FactRecorded`, `RunEnded`, `Closed`), des rapports du jeu comme un flux (`Noticed`), le refus (`Checking`) et l'annulation (`Cancel`), un scénario en scène de votre propre à partir d'un projet prêt (`Stage`) ou d'un texte à travers l'IA (`StageText`), des faits de votre propre.
- `Features.WorldActions`, `Features.AdvancedQuests`.

**AI Influence 7.1.4 (API 7)**
- API version inchangée. Toutes les limites de longueur du texte dans l’API ont disparu. Le plafond de 300 caractères par commande (`Actions.QueueForNextReply` et la liste de commande finale d'une réponse après `ReplyReceived`): avant, une longue commande (par exemple, avec une longue `reason`) a été discrètement abandonnée entière. Les notes d'histoire, les descriptions des héros du jeu, les lettres, les raisons de la rencontre, les humeurs, les nouvelles et les événements locaux, les maladies, les lignes et les actes du joueur dans une scène, les mots à un capitaine et les raisons de bataille, les actions et les descriptions de l'ordre ne sont plus coupés. `Actions.Register` ne lance plus sur un long `Description`/`Usage`, ni `World.SetDefaultData` sur des données de plus de 200000 chars. Le nom et les formats `modId` sont inchangés.

**AI Influence 7.1.3 (API 7)**
- `Npcs.Initialize(modId, heroId)` — créer les données d'un héros de jeu AI Influence chaque fois que le module add-on en a besoin, sans attendre que l'héroïque de jeu approche du joueur.

**AI Influence 7.1.2 (API 6)**
- La version API n'a pas changé (encore `6`): il n'y a pas de nouveaux membres, seulement le comportement des membres existants a changé.
- Les limites de longueur sur le texte instantané de l'IA des modules add-on ont disparu: `Prompt.SetWorldRules` (était 3000 chars), `Prompt.RegisterCharacterNotes` et `Prompt.RegisterTurnContext` (était 1500), `Battle.SetRules` (était 3000) et `Battle.SetCommanderNote` (était 1500). Le texte n'est plus coupé. Chaque NPC obtient les règles du monde dans chaque demande, donc le texte long coûte au joueur du temps et de l'argent: gardez-le court.
- Les limites des champs courts (descriptions, raisons, nouvelles locales, description du héros du jeu, lettres et autres) restent inchangées.

**AI Influence 7.1.1 (API 6)**
- Bataille: les troupes commandantes, la section `AIInfluenceApi.Battle`.
- Les naissances et les parents.
- `Npcs.RequestMeeting` avec une raison de refus (`MeetingRefusal`), `Npcs.HideDialogStats`.
- `IntimacyInfo`: `Id` et `Day`.

**AI Influence 7.1.0 (API 5)**
- `NpcBond.Escalation` Le mod n'a plus d'escalade.
- Le modèle sélectionne les actions de module add-on dans le champ `mod` du formulaire `deeds`.

**AI Influence 7.0.5 (API 4)**
- Hôpitaux, herbes et traitement: `Hospitals`, cours et protection en `Diseases`.
- Les événements `HerbsBought`, `TreatmentStarted`, `HospitalLevelChanged`, `HerbsRanOut`.

**AI Influence 7.0.3 (API 3)**
- Les lettres: `Npcs.SetAllowsLetters`, `Npcs.BlockLetters`, `NpcKnowledge.AllowsLetters`.

**API 2**
- Tout est marqué (API 2) dans le texte: relations et humeur, écriture de la confiance, romance et description d'un héros de jeu, réunions et lettres d'un Héros de jeu , événements mondiaux et nouvelles locales, données mondiales pour les conversions, la scène, les maladies, l'édition des actions d'une réponse, la plupart des événements.
- Les notes de caractères sont déplacées après l'historique de la conversation: elles ne touchent plus le cache.

**API 1 (AI Influence 7.0)**
- Première version: lecture NPC et données du monde, règles du monde, notes de caractères, contexte de tournage, actions propres, événements de ligne.


## Signatures et types de données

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
