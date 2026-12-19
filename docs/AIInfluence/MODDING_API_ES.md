# 🧩 AI Influence · API 9

[Русский](MODDING_API.md) · [English](MODDING_API_EN.md) · [简体中文](MODDING_API_ZH.md) · [Deutsch](MODDING_API_DE.md) · [Français](MODDING_API_FR.md) · [Italiano](MODDING_API_IT.md) · [Español](MODDING_API_ES.md) · [Português do Brasil](MODDING_API_PT.md) · [日本語](MODDING_API_JA.md) · [한국어](MODDING_API_KO.md) · [Türkçe](MODDING_API_TR.md) · [Polski](MODDING_API_PL.md) · [Українська](MODDING_API_UK.md) · [Nederlands](MODDING_API_NL.md) · [العربية](MODDING_API_AR.md) · [हिन्दी](MODDING_API_HI.md) · [Bahasa Indonesia](MODDING_API_ID.md) · [Tiếng Việt](MODDING_API_VI.md) · [ไทย](MODDING_API_TH.md) · [繁體中文](MODDING_API_ZH_TW.md)


La API de AI Influence permite a otros mods consultar la personalidad, los recuerdos, las relaciones y los conocimientos de los PNJ, además de los eventos del mundo y los diálogos. Un mod complementario puede añadir reglas, datos de personajes, contexto y acciones, cambiar las acciones de una respuesta y dar a los PNJ motivos para acercarse al jugador o escribirle. El texto se inserta sin invalidar la caché de instrucciones del proveedor.

Los fondos de fondo (Player2, OpenRouter, etc.), las teclas y las instrucciones en sí no forman parte de la API.

---

## 📦 Instalación

1. Referencia `Modules/AIInfluence/bin/Win64_Shipping_Client/AIInfluence.Modding.dll` en su proyecto. No es necesario copiar el DLL en su mod: AI Influence lo carga.
2. En su mod `SubModule.xml`:

```xml
<DependedModules>
  <DependedModule Id="AIInfluence" />
</DependedModules>
```

3. Espacio de nombres `AIInfluence.Modding`, punto de entrada — la clase estática `AIInfluenceApi`.

`AIInfluence.Modding.dll` no está obfuscado y no tiene referencias de juego: se puede abrir en cualquier descompilador y construir contra él sin Bannerlord. `AIInfluence.dll` no se hace referencia directa a ella ni se llaman a sus tipos a través de la reflexión: los nombres cambian de construcción a construcción.

Versión del contrato: `AIInfluenceApi.Version` (ahora `9`). Sólo se añaden nuevos miembros. La excepción es 7.1.0 (API 5): `NpcBond.Escalation` se eliminó (el mod ya no tiene escalada), y el modelo elige acciones de módulos adicionales en el campo `mod` del formulario `deeds` (ver sección 4). Todo lo nuevo en la versión 2 está marcado (API 2) a continuación, en la versión 3 (AI Influence 7.0.3) (API 3), en la versión 4 (AI Influence 7.0.5) (API 4).

---

## API 9 · Misiones, movimiento en escenas y convoyes

Llame al API en el hilo del juego después de cargar una campaña. Referencia a la DLL enviada con AI Influence. Para un objetivo de construcción API 9, compruebe `AIInfluenceApi.RuntimeVersion` y `IsReady`. Si admite instalaciones más antiguas, compruebe `typeof(AIInfluenceApi).GetNestedType("Quests") != null` antes de introducir un método separado que haga referencia a API 9 tipos. El compilador enlaza la constante `Version`.

### AIInfluenceApi.Quests

El API funciona con misiones activas AI Influence, incluyendo las creadas por otros mods. Guarda el ID que devuelve `CreateQuest`. Un número válido `modId` identifica al solicitante y no confiere la propiedad exclusiva de una búsqueda. Utilice 1–60 letras ASCII, dígitos, puntos, subtítulos o hifas. Los identificadores inválidos se lanzan `ArgumentException`.

| Llamó | Comportamiento |
|---|---|
| `CreateQuest(modId, draft)` | Requiere `Features.AdvancedQuests`, un donante vivo NPC, título y descripción. La identificación del objetivo y la identificación complementaria opcional deben identificar a los vivos NPCs. Recompensas 0–50000. Los objetivos tienen etiquetas únicas y objetivos positivos. Devuelve un ID o null. |
| `GetActiveQuests()`, `GetQuest(id)` | Una instantánea de misiones activas o una sola instantánea. Lista vacía o nula cuando no está disponible. La instantánea contiene la descripción y los contadores, no todo el diario. |
| `UpdateQuest(modId, id, message)` | Añade una entrada en el diario. Las actualizaciones de creación y texto utilizan la tubería de búsquedas existente y pueden solicitar escenario en fase de IA. |
| `SetQuestProgress(modId, id, label, current)` | Establece el valor absoluto de una meta nombrada desde cero a través de su meta. Llegar al objetivo no completa la misión. |
| `CompleteQuest`, `FailQuest` | Aplique el resultado habitual de la búsqueda. Pases de identificación mod, identificación de misión y una razón opcional. El éxito llena los contadores restantes. |
| `CancelQuest`, `RemoveQuest` | Terminar una búsqueda activa a través de la cancelación Bannerlord y cerrar sus escenarios en etapas vinculados. Cancela registros del resultado en el historial del donante. Elimine los saltos de esa entrada. Ninguno borra el diario del juego o los salvos más antiguos. |

Se devuelve un cambio rechazado `false`. Suscribirse a `QuestChanged` para `created`, `updated`, `progress`, `completed`, `failed`, `timed_out`, `cancelled` y `removed`. `QuestProgressChanged` sólo lleva cambios en un contador. Leer `change.Quest.Goals` y `change.Label`. Los escritos de Quest durante estas llamadas de regreso son rechazados. Programa cambios de seguimiento para un juego posterior. Renuncia con el mismo delegado. Seguir los escenarios escalonados vinculados con `Embodiment.GetBySource("quest:" + id)`.

### AIInfluenceApi.Embodiment

Para un escenario escenificado creado por su mod utiliza su `Id` y el local `BeingDraft.Ref`. Verifique `Pending`, `Accepted` y `Problems` antes de emitir órdenes. Un borrador puede ser aceptado en parte. Persiste la identificación de escenario escalonado por separado de la identificación del proyecto. El ejemplo crea dos registros independientes. Llame `RecordDelivery` solo después de verificar la cantidad entregada.

| Llamó | Comportamiento |
|---|---|
| `Redirect(modId, id, reference, settlementId)` | Cambia el destino del primer orden de ubicación abierta y los relojes de llegada correspondientes. Pasen una identificación real del asentamiento. |
| `SetOrder(modId, id, reference, order, settlementId)` | Sustituye el orden de ubicación actual en la siguiente marca. Las órdenes respaldadas son `go_to`, `stay`, `patrol`, `defend`, `deliver`. Una persona a pie apoya a los dos primeros. La entrega requiere carga. |
| `SetCargo(modId, id, reference, itemId, amount)` | Establece un comercio de bienes o alimentos a una cantidad absoluta. Usa una identificación del juego. Un solo convoy creado debe estar dentro de un asentamiento con suficientes existencias. Cero devuelve la mercancía. `Cargo` si el manifiesto está registrado, se podrán consumir bienes reales. |
| `RemoveBeing(modId, id, reference)` | Para los pasos del participante. Los objetos de escena y los marcadores residentes dejan el escenario escenificado. Heroes permanentes sobreviven. Los grupos de tropas creados pueden ser `Returning` antes de `Gone`. No hay eliminación de un héroe de juego de campaña. |
| `MoveNpc(modId, heroId, x, y, z)`, `StopNpc(modId, heroId)` | Utilice un héroe de juego de IA presente y disponible y un punto accesible en la escena de asentamiento actual. Las coordenadas son coordenadas de escena. El paseo termina en la llegada, interrupción, limpieza de escena o después de 120 segundos. Sólo el que llama puede detener su marcha. |

Un resultado verdadero significa que el comando fue aceptado. Para obtener resultados reales, compruebe `Events.RunEnded` con `Run.State == "done"` y el nombre de vigilancia `arrives`, `destroyed`, `captured` o `dies`. Las notificaciones generales utilizan `Events.Noticed` con `captured` o `died`. Cancelar un escenario escenificado solo deja su búsqueda activa. Una entrada en la revista mundial se gestiona por separado a través de `World.PublishEvent` y `World.RemoveEvent`.

### Ejemplo C#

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

## ⚡ Ejemplo breve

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

## 📖 Consultar los conocimientos de la IA

Una campaña debe estar en marcha: comprobar `AIInfluenceApi.IsReady`, de lo contrario las llamadas lanzar `InvalidOperationException`. Llama desde el hilo principal del juego. Todo se devuelve como copia Cambiarlo no hace nada al mod.

| Llamó | Las devoluciones |
|---|---|
| `Npcs.Get(heroId)` | El héroe del juego `NpcKnowledge`, o `null` cuando AI Influence todavía no tiene datos para ellos (nadie habló con ellos, no se creó ningún conocimiento). |
| `Npcs.GetRelations(heroId)` **(API 2)** | `NpcRelations`: la confianza y el romance del héroe del juego hacia todos los que han tratado, y su estado de ánimo con sus causas. `null` cuando no hay datos. |
| `Npcs.GetKnownWorldEvents(heroId)` | Los eventos mundiales que este héroe del juego conoce, lo más cercano primero. **La misma selección que en su instante de IA**: importancia 1–4, reino, distancia, declaraciones de gobernantes. |
| `World.GetEvents(includeExpired)` | Todos los acontecimientos mundiales (la revista World Events). |
| `World.GetRecentStatements(count)` | Las últimas declaraciones de los gobernantes, las últimas primero. |
| `World.GetKingdomLaws(kingdomId)` **(API 2)** | Leyes que un gobernante de IA ha promulgado en el reino que están en vigor (`KingdomLawInfo`: `Id`, `KingdomId`, `Name`, `Description`). |
| `World.GetSettlementDiseases(settlementId)` **(API 2)** | Enfermedades en un asentamiento (`SettlementDiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity`, `Quarantined`). |
| `AIInfluenceApi.Features` **(API 2)** | Qué sistemas tiene el jugador: `Enabled` (el mod), `Diplomacy`, `Diseases`, `WorldEvents`, `Voice`. Sin AI Influence — todos `false`. |
| `AIInfluenceApi.ModVersion` | AI Influence versión, por ejemplo `"7.0.0"`. |

`NpcKnowledge` los campos:

- Personaje (vacío hasta que la IA lo crea ]] generalmente después de la primera charla): `Personality`, `Backstory`, `SpeechQuirks`, `CognitiveStyle`, `Drives`, `Values`, `SocialBehavior`, `Religion`, `Naivety`, `Reputation`, `PersonalSecret` (el propio secreto del personaje), `SampleLines`, `CharacterDescription` (descripción del Editor de Contenido o un módulo complementario).
- **Letras (API 3)**: `AllowsLetters` — si el héroe del juego escribe al jugador por su propia cuenta (la casilla Editor de Contenido "Envía las cartas al jugador"; el héroe también puede cambiarlo en conversación).
- **Arquetipo y diarios**: `Archetypes` (id de arquetipo de `archetypes.json`), `Morality`, `Profanity`, `Piety`, `Voice`.
- **Conocimiento**: `KnownInformation` y `KnownSecrets` listas de `KnownFact` (`Id`, `Text` — como lo lee la IA, `Category` — categoría de información o nivel de acceso secreto).
- **La memoria**: `ConversationHistory` — el historial de conversación almacenado exactamente cuando entra en el instante de IA (líneas, discurso escuchado, `[System: …]` y `[Event: …]` notas); `Memories` — Páginas del Libro de la memoria; `RecentEvents` — eventos de la campaña el héroe del juego notó; `HeardWorldEventIds` — Identificación de los acontecimientos mundiales que han escuchado.
- **Otros**: `IsSick`, `Diseases`, `LastConversationDay` (día de campaña de la última charla, `-1` nunca).

