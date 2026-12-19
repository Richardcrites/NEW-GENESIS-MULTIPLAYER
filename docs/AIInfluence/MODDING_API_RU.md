# 🧩 AI Influence — API для сабмодов (API 9)

[Русский](MODDING_API.md) · [English](MODDING_API_EN.md) · [简体中文](MODDING_API_ZH.md) · [Deutsch](MODDING_API_DE.md) · [Français](MODDING_API_FR.md) · [Italiano](MODDING_API_IT.md) · [Español](MODDING_API_ES.md) · [Português do Brasil](MODDING_API_PT.md) · [日本語](MODDING_API_JA.md) · [한국어](MODDING_API_KO.md) · [Türkçe](MODDING_API_TR.md) · [Polski](MODDING_API_PL.md) · [Українська](MODDING_API_UK.md) · [Nederlands](MODDING_API_NL.md) · [العربية](MODDING_API_AR.md) · [हिन्दी](MODDING_API_HI.md) · [Bahasa Indonesia](MODDING_API_ID.md) · [Tiếng Việt](MODDING_API_VI.md) · [ไทย](MODDING_API_TH.md) · [繁體中文](MODDING_API_ZH_TW.md)


API даёт другим модам доступ к тому, что знает и делает ИИ в AI Influence: характер, память и отношения NPC, что NPC знает о мире, мировые события, реплики. Через него же сабмод может добавить NPC свои правила мира, факты о персонаже, обстановку и свои действия, править действия ответа, давать NPC поводы подойти к игроку или написать письмо. Весь текст сабмодов стоит в таких местах промпта, где он **не ломает кэш** провайдера.

Бэкенды (Player2, OpenRouter и др.), ключи и сами промпты в API не входят и недоступны.

---

## 📦 Подключение

1. Сошлитесь в своём проекте на `Modules/AIInfluence/bin/Win64_Shipping_Client/AIInfluence.Modding.dll`. Копировать DLL в свой мод **не нужно**: её загружает AI Influence.
2. В `SubModule.xml` своего мода:

```xml
<DependedModules>
  <DependedModule Id="AIInfluence" />
</DependedModules>
```

3. Пространство имён — `AIInfluence.Modding`, вход — статический класс `AIInfluenceApi`.

`AIInfluence.Modding.dll` не обфусцирована и не зависит от игры: её можно открыть в любом декомпиляторе и собрать без Bannerlord. Сама `AIInfluence.dll` защищена — ссылаться на неё напрямую и звать её типы через рефлексию нельзя: имена меняются от сборки к сборке.

Версия контракта — `AIInfluenceApi.Version` (сейчас `9`). Новое только добавляется. Исключение — 7.1.0 (API 5): убрано `NpcBond.Escalation` (эскалации в моде больше нет), а действия сабмодов модель выбирает в поле `mod` анкеты `deeds` (см. раздел 4). Всё, что появилось в версии 2, помечено ниже **(API 2)**, в версии 3 (AI Influence 7.0.3) — **(API 3)**, в версии 4 (AI Influence 7.0.5) — **(API 4)**, в версии 6 (AI Influence 7.1.1, командование в бою) — **(API 6)**.

---

## API 9 · Квесты, движение NPC и конвои

Вызывайте API в игровом потоке после загрузки кампании. Для сборки под API 9 проверяйте `AIInfluenceApi.RuntimeVersion` и `IsReady`. Если поддерживаете старые установки, сначала проверьте `typeof(AIInfluenceApi).GetNestedType("Quests") != null`. Код с типами API 9 вынесите в отдельный метод и вызывайте его после проверки. Компилятор подставляет значение константы `Version` при сборке.

### AIInfluenceApi.Quests

Доступны активные квесты AI Influence, включая созданные другими модами. Сохраняйте ID из `CreateQuest`. Параметр `modId` обозначает вызывающий мод. Исключительного права на квест он не даёт. Допустимы от 1 до 60 латинских букв, цифры, точка, дефис и подчёркивание. Неверный формат вызывает `ArgumentException`.

| Вызов | Результат и условия |
|---|---|
| `CreateQuest(modId, draft)` | Нужны `Features.AdvancedQuests`, живой NPC в роли заказчика, заголовок и описание. Участники и принимающий отчёт должны быть живыми NPC. Награда от 0 до 50 000. У целей уникальные названия и положительные значения. Метод возвращает ID или null. |
| `GetActiveQuests()`, `GetQuest(id)` | Копии активных квестов или один квест. При отсутствии данных возвращается пустой список или null. Копия содержит описание и счётчики. Полный текст журнала в неё не входит. |
| `UpdateQuest(modId, id, message)` | Добавляет запись в журнал. Создание и текстовое обновление проходят штатную обработку и могут вызвать запрос к ИИ для постановки. |
| `SetQuestProgress(modId, id, label, current)` | Устанавливает абсолютное значение указанного счётчика от нуля до цели включительно. Достижение цели само по себе квест не завершает. |
| `CompleteQuest`, `FailQuest` | Применяют обычный результат квеста. Передайте ID мода, ID квеста и при желании причину. При успехе заполняются оставшиеся счётчики. |
| `CancelQuest`, `RemoveQuest` | Оба вызова отменяют активный квест средствами Bannerlord и закрывают связанные постановки. При отмене у заказчика остаётся запись об исходе. При удалении такая запись не создаётся. История игрового журнала и старые сохранения остаются. |

При отказе метод изменения возвращает `false`. Событие `QuestChanged` передаёт `created`, `updated`, `progress`, `completed`, `failed`, `timed_out`, `cancelled` или `removed`. Для изменений счётчиков есть `QuestProgressChanged`. Смотрите `change.Quest.Goals` и `change.Label`. Изменение квеста из этих обработчиков блокируется. Отложите его до следующего игрового тика. Для отписки используйте тот же делегат. Связанные постановки ищите через `Embodiment.GetBySource("quest:" + id)`.

### AIInfluenceApi.Embodiment

Для своей постановки передайте её `Id` и локальный идентификатор участника `BeingDraft.Ref`. Проверьте `Pending`, `Accepted` и `Problems`. Движок может принять только часть команд. Сохраняйте ID постановки отдельно от ID квеста. В примере конвой и квест создаются независимо. Вызывайте `RecordDelivery` после проверки фактически доставленного количества.

| Вызов | Результат и условия |
|---|---|
| `Redirect(modId, id, reference, settlementId)` | Меняет назначение первого открытого приказа с пунктом назначения и связанных наблюдений за прибытием. Нужен игровой ID поселения. |
| `SetOrder(modId, id, reference, order, settlementId)` | На следующем тике заменяет текущий приказ. Поддерживаются `go_to`, `stay`, `patrol`, `defend`, `deliver`. Пешему герою доступны первые два. Для доставки нужен груз. |
| `SetCargo(modId, id, reference, itemId, amount)` | Задаёт количество одного товара или провианта по игровому ID. Созданный конвой из одного отряда должен находиться в поселении с достаточным запасом. Ноль возвращает товар. В `Cargo` хранится ведомость, часть груза в пути могут израсходовать. |
| `RemoveBeing(modId, id, reference)` | Останавливает шаги участника. Предмет или отметка жителя исчезает из постановки. Постоянные герои остаются в кампании. Созданный отряд может сначала отправиться домой (`Returning`), затем исчезнуть (`Gone`). |
| `MoveNpc(modId, heroId, x, y, z)`, `StopNpc(modId, heroId)` | Нужны свободный герой под управлением ИИ в текущей сцене поселения и достижимая точка в координатах сцены. Движение заканчивается при прибытии, прерывании, завершении сцены или через 120 секунд. Остановить его может инициатор. |

Результат `true` означает принятие команды. Чтобы узнать исход, проверяйте `Events.RunEnded`, состояние `Run.State == "done"` и имя наблюдения `arrives`, `destroyed`, `captured` или `dies`. Общие сообщения `Events.Noticed` используют `captured` и `died`. Отмена одной постановки оставляет квест активным. Записью в журнале мировых событий отдельно управляют `World.PublishEvent` и `World.RemoveEvent`.

### Пример для C#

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

## ⚡ Короткий пример

```csharp
using AIInfluence.Modding;

public class SubModule : TaleWorlds.MountAndBlade.MBSubModuleBase
{
    protected override void OnSubModuleLoad()
    {
        // Правило мира для всех NPC — один раз.
        AIInfluenceApi.Prompt.SetWorldRules("my_magic", "Magic exists in Calradia. Mages are rare, feared and serve only kings.");

        // Факт о конкретном персонаже.
        AIInfluenceApi.Prompt.RegisterCharacterNotes("my_magic",
            who => MagicState.IsMage(who.Id) ? "You are a trained fire mage. You hide it from strangers." : null);

        // Обстановка хода.
        AIInfluenceApi.Prompt.RegisterTurnContext("my_magic",
            turn => MagicState.StormOver(turn.SettlementId) ? "A magical storm is raging over this place." : null);

        // Своё действие.
        AIInfluenceApi.Actions.Register("my_magic", new ModAction
        {
            Name = "cast_fire",
            Usage = "target:<hero_id>",
            Description = "Cast a fire spell on someone. Only if you are a mage and truly decide to attack with magic.",
            IsAvailable = turn => turn.InScene && MagicState.IsMage(turn.Speaker.Id),
            Execute = call => MagicState.CastFire(call.Line.SpeakerId, call.Get("target"))
        });

        // Слушать реплики.
        AIInfluenceApi.Events.NpcSpoke += line =>
        {
            if (line.Text.Contains("dragon")) MyQuests.OnDragonMentioned(line.SpeakerId);
        };
    }
}
```

---

## 📖 Что знает ИИ: чтение

Нужна запущенная кампания: проверяйте `AIInfluenceApi.IsReady`, иначе вызовы бросят `InvalidOperationException`. Вызывать из главного потока игры. Всё возвращается **копией** — менять её бесполезно, мод она не трогает.

| Вызов | Что даёт |
|---|---|
| `Npcs.Get(heroId)` | `NpcKnowledge` героя или `null`, если у AI Influence о нём ещё нет данных (с ним никто не говорил, знания не создавались). |
| `Npcs.GetRelations(heroId)` **(API 2)** | `NpcRelations`: доверие и романтика героя к каждому, с кем он общался, и его настроение с причинами. `null`, если данных нет. |
| `Npcs.GetKnownWorldEvents(heroId)` | Мировые события, о которых этот герой знает, ближние первыми. **Тот же отбор, что в его промпте**: важность 1–4, королевство, расстояние, заявления правителей. |
| `World.GetEvents(includeExpired)` | Все мировые события (журнал World Events). |
| `World.GetRecentStatements(count)` | Последние заявления правителей, новые первыми. |
| `World.GetKingdomLaws(kingdomId)` **(API 2)** | Законы, которые ИИ-правитель ввёл в королевстве и которые действуют (`KingdomLawInfo`: `Id`, `KingdomId`, `Name`, `Description`). |
| `World.GetSettlementDiseases(settlementId)` **(API 2)** | Болезни в поселении (`SettlementDiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity`, `Quarantined`). |
| `AIInfluenceApi.Features` **(API 2)** | Какие системы включены у игрока: `Enabled` (мод), `Diplomacy`, `Diseases`, `WorldEvents`, `Voice`. Без AI Influence — всё `false`. |
| `AIInfluenceApi.ModVersion` | Версия AI Influence, например `"7.0.0"`. |

Поля `NpcKnowledge`:

- **Характер** (пусто, пока ИИ его не создал — обычно после первого разговора): `Personality`, `Backstory`, `SpeechQuirks`, `CognitiveStyle`, `Drives`, `Values`, `SocialBehavior`, `Religion`, `Naivety`, `Reputation`, `PersonalSecret` (личный секрет персонажа), `SampleLines`, `CharacterDescription` (описание из Content Editor или от сабмода).
- **Письма** **(API 3)**: `AllowsLetters` — пишет ли герой игроку сам (галочка «Присылает игроку письма» в Content Editor; герой может сменить её и в разговоре).
- **Типаж и шкалы**: `Archetypes` (id типажей из `archetypes.json`), `Morality`, `Profanity`, `Piety`, `Voice`.
- **Знания**: `KnownInformation` и `KnownSecrets` — списки `KnownFact` (`Id`, `Text` — как его читает ИИ, `Category` — категория сведения или уровень доступа секрета).
- **Память**: `ConversationHistory` — сохранённая история разговоров ровно так, как она идёт в промпт (реплики, подслушанное, заметки `[System: …]` и `[Event: …]`); `Memories` — страницы Книги памяти; `RecentEvents` — замеченные события кампании; `HeardWorldEventIds` — id мировых событий, которые он слышал.
- **Прочее**: `IsSick`, `Diseases`, `LastConversationDay` (день кампании последнего разговора, `-1` — не было).

`NpcRelations` **(API 2)**: `HeroId`, `Bonds` (список `NpcBond`), `With(id)` — связь с одним человеком, `Mood` и `MoodReason` (краткая сводка: `calm`, `grieving`, `mixed: proud and grieving`), `MoodCauses` (`Feeling`, `Reason`, `Lifts` — поднимает или давит, `Strength` 1–3, `StartDay`, `Days`).

`NpcBond`: `WithId` (игрок — `main_hero`), `Trust` (0–1), `Interactions`, `LastTalkDay`, `ClaimedName` (каким именем этот человек представился), `Romance` (0–100), `LastRomanceDay`, `LastIntimateDay`.

`WorldEventInfo`: `Id`, `Type`, `Title`, `Description`, `Importance` (1–4), `CreatedDay`, `ExpiresDay`, `IsExpired`, `PlayerInvolved`, `KingdomIds`, `HeroIds`, `SettlementIds`, `Updates` (развитие события), `Statements` (заявления правителей о нём).

---

## ✍️ Что можно записать

Главный поток, запущенная кампания.

**NPC**

| Вызов | Что делает |
|---|---|
| `Npcs.Initialize(modId, heroId)` **(API 7)** | Заводит герою данные AI Influence (его файл JSON) прямо сейчас — так же, как мод делает сам, когда герой оказывается рядом с игроком (члены клана, ближние отряды и армии): запись героя, известные ему сведения и тайны, сохранение файла. После этого `Npcs.Get` возвращает героя, а методы, которым нужны «данные о герое» (`AddHistoryNote`, `AdjustTrust` и др.), работают. Если данные уже есть, ничего не меняет. Тексты характера ИИ пишет, как обычно, в первом разговоре. `false` — нет такого живого героя или это игрок. Главный поток. |
| `Npcs.AddHistoryNote(modId, heroId, text)` | Дописывает в **конец** истории героя строку `[Event: text]`. Герой будет помнить это во всех следующих разговорах. `false`, если данных о герое ещё нет. |
| `Npcs.AdjustTrust(modId, heroId, withId, delta)` **(API 2)** | Меняет доверие героя к человеку (итог в пределах 0–1; игрок — `main_hero`). Возвращает новое значение или `null`. |
| `Npcs.AdjustRomance(modId, heroId, withId, delta)` **(API 2)** | Меняет уровень романтики героя к человеку (0–100). Возвращает новое значение или `null`. |
| `Npcs.AddMood(modId, heroId, mood)` **(API 2)** | Даёт герою причину настроения (`MoodDraft`: `Feeling` — одно-два слова по-английски, `Reason`, `Lifts`, `Strength` 1–3, `Days` 0.25–30). Сама проходит через `Days` дней; у героя не больше пяти причин, слабые уходят первыми. |
| `Npcs.SetCharacterDescription(modId, heroId, text)` **(API 2)** | Описание героя — то же поле, что пишет Content Editor; ИИ строит и держит характер вокруг него. Для канонических персонажей вашего сеттинга. Создаёт данные героя, если их ещё нет. |
| `Npcs.GrantInformation(modId, heroId, infoId)` **(API 2)** | Герой узнаёт запись из `world_info.json` по id. `false`, если такой записи нет. |
| `Npcs.GrantSecret(modId, heroId, secretId)` **(API 2)** | Герой узнаёт тайну из `world_secrets.json` по id. |
| `Npcs.RegisterIdResolver(modId, oldId => newId)` **(API 2)** | Для модов, которые переименовывают или заменяют героев: когда модель называет id, которого игра уже не знает, AI Influence спросит у вас нынешний id (верните `null`, если не знаете). Зовётся из любого потока: только поиск в своих данных, быстро. |
| `Npcs.RequestMeeting(modId, heroId, reason)` **(API 2)** | Герой ищет встречи с игроком по вашей причине: подходит поговорить, если рядом, иначе шлёт гонца — как обычная инициатива NPC. Причина (по-английски) говорится герою только в этом разговоре. `false`, если не может (мёртв, в плену, уже ждёт другая просьба). **(API 6)** Перегрузка `RequestMeeting(modId, heroId, reason, out MeetingRefusal refusal)` говорит причину: `None` (принято), `NoHero` (нет героя или это игрок), `Dead`, `Prisoner`, `PlayerUnreachable` (игрок в плену, гонец этого героя уже не нашёл его), `Busy` (к игроку уже идёт или ждёт открытия разговора другой герой — любой; проходит само, попросите позже), `NoReason` (пустая причина). |
| `Npcs.HideDialogStats(modId, heroId, hidden = true)` **(API 6)** | Прячет (или возвращает, `hidden = false`) шкалы «отношения / доверие / романтика» рядом с именем этого героя в окне диалога — для мода, который показывает для своих героев свою панель. Спрятано, пока прячет хоть один мод. Не сохраняется — после загрузки поставьте снова. `Npcs.AreDialogStatsHidden(heroId)` — спрятано ли сейчас. Любой поток. |
| `Npcs.SendLetter(modId, heroId, text, delayHours)` **(API 2)** | Письмо с вашим текстом от героя приходит игроку через `delayHours` часов (0–240). Герой помнит, что написал его. |
| `Npcs.SetAllowsLetters(modId, heroId, allow)` **(API 3)** | Включает или выключает письма игроку от этого героя по его собственной инициативе — та же галочка «Присылает игроку письма», что в Content Editor (`NpcKnowledge.AllowsLetters`). Хранится в сохранении. Герой может сменить её в следующем разговоре («пиши мне» / «не пиши больше»). Включено — значит, герой *может* написать; как часто, решают настройки инициативы NPC (и нужно несколько разговоров с игроком). Не трогает письма в пути, ответы на письма игрока, героев в отряде или армии игрока (они подходят сами) и `SendLetter`. Создаёт данные героя, если их ещё нет. `false`, если такого героя нет. Главный поток. |
| `Npcs.BlockLetters(modId, block)` **(API 3)** | Запрещает **всем** NPC писать игроку по своей инициативе, пока ваш мод держит запрет, что бы ни стояло у каждого героя: например, пока игрок в море или в вашем подземелье. Уже начатую инициативу с письмом тоже отменяет. Те же исключения, что у `SetAllowsLetters`, плюс `RequestMeeting` проходит. Не сохраняется — после загрузки поставьте снова, если нужно. Несколько модов могут запрещать одновременно: письма вернутся, когда не запрещает никто. `Npcs.LettersBlocked` — стоит ли сейчас чей-то запрет. Любой поток. |

**Мир**

| Вызов | Что делает |
|---|---|
| `World.PublishEvent(modId, draft)` | Публикует мировое событие (`WorldEventDraft`: `Title`, `Description`, `Type`, `Importance` 1–4, `KingdomIds`, `HeroIds`, `SettlementIds`, `PlayerInvolved`). Оно попадает в журнал и расходится по NPC по своей важности — точно как события, которые пишет сам мод. Возвращает id; событие добавляется в фоне, по готовности приходит `Events.WorldEventAdded`. |
| `World.ReportLocalNews(modId, news)` **(API 2)** | Местная новость: случившееся в поселении (`LocalNewsDraft`: `Description`, `SettlementId`, `HeroId` — с кем случилось) расходится по ближним героям как их «недавнее событие», как турниры и свадьбы. В журнал не попадает. |
| `World.SetDefaultData(modId, file, text)` **(API 2)** | Свои данные мира для **новых** кампаний вместо встроенной Кальрадии — см. ниже. |

**Действия**

| Вызов | Что делает |
|---|---|
| `Actions.QueueForNextReply(modId, speakerId, command)` **(API 2)** | Добавляет команду к **следующему ответу** этого NPC, как будто её написала модель: `romance:flirt,target:main_hero` или своё `mod:bless,target:main_hero`. Проходит те же проверки, что и действия модели. Ждёт до 10 минут, до 4 команд на говорящего. Любой поток. `Actions.ClearQueued(modId, speakerId)` — отменить. |

### Как убрать то, что добавили (API 2)

У всего, что сабмод может добавить, есть способ убрать. Главный поток, кроме отмеченного.