`NpcRelations` **(API 2)**: `HeroId`, `Bonds` (una lista de `NpcBond`), `With(id)` — el vínculo con una persona, `Mood` y `MoodReason` (un breve resumen: `calm`, `grieving`, `mixed: proud and grieving`), `MoodCauses` (`Feeling`, `Reason`, `Lifts` — eleva el estado de ánimo o pesa en él, `Strength` 1–3, `StartDay`, `Days` .

`NpcBond`: `WithId` (el jugador es `main_hero`), `Trust` (0–1), `Interactions`, `LastTalkDay`, `ClaimedName` (el nombre que dio esta persona), `Romance` (0–100), `LastRomanceDay`, `LastIntimateDay`.

`WorldEventInfo`: `Id`, `Type`, `Title`, `Description`, `Importance` (1–4), `CreatedDay`, `ExpiresDay`, `IsExpired`, `PlayerInvolved`, `KingdomIds`, `HeroIds`, `SettlementIds`, `Updates` (cómo se desarrolló el evento), `Statements` (declaraciones de los gobernantes al respecto).

---

## ✍️ Modificar datos

El tema principal, la campaña.

**NPCs**

| Llamó | Lo que hace |
|---|---|
| `Npcs.Initialize(modId, heroId)` **(API 7)** | Crea el héroe del juego AI Influence los datos (sus JSON archivo) ahora mismo — de la misma manera que lo hace el mod por sí mismo cuando el héroe del juego se acerca al jugador (miembros de clan, grupos de tropas cercanos y ejércitos): el registro del héroe del partido, la información y los secretos que saben, el archivo guardado. Después de esto `Npcs.Get` devuelve el héroe del juego, y los métodos que necesitan "datos para el héroe de juego" (`AddHistoryNote`, `AdjustTrust` y otros) funcionan. Un héroe de juego que ya tiene datos se queda como está. La IA escribe los textos de los personajes en la primera charla, como de costumbre. `false` — No hay un héroe de juego vivo, o es el jugador. El hilo principal. |
| `Npcs.AddHistoryNote(modId, heroId, text)` | Aplica `[Event: text]` al final de la historia del héroe del juego. El héroe del juego lo recordará en cada conversación posterior. `false` cuando aún no hay datos para el héroe del juego. |
| `Npcs.AdjustTrust(modId, heroId, withId, delta)` **(API 2)** | Cambia la confianza del héroe del juego en una persona (el resultado se mantiene dentro de 0–1; el jugador es `main_hero`). Retorna el nuevo valor o `null`. |
| `Npcs.AdjustRomance(modId, heroId, withId, delta)` **(API 2)** | Cambia el nivel de romance del héroe del juego hacia una persona (0–100). Retorna el nuevo valor o `null`. |
| `Npcs.AddMood(modId, heroId, mood)` **(API 2)** | Le da al héroe del juego una causa de humor (`MoodDraft`: `Feeling` — una o dos palabras en inglés, `Reason`, `Lifts`, `Strength` 1–3, `Days` 0.25–30). Se desvanece por sí mismo después de `Days` días; un héroe del juego mantiene al máximo cinco causas, las más débiles van primero. |
| `Npcs.SetCharacterDescription(modId, heroId, text)` **(API 2)** | La descripción del héroe del juego — el mismo campo que escribe el Editor de Contenido; la IA construye y mantiene al personaje a su alrededor. Para los personajes canónicos de su entorno. Crea los datos del héroe del juego cuando todavía no hay ninguno. |
| `Npcs.GrantInformation(modId, heroId, infoId)` **(API 2)** | El héroe del juego aprende una entrada de `world_info.json` por id. `false` cuando no hay tal entrada. |
| `Npcs.GrantSecret(modId, heroId, secretId)` **(API 2)** | El héroe del juego aprende un secreto de `world_secrets.json` por id. |
| `Npcs.RegisterIdResolver(modId, oldId => newId)` **(API 2)** | Para los mods que renombran o reemplazan a los héroes: cuando el modelo nombra un id que el juego ya no conoce, AI Influence le pide el id actual (retorna `null` cuando no lo conoce). Llamado desde cualquier hilo: sólo buscar en sus propios datos, rápido. |
| `Npcs.RequestMeeting(modId, heroId, reason)` **(API 2)** | El héroe del juego busca al jugador por su razón: viene a hablar cuando está cerca, de lo contrario envía un mensajero como por iniciativa propia de AI Influence NPC. La razón (en inglés) se le dice al héroe del juego sólo en esa charla. `false` cuando el héroe del juego no puede (muerto, prisionero, otra solicitud está esperando). (API 6) La sobrecarga `RequestMeeting(modId, heroId, reason, out MeetingRefusal refusal)` nos dice por qué: `None` (tomado), `NoHero` (ningún héroe de juego, o el jugador), `Dead` `Prisoner`, `PlayerUnreachable` (el jugador es un prisionero y el mensajero de este héroe del juego ya no pudo encontrarlos), `Busy` (otro héroe del partido — cualquier — ya está en camino al jugador o espera que se abra la conversación; pasa, pregunte después), `NoReason` (razón vacía). |
| `Npcs.HideDialogStats(modId, heroId, hidden = true)` **(API 6)** | Esconde (o muestra de nuevo, `hidden = false`) las medidas de relación / confianza / romance al lado del nombre del héroe de este juego en la ventana de conversación — para un mod que muestra su propio panel para sus héroes. Escondido mientras al menos un mod lo esconde. No se ha guardado — se vuelve a configurar después de la carga. `Npcs.AreDialogStatsHidden(heroId)` nos dice si está oculto ahora. Cualquier hilo. |
| `Npcs.SendLetter(modId, heroId, text, delayHours)` **(API 2)** | Una carta con su texto del héroe del juego llega al jugador después de `delayHours` horas (0–240). El héroe del juego recuerda haberlo escrito. |
| `Npcs.SetAllowsLetters(modId, heroId, allow)` **(API 3)** | Vuelve las propias cartas del héroe de este juego al jugador en o fuera — la misma casilla "Envía las cartas al jugador" como en el Editor de Contenido (`NpcKnowledge.AllowsLetters`). Me quedé en el rescate. El héroe del juego puede cambiarlo en una charla posterior ("escribame" / "deja de escribir"). En medio el héroe del juego * puede * escribir; con qué frecuencia es hasta la configuración de la iniciativa NPC (y el héroe de juego necesita varias conversaciones con el jugador). No toca cartas ya en el camino, responde a las cartas del jugador, héroes en el grupo de tropas o ejército del jugador (venen en persona) o `SendLetter`. Crea los datos del héroe del juego cuando todavía no hay ninguno. `false` Cuando no hay un héroe de juego así. El hilo principal. |
| `Npcs.BlockLetters(modId, block)` **(API 3)** | Para que todos NPCs no escriban al jugador por su propia voluntad mientras su mod mantiene el bloqueo, sea lo que sea que diga la propia caja de cada héroe del juego: por ejemplo, mientras el jugador está en el mar o en su mazmorra. Una iniciativa que ya se encuentra en camino de redactar una carta también se retira. Las mismas excepciones que `SetAllowsLetters`, y `RequestMeeting` siguen vigentes. No guardado Si lo necesita, vuelva a establecerlo después de cargarlo. Varios mods pueden bloquear a la vez: las cartas regresan cuando ninguno lo hace. `Npcs.LettersBlocked` dice si alguien bloquea ahora. Cualquier hilo. |

El mundo

| Llamó | Lo que hace |
|---|---|
| `World.PublishEvent(modId, draft)` | Publica un evento mundial (`WorldEventDraft`: `Title`, `Description`, `Type`, `Importance` 1–4, `KingdomIds`, `HeroIds`, `SettlementIds`, `PlayerInvolved`). Entra en el diario y se extiende a NPCs por importancia, exactamente como los eventos que el mod escribe él mismo. Retorna la identificación; el evento se agrega en el fondo, `Events.WorldEventAdded` se dispara cuando está en. |
| `World.ReportLocalNews(modId, news)` **(API 2)** | Noticias locales: algo que sucedió en un asentamiento (`LocalNewsDraft`: `Description`, `SettlementId`, `HeroId` — a quien le sucedió) se propaga a los héroes cercanos como uno de sus eventos recientes, como torneos y bodas. No va al diario. |
| `World.SetDefaultData(modId, file, text)` **(API 2)** | Sus propios datos mundiales para nuevas campañas en lugar de la Calradia incorporada see below. |

Acciones

| Llamó | Lo que hace |
|---|---|
| `Actions.QueueForNextReply(modId, speakerId, command)` **(API 2)** | Añade un comando a la siguiente respuesta de este NPC, como si el modelo lo hubiera escrito: `romance:flirt,target:main_hero` o su propio `mod:bless,target:main_hero`. Se superan los mismos controles que las acciones del modelo. Espera hasta 10 minutos, hasta 4 comandos por altavoz. Cualquier hilo. `Actions.ClearQueued(modId, speakerId)` Se cancela. |

### Retirando lo añadido (API 2)

Todo lo que un módulo adicional puede agregar se puede retirar. El hilo principal, a menos que se indique.

| Añadir | Retroceda . |
|---|---|
| `Npcs.Initialize` **(API 7)** | No se retira: son los mismos datos que el mod crea para cada héroe de juego cerca del jugador, y el mod tampoco los elimina. |
| `Npcs.AddHistoryNote` | `Npcs.RemoveHistoryNote(modId, heroId, text)` — elimina las líneas `[Event: text]` con exactamente este texto; el héroe del juego se olvida de ello. Retorna cuántas líneas se eliminaron. La historia es reescrita. Lo hacen raramente. |
| `Npcs.AddMood` | `Npcs.RemoveMood(modId, heroId, feeling, reason = null)` — elimina las causas del estado de ánimo con este sentimiento (y esta razón, cuando se da) antes de que desaparezcan por sí mismos. |
| `Npcs.SetCharacterDescription` | La misma llamada con `null` o una cadena vacía elimina la descripción. |
| `Npcs.GrantInformation` / `Npcs.GrantSecret` | `Npcs.RevokeInformation(modId, heroId, infoId)` / `Npcs.RevokeSecret(modId, heroId, secretId)` — El héroe del juego olvida la entrada o el secreto. `false` cuando no lo sabían. |
| `Npcs.AdjustTrust` / `Npcs.AdjustRomance` | La misma llamada con lo contrario `delta`. |
| `Npcs.RequestMeeting` | `Npcs.CancelMeeting(modId, heroId)` — retirará la solicitud mientras espera. `false` una vez que la conversación ha comenzado. |
| `Npcs.SendLetter` | `Npcs.CancelLetters(modId, heroId)` — detiene las cartas de los módulos adicionales de este héroe del juego que no han llegado; el héroe del partido ya no recuerda escribirlos. Devuelve cuántos fueron detenidos. |
| `Npcs.SetAllowsLetters` | La misma llamada con el valor antiguo (lea primero con `Npcs.Get(heroId).AllowsLetters`). |
| `Npcs.HideDialogStats` **(API 6)** | La misma llamada con `hidden = false`, o `UnregisterAll`. |
| `Npcs.BlockLetters` | `Npcs.BlockLetters(modId, false)` o `UnregisterAll(modId)`. |
| `Npcs.RegisterIdResolver` | La misma llamada con `null`. |
| `World.PublishEvent` | `World.RemoveEvent(modId, eventId)` — el evento deja la revista, sus efectos económicos se detienen, cada uno NPC lo olvida. Funciona para cualquier evento, no sólo el tuyo. Uno de los recién publicados puede estar todavía en camino en — entonces `false`. |
| `World.ReportLocalNews` | `World.RemoveLocalNews(modId, description)` — La noticia con este texto deja de difundirse y los héroes que lo escucharon lo olvidan. Retorna cuántos héroes lo olvidaron. |
| `World.SetDefaultData` | La misma llamada con `null` o una cadena vacía. Los archivos que una campaña ya ha creado no se tocan. |
| `Prompt.SetWorldRules` / `RegisterCharacterNotes` / `RegisterTurnContext` | La misma llamada con `null`. |
| `Actions.Register` | `Actions.Unregister(modId, name)`. |
| `Actions.QueueForNextReply` | `Actions.ClearQueued(modId, speakerId)` (cualquier hilo). |
| `Diseases.StartOutbreak` / `Diseases.SpreadTo` | `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` — El brote termina ahora, como si su tiempo se hubiera agotado: deja de propagarse y termina su cuarentena. Los enfermos permanecen enfermos hasta que se recuperan; con `cureEveryone = true` héroes se recuperan de inmediato y tropas en el siguiente cheque diario. |
| `Diseases.InfectHero` | `Diseases.CureHero(modId, heroId, diseaseId = null)`. |
| `Diseases.InfectParty` | `Diseases.CureParty(modId, partyId, diseaseId = null)` — los soldados enfermos y los prisioneros se recuperan en el siguiente chequeo diario, de la manera habitual. |
| `Diseases.SetQuarantine(…, true)` | `Diseases.SetQuarantine(…, false)`. |
| `Hospitals.AddHerbs` **(API 4)** | `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` con la misma cantidad. |
| `Hospitals.SetHospitalLevel` **(API 4)** | La misma llamada con el nivel antiguo (leerlo primero: `Hospitals.GetMedicalLevel(…).HospitalLevel`). |
| `Diseases.StartTreatment` / `StartTroopTreatment` **(API 4)** | `Diseases.StopTreatment` / `StopTroopTreatment`. Las hierbas y el oro gastado no se devuelven: devuélve usted mismo con `AddHerbs` y el oro del héroe del juego si es necesario. |
| `Diseases.GiveProtection` **(API 4)** | `Diseases.RemoveProtection(modId, heroId)`. |
| Suscripción al evento `+=` | `-=`. |
| Todo a la vez. | `AIInfluenceApi.UnregisterAll(modId)` — elimina las reglas del mundo, los proveedores de texto, las acciones, la cola, los datos del mundo, el resolver de identificación y el bloque de letras (no las suscripciones de eventos, y no lo que ya está escrito en el juego). |

Las líneas y los actos en una escena (`Scene.*`) suceden a la vez — no hay nada que cancelar allí.

### Datos mundiales para las conversiones totales — `World.SetDefaultData` (API 2)

`WorldDataFile`: `World` (`world.txt`, la descripción del mundo, texto plano), `WorldInfo` (`world_info.json`), `WorldSecrets` (`world_secrets.json`), `Religions` (`religion.json`), `CulturalTraditions` (`cultural_traditions.json`), `Archetypes` (`archetypes.json`). Estos son los mismos archivos que editan los editores de contenido.

- El texto solo se utiliza cuando una campaña crea el archivo, así que llámenlo en `OnSubModuleLoad`. Una campaña que ya tiene sus archivos los guarda; las ediciones del jugador nunca se sobrescriben.
- JSON debe tener la misma forma que la propia de AI Influence (utilice los archivos de la carpeta de almacenamiento de cualquier campaña como muestra).
- Cuando varios mods dan el mismo archivo, el texto del mod cuyo ID viene primero alfabéticamente gana. El diario dice de quién se usó el texto.

---

## 🧠 Instrucciones de la IA y caché

El proveedor (Player2, OpenRouter, DeepSeek...) sirve desde su caché el comienzo de una solicitud de IA que coincide con la solicitud anterior. Cualquier diferencia rompe el caché desde ese punto hasta el final. Es por eso que todo el texto del módulo de complementos se encuentra donde no toca la caché:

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

Las instrucciones de los residentes comunes se construyen de la misma manera.

- Todo después del límite (nota de carácter, situación del turno, acciones) puede cambiar sin embargo y con la frecuencia que quieras: esa parte es nueva cada turno de todos modos, no toca el caché.
- Las reglas mundiales son el único texto de módulo adicional en la parte almacenada en caché. Es una cadena, no una función: el texto cambia sólo cuando llamas `SetWorldRules` con un texto diferente tú mismo. El mismo texto de nuevo no es un cambio. Establezca una vez (en carga o en inicio de juego).
- La edición de respuestas, la confianza, el romance, la historia y los eventos ocurren después de la respuesta del modelo o en la cola; no tocan el caché.

Cuando ningún módulo adicional ha registrado nada, la solicitud de IA no cambia por un solo carácter.

### 1. Reglas mundiales `Prompt.SetWorldRules(modId, text)`

- Para cada uno NPC: héroes y residentes, en diálogo, en círculos, en cartas y en conversaciones fuera de la pantalla. (API 2) La IA que escribe los eventos mundiales y las declaraciones de los gobernantes también los obtiene.
- No hay límite de longitud, pero cada NPC recibe este texto en cada solicitud: manténlo corto. `null` o el vacío lo quita. Varios mods van en orden alfabético de identificación.

### 2. Hechos de carácter — `Prompt.RegisterCharacterNotes(modId, who => …)`

- La función se llama cada vez que se construye un prompt de IA para cualquier NPC. Retorno de texto o `null`.
- `PromptSubject` es únicamente identidad: `Id` (identificación del héroe del juego o `scene_agent_N` para un residente), `Name`, `IsHero`, `CharacterId`, `CultureId`, `IsFemale`, `IsChild`.
- (API 2) Se coloca después de la historia, antes de la situación del turno: el texto puede ser cualquier cosa y cambiar cada turno. (En la versión 1, las notas estaban en la parte caché del orador.)
- No hay límite de longitud.

### 3. La situación de este giro `Prompt.RegisterTurnContext(modId, turn => …)`

- Está detrás de la historia. Cambia como quieras.
- `PromptTurn`: `Speaker` (como anteriormente), `Kind` (`Conversation` — con el jugador, `Background` — NPCs en una escena sin el jugador, `Remote` — fuera de la pantalla en el mapa, `Letter` — una letra), `InScene`, `PlayerPresent`, `SettlementId`, `ParticipantHeroIds` (el jugador es `main_hero`).
- No hay límite de longitud.

### 4. Sus acciones — `Actions.Register(modId, new ModAction { … })`

- Dado que las acciones del módulo complementario 7.1.0 son el campo `mod` de la forma de la vuelta `deeds`, después del historial: mostrar y ocultar una acción (`IsAvailable`) no toca el caché. El campo sólo aparece cuando se ofrece al menos una acción a este NPC este giro; cada una se imprime en su propia línea con su `Description`.
- Ofrecido en la ventana de diálogo y en círculos de escena (con y sin el jugador) a héroes y residentes. No en cartas ni en conversaciones fuera de la pantalla: nadie las llevaría allí.
- El modelo selecciona la acción en la lista `deeds.mod` como `mod:<Name>` con parámetros separados por vírgenes: `"deeds": {"mod": ["mod:cast_fire,target:lord_1_1"]}`. El nombre se ajusta exactamente (insensible al caso); todo después de la primera coma llega a `Execute` como está escrito.
- `Name` — 2–40 caracteres: letras latinas minúsculas, cifras, `_`. Los nombres son compartidos por todos los mods: un nombre tomado por otro mod no se registrará.
- `Usage` — Cómo escribir los parámetros (`target:<hero_id>`). `Description` — en inglés, lo que hace y cuándo encaja.
- `Execute(call)` se ejecuta en el hilo principal cuando se entregue la línea. `ModActionCall`: `Action`, `Raw`, `Parameters` (claves de letra baja), `Get("target")`, `Line` (la línea misma).
- El modelo puede cometer errores. Verifique los parámetros en `Execute`. Una acción `mod:` que nadie ha registrado se elimina y registra.

### 5. Edición de las acciones de una respuesta — `Events.ReplyReceived` (API 2)

La respuesta del modelo ha llegado y sus acciones aún no se han leído. El manipulador obtiene un `NpcReply` y puede cambiar la lista `Commands`: añadir una acción, eliminar una (un veto), arreglar un id obsoleto. La lista luego pasa los controles habituales de AI Influence, por lo que una acción que no está permitida se deja caer.

- Se llama una vez por respuesta, para todo tipo de conversación: ventana de diálogo, círculos, cartas, NPC a NPC charlas.
- No el hilo principal (el que recibió la respuesta). Sólo lea sus propios datos y edite la lista; no llame al juego. - ¡Sé rápido!
- `NpcReply`: `SpeakerId`, `SpeakerName`, `SpeakerIsHero`, `AddressedId`, `Text` (solo para lectura), `Commands`. Los auxiliares: `Has("accept_marriage")`, `Remove("accept_marriage")`, `ReplaceId("old_id", "new_id")`, `NpcReply.VerbOf(command)`.
- Hasta 16 comandos de cualquier longitud; se dejan caer los vacíos. Cada edición está registrada con `[MOD_API]`.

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

### ¿Por qué no en otra parte?

- El comienzo del prompt de IA, Misión, JSON formato, reglas compartidas. Estos son los primeros caracteres para cada NPC: cualquier cambio restablece el caché de todo el prompt de IA para todos. Es por eso que las reglas mundiales están al final de la parte compartida.
- La propia parte del orador (pasaporte, información, conocimiento) se reescribiría todo hasta el límite de cada cambio. Es por eso que las notas de los personajes están detrás de la historia.
- En el historial de conversaciones. El historial crece en su final y se lee desde el caché en trozos; insertando dentro cambiaría la ventana. Escribir a la historia es sólo un apéndice (`AddHistoryNote`).
- El campo `response` y las descripciones del campo de respuesta. Esa es la parte compartida almacenada en caché, y cambiar el formato de respuesta rompería el análisis propio de AI Influence.
- Instrucciones de servicio (elección del próximo altavoz, resúmenes de memoria). Cache pequeña y un formato de respuesta estricto; los módulos adicionales no tienen razón para estar allí.

---

## 🎬 Escenas, misiones y conversaciones en directo (API 2)

`AIInfluenceApi.Scene` trabaja en una escena en vivo (ciudad, castillo, pueblo, charla de mapas). Sólo el hilo principal. Identificación de persona: identificación del héroe del juego o `scene_agent_N`. Cada llamada vuelve `false` cuando no se puede hacer (ninguna escena, la persona no está aquí, se está peleando).

| Llamó | Lo que hace |
|---|---|
| `Scene.ApproachPlayer(modId, personId, situation)` | La persona se acerca al jugador y habla primero sobre `situation` — por qué vino, les dijo como su propia razón (inglés). |
| `Scene.StartNpcTalk(modId, personId, otherId, purpose)` | La persona va a otra y hablan de `purpose`; el jugador puede escuchar. |
| `Scene.SubmitPlayerLine(modId, text)` | Indica una línea para el jugador en el círculo del jugador (por ejemplo, desde la entrada de voz). |
| `Scene.SubmitPlayerAct(modId, act)` | Un acto visible del jugador sin palabras en el círculo del jugador: `bows deeply`, `winks at her`. |

---

## 🦠 Enfermedades (API 2)

`AIInfluenceApi.Diseases` es el sistema de enfermedades de la MO: brotes en asentamientos, héroes y tropas enfermos, cuarentena. Sólo el hilo principal. Cuando el jugador tiene el sistema de enfermedades apagado (`Features.Diseases == false`), lee las listas vacías de devolución y escribe devolución `false`/`null`. Todo sigue las propias reglas del mod: inmunidad, tratamiento, propagación, muerte por gravedad 3+ (posible a partir de 80% progreso, cierto en 100%), efectos duraderos después de la gravedad 4–5. Hospitales, hierbas, cursos y fuerza del efecto: véase "Hospitales, herbas y tratamiento (API 4)".

La lectura

| Llamó | Lo que devuelve |
|---|---|
| `Diseases.GetActive()` | Todas las enfermedades activas: brotes y estacionales (`DiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity` 1–5, `SettlementId` (`null` para estacional), `SpreadRate`, `DurationDays`, `DaysLeft`, `Quarantined`). |
| `Diseases.Get(diseaseId)` | Una enfermedad, o `null` cuando no se conoce o ya ha terminado. |
| `Diseases.GetHeroDiseases(heroId)` | Lo que el héroe del juego está enfermo ahora (`HeroDiseaseInfo`: `DiseaseId`, `Name`, `Severity`, `Progress` 0–100, `Treated`, `InfectedDay`). |
| `Diseases.GetPartyDiseases(partyId)` | Soldados enfermos y prisioneros de un grupo de tropas (`PartyDiseaseInfo`: `InfectedTroops`, `Progress`, `Prisoners`). |
| `Diseases.IsQuarantined(settlementId)` | Si el asentamiento está en cuarentena (por enfermedad o por orden). |

La escritura

| Llamó | Lo que hace |
|---|---|
| `Diseases.StartOutbreak(modId, new DiseaseDraft { … })` | Un nuevo brote en un asentamiento; desde allí se propaga a personas, grupos de tropas y lugares cercanos como cualquier otro. Necesidades `Name`, `Description`, `SettlementId`; el resto es opcional: `Type`, `Severity`, `DurationDays`, `SpreadRate`, sanciones (`PhysicalSkillPenalty`, `CombatDamageModifier`, `CombatDefenseModifier`, `CombatSpeedModifier`, `MapSpeedModifier`, `MoraleModifier`), `DeathChance`. Los valores están sujetos a los límites MCM del jugador. devuelve la identificación de la enfermedad. Un brote no es una noticia en sí misma: si la gente debería saberlo, llame `World.ReportLocalNews` o `World.PublishEvent`. |
| `Diseases.SpreadTo(modId, diseaseId, settlementId)` | Transmite una enfermedad a otro asentamiento (un nuevo brote más corto de la misma enfermedad, como cuando una caravana la trae). `null` cuando el lugar ya tiene una enfermedad. |
| `Diseases.InfectHero(modId, heroId, diseaseId)` | Infecta a un héroe del juego. `false` para un niño, un héroe de juego que ya lo tiene, se recuperó de él antes o es inmune los mismos controles que la infección natural. |
| `Diseases.InfectParty(modId, partyId, diseaseId, count)` | Infecta hasta `count` tropas sanas de un grupo de tropas. |
| `Diseases.CureParty(modId, partyId, diseaseId = null)` | Las tropas enfermas y los prisioneros de un grupo de tropas se recuperan en el siguiente chequeo diario. |
| `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` | El brote termina ahora, como si su tiempo se hubiera agotado; con `cureEveryone` los enfermos también se recuperan. |
| `Diseases.ChangeProgress(modId, heroId, diseaseId, delta)` | Mueve la enfermedad del héroe del juego progresa: ayuda negativa, empeora positiva. A 0 el héroe del juego se recupera en el siguiente cheque diario; a partir de 80 una enfermedad de gravedad 3+ puede matar, a 100 lo hace. `diseaseId = null` — todas sus enfermedades. Vuelve el nuevo progreso. |
| `Diseases.CureHero(modId, heroId, diseaseId = null)` | Cure inmediatamente, como una recuperación natural: inmunidad a esa enfermedad, efectos duraderos de la gravedad 4–5 permanecer. |
| `Diseases.SetQuarantine(modId, settlementId, quarantined, days = 0)` | Quarantena un asentamiento o lo eleva, quien sea su dueño (como una orden de un gobernante). `days = 0` — hasta que se levante. |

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

## 🏥 Hospitales, hierbas y tratamientos (API 4)

`AIInfluenceApi.Hospitals` y las nuevas llamadas `AIInfluenceApi.Diseases` cubren la medicina del mod desde AI Influence 7.0.5. Sólo el hilo principal. Con el sistema de enfermedad apagado, las lecturas están vacías y escribe regreso `false`/`null`. Bandera de características: `Features.Hospitals`.

Cómo funciona:
- Cada ciudad tiene un edificio "Hospital" y cada castillo una "Infermería", niveles 1–3. El jugador y la IA los construyen. En un nuevo juego cada capital del reino comienza con un hospital de nivel 3.
- El tratamiento hospitalario es el tratamiento con hierbas comunes, x1.0 en todas partes (desde el 7.1 ya no depende del nivel hospitalario o de la capital). No hay hierbas comunes, no hay tratamiento hospitalario. Sólo las hierbas compradas para el curso curan mejor: raras x1.3, valiosas x1.6, excepcionales x2.0, legendarias x2.5.
- El nivel del hospital determina al médico (Medicina 30/80/140, un curandero de pueblo 30; la Infraestructura Limpia del gobernador y los Good Lodging del paciente lo elevan un paso, hasta 200) y cuántas y qué hierbas produce. Una capital produce un 25% más de hierbas y solo hace legendarias (con un hospital de nivel 3).
- Los tratamientos hospitalarios curan la gravedad 1–3. La gravedad 4 necesita hierbas raras o más fuertes, la gravedad 5 sólo excepcional o legendaria. Un curso más débil sólo detiene la enfermedad.
- El precio del tratamiento hospitalario sigue la prosperidad del lugar frente a los demás de su tipo (x 0.7–1.6; un pueblo paga 80% de su pueblo) y el stock de hierbas comunes.
- Las hierbas. Los hospitales hacen hierbas cada día en un stock. Los pueblos obtienen hierbas comunes, raras y valiosas de su ciudad: todos los pueblos de la ciudad juntos mantienen el 20% de su stock actual, compartido por igual. Las existencias se deterioran en un 5% al día; los habitantes de las ciudades y los aldeanos las utilizan.
- El curso de un héroe de juego o una protección requiere 1 paquete; las tropas requieren 0,2 paquete por soldado enfermo. El stock es fraccionario: una hierba trata mientras cubre el curso (0.9 paquete: cuatro soldados, no un héroe de juego).
- La IA trata todas las enfermedades y nadie es tratado gratis: un héroe paga (un señor es ayudado por el líder del clan), una caravana de su propia bolsa, los aldeanos a través del jefe de su pueblo, una patrulla a través del propietario de su asentamiento.
- **Identificación de las hierbas**: `herb_common`, `herb_rare`, `herb_valuable`, `herb_exceptional`, `herb_legendary`.

La lectura

| Llamó | Las devoluciones |
|---|---|
| `Hospitals.GetMedicalLevel(settlementId)` | `MedicalLevelInfo`: `MedicalLevel` (siempre 1 desde 7.1: hasta qué punto llega el tratamiento hospitalario), `HospitalLevel` 1–3 (0 para un pueblo), `HospitalBuildingId`, `IsCapital`, `DoctorMedicine` (el médico, el gobernador perk contado), `CareQuality` (siempre 1.0 desde 7.1), `CareShortOfHerbs` (bajo 0.2 hierbas comunes: no hay tratamiento hospitalarios aquí). |
| `Hospitals.GetHerbs()` | Las cinco hierbas (`HerbInfo`): `Id`, `Name`, `Strength` 1–5, `TreatmentQuality`, `CuresUpToLevel` 1–3 (cuál es la severidad de un curso con esta hierba cura: 2 — severidad 4, 3 — una plaga), `ImmunityBonus`, `ProtectionDays`, precios básicos, `MadeFromHospitalLevel`. |
| `Hospitals.GetHerbStock(settlementId)` | El stock de un pueblo, castillo o pueblo (`HerbStockInfo`): `Stock` en paquetes, `DailyIncome`, `Normal` (el precio es x1 allí: 10 días de producción para un pueblo o castillo; para un pueblo su parte del 20% del stock de su ciudad), `Limit`, `PriceFactor` (x0.8–x1.75), `ProtectionPrice`. |
| `Diseases.GetProtection(heroId)` | La hierba que protege a un héroe de juego ahora (`ProtectionInfo`: `HerbId`, `ImmunityBonus`, `DaysLeft`) o `null`. |
| `Diseases.GetHeroEffects(heroId)` | Lo que todas las enfermedades de un héroe de juego se llevan ahora, juntas (`DiseaseEffectsInfo`: daño, armadura, velocidad de batalla, precisión, multiplicadores de velocidad de mapa, moral, habilidades físicas). Cada enfermedad es tan fuerte como su progreso (la mitad en 0%, la totalidad en 100%); se incluyen los efectos duraderos de las enfermedades graves. |

Los datos existentes obtuvieron nuevos campos:
- `DiseaseInfo.RequiredMedicalLevel` y `DiseaseInfo.Effects` (fuerza completa);
- en `HeroDiseaseInfo` y `PartyDiseaseInfo`:
  - `RequiredMedicalLevel`;
  - `EffectStrength` 0.5–1;
  - `Course`: `none`, `curing`, `holding` (sólo retiene la enfermedad) o `aftercare`;
  - `CourseDaysLeft`, `CourseHerbId`;
- en un grupo de tropas, también `Treated`.

La escritura

| Llamó | Lo que hace |
|---|---|
| `Hospitals.AddHerbs(modId, settlementId, herbId, bundles)` | Trae hierbas a un lugar (una caravana, la búsqueda de un herbolario), hasta 10000 a la vez, por encima del límite de producción si lo desea. Vuelve el nuevo stock. |
| `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` | Se quita las hierbas (un robo, un incendio, una requisición), nunca por debajo de cero. |
| `Hospitals.SetHospitalLevel(modId, settlementId, level)` | Establece el Hospital o Enfermería de nivel 1–3, como si hubiera sido construido o dañado. Los puntos de construcción se mantienen. `false` para una aldea. |
| `Diseases.StartTreatment(modId, heroId, diseaseId, settlementId, herbId = null, payerId = null)` | Inicia un curso para una enfermedad de un héroe de juego en un lugar, como lo haría el hospital. `herbId = null` — tratamiento hospitalario (herbas comunes, x1.0), o una hierba de su stock; el curso toma paquetes de su hierba (`false` cuando no hay ninguna). `payerId` paga el precio habitual (`false` cuando falta oro), `null` — gratis. Una hierba demasiado débil para la enfermedad sólo la sostiene. `false` mientras se realiza un curso o su cuidado posterior. |
| `Diseases.StartTroopTreatment(modId, partyId, diseaseId, settlementId, herbId = null, payerId = null, prisoners = false)` | Lo mismo para las tropas enfermas de un grupo de tropas (o prisioneros): un curso para la peor ola no tratada de la enfermedad (las olas mantienen su propio progreso y no se unen), 0.2 paquete por soldado enfermo; `false` cuando el stock no cubre toda la ola. |
| `Diseases.StopTreatment(modId, heroId, diseaseId = null)` / `StopTroopTreatment(modId, partyId, diseaseId = null, prisoners = false)` | Acaba el curso y el cuidado posterior ahora (cualquier, no sólo el tuyo). Nada es reembolsado. |
| `Diseases.GiveProtection(modId, heroId, herbId, days = 0)` | Protege a un héroe de juego con una hierba, libre y no de una acción (un regalo, una poción de su mod): su bono de inmunidad para `days` (0 = el término propio de la hierba, máximo 365). Sustituye la vieja protección. |
| `Diseases.RemoveProtection(modId, heroId)` | Quita la protección de hierbas. |

```csharp
// A herbalist's caravan brings rare herbs to Pravend
AIInfluenceApi.Hospitals.AddHerbs("my_mod", "town_V1", "herb_rare", 20);

// A lord with a plague is treated with the legendary herb at his own cost, if the place has it
var plague = AIInfluenceApi.Diseases.GetHeroDiseases("lord_1_1").FirstOrDefault(d => d.Severity >= 5);
if (plague != null)
    AIInfluenceApi.Diseases.StartTreatment("my_mod", "lord_1_1", plague.DiseaseId, "town_V1", "herb_legendary", payerId: "lord_1_1");
```

---

## ⚔️ Batallas y mando de tropas (API 6)

En las batallas de campo (y en las peleas armadas dentro de los asentamientos) los señores mandan a sus tropas a través de la IA — el "Táctica de Batalla AI" configuración. `AIInfluenceApi.Battle` permite que un módulo adicional lea el campo, escuche las órdenes, dé su propio y enseñe a los comandantes nuevas órdenes.

Todo aquí sólo funciona dentro de una batalla así y sólo en el hilo principal. Fuera de él se lee retorno `null` o una lista vacía y se escribe retorno `false`. Si el jugador tiene el sistema en: `AIInfluenceApi.Features.BattleTactics`.

Una formación tiene un nombre en todas partes: `T<team index>F<slot>`, por ejemplo `T1F2`. Se mantiene igual durante toda la batalla. El objeto del juego: `Mission.Current.Teams.First(t => t.TeamIndex == info.TeamIndex).GetFormation((FormationClass)info.FormationIndex)`.

### La lectura

| Llamó | Las donaciones |
|---|---|
| `Battle.Get()` | `BattleInfo`: tiempo, equipos, cada uno con su comandante y formaciones |
| `Battle.GetFormation("T1F2")` | Una formación |
| `Battle.GetCommanders()` | ¿Quién manda a través de la IA ahora, qué formaciones, su último plan |
| `Battle.IsActive` | Si se está llevando a cabo una batalla con el comando de IA |

`BattleFormationInfo`: `Kind` (infantería, arqueros...), `Men`, `Lost`, `LostLastMinute`, `Morale`, `Tier`, `X`/`Y`, `Bowshot`, `Movement` (carga, avance, movimiento, retención, fall_back, seguimiento, retirada), `MoveX`/`MoveY`, `TargetId`, `Arrangement`, `CustomOrder`, `HoldingFire`, `Dismounted`, `Combat` (hielo, mezcla, sub_ranged, lucha, huida), `CaptainId`, `NearestEnemyId`, `NearestEnemyDistance`, `Word` (orden permanente del capitán en palabras).

`Control` — quien decide la formación ahora: `player`, `ai_commander` (el señor del anfitrión a través de la IA), `ai_captain` (su propio capitán a través de las IA), `native` (la IA de batalla del juego), `mod` (tendida por orden de un módulo adicional).

### Las órdenes

```csharp
// Cavalry T1F3 charges the enemy archers T0F2; for 60 seconds its own commander leaves the order alone.
bool ok = AIInfluenceApi.Battle.GiveOrder("my.mod",
    new BattleOrder { Formation = "T1F3", Movement = "charge", Target = "T0F2" },
    out string refusal, holdSeconds: 60);

// Give the formation back to its commander (or to the game's battle AI when it has none).
AIInfluenceApi.Battle.ReleaseFormation("my.mod", "T1F3");
```

Las palabras son las que usan los comandantes de IA: `Movement` — `charge`, `advance`, `move` (necesidades `X` y `Y`), `hold`, `fall_back`, `follow`, `retreat`, `auto` (volver a la IA de batalla del juego); `Arrangement` — `line`, `shield_wall`, `loose`, `circle`, `square`, `skein`, `column`, `scatter`; `Form` — `deep`, `wide`, `wider`; `Firing` — `fire_at_will`, `hold_fire`; `Mount` — `mount`, `dismount`. Sólo lo que está establecido cambia.

- Cualquier formación de cualquier equipo puede ser ordenada.
- `holdSeconds` es importante para una formación que tiene su propio comandante o capitán de IA: deja el orden solo durante tanto tiempo. Una formación sin uno mantiene el orden hasta que lo liberes.
- Cuando la orden no se ejecuta, `GiveOrder` devuelve `false` y `refusal` dice por qué (un punto fuera del campo, no hay manera de pasar, la formación ya lo hace, el veto de otro módulo complementario).

| Llamó | ¿Qué hace? | Retrocede con |
|---|---|---|
| `GiveOrder(modId, order, out refusal, holdSeconds)` | Una orden a una formación | `ReleaseFormation` |
| `TellCaptain(modId, formationId, text, from)` | Un orden permanente en palabras: el capitán lo lleva a cabo él mismo hasta el siguiente. Necesita una formación con un capitán pensante | `ClearWord` |
| `SubmitPlayerCommand(modId, text)` | Una orden oral en nombre del jugador, como Alt+B | — |
| `RequestDecision(modId, heroId, reason)` | El comandante decide ahora en lugar de a su vez; `reason` es lo que se le dice ("los refuerzos han llegado") | — |
| `Shout(modId, heroId, text)` | Un héroe del juego en el campo grita estas palabras: registro de mensajes, texto sobre su cabeza y voz siguen las mismas reglas de audición | — |

### Lo que se les dice a los comandantes

| Llamó | A donde va | Eliminar con |
|---|---|---|
| `SetRules(modId, text)` | Reglas de batalla para todos los comandantes de IA (en inglés, sin límite de longitud), después del propio archivo de reglas del jugador | `SetRules(modId, null)` |
| `SetCommanderNote(modId, heroId, text)` | Nota para un comandante o capitán, mostrada en cada una de sus decisiones (sin límite de longitud) | `SetCommanderNote(modId, heroId, null)` |

Las reglas se sitúan en la parte fija de la llamada de IA de un comandante: cambiarlas rara vez, cada cambio hace que los comandantes lo lean de nuevo. Las notas se sientan en la parte cambiante y no rompen nada.

### ¿Quién manda?

| Llamó | ¿Qué hace? | Descargado con |
|---|---|---|
| `SetTeamAiCommand(modId, teamIndex, false)` | Desactiva el comando de IA para un equipo: la batalla del juego AI lidera sus formaciones, sin peticiones | la misma llamada con `true` |
| `SetHeroAiCommand(modId, heroId, false)` | Lo mismo para un héroe de juego, comandante o capitán | la misma llamada con `true` |
| `SetCommander(modId, teamIndex, heroId)` | Nombros del comandante de un equipo (un héroe de juego vivo en el campo en ese equipo) | `SetCommander(modId, teamIndex, null)` |

Todo esto dura hasta que termine la batalla. No se puede tomar el mando del jugador.

### Sus propias órdenes .

Un módulo adicional puede enseñar a los comandantes un nuevo orden, una maniobra, una forma de formación o cualquier otra cosa. El orden está listado junto a los integrados, un comandante de IA lo elige él mismo cuando lo considere conveniente, y su código lo lleva a cabo. El jugador también puede usarlo cuando manda en palabras.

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

| `Kind` | Cómo lo escribe la IA | Para |
|---|---|---|
| `Movement` | `"movement": "feigned_retreat"` | Una forma de moverse o luchar; reemplaza el orden actual de movimiento |
| `Arrangement` | `"arrangement": "tortoise"` | Una forma de la formación |
| `Extra` | `"special": "war_cry"` | Cualquier otra cosa, junto a los campos habituales |

- Nombre: letras pequeñas, dígitos y `_`, de 2 a 40 caracteres, distintos de los ordenes incorporados y otros ordenes de módulos complementarios.
- `Description` se requiere: el modelo aprende lo que hace el pedido y cuándo encaja solo a partir de él. Escribe en inglés, una o dos frases.
- `Execute` recibe `FormationId`, `TeamIndex`, `FormationIndex`, `CommanderId`, `Argument`, y `TargetId` y `X`/`Y` cuando el comandante las haya dado.
- Retorno `true` cuando las tropas tomaron la orden. Para rechazar, devolver `false` y llenar `Refusal`: un comandante de IA se le dice la razón y decide de nuevo.
- Tú mismo mueves las tropas. Si la maniobra toma tiempo, conduzca desde su propio `MissionBehavior`; mientras se ejecuta una `Movement` orden, el informe de campo del comandante muestra que la formación lleva a cabo un "retiro falso" y `BattleFormationInfo.CustomOrder` tiene su nombre. La siguiente orden de movimiento lo limpia.
- Eliminar una orden: `UnregisterOrder(modId, name)`.

### Eventos de batalla

Suscribirse con `AIInfluenceApi.Battle.<Event> += ...`. Todos llegan en el hilo principal.

| Evento | ¿Cuándo? |
|---|---|
| `Started` / `Ended` | Una batalla con el comando de la IA comenzó / terminó |
| `OrderChecking` | Una orden está a punto de ser ejecutada (de un comandante de IA, de uno hablado del jugador o de un módulo adicional). `Cancel = true` lo detiene; se informa al comandante `CancelReason` |
| `OrderGiven` | Se realizó una orden; `Order` sólo contiene lo que realmente cambió |
| `ShoutChecking` | Un comandante está a punto de gritar: `Text` puede ser reemplazado, `Cancel = true` lo mantiene en silencio |
| `CommanderShouted` | Un comandante gritó; `PlayerNear` — si el jugador escuchó |
| `CommanderChanged` | El comandante de un equipo cambió . |
| `WordGiven` | A un capitán se le dio una orden permanente en palabras (por el jugador, un comandante de IA o un módulo adicional) |
| `PlayerCommanded` | El jugador dio una orden en palabras (antes de que la IA lo convirtiera en órdenes) |

```csharp
// The king forbade retreat: nobody leaves the field.
AIInfluenceApi.Battle.OrderChecking += info =>
{
    if (info.Order.Movement == "retreat") { info.Cancel = true; info.CancelReason = "the king forbade retreat"; }
};
```

## 👶 Nacimientos y filiación (API 6)

La sección `AIInfluenceApi.Family`. Sólo el hilo principal; el jugador está `main_hero` en ids.

¿Cómo lo hizo? AI Influence Los datos del juego son lo que la gente sabe. La verdad se mantiene aparte y se le dice a la madre sola.

- El hijo de una mujer casada por otro hombre, su marido es el padre, el niño vive en su clan. Sólo la madre conoce al verdadero padre.
- Una mujer soltera (quien tiene un clan) — el niño no tiene padre en los datos del juego y vive en el clan de la madre. Un padre aparece cuando se le llama: por la palabra de la madre y el consentimiento del hombre, dándole el hijo, o casándose con la madre.
- Quien puede ser el padre. Un hombre que se acostó con la mujer dentro `ConceptionWindowDays` de la concepción escucha el nacimiento como alguien cercano a ella y sabe que el niño puede ser suyo. Sólo tal hombre (o el verdadero padre) será nombrado por un NPC de su propia voluntad.
- Un niño muere en el juego sólo como nacido muerto: ningún héroe del juego existe. El padre de tal nacimiento también puede ser nombrado, mientras que su registro dura 21 días.

### La lectura

| Llamó | Las devoluciones |
|---|---|
| `Family.GetParentage(childId)` | `ParentageInfo`: `MotherId`, `FatherId` (el padre la gente sabe; `null` — ninguno nombrado), `RealFatherId` (el padre sólo la madre sabe de, cuando diferente), `MaybeFatherIds` (quién puede ser nombrado), `ClanId`, `IsAlive`, `IsMinor` |
| `Family.GetRecentBirths()` | Nacimientos de los últimos 21 días y la noticia "un padre fue nombrado" (`IsNaming`), más reciente primero: `BirthInfo` con `MotherId`, `FatherId`, `RealFatherId`, `MaybeFatherIds`, `ChildIds`, `Stillborn`, `DaysAgo`, `SettlementId` |
| `Family.GetChildrenWithoutFather(motherId)` | Hijos vivos de esta madre sin padre nombrado ante la gente |
| `Family.GetIntimacies(womanId)` | El diario "quién se acostó con esta mujer y cuándo" (`IntimacyRecord`: `ManId`, `DaysAgo`); mantenido durante aproximadamente la duración de un embarazo |
| `Family.ConceptionWindowDays` | Cuántos días desde la concepción un hombre puede pensar que el niño es suyo (3 con el embarazo habitual de 36 días) |

### La escritura

| Llamó | Lo que hace | Lo retiro. |
|---|---|---|
| `Family.NoteIntimacy(modId, womanId, manId, daysAgo = 0)` | Escribe una intimidad en la revista: para un módulo adicional con intimidad propia (entre dos NPCs, digamos). No comienza el embarazo | `Family.ForgetIntimacy(modId, womanId, manId)` — Regresa cuántas entradas se han eliminado |
| `Family.NameFather(modId, childId, manId)` | Nombra a un hombre el padre ante la gente: se escribe como el padre en el juego, el niño se queda donde vive. Un módulo adicional puede nombrar a cualquier hombre adulto vivo; si no es el verdadero padre, el verdadero se queda con la madre. `false` Cuando un padre ya es nombrado | `Family.UnnameFather(modId, childId)` |
| `Family.UnnameFather(modId, childId)` | El padre es desconocido de nuevo para la gente; el hombre que está escrito permanece como el verdadero padre, conocido a la madre. `false` para un hijo del marido de la madre | `Family.NameFather` |
| `Family.SetRealFather(modId, childId, manId)` | Solo la madre conoce al padre. No cambia nada en lo que la gente sabe | La misma llamada con `null` |
| `Family.AddMaybeFather(modId, childId, manId)` | Añade un hombre a los que pueden ser llamados el padre de un niño sin uno | `Family.RemoveMaybeFather(modId, childId, manId)` |
| `Family.HandOver(modId, childId, toParentId)` | Traslada a un niño menor al clan de su otro padre por las mismas reglas que en una charla: son su madre y su padre, no casados entre sí, el niño vive en el clan del donante. Un padre aún no nombrado es nombrado por esto | Entregue por el otro lado. |

### Los acontecimientos

Suscribirse con `AIInfluenceApi.Family.Events.<Event> += ...`.

| Evento | ¿Cuándo? |
|---|---|
| `PaternityDeciding` (`BirthDecision`) | El juego acaba de dar a luz a un niño (o un nacimiento muerto) y el mod no ha cambiado nada todavía. `Handling` contiene lo que el mod está a punto de hacer: `Vanilla`, `HusbandAsFather` o `MotherAlone`. Configuración `Vanilla` para mantener al padre y al clan según decida el juego. La noticia del nacimiento se registra de cualquier manera |
| `ChildBorn` (`BirthInfo`) | Se registró un nacimiento: quién la gente toma como el padre, quién es realmente, quién puede pensar que el niño es su padre. |
| `FatherNamed` (`FatherNamedInfo`) | Un padre fue nombrado ante la gente. `By`: `Word` (la palabra de la madre y el consentimiento del hombre), `HandOver`, `Marriage`, `Mod`. Para un niño nacido muerto `ChildId` es `null` y `Stillborn` es `true` |
| `ChildHandedOver` (`ChildHandOverInfo`) | Un niño se mudó a su otro padre: `FromId`, `ToId`, `FatherNamed` |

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

## 🌍 Acciones de la IA en el mundo (API 8)

Sección `AIInfluenceApi.Embodiment`. Sólo el hilo principal; el jugador está `main_hero` en ids.

> El sistema es nuevo (AI Influence 8.0) y cambiará. No codifique los nombres de las capacidades y sus campos `Embodiment.GetCapabilities()`.

Cómo funciona en AI Influence. El texto de una búsqueda, un evento mundial o la declaración de un gobernante es leído por una solicitud de IA separada que decide qué aparece en el juego. El resultado es un escenario escalonado — un registro por un texto:

- Los seres (`Beings`) — de quién y de qué habla el texto. O bien son reales del juego (un héroe del juego, un clan, un reino, un asentamiento, un escondite, un grupo de tropas) o son hechos a partir de una descripción: un grupo de soldados en el mapa, una cosa en una escena, una persona, marcados residentes de una escena.
- Hechos (`Runs`, capa `does`) — lo que hace un ser: viaja, patrulla, lleva mercancías, reúne un ejército.
- Los relojes (`Runs`, capa `watch`) — lo que el juego debe notar: un grupo de tropas destruido, una cosa recogida, bienes vendidos, un prisionero libre. Un reloj que se ha cumplido es "el paso se ha hecho".
- Hechos (`Facts`) — lo que ya ha ocurrido, líneas escritas por el código. Los acontecimientos posteriores y las declaraciones se escriben de ellos, y los personajes hablan de ellos.

Un escenario escenificado vive mientras algo en él está en marcha, luego se desvanece: los verdaderos señores vuelven a sus propios negocios, hacen que grupos de tropas se unan a una guarnición, las cosas se toman de escena. Los hechos permanecen registrados.

Lo que el sistema nunca hace y tampoco su escenario en escena: no declara guerra o paz, no cambia la prosperidad, la comida o la lealtad de un asentamiento, y no decide el resultado de una batalla, cautiverio o muerte. Los resultados sólo vienen del juego.

Si el sistema está activado: `Features.WorldActions` (eventos mundiales, declaraciones y escenarios escenificados de módulos complementarios) y `Features.AdvancedQuests` (cuestas).

### La lectura

| Llamó | Las devoluciones |
|---|---|
| `Embodiment.GetActive()` | escenarios escenificados que están en marcha o terminando, primero los más antiguos (`StagingInfo`) |
| `Embodiment.GetAll()` | Todo el registro, también los terminados: sus hechos se guardan |
| `Embodiment.Get(stagingId)` | Un escenario escalonado por id (`stage_12`), terminado o no |
| `Embodiment.GetBySource(source)` | Scenarios en fase activa de una fuente: `quest:<quest id>`, `event:<event id>`, su `mod:<modId>:<key>`. Una fuente puede tener varias: una búsqueda se lee de nuevo en cada una de sus actualizaciones |
| `Embodiment.GetOwn(modId, key = null)` | Escenarios escalonados activos de su módulo complementario; con una llave — sólo los que están debajo de él |
| `Embodiment.GetFor(gameId)` | Scenarios en escena activos en los que participa este héroe del juego, grupo de tropas, asentamiento, clan o reino |
| `Embodiment.IsCreatedParty(partyId)` | El grupo de tropas fue creado por un escenario escenificado y todavía es sobre su negocio |
| `Embodiment.IsLedParty(partyId)` | El grupo de tropas (un señor real o uno hecho) está liderado por un escenario escenificado en este momento: sus órdenes no son sus propias. Deja su IA en paz, o cancela el escenario en escena primero |
| `Embodiment.GetCapabilities()` | Todo lo que el motor puede ejecutar (`does`) y notar (`watch`), con campos y significados — la misma lista que se le da a la IA |
| `Embodiment.SourceOf(modId, key = null)` | La fuente de sus escenarios en escena: `mod:<modId>` o `mod:<modId>:<key>` |

`StagingInfo`: `Id`, `Source`, `SourceKind` (`quest`, `event`, `statement`, `mod`), `SourceId` (id de la búsqueda o del evento; clave de un módulo adicional), `ModId`, `Key`, `AuthorId`, `What`, `Words` (el texto mismo), `Beings`, `Runs`, `Facts`, `CreatedDay`, `Closing`, `Done`, `Description` (el escenario escenificado en una línea en inglés — la forma en que se cuentan los eventos, las declaraciones y los personajes). Es una instantánea: no cambia después de que la recibas.

`StagedBeingInfo`: `Ref` (un nombre corto dentro del escenario escenificado), `Kind` (`StagedBeingKinds`), `GameId` (la identificación en el juego; separada por comas para un clan con varios grupos de tropas; `null` para una cosa y para los residentes), `Created` (hecho por el escenario escenado, o real), `Name`, `Count`, `SettlementId` y `Inside` (donde una cosa se encuentra o los residentes se paran), `GoodsItemId` (el elemento del juego una cosa se convierte en manos del jugador), `Gone`.

`StagedRunInfo`: `Layer` (`does` / `watch`), `Name` (la capacidad), `Who` (de un ser `Ref`), `Label` (etiqueta de un reloj), `State` (`waiting`, `running`, `done`, `failed`), `FailReason`, `Fields` (los campos de la entrada como texto), `Target` y `Progress` (un reloj: cuántas unidades espera y cuántas están hechas) piezas de una cosa, monedas, hombres; 1 para un reloj simple).