| Добавить | Убрать |
|---|---|
| `Npcs.Initialize` **(API 7)** | Не убирается: это те же данные, что мод заводит каждому герою рядом с игроком, и сам мод их тоже не удаляет. |
| `Npcs.AddHistoryNote` | `Npcs.RemoveHistoryNote(modId, heroId, text)` — убирает строки `[Event: text]` с точно этим текстом; герой это забывает. Возвращает, сколько строк убрано. История переписывается — делайте это редко. |
| `Npcs.AddMood` | `Npcs.RemoveMood(modId, heroId, feeling, reason = null)` — убирает причины настроения с этим чувством (и этой причиной, если задана), не дожидаясь, пока пройдут сами. |
| `Npcs.SetCharacterDescription` | Тот же вызов с `null` или пустой строкой — описание очищается. |
| `Npcs.GrantInformation` / `Npcs.GrantSecret` | `Npcs.RevokeInformation(modId, heroId, infoId)` / `Npcs.RevokeSecret(modId, heroId, secretId)` — герой забывает запись или тайну. `false`, если он её не знал. |
| `Npcs.AdjustTrust` / `Npcs.AdjustRomance` | Тот же вызов с обратным `delta`. |
| `Npcs.RequestMeeting` | `Npcs.CancelMeeting(modId, heroId)` — отзывает просьбу, пока она ждёт. `false`, если разговор уже начался. |
| `Npcs.SendLetter` | `Npcs.CancelLetters(modId, heroId)` — останавливает недошедшие письма сабмодов от этого героя; он больше не помнит, что их писал. Возвращает, сколько остановлено. |
| `Npcs.SetAllowsLetters` | Тот же вызов со старым значением (прочитайте его заранее через `Npcs.Get(heroId).AllowsLetters`). |
| `Npcs.HideDialogStats` **(API 6)** | Тот же вызов с `hidden = false`, или `UnregisterAll`. |
| `Npcs.BlockLetters` | `Npcs.BlockLetters(modId, false)` или `UnregisterAll(modId)`. |
| `Npcs.RegisterIdResolver` | Тот же вызов с `null`. |
| `World.PublishEvent` | `World.RemoveEvent(modId, eventId)` — событие уходит из журнала, его экономические эффекты прекращаются, все NPC его забывают. Работает для любого события, не только вашего. Только что опубликованное может быть ещё в пути — тогда `false`. |
| `World.ReportLocalNews` | `World.RemoveLocalNews(modId, description)` — новость с этим текстом перестаёт расходиться, и герои, что её слышали, её забывают. Возвращает, сколько героев забыли. |
| `World.SetDefaultData` | Тот же вызов с `null` или пустой строкой. На уже созданные файлы кампании не влияет. |
| `Prompt.SetWorldRules` / `RegisterCharacterNotes` / `RegisterTurnContext` | Тот же вызов с `null`. |
| `Actions.Register` | `Actions.Unregister(modId, name)`. |
| `Actions.QueueForNextReply` | `Actions.ClearQueued(modId, speakerId)` (любой поток). |
| `Diseases.StartOutbreak` / `Diseases.SpreadTo` | `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` — вспышка кончается сейчас, как будто вышел срок: перестаёт распространяться, её карантин снимается. Больные болеют до выздоровления, а с `cureEveryone = true` герои выздоравливают сразу, войска — при ближайшей ежедневной проверке. |
| `Diseases.InfectHero` | `Diseases.CureHero(modId, heroId, diseaseId = null)`. |
| `Diseases.InfectParty` | `Diseases.CureParty(modId, partyId, diseaseId = null)` — больные солдаты и пленники выздоравливают при ближайшей ежедневной проверке, обычным порядком. |
| `Diseases.SetQuarantine(…, true)` | `Diseases.SetQuarantine(…, false)`. |
| `Hospitals.AddHerbs` **(API 4)** | `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` с тем же числом. |
| `Hospitals.SetHospitalLevel` **(API 4)** | Тот же вызов со старым уровнем (прочитайте его заранее через `Hospitals.GetMedicalLevel(…).HospitalLevel`). |
| `Diseases.StartTreatment` / `StartTroopTreatment` **(API 4)** | `Diseases.StopTreatment` / `StopTroopTreatment`. Потраченные травы и деньги не возвращаются: верните их сами через `AddHerbs` и золото героя, если нужно. |
| `Diseases.GiveProtection` **(API 4)** | `Diseases.RemoveProtection(modId, heroId)`. |
| Подписка на событие `+=` | `-=`. |
| Всё сразу | `AIInfluenceApi.UnregisterAll(modId)` — снимает правила мира, поставщиков текста, действия, очередь, данные мира, распознаватель id и запрет писем (но не подписки на события и не то, что уже записано в игру). |

Реплики и поступки в сцене (`Scene.*`) происходят сразу — отменять там нечего.

### Данные мира для конверсий — `World.SetDefaultData` (API 2)

`WorldDataFile`: `World` (`world.txt`, описание мира, обычный текст), `WorldInfo` (`world_info.json`), `WorldSecrets` (`world_secrets.json`), `Religions` (`religion.json`), `CulturalTraditions` (`cultural_traditions.json`), `Archetypes` (`archetypes.json`). Это те же файлы, что правит Content Editor.

- Текст берётся, только когда кампания **создаёт** файл. Поэтому вызывайте в `OnSubModuleLoad`. Кампания, у которой файлы уже есть, оставляет их; правки игрока не перезаписываются никогда.
- JSON — того же вида, что у AI Influence (возьмите файлы из папки сохранения любой кампании как образец).
- Если файл дают несколько модов, берётся текст мода, чей id первый по алфавиту. В логе пишется, чей текст взят.

---

## 🧠 Текст в промпте и кэш

Провайдер (Player2, OpenRouter, DeepSeek…) берёт из кэша **начало** промпта, совпадающее с прошлым запросом. Любая разница обрывает кэш с этого места до конца. Поэтому весь текст сабмодов стоит там, где он кэш не трогает:

```
┌─ общее для всех говорящих ──────────────────────────────┐
│ Mission · World · формат JSON · правила · шаги проверки │
│ постоянные действия · Overheard speech                  │
│ ▶ 1. World rules added by other mods      ← SetWorldRules
├─ своё у говорящего (кэшируется) ─── ### Character ### ──┤
│ паспорт · бриф · знания · обстановка · Lie detection    │
│ романтика                                               │
╞═ ГРАНИЦА КЭША ══════════════════════════════════════════╡
│ история разговора                                       │
│ кто рядом · участники · прошлый ход · места             │
│ ▶ 2. More about you                ← RegisterCharacterNotes
│ ▶ 3. Also true right now            ← RegisterTurnContext
│ анкета дел хода (`deeds`) …                             │
│ ▶ 4. поле `mod` анкеты               ← Actions.Register │
│ STEP 6 (проверка дел) · формат ответа                   │
└─────────────────────────────────────────────────────────┘
```

Так же устроены промпты простых жителей.

- **Всё, что после границы** (заметки о персонаже, обстановка хода, действия), меняйте как угодно и как часто угодно: эта часть и так новая на каждом ходу, кэш она не трогает.
- **Правила мира** — единственный текст сабмода в кэшируемой части. Это строка, а не функция: текст меняется, только когда вы сами вызвали `SetWorldRules` с другим текстом. Тот же текст повторно — не изменение. Ставьте один раз (при загрузке или старте игры).
- Правка действий ответа, доверие, романтика, история, события — после ответа модели или в хвосте, кэш не трогают.

**Если сабмод ничего не зарегистрировал, промпт не меняется ни на символ.**

### 1. Правила мира — `Prompt.SetWorldRules(modId, text)`

- Для всех NPC: героев и жителей, в диалоге, в кружках, в письмах и в разговорах заочно. **(API 2)** Их получает и ИИ, который пишет мировые события и заявления правителей.
- Без ограничения длины, но этот текст получает каждый NPC в каждом запросе: пишите коротко. `null` или пустая строка — убрать. Несколько модов идут по алфавиту id.

### 2. Факты о персонаже — `Prompt.RegisterCharacterNotes(modId, who => …)`

- Функция зовётся при каждой сборке промпта для каждого NPC. Верните текст или `null`.
- `PromptSubject` — только личность: `Id` (id героя или `scene_agent_N` у жителя), `Name`, `IsHero`, `CharacterId`, `CultureId`, `IsFemale`, `IsChild`.
- **(API 2)** Стоит после истории, перед обстановкой хода: текст может быть любым и меняться каждый ход — кэш это не трогает. (В версии 1 заметки стояли в кэшируемой части говорящего.)
- Без ограничения длины.

### 3. Обстановка хода — `Prompt.RegisterTurnContext(modId, turn => …)`

- Стоит после истории. Меняйте как угодно.
- `PromptTurn`: `Speaker` (как выше), `Kind` (`Conversation` — с игроком, `Background` — NPC в сцене без игрока, `Remote` — заочно на карте, `Letter` — письмо), `InScene`, `PlayerPresent`, `SettlementId`, `ParticipantHeroIds` (игрок — `main_hero`).
- Без ограничения длины.

### 4. Свои действия — `Actions.Register(modId, new ModAction { … })`

- С 7.1.0 действия сабмодов — поле `mod` анкеты дел хода `deeds`, после истории: показ и скрытие действия (`IsAvailable`) кэш не трогают. Поле появляется, только когда этому NPC в этом ходу предложено хоть одно действие; каждое печатается своей строкой с вашим `Description`.
- Предлагаются в окне диалога и в кружках в сцене (с игроком и без) — героям и жителям. В письмах и разговорах заочно их нет: там их некому исполнить.
- Модель выбирает действие в списке `deeds.mod` как `mod:<Name>` и параметры через запятую: `"deeds": {"mod": ["mod:cast_fire,target:lord_1_1"]}`. Имя сверяется точно (без учёта регистра); всё после первой запятой доходит до `Execute` как есть.
- `Name` — 2–40 символов: строчные латинские буквы, цифры, `_`. Имена общие для всех модов: занятое другим модом имя не зарегистрируется.
- `Usage` — как писать параметры (`target:<hero_id>`). `Description` — по-английски, что делает и когда уместно.
- `Execute(call)` вызывается **в главном потоке, когда реплика прозвучала**. `ModActionCall`: `Action`, `Raw`, `Parameters` (ключи строчные), `Get("target")`, `Line` (сама реплика).
- Модель может ошибиться — проверяйте параметры в `Execute`. Действие `mod:`, которого никто не зарегистрировал, отбрасывается с записью в лог.

### 5. Правка действий ответа — `Events.ReplyReceived` (API 2)

Ответ модели пришёл, его действия ещё не разобраны. Обработчик получает `NpcReply` и может менять список команд `Commands`: добавить действие, убрать (вето), исправить устаревший id. Дальше список проходит обычные проверки AI Influence, поэтому недопустимое действие всё равно будет отброшено.

- Вызывается **один раз на ответ**, для любого разговора: окно диалога, кружки, письма, разговоры NPC между собой.
- **Поток — не главный** (тот, что получил ответ). Только читайте свои данные и правьте список; игру не трогайте. Работайте быстро.
- `NpcReply`: `SpeakerId`, `SpeakerName`, `SpeakerIsHero`, `AddressedId`, `Text` (только чтение), `Commands`. Помощники: `Has("accept_marriage")`, `Remove("accept_marriage")`, `ReplaceId("старый_id", "новый_id")`, `NpcReply.VerbOf(command)`.
- До 16 команд, длина не ограничена; пустые отбрасываются. Каждая правка пишется в лог с пометкой `[MOD_API]`.

```csharp
// Вместо брака — своё действие; устаревшие id лордов — на новые.
AIInfluenceApi.Events.ReplyReceived += reply =>
{
    if (reply.Has("accept_marriage") && MyState.WantsConcubinage(reply.SpeakerId))
    {
        reply.Remove("accept_marriage");
        reply.Commands.Add("mod:ic_concubine,target:main_hero");
    }
    foreach (var renamed in MyState.RenamedLords)        // свой словарь, без обращений к игре
        reply.ReplaceId(renamed.Key, renamed.Value);
};

// Кнопка в интерфейсе: NPC ответит флиртом в следующей реплике.
AIInfluenceApi.Actions.QueueForNextReply("ic", npc.StringId, "romance:flirt,target:main_hero");
```