### Rechazo y cancelación

| Llamó | Lo que hace |
|---|---|
| `Embodiment.Events.Checking` (`StagingCheck`) | Un escenario en fase está a punto de ser aceptado en el módulo o en un módulo adicional; todavía no se ha hecho nada. `check.Refuse("reason")` se detiene todo: la búsqueda, el evento o la declaración se mantiene en palabras simples |
| `Embodiment.Cancel(modId, stagingId)` | Se deshace de cualquier escenario encenado: los actos se detienen, los señores vuelven a sus propios negocios, hacen que los grupos de tropas caminen a casa, las cosas se eliminan. Los hechos registrados permanecen. La búsqueda o el evento cuyo escenario en escena que cancelaron continúa como texto simple |
| `Embodiment.CancelOwn(modId, key = null)` | Reducir los escenarios de su módulo adicional; devuelve cuántos |

### Su propio escenario en escena

Hay dos formas de entrar. Ambos funcionan mientras está encendido el set de "AI Acts in the World"; si se apaga más tarde, el escenario escenificado termina como cualquier otro.

Listo, sin IA — `Embodiment.Stage(modId, draft)`. Nombras quiénes existen, qué hacen y qué observar. El motor revisa el borrador de la manera en que revisa los escenarios escenificados de la IA: encuentra lo que es real, hace el resto y deja caer lo que no puede ejecutar, con una razón. Regresos `StagingResult`: `Id` y `Accepted`, `Problems` (lo que se dejó caer y por qué; un escenario escenificado puede ser aceptado en parte), `Pending` (el borrador tiene una nueva persona, cuyo carácter la IA escribe primero — el resultado viene como `Accepted` o `NotStaged`).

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