### Почему не в другие места

- **Начало промпта, Mission, формат JSON, общие правила.** Это первые символы у всех NPC: любое изменение обнуляет кэш всего промпта у всех. Правила мира поэтому стоят в конце общей части.
- **Личная часть говорящего (паспорт, бриф, знания).** Вставка туда переписывала бы при каждом изменении всё до границы. Поэтому заметки о персонаже стоят после истории.
- **Внутрь истории разговора.** История растёт с конца и читается из кэша кусками; вставка внутрь сдвигала бы окно. Запись в историю — только в конец (`AddHistoryNote`).
- **Поле `response` и описание полей ответа.** Это кэшируемая общая часть, и правка формата ответа сломала бы разбор ответа самим AI Influence.
- **Служебные промпты** (выбор следующего говорящего, сводки памяти). Маленький кэш и строгий формат ответа; сабмодам туда незачем.

---

## 🎬 Сцена: квесты и живые разговоры (API 2)

`AIInfluenceApi.Scene` работает в живой сцене (город, замок, деревня, разговор на карте). Только главный поток. Id человека — id героя или `scene_agent_N`. Каждый вызов возвращает `false`, если сделать нельзя (нет сцены, человека здесь нет, идёт бой).

| Вызов | Что делает |
|---|---|
| `Scene.ApproachPlayer(modId, personId, situation)` | Человек подходит к игроку и первым заговаривает о `situation` — ради чего пришёл; это говорится ему как его собственная причина (по-английски). |
| `Scene.StartNpcTalk(modId, personId, otherId, purpose)` | Человек идёт к другому, и они говорят о `purpose`; игрок может подслушать. |
| `Scene.SubmitPlayerLine(modId, text)` | Реплика за игрока в его кружке (например, из голосового ввода). |
| `Scene.SubmitPlayerAct(modId, act)` | Видимое действие игрока без слов в его кружке: `bows deeply`, `winks at her`. |

---

## 🦠 Болезни (API 2)

`AIInfluenceApi.Diseases` — система болезней мода: вспышки в поселениях, больные герои и войска, карантин. Только главный поток. Если у игрока система болезней выключена (`Features.Diseases == false`), чтение возвращает пустые списки, а запись — `false`/`null`. Всё идёт по правилам самого мода: иммунитет, лечение, распространение, смерть у болезней тяжести 3+ (возможна с 80% прогресса, на 100% неизбежна), стойкие последствия после тяжести 4–5. Больницы, травы, курсы и сила эффектов — в разделе «Больницы, травы и лечение (API 4)».

**Чтение**

| Вызов | Что возвращает |
|---|---|
| `Diseases.GetActive()` | Все активные болезни: вспышки и сезонные (`DiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity` 1–5, `SettlementId` (у сезонных `null`), `SpreadRate`, `DurationDays`, `DaysLeft`, `Quarantined`). |
| `Diseases.Get(diseaseId)` | Одна болезнь или `null`, если её нет или она кончилась. |
| `Diseases.GetHeroDiseases(heroId)` | Чем герой болен сейчас (`HeroDiseaseInfo`: `DiseaseId`, `Name`, `Severity`, `Progress` 0–100, `Treated`, `InfectedDay`). |
| `Diseases.GetPartyDiseases(partyId)` | Больные солдаты и пленники отряда (`PartyDiseaseInfo`: `InfectedTroops`, `Progress`, `Prisoners`). |
| `Diseases.IsQuarantined(settlementId)` | Закрыто ли поселение на карантин (из-за болезни или по приказу). |

**Запись**

| Вызов | Что делает |
|---|---|
| `Diseases.StartOutbreak(modId, new DiseaseDraft { … })` | Новая вспышка в поселении; дальше она расходится на людей, отряды и соседние места, как любая другая. Нужны `Name`, `Description`, `SettlementId`; остальное по желанию: `Type`, `Severity`, `DurationDays`, `SpreadRate`, штрафы (`PhysicalSkillPenalty`, `CombatDamageModifier`, `CombatDefenseModifier`, `CombatSpeedModifier`, `MapSpeedModifier`, `MoraleModifier`), `DeathChance`. Значения зажимаются лимитами игрока из MCM. Возвращает id болезни. Новостью вспышка сама не становится: если люди должны знать, вызовите `World.ReportLocalNews` или `World.PublishEvent`. |
| `Diseases.SpreadTo(modId, diseaseId, settlementId)` | Переносит болезнь в другое поселение (новая вспышка той же болезни, короче — как когда её привозит караван). `null`, если там уже есть болезнь. |
| `Diseases.InfectHero(modId, heroId, diseaseId)` | Заражает героя. `false`, если это ребёнок, он уже болен этим, переболел раньше или у него иммунитет — те же проверки, что при обычном заражении. |
| `Diseases.InfectParty(modId, partyId, diseaseId, count)` | Заражает до `count` здоровых солдат отряда. |
| `Diseases.CureParty(modId, partyId, diseaseId = null)` | Больные солдаты и пленники отряда выздоравливают при ближайшей ежедневной проверке. |
| `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` | Вспышка кончается сейчас, как будто вышел срок; с `cureEveryone` больные тоже выздоравливают. |
| `Diseases.ChangeProgress(modId, heroId, diseaseId, delta)` | Сдвигает прогресс болезни героя: минус — лучше, плюс — хуже. На 0 герой выздоровеет при ближайшей ежедневной проверке; с 80 болезнь тяжести 3+ может убить, на 100 убивает. `diseaseId = null` — все его болезни. Возвращает новый прогресс. |
| `Diseases.CureHero(modId, heroId, diseaseId = null)` | Вылечивает сразу, как при обычном выздоровлении: иммунитет к этой болезни, стойкие последствия тяжести 4–5 остаются. |
| `Diseases.SetQuarantine(modId, settlementId, quarantined, days = 0)` | Ставит или снимает карантин, кто бы ни владел поселением (как приказ правителя). `days = 0` — до снятия. |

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

## 🏥 Больницы, травы и лечение (API 4)

`AIInfluenceApi.Hospitals` и новые вызовы `AIInfluenceApi.Diseases` — медицина мода с AI Influence 7.0.5. Главный поток. Когда система болезней выключена, чтение пустое, а запись возвращает `false`/`null`. Признак — `Features.Hospitals`.

Как устроено:
- **Больницы.** В каждом городе есть постройка «Больница», в каждом замке — «Лазарет», уровни 1–3. Их строят игрок и ИИ. В новой игре столица каждого королевства начинает с больницей 3-го уровня.
- **Лечение госпиталя** — это лечение обычными травами, везде ×1.0 (с 7.1 не зависит от уровня больницы и столицы). Нет обычных трав — нет лечения госпиталя. Сильнее лечат только травы, которые покупают на курс: редкие ×1.3, ценные ×1.6, редчайшие ×2.0, легендарные ×2.5.
- **Уровень больницы** определяет врача (Медицина 30/80/140, у деревенского лекаря 30; «Чистая инфраструктура» губернатора и «Хорошие условия» больного поднимают его на ступень, до 200) и сколько и каких трав она делает. Столица делает трав на 25% больше и одна делает легендарные (с больницей 3-го уровня).
- **Что вылечивается.** Лечение госпиталя вылечивает тяжесть 1–3. Тяжесть 4 — редкими травами и сильнее, тяжесть 5 — только редчайшими или легендарными. Более слабый курс только сдерживает болезнь.
- **Цена лечения госпиталя** зависит от процветания места против других такого же вида (×0.7–1.6; деревня платит 80% цены своего города) и от запаса обычных трав.
- **Травы.** Больница каждый день готовит травы в запас. Деревни получают от своего города обычные, редкие и ценные травы: все деревни города вместе держат 20% его текущего запаса, поровну. Запасы портятся на 5% в день, их тратят горожане и крестьяне.
- **Расход.** Курс героя или защита забирает 1 пучок, курс войск — 0,2 пучка на каждого больного солдата. Запас дробный: травой лечат, пока её хватает на курс (0,9 пучка — четверо солдат, но не герой).
- **Кто платит.** ИИ лечит любые болезни, бесплатного лечения нет: герой платит сам (лорду помогает глава клана), караван — из своей казны, за крестьян платит староста их деревни, за патруль — владелец его поселения.
- **Id трав:** `herb_common`, `herb_rare`, `herb_valuable`, `herb_exceptional`, `herb_legendary`.

**Чтение**

| Вызов | Что возвращает |
|---|---|
| `Hospitals.GetMedicalLevel(settlementId)` | `MedicalLevelInfo`: `MedicalLevel` (с 7.1 всегда 1: докуда доходит лечение госпиталя), `HospitalLevel` 1–3 (0 у деревни), `HospitalBuildingId`, `IsCapital`, `DoctorMedicine` (врач с учётом перка губернатора), `CareQuality` (с 7.1 всегда 1.0), `CareShortOfHerbs` (обычных трав меньше 0,2 — лечения госпиталя здесь нет). |
| `Hospitals.GetHerbs()` | Пять трав (`HerbInfo`): `Id`, `Name`, `Strength` 1–5, `TreatmentQuality`, `CuresUpToLevel` 1–3 (какую тяжесть вылечит курс с этой травой: 2 — тяжесть 4, 3 — чума), `ImmunityBonus`, `ProtectionDays`, базовые цены, `MadeFromHospitalLevel`. |
| `Hospitals.GetHerbStock(settlementId)` | Запас города, замка или деревни (`HerbStockInfo`): `Stock` в пучках, `DailyIncome`, `Normal` (норма, цена там ×1: у города и замка — запас на 10 дней, у деревни — её доля от 20% запаса города), `Limit`, `PriceFactor` (×0.8–×1.75), `ProtectionPrice`. |
| `Diseases.GetProtection(heroId)` | Трава, которая защищает героя сейчас (`ProtectionInfo`: `HerbId`, `ImmunityBonus`, `DaysLeft`), или `null`. |
| `Diseases.GetHeroEffects(heroId)` | Что сейчас отнимают все болезни героя вместе (`DiseaseEffectsInfo`: множители урона, брони, скорости в бою, точности, скорости на карте, мораль, физические навыки). Сила каждой болезни — по её прогрессу (половина на 0%, вся на 100%), стойкие последствия тяжёлых болезней учтены. |

Ещё в старых данных появились новые поля:
- `DiseaseInfo.RequiredMedicalLevel` и `DiseaseInfo.Effects` — эффекты в полную силу;
- у `HeroDiseaseInfo` и `PartyDiseaseInfo`:
  - `RequiredMedicalLevel`;
  - `EffectStrength` 0.5–1;
  - `Course`: `none`, `curing` (лечит), `holding` (только сдерживает) или `aftercare` (долечивание);
  - `CourseDaysLeft`, `CourseHerbId`;
- у отряда ещё `Treated`.

**Запись**