Reglas del proyecto:

- `Real` Es un verdadero ser del juego; entonces no se necesita nada más. Sin `Real` el motor lo hace: `party`, `thing`, `person`, `resident`. No se puede hacer un asentamiento, un clan y un reino.
- Las palabras en `Looks`, `Goods`, `Carries` son en inglés simple: el motor las busca en los catálogos del juego (tropas, modelo de una cosa, bienes). La palabra más reveladora primero.
- Un grupo de tropas de un lado que tiene señores propios (`Of` es un id de clan) es llevado a cabo por un verdadero señor libre; un nuevo grupo de tropa se eleva sólo cuando no hay ninguno.
- Una cosa llamada medida de bienes (`Goods`) se convierte en ese objeto de juego en las manos del jugador. Se usa un objeto real cuando la escena ya lo tiene.
- `Commands = true` (necesidades `AuthorId`): el autor da órdenes a su propio pueblo, como un gobernante en una declaración. Sólo su pueblo puede ser movido entonces.
- Los nombres de las capacidades y campos provienen de `GetCapabilities()`. Un campo que nombra un ser toma un `Ref` del mismo borrador o una identificación real. Cualquier escritura también puede contener `days` (acaba después de ese tiempo) y `until` (la etiqueta de un reloj: termina cuando se cumple). `whom` toma `caravans`, `villagers`, `bandits`, `lords`, `main_hero`, un nombre de clan o reino, o un `Ref`.
- Los acontecimientos mundiales, las declaraciones y los que participan saben de su escenario en escena: leen `What`, `Words` y los hechos.