| Вызов | Что делает |
|---|---|
| `Hospitals.AddHerbs(modId, settlementId, herbId, bundles)` | Привозит травы в место (караван, квест травника), до 10000 за раз, можно выше потолка производства. Возвращает новый запас. |
| `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` | Забирает травы (кража, пожар, реквизиция), не ниже нуля. |
| `Hospitals.SetHospitalLevel(modId, settlementId, level)` | Ставит уровень больницы или лазарета 1–3, как будто её отстроили или разрушили. Очки строительства сохраняются. Для деревни — `false`. |
| `Diseases.StartTreatment(modId, heroId, diseaseId, settlementId, herbId = null, payerId = null)` | Начинает курс одной болезни героя в этом месте, как больница. `herbId = null` — лечение госпиталя (обычные травы, ×1.0), иначе трава из запаса; курс берёт пучок своей травы (`false`, если её нет). `payerId` платит обычную цену (`false`, если не хватает денег), `null` — бесплатно. Если трава слабее болезни, курс только сдерживает её. `false`, если курс или долечивание ещё идут. |
| `Diseases.StartTroopTreatment(modId, partyId, diseaseId, settlementId, herbId = null, payerId = null, prisoners = false)` | То же для больных солдат (или пленных) отряда: курс на самую тяжёлую нелеченую волну этой болезни (волны не сливаются, у каждой свой прогресс), 0,2 пучка на каждого больного; `false`, если трав не хватает на всю волну. |
| `Diseases.StopTreatment(modId, heroId, diseaseId = null)` / `StopTroopTreatment(modId, partyId, diseaseId = null, prisoners = false)` | Обрывает курс и долечивание сейчас (любые, не только ваши). Деньги не возвращаются. |
| `Diseases.GiveProtection(modId, heroId, herbId, days = 0)` | Защищает героя травой бесплатно и не из запаса (подарок, зелье вашего мода): её бонус к иммунитету на `days` дней (0 — родной срок травы, не больше 365). Заменяет прежнюю защиту. |
| `Diseases.RemoveProtection(modId, heroId)` | Снимает защиту травой. |

```csharp
// Караван травника привёз в Правенд редкие травы
AIInfluenceApi.Hospitals.AddHerbs("my_mod", "town_V1", "herb_rare", 20);

// Лорда с чумой лечат легендарной травой за его счёт, если трава есть в запасе
var plague = AIInfluenceApi.Diseases.GetHeroDiseases("lord_1_1").FirstOrDefault(d => d.Severity >= 5);
if (plague != null)
    AIInfluenceApi.Diseases.StartTreatment("my_mod", "lord_1_1", plague.DiseaseId, "town_V1", "herb_legendary", payerId: "lord_1_1");
```

---

## ⚔️ Бой: командование войсками (API 6)

В полевых битвах (и в вооружённых стычках в поселениях) лорды командуют войсками через ИИ — настройка «Battle Tactics AI». Раздел `AIInfluenceApi.Battle` даёт сабмоду читать поле боя, слушать приказы, отдавать свои и учить командиров новым приказам.

Всё здесь работает **только внутри такого боя и только из главного потока**. Вне боя чтение возвращает `null` или пустой список, запись — `false`. Включена ли система у игрока: `AIInfluenceApi.Features.BattleTactics`.

Отряд везде называется одинаково: `T<номер команды>F<слот>`, например `T1F2`. Имя не меняется весь бой. Игровой объект по нему: `Mission.Current.Teams.First(t => t.TeamIndex == info.TeamIndex).GetFormation((FormationClass)info.FormationIndex)`.

### Чтение

| Вызов | Что даёт |
|---|---|
| `Battle.Get()` | `BattleInfo`: время, команды, у каждой — командир и отряды |
| `Battle.GetFormation("T1F2")` | Один отряд |
| `Battle.GetCommanders()` | Кто сейчас командует через ИИ, какими отрядами, его последний план |
| `Battle.IsActive` | Идёт ли бой с ИИ-командованием |

`BattleFormationInfo`: `Kind` (infantry, archers…), `Men`, `Lost`, `LostLastMinute`, `Morale`, `Tier`, `X`/`Y`, `Bowshot`, `Movement` (charge, advance, move, hold, fall_back, follow, retreat), `MoveX`/`MoveY`, `TargetId`, `Arrangement`, `CustomOrder`, `HoldingFire`, `Dismounted`, `Combat` (idle, melee, under_ranged, fighting, fleeing), `CaptainId`, `NearestEnemyId`, `NearestEnemyDistance`, `Word` (поручение капитану словами).

`Control` — кто сейчас решает за отряд: `player`, `ai_commander` (лорд войска через ИИ), `ai_captain` (капитан отряда через ИИ), `native` (обычный ИИ игры), `mod` (отряд держит приказ сабмода).

### Приказы

```csharp
// Конницу T1F3 — в атаку на вражеских лучников T0F2; 60 секунд её собственный командир приказ не меняет.
bool ok = AIInfluenceApi.Battle.GiveOrder("my.mod",
    new BattleOrder { Formation = "T1F3", Movement = "charge", Target = "T0F2" },
    out string refusal, holdSeconds: 60);

// Вернуть отряд его командиру (или обычному ИИ игры, если командира нет).
AIInfluenceApi.Battle.ReleaseFormation("my.mod", "T1F3");
```

Слова те же, что у ИИ-командиров: `Movement` — `charge`, `advance`, `move` (нужны `X` и `Y`), `hold`, `fall_back`, `follow`, `retreat`, `auto` (вернуть обычному ИИ игры); `Arrangement` — `line`, `shield_wall`, `loose`, `circle`, `square`, `skein`, `column`, `scatter`; `Form` — `deep`, `wide`, `wider`; `Firing` — `fire_at_will`, `hold_fire`; `Mount` — `mount`, `dismount`. Меняется только то, что задано.

- Приказать можно любому отряду любой команды.
- `holdSeconds` действует на отряд, у которого есть свой ИИ-командир или капитан: столько секунд он приказ не трогает. Отряд без такого командира держит приказ, пока вы его не отпустите.
- Если приказ не исполнен, `GiveOrder` возвращает `false`, а в `refusal` — причина (точка вне поля, нет прохода, отряд уже это делает, запрет другого сабмода).

| Вызов | Что делает | Как забрать |
|---|---|---|
| `GiveOrder(modId, order, out refusal, holdSeconds)` | Приказ отряду | `ReleaseFormation` |
| `TellCaptain(modId, formationId, text, from)` | Поручение капитану словами: он исполняет его сам, пока не получит новое. Нужен отряд с думающим капитаном | `ClearWord` |
| `SubmitPlayerCommand(modId, text)` | Приказ от имени игрока фразой, как Alt+B | — |
| `RequestDecision(modId, heroId, reason)` | Командир думает сейчас, а не в свою очередь; `reason` — что ему сказать («reinforcements have arrived») | — |
| `Shout(modId, heroId, text)` | Герой на поле кричит эти слова: журнал, текст над головой и голос — по тем же правилам слышимости | — |

### Что говорят командирам

| Вызов | Куда идёт | Как убрать |
|---|---|---|
| `SetRules(modId, text)` | Правила боя для всех ИИ-командиров (по-английски, без ограничения длины), после файла правил игрока | `SetRules(modId, null)` |
| `SetCommanderNote(modId, heroId, text)` | Заметка одному командиру или капитану, видна ему при каждом решении (без ограничения длины) | `SetCommanderNote(modId, heroId, null)` |

Правила стоят в постоянной части промпта командира: меняйте их редко, каждое изменение заставляет командиров перечитать её целиком. Заметки стоят в меняющейся части и ничего не ломают.

### Кто командует

| Вызов | Что делает | Как вернуть |
|---|---|---|
| `SetTeamAiCommand(modId, teamIndex, false)` | Выключает ИИ-командование у команды: отряды ведёт обычный ИИ игры, запросов нет | тот же вызов с `true` |
| `SetHeroAiCommand(modId, heroId, false)` | То же для одного героя, командира или капитана | тот же вызов с `true` |
| `SetCommander(modId, teamIndex, heroId)` | Назначает командира команды (герой жив и на поле в этой команде) | `SetCommander(modId, teamIndex, null)` |

Всё это действует до конца боя. Команду игрока, которой он командует сам, отобрать нельзя.

### Свои приказы

Сабмод может научить командиров новому приказу — манёвру, строю или чему угодно ещё. Приказ попадает в список рядом со встроенными, ИИ-командир выбирает его сам, когда считает нужным, а исполняет его ваш код. Им же может пользоваться игрок, когда командует словами.