Desde un texto, a través de la IA — `Embodiment.StageText(modId, key, text, authorId = null, what = null, commands = false, knownIds = null)`. Un texto en cualquier idioma va de la misma manera que un evento mundial: la IA decide lo que aparece en el juego. Cuesta una solicitud corta (dos cuando el texto tiene nombres que no están en `knownIds`). `true` — el texto fue tomado; cómo terminó viene como `Accepted` o `NotStaged` con su fuente.

```csharp
AIInfluenceApi.Embodiment.StageText("my_mod", "rumour_17",
    "They say a gang has turned up near Savent and robs the grain carts.",
    what: "A rumour spread by the mod My Mod", knownIds: new[] { "village_V3_2" });
```

Un hecho propio — `Embodiment.AddFact(modId, stagingId, text)`: Una línea sobre lo que realmente sucedió. Los personajes más tarde hablan a partir de hechos y los acontecimientos se escriben a partir de ellos, así que no pongas planes o suposiciones allí. Retorna con `Embodiment.RemoveFact(modId, stagingId, text)`.

| Añadido | ¿Cómo regresar? |
|---|---|
| `Embodiment.Stage`, `Embodiment.StageText` | `Embodiment.Cancel(modId, stagingId)` o `Embodiment.CancelOwn(modId, key)` |
| `Embodiment.AddFact` | `Embodiment.RemoveFact(modId, stagingId, text)` |