```csharp
AIInfluenceApi.Battle.RegisterOrder("my.mod", new BattleCustomOrder
{
    Name = "feigned_retreat",
    Kind = BattleOrderKind.Movement,
    Description = "Riders turn and run as if beaten, then wheel round and charge those who chase them. Worth it against infantry that leaves its line to pursue.",
    Argument = "metres to run before turning",          // необязательно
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

| `Kind` | Как пишет ИИ | Для чего |
|---|---|---|
| `Movement` | `"movement": "feigned_retreat"` | Способ двигаться или драться; заменяет текущий приказ движения |
| `Arrangement` | `"arrangement": "tortoise"` | Форма строя |
| `Extra` | `"special": "war_cry"` | Всё остальное, вместе с обычными полями |

- Имя: строчные латинские буквы, цифры и `_`, от 2 до 40 знаков, не совпадает со встроенными приказами и с приказами других сабмодов.
- `Description` обязательно: только из него модель узнаёт, что делает приказ и когда он уместен. Пишите по-английски, одно-два предложения.
- В `Execute` приходят `FormationId`, `TeamIndex`, `FormationIndex`, `CommanderId`, `Argument`, а также `TargetId` и `X`/`Y`, если командир их указал.
- Верните `true`, когда отряд принял приказ. Чтобы отказать, верните `false` и заполните `Refusal`: ИИ-командир узнает причину и решит заново.
- Войска двигаете вы сами. Если манёвр длится, ведите его в своём `MissionBehavior`; пока идёт приказ вида `Movement`, отряд в сводке командира значится как «carrying out "feigned_retreat"», а `BattleFormationInfo.CustomOrder` хранит его имя. Запись снимается следующим приказом движения.
- Убрать приказ: `UnregisterOrder(modId, name)`.

### События боя

Подписка: `AIInfluenceApi.Battle.<Событие> += ...`. Все приходят в главном потоке.

| Событие | Когда |
|---|---|
| `Started` / `Ended` | Бой с ИИ-командованием начался / закончился |
| `OrderChecking` | Приказ вот-вот исполнится (ИИ-командира, игрока словами или сабмода). `Cancel = true` останавливает его, `CancelReason` командир узнает |
| `OrderGiven` | Приказ исполнен; в `Order` только то, что действительно изменилось |
| `ShoutChecking` | Командир собирается крикнуть: `Text` можно заменить, `Cancel = true` — промолчит |
| `CommanderShouted` | Командир крикнул; `PlayerNear` — слышал ли игрок |
| `CommanderChanged` | Командир команды сменился |
| `WordGiven` | Капитан получил поручение словами (от игрока, ИИ-командира или сабмода) |
| `PlayerCommanded` | Игрок отдал приказ словами (до того как ИИ превратил его в приказы) |

```csharp
// Король запретил отступать: никто не уйдёт с поля.
AIInfluenceApi.Battle.OrderChecking += info =>
{
    if (info.Order.Movement == "retreat") { info.Cancel = true; info.CancelReason = "the king forbade retreat"; }
};
```

## 👶 Рождения и отцовство (API 6)

Раздел `AIInfluenceApi.Family`. Всё в главном потоке; игрок в id — `main_hero`.

**Как это устроено в AI Influence.** Данные игры — это то, что знают люди. Правду мод хранит отдельно и показывает только матери.

- **Замужняя родила не от мужа** — отцом в игре записан муж, ребёнок живёт в их клане. Настоящего отца знает только мать.
- **Незамужняя (у неё есть клан)** — отца в игре у ребёнка нет, ребёнок живёт в клане матери. Отец появится, когда его назовут: словом матери и согласием мужчины, передачей ему ребёнка или браком с матерью.
- **Кто может быть отцом.** Мод ведёт журнал близости. Мужчина, бывший с женщиной в пределах `ConceptionWindowDays` от дня зачатия, узнаёт о родах как близкий ей человек и знает, что ребёнок может быть его. Только такого мужчину (или настоящего отца) NPC назовёт отцом сам.
- **Ребёнок в игре умирает только мертворождённым**: героя нет. У таких родов отца тоже можно назвать, пока жива запись о них (21 день).

### Чтение

| Вызов | Что возвращает |
|---|---|
| `Family.GetParentage(childId)` | `ParentageInfo`: `MotherId`, `FatherId` (отец для людей; `null` — не назван), `RealFatherId` (отец, которого знает только мать, если он другой), `MaybeFatherIds` (кого можно назвать отцом), `ClanId`, `IsAlive`, `IsMinor` |
| `Family.GetRecentBirths()` | Роды за 21 день и вести «назван отец» (`IsNaming`), новые первыми: `BirthInfo` с `MotherId`, `FatherId`, `RealFatherId`, `MaybeFatherIds`, `ChildIds`, `Stillborn`, `DaysAgo`, `SettlementId` |
| `Family.GetChildrenWithoutFather(motherId)` | Живые дети этой матери, у которых отец перед людьми не назван |
| `Family.GetIntimacies(womanId)` | Журнал «кто был с этой женщиной и когда» (`IntimacyRecord`: `ManId`, `DaysAgo`); хранится примерно срок беременности |
| `Family.ConceptionWindowDays` | Сколько дней в обе стороны от зачатия мужчина может считать ребёнка своим (3 при обычных 36 днях беременности) |

### Запись

| Вызов | Что делает | Как убрать |
|---|---|---|
| `Family.NoteIntimacy(modId, womanId, manId, daysAgo = 0)` | Пишет близость в журнал: для сабмода со своей близостью (например, между двумя NPC). Беременности не создаёт | `Family.ForgetIntimacy(modId, womanId, manId)` — возвращает, сколько записей убрано |
| `Family.NameFather(modId, childId, manId)` | Называет мужчину отцом перед людьми: он записан отцом в игре, ребёнок остаётся жить, где жил. Сабмод может назвать любого живого взрослого мужчину; если это не настоящий отец, настоящий остаётся у матери. `false`, если отец уже назван | `Family.UnnameFather(modId, childId)` |
| `Family.UnnameFather(modId, childId)` | Отец снова не известен людям; тот, кто был записан, остаётся настоящим отцом, известным матери. `false` для ребёнка мужа матери | `Family.NameFather` |
| `Family.SetRealFather(modId, childId, manId)` | Задаёт отца, которого знает только мать. Того, что знают люди, не меняет | Тот же вызов с `null` |
| `Family.AddMaybeFather(modId, childId, manId)` | Добавляет мужчину к тем, кого можно назвать отцом ребёнка без отца | `Family.RemoveMaybeFather(modId, childId, manId)` |
| `Family.HandOver(modId, childId, toParentId)` | Переводит малолетнего ребёнка в клан другого родителя по тем же правилам, что и в разговоре: они мать и отец, не женаты, ребёнок живёт в клане отдающего. Если отец не был назван, он назван этим | Передать обратно |

### События

Подписка: `AIInfluenceApi.Family.Events.<Событие> += ...`.

| Событие | Когда |
|---|---|
| `PaternityDeciding` (`BirthDecision`) | Игра только что родила ребёнка (или мертворождённого), мод ещё ничего не менял. В `Handling` стоит то, что мод собирается сделать: `Vanilla`, `HusbandAsFather` или `MotherAlone`. Поставьте `Vanilla`, чтобы оставить отца и клан, как решила игра. Весть о родах записывается в любом случае |
| `ChildBorn` (`BirthInfo`) | Роды записаны: кто отец для людей, кто на самом деле, кто может считать ребёнка своим |
| `FatherNamed` (`FatherNamedInfo`) | Отец назван перед людьми. `By`: `Word` (слово матери и согласие мужчины), `HandOver`, `Marriage`, `Mod`. У мертворождённого `ChildId` = `null`, `Stillborn` = `true` |
| `ChildHandedOver` (`ChildHandOverInfo`) | Ребёнок перешёл к другому родителю: `FromId`, `ToId`, `FatherNamed` |

```csharp
// У сабмода свои правила для внебрачных детей: оставить отца и клан, как решила игра.
AIInfluenceApi.Family.Events.PaternityDeciding += birth =>
{
    if (birth.Handling == PaternityHandling.MotherAlone)
        birth.Handling = PaternityHandling.Vanilla;
};

// Своя близость между двумя NPC: пусть потом он знает, что ребёнок может быть его.
AIInfluenceApi.Family.NoteIntimacy("my_mod", womanId, manId);
```

## 🌍 ИИ действует в мире (API 8)

Раздел `AIInfluenceApi.Embodiment`. Всё в главном потоке; игрок в id — `main_hero`.

> **Ранняя версия.** Система новая (AI Influence 8.0) и будет меняться. Названия умений и их поля не зашивайте в код — читайте их из `Embodiment.GetCapabilities()`.

**Как это устроено в AI Influence.** Текст задания, события мира или заявления правителя читает отдельный запрос к ИИ и решает, что из сказанного появится в игре. Получается **постановка** (staging) — одна запись на один текст:

- **Существующее** (`Beings`) — о ком и о чём речь. Либо настоящее из игры (герой, клан, королевство, поселение, логово, отряд), либо созданное по описанию: отряд на карте, вещь в сцене, человек, отмеченные жители сцены.
- **Дела** (`Runs`, слой `does`) — что существующее делает: едет, патрулирует, везёт груз, собирает армию.
- **Наблюдения** (`Runs`, слой `watch`) — что игра должна заметить: отряд разбит, вещь подобрана, товар продан, пленник на свободе. Сбывшееся наблюдение — это «шаг сделан».
- **Факты** (`Facts`) — что уже случилось, строками от кода. По ним дальше пишутся события и заявления и говорят персонажи.

Постановка живёт, пока в ней что-то идёт, потом сворачивается: настоящие лорды возвращаются к своим делам, созданные отряды уходят в гарнизон, вещи убираются из сцен. Факты остаются в записи.

**Чего система не делает никогда** — и ваша постановка тоже: не объявляет войну и мир, не меняет достаток, еду и верность поселений, не назначает исход боя, плена или смерти. Исход приходит только от игры.

Включена ли система: `Features.WorldActions` (события мира, заявления и постановки сабмодов) и `Features.AdvancedQuests` (задания).

### Чтение

| Вызов | Что возвращает |
|---|---|
| `Embodiment.GetActive()` | Постановки, которые идут или сворачиваются, старые первыми (`StagingInfo`) |
| `Embodiment.GetAll()` | Вся запись, с оконченными: их факты хранятся |
| `Embodiment.Get(stagingId)` | Одна постановка по id (`stage_12`), идущая или оконченная |
| `Embodiment.GetBySource(source)` | Идущие постановки одного источника: `quest:<id задания>`, `event:<id события>`, ваш `mod:<modId>:<key>`. У одного источника их может быть несколько: задание читается заново при каждом обновлении |
| `Embodiment.GetOwn(modId, key = null)` | Идущие постановки вашего сабмода; с ключом — только под этим ключом |
| `Embodiment.GetFor(gameId)` | Идущие постановки, где участвует этот герой, отряд, поселение, клан или королевство |
| `Embodiment.IsCreatedParty(partyId)` | Отряд создан постановкой и ещё при деле |
| `Embodiment.IsLedParty(partyId)` | Отряд (настоящего лорда или созданный) прямо сейчас ведёт постановка: его приказы не его собственные. Не трогайте его ИИ или сначала отмените постановку |
| `Embodiment.GetCapabilities()` | Всё, что движок умеет исполнить (`does`) и заметить (`watch`), с полями и описаниями — тот же список, что получает ИИ |
| `Embodiment.SourceOf(modId, key = null)` | Источник ваших постановок: `mod:<modId>` или `mod:<modId>:<key>` |

`StagingInfo`: `Id`, `Source`, `SourceKind` (`quest`, `event`, `statement`, `mod`), `SourceId` (id задания или события; у сабмода — ключ), `ModId`, `Key`, `AuthorId`, `What`, `Words` (сам текст), `Beings`, `Runs`, `Facts`, `CreatedDay`, `Closing`, `Done`, `Description` (постановка одной английской строкой — так о ней сказано событиям, заявлениям и персонажам). Это снимок: после получения он не меняется.

`StagedBeingInfo`: `Ref` (короткое имя внутри постановки), `Kind` (`StagedBeingKinds`), `GameId` (id в игре; у клана с несколькими отрядами — через запятую; у вещи и жителей — `null`), `Created` (создано постановкой или настоящее), `Name`, `Count`, `SettlementId` и `Inside` (где лежит вещь или стоят жители), `GoodsItemId` (каким товаром игры вещь станет в руках игрока), `Gone`.

`StagedRunInfo`: `Layer` (`does` / `watch`), `Name` (имя умения), `Who` (`Ref` существующего), `Label` (метка наблюдения), `State` (`waiting`, `running`, `done`, `failed`), `FailReason`, `Fields` (поля записи текстом), `Target` и `Progress` (у наблюдения: сколько единиц ждёт и сколько сделано — штук вещи, монет, людей; у простого наблюдения 1).

### Запрет и отмена

| Вызов | Что делает |
|---|---|
| `Embodiment.Events.Checking` (`StagingCheck`) | Постановка вот-вот будет принята — мода или сабмода; ещё ничего не создано. `check.Refuse("причина")` останавливает её целиком: задание, событие или заявление остаётся просто словами |
| `Embodiment.Cancel(modId, stagingId)` | Сворачивает любую постановку: дела останавливаются, лорды возвращаются к своим делам, созданные отряды уходят домой, вещи убираются. Записанные факты остаются. Задание или событие, чью постановку вы отменили, продолжается как обычный текст |
| `Embodiment.CancelOwn(modId, key = null)` | Сворачивает постановки вашего сабмода; возвращает, сколько |

### Своя постановка

Два входа. Оба работают, пока включена настройка «ИИ действует в мире»; выключат её позже — постановка свернётся, как любая другая.

**Готовая, без ИИ** — `Embodiment.Stage(modId, draft)`. Вы сами называете, кто существует, что делает и за чем следить. Движок проверяет черновик так же, как постановку ИИ: настоящее находит, остальное создаёт, а чего исполнить не может — отбрасывает с причиной. Возвращает `StagingResult`: `Id` и `Accepted`, `Problems` (что отброшено и почему; постановка может быть принята частично), `Pending` (в черновике новый человек, ему сначала пишет характер ИИ — итог придёт событием `Accepted` или `NotStaged`).

```csharp
// Шайка у города, которая нападает на караваны; мешки зерна на площади, которые игрок должен забрать.
var draft = new StagingDraft
{
    Key = "grain_trouble",
    What = "Trouble with grain, set up by the mod My Mod",
    Words = "Разбойники стерегут дорогу, а зерно лежит на площади без присмотра.",
};
draft.Beings.Add(new BeingDraft { Ref = "town", Kind = StagedBeingKinds.Settlement, Real = "town_V1" });
draft.Beings.Add(new BeingDraft { Ref = "gang", Kind = StagedBeingKinds.Party, Looks = "bandits, ragged robbers",
    Name = "Шайка у дороги", Count = 25, Of = "bandits", Where = "town" });
draft.Beings.Add(new BeingDraft { Ref = "sacks", Kind = StagedBeingKinds.Thing, Looks = "sack, grain",
    Name = "Мешок зерна", Count = 3, Where = "town", Inside = "center", Goods = "grain" });

draft.Does.Add(new RunDraft("gang", "prey_on").With("at", "town").With("whom", "caravans").With("until", "gang_gone"));
draft.Watch.Add(new RunDraft("gang", "destroyed", "gang_gone"));
draft.Watch.Add(new RunDraft("sacks", "taken", "grain_taken"));

StagingResult result = AIInfluenceApi.Embodiment.Stage("my_mod", draft);
foreach (string problem in result.Problems)
    Log(problem);

// Шаг сделан — без опроса состояния.
AIInfluenceApi.Embodiment.Events.RunEnded += e =>
{
    if (e.Staging.ModId == "my_mod" && e.Run.Label == "grain_taken" && e.Run.State == StagedRunStates.Done)
        GiveReward();
};
```

Правила черновика:

- `Real` — настоящее из игры; тогда остальные поля не нужны. Без `Real` движок создаёт: `party`, `thing`, `person`, `resident`. Поселение, клан и королевство создать нельзя.
- Слова в `Looks`, `Goods`, `Carries` — простой английский: по ним движок ищет в каталогах самой игры (вид отряда, модель вещи, товар). Сначала самое говорящее слово.
- Отряд стороны, у которой есть свои лорды (`Of` — id клана), исполняет настоящий свободный лорд; новый отряд поднимается, только когда такого нет.
- Вещь, названная мерой товара (`Goods`), в руках игрока становится этим товаром игры. В сцене берётся настоящий предмет, если такой там уже стоит.
- `Commands = true` (нужен `AuthorId`): автор распоряжается своими людьми, как правитель в заявлении. Тогда двигать можно только его людей.
- Имена умений и полей — из `GetCapabilities()`. Поле, которое называет существующее, принимает `Ref` из этого же черновика или настоящий id. У любого дела могут быть ещё `days` (кончится через столько дней) и `until` (метка наблюдения: кончится, когда оно сбудется). В `whom` идут `caravans`, `villagers`, `bandits`, `lords`, `main_hero`, id клана или королевства либо `Ref`.
- О вашей постановке знают события мира, заявления и её участники: они читают `What`, `Words` и факты.

**Текстом, через ИИ** — `Embodiment.StageText(modId, key, text, authorId = null, what = null, commands = false, knownIds = null)`. Текст на любом языке идёт тем же путём, что событие мира: ИИ решает, что из него появится в игре. Стоит один короткий запрос (два, если в тексте есть имена, которых нет в `knownIds`). `true` — текст принят в работу; чем кончилось — событием `Accepted` или `NotStaged` с вашим источником.

```csharp
AIInfluenceApi.Embodiment.StageText("my_mod", "rumour_17",
    "Говорят, у Савента объявилась шайка и грабит обозы с зерном.",
    what: "A rumour spread by the mod My Mod", knownIds: new[] { "village_V3_2" });
```

**Свой факт** — `Embodiment.AddFact(modId, stagingId, text)`: одна строка о том, что действительно случилось. По фактам потом говорят персонажи и пишутся события, поэтому не пишите туда планы и догадки. Убрать: `Embodiment.RemoveFact(modId, stagingId, text)`.

| Добавили | Как убрать |
|---|---|
| `Embodiment.Stage`, `Embodiment.StageText` | `Embodiment.Cancel(modId, stagingId)` или `Embodiment.CancelOwn(modId, key)` |
| `Embodiment.AddFact` | `Embodiment.RemoveFact(modId, stagingId, text)` |

### События

Подписка: `AIInfluenceApi.Embodiment.Events.<Событие> += ...`.

| Событие | Когда |
|---|---|
| `Checking` (`StagingCheck`) | Перед приёмом постановки; можно запретить (см. выше). `Staging.Id` ещё `null`, id создаваемого ещё не известны |
| `Accepted` (`StagingInfo`) | Постановка принята: существующее есть, дела в очереди, наблюдения стоят |
| `NotStaged` (`StagingRefusal`) | Текст прочитан, и из него ничего не вышло: ставить нечего, движок всё отбросил, запретил сабмод или запрос к ИИ не удался. `Reasons` — причины по-английски (может быть пусто) |
| `FactRecorded` (`StagingFactInfo`) | Записан факт: что-то действительно случилось в игре |
| `RunEnded` (`StagingRunEvent`) | Запись кончилась: наблюдение сбылось или дело исполнено (`done`), либо сорвалось (`failed`, причина в `FailReason`). Записи, оборванные концом постановки, по одной не объявляются — приходит `Closed` |
| `Closed` (`StagingInfo`) | Постановка начала сворачиваться: сама, с концом своего задания или события, по настройке или через `Cancel` |
| `Noticed` (`WorldNotice`) | Игра сообщила о случившемся — следит за этим какая-нибудь постановка или нет |

`WorldNotice` — тот же поток сообщений игры, по которому работают наблюдения, собранный в одном месте: `Kind` (`WorldNoticeKinds`), `HeroId`, `PartyId`, `SettlementId`, `ItemId`, `Amount`, `What`, `Text`.

| `Kind` | Что случилось |
|---|---|
| `sold`, `bought` | Игрок продал или купил товар на рынке поселения (`ItemId`, `Amount`, `SettlementId`) |
| `given`, `received` | Игрок отдал или получил золото (`ItemId` = `null`) или товар: герою, отряду, поселению, жителю |
| `prisoners_handed`, `recruited` | Игрок сдал пленных или нанял людей в поселении (`Amount`) |
| `tournament_won`, `entered` | Игрок выиграл турнир; вошёл в поселение |
| `captured`, `freed`, `died` | Герой взят в плен, вышел на свободу (как — в `Text`), умер |
| `built`, `cleared` | В городе достроено здание (`What`); логово разбойников вычищено |
| `talked`, `settled` | Игрок поговорил с жителем, отмеченным делом; собеседник сделал то, чего от него ждало дело |

```csharp
// Свои правила: не давать ИИ выводить отряды на карту в моей особой области.
AIInfluenceApi.Embodiment.Events.Checking += check =>
{
    if (check.Staging.Beings.Any(b => b.Kind == StagedBeingKinds.Settlement && MyRegion.Contains(b.GameId)))
        check.Refuse("this region is run by My Mod");
};