### Los acontecimientos

Suscribirse: `AIInfluenceApi.Embodiment.Events.<Event> += ...`.

| Evento | ¿Cuándo? |
|---|---|
| `Checking` (`StagingCheck`) | Antes de que se acepte un escenario en etapas; puede rechazarse (véase arriba). `Staging.Id` es todavía `null`, no se conocen aún las identidades de los seres que se deben hacer |
| `Accepted` (`StagingInfo`) | Se aceptó un escenario escenificado: sus seres existen, sus acciones están en cola, sus relojes están fijados |
| `NotStaged` (`StagingRefusal`) | Se leía un texto y nada resultó: nada para poner en escena, el motor lo dejó caer todo, un módulo adicional lo rechazó, o la solicitud de IA falló. `Reasons` están en inglés (puede estar vacío) |
| `FactRecorded` (`StagingFactInfo`) | Se registró un hecho: algo realmente sucedió en el juego |
| `RunEnded` (`StagingRunEvent`) | Una entrada terminó: un reloj se hizo realidad o se realizó un acto (`done`), o falló (`failed`, la razón está en `FailReason`). Las entradas cortadas al final del escenario escalonado no se informan una por una — `Closed` viene en su lugar |
| `Closed` (`StagingInfo`) | Un escenario escenificado comenzó a terminar: por sí mismo, con el final de su búsqueda o evento, por las configuraciones, o a través de `Cancel` |
| `Noticed` (`WorldNotice`) | El juego informó algo ¿ si o no cualquier escenario en escena observa para ello |