// Что игрок продал и где — без подписки на события самой игры.
AIInfluenceApi.Embodiment.Events.Noticed += n =>
{
    if (n.Kind == WorldNoticeKinds.Sold)
        MyTradeLog.Add(n.SettlementId, n.ItemId, n.Amount);
};
```

---

## 🔔 События

Обработчики вызываются в главном потоке (кроме `ReplyReceived` и `DiplomacyChecking`, см. ниже). Исключение в одном обработчике не мешает другим и самому моду (оно пишется в лог, первые 3 раза).

| Событие | Когда |
|---|---|
| `Events.NpcSpoke` (`NpcLine`) | Реплика NPC прозвучала: окно диалога или кружок в сцене (в том числе разговор NPC между собой). |
| `Events.PlayerSpoke` (`PlayerLine`) | Игрок сказал что-то NPC в окне или в кружке. |
| `Events.WorldEventAdded` (`WorldEventInfo`) | Добавлено мировое событие (самим модом или сабмодом). |
| `Events.ReplyReceived` (`NpcReply`) **(API 2)** | Ответ модели получен, действия ещё не разобраны; список команд можно править. **Не главный поток.** |
| `Events.NpcLineApplied` (`NpcLine`) **(API 2)** | Последствия реплики применены: отношения, переводы, решения, встроенные действия и действия сабмодов. |
| `Events.IntimacyHappened` (`IntimacyInfo`) **(API 2)** | Близость игрока с NPC состоялась, исход с зачатием уже решён (романтика записана). Близость двух NPC между собой этого события не даёт — свою пишите в журнал `Family.NoteIntimacy`. В окне диалога приходит после действий сабмодов этой реплики и до `NpcLineApplied`. |
| `Events.MarriageHappened` (`MarriageInfo`) **(API 2)** | AI Influence поженил двух героев. |
| `Events.RequestStarted` / `Events.RequestFinished` (`AiRequestInfo`) **(API 2)** | Текстовый запрос к ИИ ушёл / закончился: реплики, события мира, заявления, письма, приговоры и прочее. |
| `Events.HeroDied` (`DeathInfo`) **(API 2)** | Герой умер. |
| `Events.BecameHero` (`PromotionInfo`) **(API 2)** | Житель или солдат стал героем: его id сменился с `scene_agent_N` на id героя. |
| `Events.StatementMade` (`KingdomStatementInfo`) **(API 2)** | Правитель сделал заявление. |
| `Events.DiplomacyChecking` (`DiplomacyActionInfo`) **(API 2)** | ИИ правителя вот-вот совершит дипломатическое действие; `Cancel = true` — остановить. **Может быть не главный поток**: решайте по своим данным. |
| `Events.DiplomacyTaken` (`DiplomacyActionInfo`) **(API 2)** | ИИ правителя совершил дипломатическое действие. |
| `Events.LawsChanged` (`LawChangeInfo`) **(API 2)** | ИИ правителя изменил законы королевства. |
| `Events.LetterDelivered` (`LetterInfo`) **(API 2)** | Письмо NPC дошло до игрока. |
| `Events.DiseaseAppeared` (`DiseaseInfo`) **(API 2)** | Появилась болезнь; `Origin`: `event` (вспышка из мирового события), `seasonal`, `spread` (перенос в новое место), `mod`. |
| `Events.HeroFellIll` / `Events.HeroRecovered` (`HeroDiseaseChange`) **(API 2)** | Герой заболел / выздоровел. Смерть от болезни приходит как `HeroDied` с `Kind = "Disease"`. |
| `Events.QuarantineChanged` (`QuarantineInfo`) **(API 2)** | Карантин поставлен, снят или истёк (`Quarantined`, `EndDay`). |
| `Events.HerbsBought` (`HerbPurchaseInfo`) **(API 4)** | Кто-то купил травы: игрок или герой ИИ — лорд, нотабль, староста за своих крестьян (`ByAi`), для защиты или курса (`Purpose`: `protection`/`treatment`), где, какие, сколько пучков (для войск округлено вверх) и за сколько, кого лечат (`PatientId`). Покупка каравана из его казны события не даёт: у неё нет героя. |
| `Events.TreatmentStarted` (`TreatmentStartInfo`) **(API 4)** | Начался курс: герой или войска/пленные отряда, где, уход или трава, лечит или только сдерживает (`HoldsOnly`), дней, цена, кто начал (`Origin`: `player`, `ai`, `mod`). |
| `Events.HospitalLevelChanged` (`HospitalLevelInfo`) **(API 4)** | Больница или лазарет сменили уровень: достроили, повредили в осаде, мод поставил. |
| `Events.HerbsRanOut` (`HerbShortageInfo`) **(API 4)** | В месте кончилась трава: осталось меньше 0,2 пучка, не хватит даже на одного солдата. Для обычных трав (`Strength` 1) это значит, что лечения госпиталя там нет, пока не придут новые. |

`NpcLine`: `SpeakerId` (id героя; у жителя — `scene_agent_N`), `SpeakerName`, `SpeakerIsHero`, `Text`, `AddressedId`, `ListenerHeroIds`, `Place` (`DialogueWindow` / `SceneCircle`), `PlayerPresent`, `SettlementId`, `Actions` (принятые действия реплики как команды, например `attack:main_hero`, включая `mod:`).

`PlayerLine`: `Text`, `AddressedId`, `ListenerHeroIds`, `Place`, `SettlementId`.

`IntimacyInfo`: `NpcId`, `PartnerId` (игрок — `main_hero`), `Conceived` (началась ли беременность), `MotherId`, `FatherId` (`null` у однополой пары), `SettlementId` (где сейчас игрок; `null` на карте), **(API 6)** `Id` (свой у каждой близости, в том числе у двух одной пары за день; одинаковый во всех обработчиках), `Day` (время кампании в днях, с дробью).

`MarriageInfo`: `FirstId`, `SecondId`, `PlayerInvolved`.

`AiRequestInfo`: `Id` (одинаковый в начале и в конце), `Kind` (`dialogue` — реплика разговора, иначе имя задачи: `dynamic_event_generation`, `npc_letter_response`, `settlement_verdict`…; `raw` — без имени), `Subject` (у `dialogue` — имя говорящего), `Success`, `Seconds`, `ReplyText` (сырой ответ модели; только в `RequestFinished` и только при успехе). Сам промпт не отдаётся. Запросы картинок, видео и речи сюда не входят.

`DeathInfo`: `HeroId`, `Kind` (`OldAge`, `Childbirth`, `Disease`, `Battle`, `Execution`, `Murder`, `Roleplay`…), `KillerId` (убийца, как его знают люди; тайный убийца не раскрывается), `SettlementId`, `WasRuler`, `CampaignDay`.

`PromotionInfo`: `OldId`, `HeroId`, `Name`, `SettlementId`.

`DiplomacyActionInfo`: `Action` (`DeclareWar`, `ProposePeace`, `AcceptPeace`, `ProposeAlliance`, `DemandTribute`, `ExpelClan`, `GrantFief`…), `KingdomId`, `TargetKingdomId`, `TargetClanId`, `SettlementId`, `Reason`, `Cancel`.

`LawChangeInfo`: `KingdomId`, `Changes` (`Kind`, `LawId`, `Name`). `LetterInfo`: `FromId`, `Text`.

**Порядок событий одной реплики.** `RequestStarted` → `RequestFinished` → `ReplyReceived` → `NpcSpoke` → `NpcLineApplied`. В окне диалога `NpcSpoke` приходит **до** последствий реплики, а `NpcLineApplied` — после них. Свадьба и бой, которые начинаются при закрытии окна, происходят ещё позже: для свадьбы есть `MarriageHappened`. В кружках `NpcSpoke` и `NpcLineApplied` идут подряд, оба после последствий.

Таймер ожидания ответа: запускайте по `RequestStarted`, останавливайте по `RequestFinished` с тем же `Id`.

---

## ⚠️ Правила

- **`modId`** — 1–60 символов: латиница, цифры, `_ . -`. Один и тот же во всех вызовах вашего мода. `AIInfluenceApi.UnregisterAll(modId)` снимает всё ваше (правила, функции, действия, очередь, данные мира, поиск id, запрет писем), кроме подписок на события.
- **Регистрировать можно в любой момент**, в том числе в `OnSubModuleLoad` — до кампании. Данные (`Npcs`, `World`, `Scene`) — только при запущенной кампании. Регистрации живут всю игровую сессию; повторная регистрация того же имени заменяет старую.
- **События — обычные C# `event`.** Подписывайтесь один раз (например, в `OnSubModuleLoad`). Если `+=` стоит в `OnSessionLaunched`, после второй загрузки кампании обработчик вызовется дважды; `UnregisterAll` подписки не снимает.
- **Действия предлагаются в двух видах разговора:** `Conversation` (игрок участвует) и `Background` (NPC говорят между собой в сцене, игрока рядом нет). Действие, которое касается игрока, проверяет в `IsAvailable` `turn.PlayerPresent`. В письмах и заочных беседах действий нет; заметки и обстановка хода идут во все виды (смотрите `turn.Kind`).
- **Не кладите `AIInfluence.Modding.dll` в папку своего мода** — только ссылка при сборке (`Private = false`). Вторая загруженная копия — своё пустое хранилище: ничего не дойдёт до промпта, без ошибок.
- **Функции промпта** (`RegisterCharacterNotes`, `RegisterTurnContext`, `IsAvailable`) и **поиск id** могут вызываться не из главного потока. Только чтение, быстро, без изменения игры. Исключение в них — текст просто не добавится, запись в лог.
- **Текст промпта пишите по-английски**, как весь промпт AI Influence: ИИ отвечает на языке игры сам.
- **Переводы строк** приводятся к `\n`. Текст промпта (правила мира, заметки о персонаже, обстановка хода, правила и заметки боя) не обрезается, как и короткие поля (описания, причины, местные новости и т. п.): длина текста нигде не ограничена. Пишите коротко — длинный текст стоит игроку времени и денег.
- В логе мода (`logs/mod_log.txt`) всё, что связано с API, помечено `[MOD_API]`.

---

## 🧪 Быстрая проверка в игре

1. Зарегистрируйте правило мира и запустите кампанию.
2. Спросите любого NPC о том, что сказано в правиле, — он должен знать это как часть мира.
3. Подпишитесь на `Events.NpcSpoke` и выведите `line.Text` через `InformationManager.DisplayMessage` — сообщение придёт с каждой репликой.

---

## 📜 История изменений API

Новое сверху. Номер в скобках — `AIInfluenceApi.Version`.

**API 9** · Квесты, события прогресса, управление участниками, движением и грузом. Добавлена проверка версии во время выполнения.

**AI Influence 8.0.1 (API 8)**
- «ИИ действует в мире» — раздел `AIInfluenceApi.Embodiment` (ранняя версия): чтение постановок, события (`Accepted`, `NotStaged`, `FactRecorded`, `RunEnded`, `Closed`), сообщения игры одним потоком (`Noticed`), запрет (`Checking`) и отмена (`Cancel`), своя постановка готовым черновиком (`Stage`) или текстом через ИИ (`StageText`), свои факты.
- `Features.WorldActions`, `Features.AdvancedQuests`.

**AI Influence 7.1.4 (API 7)**
- Версия API не изменилась. Сняты все ограничения длины текста в API. Предел 300 символов на команду (`Actions.QueueForNextReply` и итоговый список команд ответа после `ReplyReceived`): раньше длинная команда (например, с длинной причиной `reason`) молча выбрасывалась целиком. Больше не обрезаются заметки в истории, описание героя, письма, причины встреч, настроение, местные новости и события, болезни, реплики и действия игрока в сцене, слова командиру и причины в бою, описания действий и приказов. `Actions.Register` больше не бросает исключение из-за длинных `Description`/`Usage`, `World.SetDefaultData` — из-за данных длиннее 200000 символов. Форматы имён и `modId` не менялись.

**AI Influence 7.1.3 (API 7)**
- `Npcs.Initialize(modId, heroId)` — завести герою данные AI Influence, когда это нужно сабмоду, не дожидаясь, пока он окажется рядом с игроком.

**AI Influence 7.1.2 (API 6)**
- Версия API не изменилась (по-прежнему `6`): новых методов нет, поменялось только поведение существующих.
- Сняты ограничения длины с текста промпта сабмодов: `Prompt.SetWorldRules` (было 3000 знаков), `Prompt.RegisterCharacterNotes` и `Prompt.RegisterTurnContext` (было 1500), `Battle.SetRules` (было 3000) и `Battle.SetCommanderNote` (было 1500). Текст больше не обрезается. Правила мира получает каждый NPC в каждом запросе — длинный текст стоит игроку времени и денег, пишите коротко.
- Лимиты коротких полей (описания, причины, местные новости, описание героя, письма и т. п.) не менялись.

**AI Influence 7.1.1 (API 6)**
- Бой: командование войсками — раздел `AIInfluenceApi.Battle`.
- Рождения и отцовство.
- `Npcs.RequestMeeting` с причиной отказа (`MeetingRefusal`), `Npcs.HideDialogStats`.
- `IntimacyInfo`: `Id` и `Day`.

**AI Influence 7.1.0 (API 5)**
- Убрано `NpcBond.Escalation`: эскалации в моде больше нет.
- Действия сабмодов модель выбирает в поле `mod` анкеты `deeds`.

**AI Influence 7.0.5 (API 4)**
- Больницы, травы и лечение: `Hospitals`, курсы и защита в `Diseases`.
- События `HerbsBought`, `TreatmentStarted`, `HospitalLevelChanged`, `HerbsRanOut`.

**AI Influence 7.0.3 (API 3)**
- Письма: `Npcs.SetAllowsLetters`, `Npcs.BlockLetters`, `NpcKnowledge.AllowsLetters`.

**API 2**
- Всё, что помечено в тексте **(API 2)**: отношения и настроение, запись доверия, романтики и описания героя, встречи и письма от героя, мировые события и местные новости, данные мира для конверсий, сцена, болезни, правка действий ответа, большинство событий.
- Заметки о персонаже перенесены после истории разговора: они больше не трогают кэш.

**API 1 (AI Influence 7.0)**
- Первая версия: чтение данных NPC и мира, правила мира, заметки о персонаже, обстановка хода, свои действия, события реплик.


## Сигнатуры и типы данных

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