`WorldNotice` es el mismo flujo de informes del juego de los relojes trabajan, reunidos en un solo lugar: `Kind` (`WorldNoticeKinds`), `HeroId`, `PartyId`, `SettlementId`, `ItemId`, `Amount`, `What`, `Text`.

| `Kind` | ¿Qué pasó? |
|---|---|
| `sold`, `bought` | El jugador vendió o compró bienes en el mercado de un acuerdo (`ItemId`, `Amount`, `SettlementId`) |
| `given`, `received` | El jugador dio o recibió oro (`ItemId` = `null`) o bienes: un héroe de juego, un grupo de tropas, un asentamiento, un residente |
| `prisoners_handed`, `recruited` | El jugador entregó prisioneros o hombres reclutados en un asentamiento (`Amount`) |
| `tournament_won`, `entered` | El jugador ganó un torneo; entró en un acuerdo |
| `captured`, `freed`, `died` | Un héroe del juego fue tomado prisionero, es libre de nuevo (cómo — en `Text`), murió |
| `built`, `cleared` | Un edificio se terminó en una ciudad (`What`); un escondite de los forajidos fue despejado |
| `talked`, `settled` | El jugador habló con un residente marcado para un asunto; alguien hizo lo que un asunto les pidió |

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

## 🔔 Eventos

Los manipuladores se ejecutan en el hilo principal (excepto `ReplyReceived` y `DiplomacyChecking`, véase a continuación). Una excepción en un manipulador no afecta a los demás ni al mod (se registra, primero 3 veces).

| Evento | ¿Cuándo? |
|---|---|
| `Events.NpcSpoke` (`NpcLine`) | Se entregó una línea NPC: ventana de diálogo o un círculo de escena (incluyendo NPCs hablar entre sí). |
| `Events.PlayerSpoke` (`PlayerLine`) | El jugador dijo algo a NPCs en la ventana o en un círculo. |
| `Events.WorldEventAdded` (`WorldEventInfo`) | Se añadió un evento mundial (por el mod o un módulo adicional). |
| `Events.ReplyReceived` (`NpcReply`) **(API 2)** | La respuesta del modelo ha llegado, sus acciones aún no se han leído; la lista de comandos se puede editar. No es el hilo principal. |
| `Events.NpcLineApplied` (`NpcLine`) **(API 2)** | Se aplican los efectos de una línea: relaciones, transferencias, decisiones, acciones de módulos integrados y complementarios. |
| `Events.IntimacyHappened` (`IntimacyInfo`) **(API 2)** | Se produjo una interacción íntima del jugador con un NPC; la concepción ya se ha decidido (romance escrito). Dos NPCs juntas no levantar ninguno escribe su propio en el diario con `Family.NoteIntimacy`. En la ventana de diálogo viene después de las acciones del módulo complementario de la línea y antes `NpcLineApplied`. |
| `Events.MarriageHappened` (`MarriageInfo`) **(API 2)** | AI Influence Se casó con dos héroes. |
| `Events.RequestStarted` / `Events.RequestFinished` (`AiRequestInfo`) **(API 2)** | Se envió / terminó una solicitud de texto a la IA: líneas de conversación, eventos mundiales, declaraciones, cartas, veredictos y el resto. |
| `Events.HeroDied` (`DeathInfo`) **(API 2)** | Un héroe del juego murió. |
| `Events.BecameHero` (`PromotionInfo`) **(API 2)** | Un residente o un soldado se convirtió en un héroe de juego: su identidad cambió de `scene_agent_N` a una identidad de héroe de partido. |
| `Events.StatementMade` (`KingdomStatementInfo`) **(API 2)** | Un gobernante hizo una declaración pública. |
| `Events.DiplomacyChecking` (`DiplomacyActionInfo`) **(API 2)** | La IA de un gobernante está a punto de tomar una acción diplomática; establecida `Cancel = true` para detenerla. **Puede que no sea el asunto principal**: decida por tus propios datos. |
| `Events.DiplomacyTaken` (`DiplomacyActionInfo`) **(API 2)** | La IA de un gobernante tomó una acción diplomática. |
| `Events.LawsChanged` (`LawChangeInfo`) **(API 2)** | La IA de un gobernante cambió las leyes de un reino. |
| `Events.LetterDelivered` (`LetterInfo`) **(API 2)** | Una carta de un NPC llegó al jugador. |
| `Events.DiseaseAppeared` (`DiseaseInfo`) **(API 2)** | Una enfermedad apareció; `Origin`: `event` (un brote de un evento mundial), `seasonal`, `spread` (transportado a un nuevo lugar), `mod`. |
| `Events.HeroFellIll` / `Events.HeroRecovered` (`HeroDiseaseChange`) **(API 2)** | Un héroe del juego cayó enfermo / se recuperó. Una muerte por enfermedad viene como `HeroDied` con `Kind = "Disease"`. |
| `Events.QuarantineChanged` (`QuarantineInfo`) **(API 2)** | Se estableció, se levantó o se agotó una cuarentena (`Quarantined`, `EndDay`). |
| `Events.HerbsBought` (`HerbPurchaseInfo`) **(API 4)** | Alguien compró hierbas: el jugador o un héroe de juego de IA, un señor, un notable o un jefe para sus aldeanos (`ByAi`), para protección o un curso (`Purpose`: `protection`/`treatment`), dónde, cuáles, cuántos paquetes (redondeados para tropas) y por cuánto, quién es tratado (`PatientId`). Una caravana que paga de su bolso no levanta ninguno: no tiene un héroe de juego. |
| `Events.TreatmentStarted` (`TreatmentStartInfo`) **(API 4)** | Un curso comenzó: un héroe de juego o las tropas/prisioneros de un grupo de tropas, donde, cuidado o hierba, curación o solo mantenimiento (`HoldsOnly`), días, precio, quién lo comenzó (`Origin`: `player`, `ai`, `mod`). |
| `Events.HospitalLevelChanged` (`HospitalLevelInfo`) **(API 4)** | Un hospital o enfermería cambió su nivel: construido, dañado en un sitio, establecido por un mod. |
| `Events.HerbsRanOut` (`HerbShortageInfo`) **(API 4)** | Un lugar se consumió una hierba: menos de 0,2 paquetes quedaron, ni siquiera el curso de un soldado. Para las hierbas comunes (`Strength` 1) no hay tratamiento hospitalario allí hasta que lleguen nuevas. |

`NpcLine`: `SpeakerId` (id del héroe del juego; para un residente — `scene_agent_N`), `SpeakerName`, `SpeakerIsHero`, `Text`, `AddressedId`, `ListenerHeroIds`, `Place` (`DialogueWindow` / `SceneCircle`), `PlayerPresent`, `SettlementId`, `Actions` (incluidas las acciones aceptadas de la línea como comandos, por ejemplo `attack:main_hero`, `mod:`).

`PlayerLine`: `Text`, `AddressedId`, `ListenerHeroIds`, `Place`, `SettlementId`.

`IntimacyInfo`: `NpcId`, `PartnerId` (el jugador es `main_hero`), `Conceived` (si comenzó un embarazo), `MotherId`, `FatherId` (`null` para una pareja del mismo sexo), `SettlementId` (donde está el jugador; `null` en el mapa), (API 6) `Id` (cada interacción propia, también dos de una pareja en un día; lo mismo en cada manipulador), `Day` (tiempo de campaña en días, con la fracción).

`MarriageInfo`: `FirstId`, `SecondId`, `PlayerInvolved`.

`AiRequestInfo`: `Id` (lo mismo al principio y al final), `Kind` (`dialogue` — una línea de charla, de lo contrario el nombre de la tarea: `dynamic_event_generation`, `npc_letter_response`, `settlement_verdict`...; `raw` — sin nombre), `Subject` (para `dialogue`: el nombre del orador), `Success`, `Seconds`, `ReplyText` (la respuesta cruda del modelo; solo en `RequestFinished` y solo sobre el éxito). El propio impulso de IA nunca se entrega. No se incluyen las solicitudes de imágenes, vídeos y voz.

`DeathInfo`: `HeroId`, `Kind` (`OldAge`, `Childbirth`, `Disease`, `Battle`, `Execution`, `Murder`, `Roleplay`...), `KillerId` (el asesino como la gente lo conoce; un asesino oculto no se revela), `SettlementId`, `WasRuler`, `CampaignDay`.

`PromotionInfo`: `OldId`, `HeroId`, `Name`, `SettlementId`.

`DiplomacyActionInfo`: `Action` (`DeclareWar`, `ProposePeace`, `AcceptPeace`, `ProposeAlliance`, `DemandTribute`, `ExpelClan`, `GrantFief`…), `KingdomId`, `TargetKingdomId`, `TargetClanId`, `SettlementId`, `Reason`, `Cancel`.

`LawChangeInfo`: `KingdomId`, `Changes` (`Kind`, `LawId`, `Name`). `LetterInfo`: `FromId`, `Text`.

Orden de eventos para una línea. `RequestStarted` → `RequestFinished` → `ReplyReceived` → `NpcSpoke` → `NpcLineApplied`. En la ventana de diálogo `NpcSpoke` aparece antes de los efectos de la línea y `NpcLineApplied` después de ellos. Una boda o una pelea que comienza cuando se cierra la ventana ocurre más tarde: para una boda hay `MarriageHappened`. En los círculos `NpcSpoke` y `NpcLineApplied` vienen uno tras otro, ambos después de los efectos.

Tiempo de "Espera de respuesta": encienda `RequestStarted`, detenga `RequestFinished` con el mismo `Id`.

---

## ⚠️ Reglas

- **`modId` — 1–60 caracteres**: letras latinas, dígitos, `_ . -`. Lo mismo en cada llamada de tu mod. `AIInfluenceApi.UnregisterAll(modId)` elimina todo lo tuyo (reglas, funciones, acciones, cola, datos del mundo, resolver de identificación, bloqueo de letras) excepto las suscripciones de eventos.
- Se puede registrar en cualquier momento, incluso en `OnSubModuleLoad` antes de una campaña. Las llamadas de datos (`Npcs`, `World`, `Scene`) necesitan una campaña en ejecución. Las inscripciones son vigentes durante toda la sesión de juego; registrar el mismo nombre nuevamente reemplaza el antiguo.
- Los eventos son simples C# `event`s. Suscríbete una vez (por ejemplo, en `OnSubModuleLoad`). Con `+=` en `OnSessionLaunched` el procesador se ejecuta dos veces después de una segunda carga de campaña; `UnregisterAll` no elimina las suscripciones.
- Las acciones se ofrecen en dos tipos de conversación: `Conversation` (el jugador participa) y `Background` (NPCs habla entre sí en una escena, el jugador no está cerca). Una acción sobre los controles del jugador `turn.PlayerPresent` en `IsAvailable`. Las cartas y las charlas remotas no obtienen ninguna acción; las notas y el contexto de giro van a todos los tipos (ver `turn.Kind`).
- No ponga `AIInfluence.Modding.dll` en la carpeta de su mod referirse sólo a ella (`Private = false`). Una segunda copia cargada tiene su propio almacenamiento vacío: nada llega al prompt de IA, sin errores.
- Las funciones de llamada de AI (`RegisterCharacterNotes`, `RegisterTurnContext`, `IsAvailable`) y los resolvadores de id pueden ser cancelados del hilo principal. Sólo para leer, rápido, sin cambios de juego. Una excepción en ellos simplemente deja el texto fuera y se registra.
- Escriba texto en inglés, como el resto de las instrucciones de IA de AI Influence: la IA responde por sí misma en el idioma del juego.
- Las interrupciones de línea se unifican a `\n`. El texto rápido de IA (reglas del mundo, notas de caracteres, contexto de giro, reglas de batalla y notas) nunca se corta, ni son campos cortos (descripciones, razones, noticias locales y similares): ninguna longitud del texto está limitada en ninguna parte. Mantenerlo corto — texto largo cuesta al jugador tiempo y dinero.
- En el registro de mod (`logs/mod_log.txt`) todo lo relacionado con API está etiquetado `[MOD_API]`.

---

## 🧪 Comprobación en el juego

1. Registre un gobierno mundial y comience una campaña.
2. Pregunte a cualquiera NPC sobre lo que dice la regla — deberían saberlo como parte del mundo.
3. Suscribirse a `Events.NpcSpoke` y mostrar `line.Text` con `InformationManager.DisplayMessage` — aparecerá un mensaje con cada línea.

---

## 📜 Historial de la API

Lo más nuevo primero. El número en corchetes es `AIInfluenceApi.Version`.

API 9 · Eventos de ciclo de vida y progreso de la búsqueda, controles de participantes, controles de movimiento, carga y versión en tiempo de ejecución.

**AI Influence 8.0.1 (API 8)**
- "AI Actes in the World" sección `AIInfluenceApi.Embodiment` (versión temprana): lectura de escenarios escenificados, eventos (`Accepted`, `NotStaged`, `FactRecorded`, `RunEnded`, `Closed`), informes del juego como una corriente (`Noticed`), rechazo (`Checking`) y cancelación (`Cancel`), un escenario escenificado propio de un borrador listo (`Stage`) o de un texto a través de la IA (`StageText`), hechos propios.
- `Features.WorldActions`, `Features.AdvancedQuests`.

**AI Influence 7.1.4 (API 7)**
- API La versión no ha cambiado. Todos los límites de longitud del texto en el API han desaparecido. El límite de 300 caracteres por comando (`Actions.QueueForNextReply` y la lista final de comandos de una respuesta después de `ReplyReceived`): antes, un comando largo (por ejemplo, con un largo `reason`) se soltaba en silencio entero. Las notas de historia, las descripciones de los héroes del juego, las cartas, las razones de las reuniones, los estados de ánimo, las noticias y eventos locales, las enfermedades, las líneas y los actos del jugador en una escena, las palabras a un capitán y las razones de batalla, la acción y las descripciones del orden ya no se cortan. `Actions.Register` ya no lanza en un largo `Description`/`Usage`, ni `World.SetDefaultData` en datos de más de 200000 caros. El nombre y los formatos `modId` no han cambiado.

**AI Influence 7.1.3 (API 7)**
- `Npcs.Initialize(modId, heroId)` — crear los datos de un héroe del juego AI Influence cada vez que el módulo adicional lo necesita, sin esperar a que el héroe del partido se acerque al jugador.

**AI Influence 7.1.2 (API 6)**
- La versión API no cambió (todavía `6`): no hay nuevos miembros, solo cambió el comportamiento de los existentes.
- Los límites de longitud en el texto rápido de IA de los módulos complementarios se han ido: `Prompt.SetWorldRules` (era 3000 caros), `Prompt.RegisterCharacterNotes` y `Prompt.RegisterTurnContext` (era 1500), `Battle.SetRules` (era 3000) y `Battle.SetCommanderNote` (era 1500). El texto ya no está cortado. Cada NPC obtiene las reglas del mundo en cada solicitud, por lo que el texto largo le cuesta al jugador tiempo y dinero: manténgalo corto.
- Los límites en los campos cortos (descripciones, razones, noticias locales, descripción de héroes del juego, letras y similares) no han cambiado.

**AI Influence 7.1.1 (API 6)**
- Batalla: las tropas al mando, la sección `AIInfluenceApi.Battle`.
- Los nacimientos y los padres.
- `Npcs.RequestMeeting` con motivo de rechazo (`MeetingRefusal`), `Npcs.HideDialogStats`.
- `IntimacyInfo`: `Id` y `Day`.

**AI Influence 7.1.0 (API 5)**
- `NpcBond.Escalation` Se eliminó: el mod ya no tiene escalada.
- El modelo selecciona las acciones de módulos adicionales en el campo `mod` del formulario `deeds`.

**AI Influence 7.0.5 (API 4)**
- Hospitales, hierbas y tratamiento: `Hospitals`, cursos y protección en `Diseases`.
- Eventos `HerbsBought`, `TreatmentStarted`, `HospitalLevelChanged`, `HerbsRanOut`.

**AI Influence 7.0.3 (API 3)**
- Las letras: `Npcs.SetAllowsLetters`, `Npcs.BlockLetters`, `NpcKnowledge.AllowsLetters`.

**API 2**
- Todo marcado (API 2) en el texto: relaciones y estado de ánimo, escritura de confianza, romance y descripción de un héroe de juego, reuniones y cartas de un héreo de juego, eventos mundiales y noticias locales, datos mundiales para las conversiones, la escena, enfermedades, edición de acciones de una respuesta, la mayoría de los eventos.
- Las notas de caracteres se mueven después del historial de conversación: ya no tocan el caché.

**API 1 (AI Influence 7.0)**
- Primera versión: lectura NPC y datos del mundo, reglas del mundo, notas de personajes, contexto de giro, acciones propias, eventos de línea.


## Firmas y tipos de datos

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
