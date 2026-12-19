# 🧩 AI Influence · API 9

[Русский](MODDING_API.md) · [English](MODDING_API_EN.md) · [简体中文](MODDING_API_ZH.md) · [Deutsch](MODDING_API_DE.md) · [Français](MODDING_API_FR.md) · [Italiano](MODDING_API_IT.md) · [Español](MODDING_API_ES.md) · [Português do Brasil](MODDING_API_PT.md) · [日本語](MODDING_API_JA.md) · [한국어](MODDING_API_KO.md) · [Türkçe](MODDING_API_TR.md) · [Polski](MODDING_API_PL.md) · [Українська](MODDING_API_UK.md) · [Nederlands](MODDING_API_NL.md) · [العربية](MODDING_API_AR.md) · [हिन्दी](MODDING_API_HI.md) · [Bahasa Indonesia](MODDING_API_ID.md) · [Tiếng Việt](MODDING_API_VI.md) · [ไทย](MODDING_API_TH.md) · [繁體中文](MODDING_API_ZH_TW.md)


AI Influence API를 통해 다른 모드가 NPC의 성격, 기억, 관계, 세계에 대한 지식, 사건과 대사를 읽을 수 있습니다. 하위 모드는 세계 규칙, 인물 정보, 상황과 행동을 추가하거나 응답에 포함된 행동을 수정할 수 있습니다. NPC가 플레이어에게 다가가거나 편지를 쓰는 이유도 지정할 수 있습니다. 추가된 텍스트는 서비스 제공자의 프롬프트 캐시에 영향을 주지 않는 위치에 들어갑니다.

백엔드 (Player2, OpenRouter, 등), 키 및 명령어 자체는 API의 일부가 아닙니다.

---

## 📦 설치

1. 프로젝트의 참고자료 `Modules/AIInfluence/bin/Win64_Shipping_Client/AIInfluence.Modding.dll` 당신은 당신의 모드로 DLL를 복사할 필요가 없습니다: AI Influence 로드합니다.
2. 당신의 모드에서 `SubModule.xml`:

```xml
<DependedModules>
  <DependedModule Id="AIInfluence" />
</DependedModules>
```

3. 네임스페이스 `AIInfluence.Modding`, 입점점 — 정적 클래스 `AIInfluenceApi`.

`AIInfluence.Modding.dll` 오버드되지 않고 게임 참조도 없습니다: 당신은 그것을 어떤 디컴파일러에서든 열고 그것을 만들 수 있습니다 Bannerlord. `AIInfluence.dll` 그 자체는 보호되어 있습니다. 직접 참조하거나 반영을 통해 그 유형을 호출하지 않습니다. 이름들은 건축에서 건축으로 변합니다.

계약 버전: `AIInfluenceApi.Version` (현재 `9`). 새로운 회원이 추가됩니다. 예외는 7.1.0입니다 (API 5): `NpcBond.Escalation` 모드가 제거되었습니다 (모드가 더 이상 격화되지 않습니다), 그리고 모델은 `mod` 이 분야 `deeds` 양식 (부문 4 참조)). 버전 2의 새로운 모든 것은 아래 (API 2)에 표시되어 있으며, 버전 3 (AI Influence 7.0.3) (API 3), 버전 4 (AI Influence 7.0.5) (API 4)에 표시되어 있습니다.

---

## API 9 · 퀘스트, 장면 내 이동 및 수송대

캠페인을 로드 한 후 게임 스레드에서 API을 호출하십시오. 참조 DLL 배포된 AI Influence. 빌드 타깃 API 9에 대해서는 `AIInfluenceApi.RuntimeVersion` 및 `IsReady`에 대한 확인 오래된 설비를 지원하는 경우, `typeof(AIInfluenceApi).GetNestedType("Quests") != null` 참조하는 별도의 방법을 입력하기 전에 API 9 종류. 컴파일러는 상수를 내장한다 `Version`.

### AIInfluenceApi.Quests

API는 다른 모드가 만든 과제를 포함하여 활성 AI Influence 과제에 의해 작동합니다. `CreateQuest`가 반환한 ID를 저장하세요. 유효한 `modId`은 호출자를 식별하고 검색에 대한 독점 소유권을 부여하지 않습니다. 1–60 ASCII 문자, 숫자, 점, 하위점 또는 줄여서 표시를 사용한다. 유효하지 않은 식별자 투기 `ArgumentException`

| 전화 | 행동 |
|---|---|
| `CreateQuest(modId, draft)` | `Features.AdvancedQuests` 살아있는 NPC 기증자, 제목 및 설명이 필요합니다. 선택적 대상 및 완전 인증을 통해 살아있는 사람을 확인해야 한다 NPCs. 보상 0–50000 목표는 고유한 표지와 긍정적인 목표가 있습니다. ID 또는 null을 반환합니다. |
| `GetActiveQuests()`, `GetQuest(id)` | 활동적인 임무를 촬영하거나 단 한 장의 임프샷을 촬영합니다. 빈 목록 또는 사용할 수 없을 때 무효 사진에는 설명과 카운터가 포함되어 있습니다. 전체 일정이 아닙니다. |
| `UpdateQuest(modId, id, message)` | 일기 항목을 추가합니다. 생성 및 텍스트 업데이트는 기존 퀘스트 파이프라인을 사용하여 AI 단계 시나리오를 요청할 수 있습니다. |
| `SetQuestProgress(modId, id, label, current)` | 명명된 목표의 절대 값을 제로에서 목표까지 설정합니다. 목표에 도달하는 것은 탐구를 완료하지 않습니다. |
| `CompleteQuest`, `FailQuest` | 일반적인 탐색 결과를 적용하세요. 패스 모드 아이디, 퀘스트 아이디 그리고 선택적 이유 성공은 나머지 카운터를 채우죠. |
| `CancelQuest`, `RemoveQuest` | Bannerlord 취소를 통해 활발한 탐구를 종료하고 연결된 단계적 시나리오를 종료합니다. 기증자의 역사에서 결과를 취소하는 기록. 이 항목을 빼내세요. 게임 일정을 지우거나 오래된 저장소를 지우지 않습니다. |

거절된 변경사항은 반환된다 `false`. 가입하세요 `QuestChanged` 에 대한 `created`, `updated`, `progress`, `completed`, `failed`, `timed_out`, `cancelled` 그리고 `removed`. `QuestProgressChanged` 카운터에 변경사항만 가지고 있습니다. `change.Quest.Goals` 및 `change.Label`를 읽어보십시오. 이 콜백에 대한 퀘스트 글은 거부됩니다. 나중에 게임 할 때 후속 변경 계획을 세워야 합니다. 같은 대원과 함께 가입을 취소하세요. `Embodiment.GetBySource("quest:" + id)`로 연결된 단계적 시나리오를 추적하십시오.

### AIInfluenceApi.Embodiment

모드가 만든 스테이지화된 시나리오를 위해서는 `Id` 및 로컬 `BeingDraft.Ref`을 사용한다. 명령을 내리기 전에 `Pending`, `Accepted` 및 `Problems`를 확인한다. 초안은 부분적으로 받아들일 수 있습니다. 단계적 시나리오 ID를 퀘스트 ID와 분리하여 유지하십시오. 이 예는 두 개의 독립적인 기록을 만듭니다. 배달된 양을 확인한 후에 전화 `RecordDelivery`

| 전화 | 행동 |
|---|---|
| `Redirect(modId, id, reference, settlementId)` | 첫 번째 개방된 위치 순서의 목적지 및 일치하는 도착 시계를 변경합니다. 실제 주민등록증을 제출해 |
| `SetOrder(modId, id, reference, order, settlementId)` | 다음 틱에서 현재의 위치 순서를 대체합니다. 지원된 주문은 `go_to`, `stay`, `patrol`, `defend`, `deliver`. 보행자가 첫 번째 두 개를 지지합니다. 배달은 화물을 필요로 합니다. |
| `SetCargo(modId, id, reference, itemId, amount)` | 상품이나 음식의 거래량을 절대적인 양으로 설정합니다. 게임 아이템 ID를 사용하세요. 한 개만 만들어낸 열대가 충분한 재산을 가진 마을 안에 있어야 합니다. 제로가 상품을 돌려주었습니다. `Cargo` 등록된 표지판이 있는 경우 실제 상품을 소비할 수 있습니다. |
| `RemoveBeing(modId, id, reference)` | 참가자의 발걸음을 멈추게 합니다. 무대 객체와 주민 마크는 무대화된 시나리오를 떠난다. 영구적인 영웅들은 살아남습니다. 창설된 군집단은 `Returning` 이전에 `Gone` 될 수 있다. 캠페인 게임 영웅을 삭제할 수 없습니다. |
| `MoveNpc(modId, heroId, x, y, z)`, `StopNpc(modId, heroId)` | 현재 사용 가능한 인공지능 게임 영웅과 현재 정착 현장에서 접근 가능한 지점을 사용하십시오. 좌표는 장면 좌표입니다. 도보는 도착, 중단, 현장 청소 또는 120초 후에 끝납니다. 통화를 하는 사람만이 그 걸음을 멈출 수 있습니다. |

진정한 결과가 명령이 받아들여졌다는 뜻입니다. 실제 결과를 확인하기 위해 `Events.RunEnded` `Run.State == "done"`와 감시명 `arrives`, `destroyed`, `captured` 또는 `dies`을 확인합니다. 일반 통지에는 `Events.Noticed`와 `captured` 또는 `died`를 사용한다. 무대에 놓인 시나리오를 취소하면 그 탐구가 활발하게 진행됩니다. 세계 저널 엔트리는 `World.PublishEvent` 및 `World.RemoveEvent`을 통해 별도로 관리됩니다.

### C# 예제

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

## ⚡ 간단한 예제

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

## 📖 AI가 알고 있는 정보 읽기

캠페인이 실행되어야 합니다: 체크 `AIInfluenceApi.IsReady`, 그렇지 않으면 호출 투하 `InvalidOperationException`. 게임의 주요 스레드에서 전화합니다. 모든 것은 복사본으로 반환됩니다. 변경은 모드에 아무런 영향을 미치지 않습니다.

| 전화 | 환불 |
|---|---|
| `Npcs.Get(heroId)` | 게임 히어로의 `NpcKnowledge` 또는 `null` AI Influence에 대한 데이터가 아직 없습니다 (아무도 그들과 이야기하지 않았습니다, 지식이 만들어지지 않았습니다). |
| `Npcs.GetRelations(heroId)` **(API 2)** | `NpcRelations`: 게임 히어로의 신뢰와 로맨스, 그들이 다룬 모든 사람들과 그들의 기분과 그 원인에 대한 `null` 자료가 없을 때 |
| `Npcs.GetKnownWorldEvents(heroId)` | 이 게임 영웅이 알고 있는 세계 이벤트, 가장 가까운 첫번째. **그들의 AI 프롬프트와 같은 선택**: 중요성 1–4, 왕국, 거리가, 통치자의 진술. |
| `World.GetEvents(includeExpired)` | 모든 세계 이벤트 (세계 이벤트 잡지). |
| `World.GetRecentStatements(count)` | 가장 최근의 통치자들의 진술, 가장 새로운 것. |
| `World.GetKingdomLaws(kingdomId)` **(API 2)** | 인공지능 통치자가 현행하는 왕국에서 제정한 법률 (`KingdomLawInfo`: `Id`, `KingdomId`, `Name`, `Description`). |
| `World.GetSettlementDiseases(settlementId)` **(API 2)** | 정착촌의 질병 (`SettlementDiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity`, `Quarantined`). |
| `AIInfluenceApi.Features` **(API 2)** | 플레이어가 사용하는 시스템: `Enabled` (mod), `Diplomacy`, `Diseases`, `WorldEvents`, `Voice`. AI Influence — 모두 `false` 없이 |
| `AIInfluenceApi.ModVersion` | AI Influence 버전, 예를 들어 `"7.0.0"`. |

`NpcKnowledge` 필드:

- 캐릭터 (AI가 생성하기 전까지는 빈) `Personality` `Backstory`, `SpeechQuirks`, `CognitiveStyle`, `Drives`, `Values`, `SocialBehavior`, `Religion`, `Naivety`, `Reputation`, `PersonalSecret` ( 캐릭터의 자신의 비밀), `SampleLines`, `CharacterDescription` (콘텐츠 편집자 또는 추가 모듈에서 설명).
- **글자 (API 3)**: `AllowsLetters` — 게임 영웅이 플레이어에게 자발적으로 글을 쓰는지 (콘텐츠 편집자 박스 " 플레이어에게 편지를 보내는 것"; 게임 영웅은 대화에서도 변경할 수 있습니다).
- **아키테이프 및 다이얼**: `Archetypes` ( `archetypes.json`), `Morality`, `Profanity`, `Piety`, `Voice`에서 아키테이지 ID.
- **지식**: `KnownInformation` 및 `KnownSecrets` `KnownFact`의 목록 (`Id`, `Text` AI가 읽은 대로, `Category` 정보 카테고리 또는 비밀 액세스 수준).
- **메모리**: `ConversationHistory` AI 프롬프트에 들어가면서 저장된 대화 역사 (라인, 듣기 연설, `[System: …]` 및 `[Event: …]` 메모); `Memories` Memory Book 페이지; `RecentEvents` 게임 영웅이 주목한 캠페인 이벤트; `HeardWorldEventIds` 그들이 들은 세계 사건의 ID.
- **다른**: `IsSick`, `Diseases`, `LastConversationDay` (최후의 연설 캠페인 날, `-1` — 결코).

`NpcRelations` **(API 2)**: `HeroId`, `Bonds` (개인 목록 `NpcBond`), `With(id)` — 한 사람과의 유대, `Mood` 및 `MoodReason` (단결: `calm`, `grieving`, `mixed: proud and grieving`), `MoodCauses` (`Feeling`, `Reason`, `Lifts` — 는 분위기를 높이고 또는 무게를 가집니다, `Strength` 1–3, `StartDay`, `Days`).

`NpcBond`: `WithId` (플레이어는 `main_hero`), `Trust` (0–1), `Interactions`, `LastTalkDay`, `ClaimedName` (이 사람이 준 이름), `Romance` (0–100), `LastRomanceDay`, `LastIntimateDay`.

`WorldEventInfo`: `Id`, `Type`, `Title`, `Description`, `Importance` (1–4), `CreatedDay`, `ExpiresDay`, `IsExpired`, `PlayerInvolved`, `KingdomIds`, `HeroIds`, `SettlementIds`, `Updates` (이 사건의 전개방법), `Statements` (이 사건에 대한 통치자의 진술).

---

## ✍️ 데이터 쓰기

주요 주제는 캠페인을 진행하는 것입니다.

**NPCs**

| 전화 | 그 역할은 |
|---|---|
| `Npcs.Initialize(modId, heroId)` **(API 7)** | 게임 히어로의 AI Influence 데이터를 (그들의 JSON 파일을) 지금 생성합니다. 게임 히어로가 플레이어 (클랜 멤버, 인근 군집 및 군중) 에 접근할 때 모드가 직접하는 것과 같은 방식으로: 게임 히어로 기록, 그들이 알고 있는 정보 및 비밀, 저장된 파일. 이 후 `Npcs.Get` 게임 영웅을 반환하고, "게임 영웅에 대한 데이터" (`AddHistoryNote`, `AdjustTrust` 및 기타) 를 필요로하는 방법이 작동합니다. 이미 데이터를 가지고 있는 게임 영웅은 그대로 남아 있습니다. 인공지능은 보통처럼 첫 번째 강연에서 문자 텍스트를 작성합니다. `false` — 그런 살아있는 게임 영웅은 없거나, 플레이어가죠. 주선. |
| `Npcs.AddHistoryNote(modId, heroId, text)` | 추가 `[Event: text]` 게임 히어로의 역사의 마지막까지. 게임 영웅은 나중에 할 모든 이야기에서 그것을 기억할 것입니다. `false` 아직 게임 영웅에 대한 데이터가 없는 상태입니다. |
| `Npcs.AdjustTrust(modId, heroId, withId, delta)` **(API 2)** | 게임 영웅의 사람에 대한 신뢰를 변경합니다 (결과는 0–1 내에 유지됩니다; 플레이어는 `main_hero`). 새로운 값 또는 `null`을 반환합니다. |
| `Npcs.AdjustRomance(modId, heroId, withId, delta)` **(API 2)** | 게임 영웅의 인간에 대한 로맨스 레벨 (0–100) 을 변경합니다. 새로운 값 또는 `null`을 반환합니다. |
| `Npcs.AddMood(modId, heroId, mood)` **(API 2)** | 게임 히어로에게 기분의 원인을 제공합니다 (`MoodDraft`: `Feeling` 영어에서 하나 또는 두 단어, `Reason`, `Lifts`, `Strength` 1 — 3, `Days` 0.25–30). `Days` 일 후에 스스로 사라집니다. 게임 영웅은 가장 많은 다섯 가지 원인을 유지하며, 가장 약한 것은 먼저 간다. |
| `Npcs.SetCharacterDescription(modId, heroId, text)` **(API 2)** | 게임 히어로의 설명은 컨텐츠 편집자가 작성한 필드와 같습니다. 인공지능은 캐릭터를 만들고 그 주위에 유지합니다. 당신의 설정의 대법적 인물을 위해. 아직 없는 게임 영웅의 데이터를 생성합니다. |
| `Npcs.GrantInformation(modId, heroId, infoId)` **(API 2)** | 게임 히어로는 id에 의해 `world_info.json`의 항목을 배운다. `false` 그런 출입이 없는 경우 |
| `Npcs.GrantSecret(modId, heroId, secretId)` **(API 2)** | 게임 히어로는 아이디를 통해 `world_secrets.json`의 비밀을 배운다. |
| `Npcs.RegisterIdResolver(modId, oldId => newId)` **(API 2)** | 영웅을 변경하거나 대체하는 모드: 모델이 게임이 더 이상 알지 못하는 아이디를 명명하면 AI Influence 현재 아이디를 요청합니다 (당신이 알지 못할 때 반환 `null`). 모든 스레드에서 호출: 자신의 데이터에서 검색만, 빨리. |
| `Npcs.RequestMeeting(modId, heroId, reason)` **(API 2)** | 게임 영웅은 당신의 이유 때문에 플레이어를 찾습니다. 근처에 있을 때 이야기하기 위해 온다. 그렇지 않으면 메신저를 보내죠 AI Influence자신의 NPC 이니셔티브. 그 이유 (영어) 는 게임 영웅에게 그 연설에서만 알려집니다. `false` 게임 히어로가 할 수 없는 경우 (죽은, 포로, 또 다른 요청이 기다리고 있습니다). (API 6) 과부하 `RequestMeeting(modId, heroId, reason, out MeetingRefusal refusal)` 그 이유: `None` (취하는), `NoHero` (그런 게임 영웅이 없거나, 플레이어는), `Dead`, `Prisoner`, `PlayerUnreachable` (플레이어는 포로이고 이 게임의 영웅의 사도는 이미 그들을 찾지 못했습니다), `Busy` (다른 게임 영웅은 이미 플레이어로 가고 있거나 대화가 열기를 기다리고 있습니다), `NoReason` (공허한 이유). |
| `Npcs.HideDialogStats(modId, heroId, hidden = true)` **(API 6)** | 은폐 (또는 다시 표시), `hidden = false`) 이 게임 옆에 있는 관계 / 신뢰 / 로맨스 매거지는 대화 창에서 영웅의 이름입니다. 적어도 한 모드가 숨기는 동안 숨겨져 있습니다. 저장되지 않은 — 로딩 후 다시 설정합니다. `Npcs.AreDialogStatsHidden(heroId)` 이제 숨겨져 있는지 여부를 알려줍니다. 모든 밧줄이 |
| `Npcs.SendLetter(modId, heroId, text, delayHours)` **(API 2)** | 게임 히어로의 텍스트를 담은 글은 `delayHours` 시간 (0–240) 후에 플레이어에게 도착합니다. 게임 영웅은 그것을 썼다는 것을 기억합니다. |
| `Npcs.SetAllowsLetters(modId, heroId, allow)` **(API 3)** | 이 게임 영웅의 자신의 문자를 플레이어에게 켜거나 끄는 ′′ 콘텐츠 편집기 (`NpcKnowledge.AllowsLetters`) 에 있는 동일한 " 플레이어 문자를 보내" 상자를 사용합니다. 구금지 안에 있어 게임 영웅은 나중에 연설에서 그것을 변경할 수 있습니다 ("나에게 쓰" / "쓰기를 중단하십시오"). 게임 히어로 *may*를 작성하는 것을 의미합니다; 얼마나 자주 시작 설정까지 NPC (그리고 게임 히어로는 플레이어와 몇 가지 대화를해야합니다). 그것은 이미 도중에 있는 문자, 플레이어의 편지, 플레이어의 군단이나 군대의 영웅 (그들은 직접 등장) 또는 `SendLetter`에 대한 답변을 만지지 않습니다. 아직 없는 게임 영웅의 데이터를 생성합니다. `false` 그런 게임 영웅이 존재하지 않을 때. 주선. |
| `Npcs.BlockLetters(modId, block)` **(API 3)** | 각 게임 히어로의 자신의 박스가 무엇을 말하는지, 모드가 블록을 유지하는 동안 모든 NPCs이 스스로 플레이어에게 글을 쓰는 것을 막습니다. 예를 들어 플레이어가 바다에 있거나 당신의 던전에서있을 때. 이미 편지를 받고 있는 이니셔티브도 폐기됩니다. `SetAllowsLetters` 및 `RequestMeeting`와 같은 예외는 여전히 유효합니다. 저장되지 않은 — 로딩 후 다시 설정할 필요가 있습니다. 여러 모드는 동시에 차단할 수 있습니다. 글자는 없어도 반환됩니다. `Npcs.LettersBlocked` 지금 누가 막는지 알려줍니다. 모든 밧줄이 |

세계

| 전화 | 그 역할은 |
|---|---|
| `World.PublishEvent(modId, draft)` | 세계 행사를 발표 (`WorldEventDraft`: `Title`, `Description`, `Type`, `Importance` 1–4, `KingdomIds`, `HeroIds`, `SettlementIds`, `PlayerInvolved`). 그것은 저널에 들어가며 그 중요성에 따라 NPCs에 퍼집니다. 모드가 직접 작성하는 이벤트와 마찬가지로. 아이디를 반환합니다. 이벤트는 배경에 추가되며 `Events.WorldEventAdded`가 들어가면 발사됩니다. |
| `World.ReportLocalNews(modId, news)` **(API 2)** | 지역 뉴스: 정착촌에서 일어난 일 (`LocalNewsDraft`: `Description`, `SettlementId`, `HeroId` — 누가 그런 일이 있었는지) 은 토너먼트 및 결혼식과 같은 최근의 이벤트 중 하나로 인근의 영웅들에게 퍼집니다. 저널에 올라가지 않습니다. |
| `World.SetDefaultData(modId, file, text)` **(API 2)** | 내장된 Calradia 대신 새로운 캠페인에 대한 자신의 세계 데이터를 아래 참조하십시오. |

행동

| 전화 | 그 역할은 |
|---|---|
| `Actions.QueueForNextReply(modId, speakerId, command)` **(API 2)** | 이 NPC의 다음 답변에 명령어를 추가합니다. 마치 모델이 작성한 것처럼: `romance:flirt,target:main_hero` 또는 자신의 `mod:bless,target:main_hero`. 모델의 행동과 동일한 검사를 통과합니다. 스피커당 최대 10 분, 최대 4 명령까지 기다립니다. 모든 밧줄이 `Actions.ClearQueued(modId, speakerId)` 취소합니다. |

### 추가한 것을 다시 가져가는 것 (API 2)

추가 모듈이 추가할 수 있는 모든 것은 다시 가져갈 수 있습니다. 주요 스레드, 언급하지 않는 한

| 추가 | 다시 가져와 |
|---|---|
| `Npcs.Initialize` **(API 7)** | 다시 가져가지 않습니다. 그것은 모드가 플레이어 근처의 모든 게임 영웅에 대해 생성하는 동일한 데이터입니다. 그리고 모드는 그것을 결코 삭제하지 않습니다. |
| `Npcs.AddHistoryNote` | `Npcs.RemoveHistoryNote(modId, heroId, text)` — 이 경우 `[Event: text]` 이 글과 같은 라인; 게임 영웅은 그것을 잊는다. 얼마나 많은 줄이 제거되었는지 반환합니다. 역사가 다시 쓰여져 있습니다. |
| `Npcs.AddMood` | `Npcs.RemoveMood(modId, heroId, feeling, reason = null)` — 이러한 감정 (그리고 이러한 이유, 주어진 경우) 을 가지고 있는 기분 원인을 스스로 사라지기 전에 제거합니다. |
| `Npcs.SetCharacterDescription` | `null` 또는 빈 문자열과 같은 호출은 설명을 클리어합니다. |
| `Npcs.GrantInformation` / `Npcs.GrantSecret` | `Npcs.RevokeInformation(modId, heroId, infoId)` / `Npcs.RevokeSecret(modId, heroId, secretId)` — 게임 영웅은 입력이나 비밀을 잊는다. `false` 그들은 그것을 알지 못했을 때 |
| `Npcs.AdjustTrust` / `Npcs.AdjustRomance` | 반대되는 것과 같은 호출 `delta` |
| `Npcs.RequestMeeting` | `Npcs.CancelMeeting(modId, heroId)` — 요청이 기다리고 있는 동안 철수한다. `false` 대화가 시작되면 |
| `Npcs.SendLetter` | `Npcs.CancelLetters(modId, heroId)` — 이 게임 히어로로부터 아직 도착하지 않은 추가 모듈의 편지를 중지합니다. 게임 히어로는 더 이상 그것들을 작성하는 것을 기억하지 않습니다. 얼마나 많은 사람들이 멈췄는지 알려줍니다. |
| `Npcs.SetAllowsLetters` | 이전 값과 동일한 호출 (첫째로 `Npcs.Get(heroId).AllowsLetters`로 읽으십시오). |
| `Npcs.HideDialogStats` **(API 6)** | `hidden = false` 또는 `UnregisterAll`와 같은 호출 |
| `Npcs.BlockLetters` | `Npcs.BlockLetters(modId, false)` 또는 `UnregisterAll(modId)`. |
| `Npcs.RegisterIdResolver` | `null`와 같은 호출 |
| `World.PublishEvent` | `World.RemoveEvent(modId, eventId)` — 이 사건은 저널을 떠나고, 그 경제적 영향은 멈춰, 모든 NPC이 그것을 잊는다. 모든 이벤트에 적합합니다. 당신뿐만 아니라 최근에 발표된 것은 아직 — 에 도착할 수도 있다 `false`. |
| `World.ReportLocalNews` | `World.RemoveLocalNews(modId, description)` — 이 글의 뉴스는 전파를 멈추고, 그것을 들은 영웅들은 그것을 잊는다. 얼마나 많은 영웅들이 잊었는지 보여준다. |
| `World.SetDefaultData` | `null` 또는 빈 문자열과 같은 호출. 캠페인이 이미 만든 파일은 만지지 않습니다. |
| `Prompt.SetWorldRules` / `RegisterCharacterNotes` / `RegisterTurnContext` | `null`와 같은 호출 |
| `Actions.Register` | `Actions.Unregister(modId, name)`. |
| `Actions.QueueForNextReply` | `Actions.ClearQueued(modId, speakerId)` (어떤 스레드) |
| `Diseases.StartOutbreak` / `Diseases.SpreadTo` | `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` — 전염병은 이제 끝납니다. 마치 그 시간이 지나고 있는 것처럼. 전염병은 더 이상 확산되지 않고 격리 상태가 끝납니다. 병자들은 회복될 때까지 병에 걸리지만 `cureEveryone = true` 영웅들은 즉시 회복하고, 군대는 다음 매일 체크에서 회복한다. |
| `Diseases.InfectHero` | `Diseases.CureHero(modId, heroId, diseaseId = null)`. |
| `Diseases.InfectParty` | `Diseases.CureParty(modId, partyId, diseaseId = null)` — 병든 병력과 죄수들은 다음 매일 체크에서 정상적으로 회복합니다. |
| `Diseases.SetQuarantine(…, true)` | `Diseases.SetQuarantine(…, false)`. |
| `Hospitals.AddHerbs` **(API 4)** | `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` 같은 금액으로 |
| `Hospitals.SetHospitalLevel` **(API 4)** | 이전 레벨과 같은 호출 (첫째 읽으십시오: `Hospitals.GetMedicalLevel(…).HospitalLevel`). |
| `Diseases.StartTreatment` / `StartTroopTreatment` **(API 4)** | `Diseases.StopTreatment` / `StopTroopTreatment`. 사용된 허브와 금은 반환되지 않습니다: 필요하다면 직접 `AddHerbs` 및 게임 영웅의 금으로 돌려주세요. |
| `Diseases.GiveProtection` **(API 4)** | `Diseases.RemoveProtection(modId, heroId)`. |
| 이벤트 가입 `+=` | `-=`. |
| 모두 한꺼번에 | `AIInfluenceApi.UnregisterAll(modId)` — 세계 규칙, 텍스트 제공자, 액션, 큐, 세계 데이터, 아이디 리솔러 및 문자 블록을 제거합니다 (행사 구독이 아니라, 이미 게임에 작성된 것이 아닙니다). |

한 장면의 선과 행위 (`Scene.*`) 는 한 번에 발생한다.

### 전 세계 전체 변환 데이터 — `World.SetDefaultData` (API 2)

`WorldDataFile`: `World` (`world.txt`, 세계 설명, 순수한 텍스트), `WorldInfo` (`world_info.json`), `WorldSecrets` (`world_secrets.json`), `Religions` (`religion.json`), `CulturalTraditions` (`cultural_traditions.json`), `Archetypes` (`archetypes.json`). 이 파일들은 컨텐츠 편집자가 편집한 파일들입니다.

- 텍스트는 캠페인이 파일을 생성할 때만 사용됩니다. 그래서 그것을 호출하십시오 `OnSubModuleLoad`. 이미 파일을 가지고 있는 캠페인은 파일을 보관합니다. 플레이어의 편집은 결코 덮어쓰지 않습니다.
- JSON AI Influence의 모양과 동일한 모양을 가져야 합니다 (어떤 캠페인 저장 폴더에서 파일을 샘플로 사용하십시오).
- 여러 모드가 동일한 파일을 제공하면, 모드의 아이디가 알파벳 순서대로 먼저 나오는 텍스트가 승리합니다. 로그에 누가 사용했는지 적혀 있습니다.

---

## 🧠 프롬프트 및 캐시

제공자 (Player2, OpenRouter, DeepSeek...) 는 이전 요청과 일치하는 AI 프롬프트의 시작을 캐시에서 제공합니다. 어떤 차이도 그 시점부터 끝까지 캐시를 깨뜨립니다. 그렇기 때문에 모든 추가 모듈 텍스트는 캐시를 만지지 않는 곳에 위치합니다:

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

일반 주민들의 엑스포는 같은 방식으로 만들어집니다.

- 경계를 지나면 모든 것 (자료 메모, 회전 상황, 동작) 은 얼마든지, 얼마든지 변화할 수 있습니다. 그 부분은 매 회전마다 새로운 것이고, 캐시를 만지지 않습니다.
- 세계 규칙은 캐시된 부분에서 유일한 추가 모듈 텍스트입니다. 문자열이 아니라 함수: 텍스트는 호출할 때만 변경됩니다 `SetWorldRules` 다른 텍스트를 가지고. 다시 같은 글은 변하지 않습니다. 한 번 설정 (부하 또는 게임 시작)
- 응답 편집, 신뢰, 로맨스, 역사 및 사건은 모델의 답변 후 또는 꼬리에 발생합니다. 그들은 캐시를 만지지 않습니다.

추가 모듈이 아무것도 등록하지 않은 경우 AI 프롬프트는 단 한 문자로 변경되지 않습니다.

### 1. 세계 규칙 — `Prompt.SetWorldRules(modId, text)`

- 모든 NPC: 영웅과 주민, 대화, 서클, 편지 및 화면 밖의 대화. (API 2) 세계 사건과 통치자의 진술을 기록하는 인공지능도 그것을 얻습니다.
- 길이가 제한되지 않지만 모든 NPC 요청에 이 텍스트가 있습니다: 짧게 유지하십시오. `null` 아니면 빈 것이 그것을 제거합니다. 몇 가지 모드는 알파벳 순서로 나열됩니다.

### 2. 성격 사실 — `Prompt.RegisterCharacterNotes(modId, who => …)`

- 이 함수는 AI 프롬프트가 만들어질 때마다 호출된다 NPC. 반환 텍스트 또는 `null`.
- `PromptSubject` 신분만: `Id` (게임 히어로 ID 또는 `scene_agent_N` 거주자), `Name`, `IsHero`, `CharacterId`, `CultureId`, `IsFemale`, `IsChild`.
- **(API 2) 그것은 회전 상황 전에 역사 뒤에 서 있습니다**: 텍스트는 무엇이든 될 수 있으며 각 회전마다 변경됩니다. (번역 1판에서는 메모가 스피커의 캐시된 부분에 있었다.)
- 길이 제한이 없습니다.

### 3. 이 턴의 상황 — `Prompt.RegisterTurnContext(modId, turn => …)`

- 역사에 따라 서 있습니다. 당신이 원하는 대로 바꾸세요.
- `PromptTurn`: `Speaker` (이하와 같이), `Kind` (`Conversation` — 플레이어와 함께, `Background` — NPCs 플레이어가 없는 시나에서, `Remote` — 지도에서 화면 밖에서, `Letter` — 문자), `InScene`, `PlayerPresent`, `SettlementId`, `ParticipantHeroIds` (플레이어는 `main_hero`).
- 길이 제한이 없습니다.

### 4. 당신의 행동 — `Actions.Register(modId, new ModAction { … })`

- 7.1.0 추가 모듈의 동작은 `mod` 턴의 필드 `deeds` 역사 후의 형태: 행동을 보여 주며 숨기기 (`IsAvailable`) 캐시를 만지지 않습니다. 이 필드는 이 NPC 이 번에 적어도 한 가지 동작이 제공될 때만 나타납니다. 각각의 동작은 당신의 `Description` 과 함께 자신의 선에 인쇄됩니다.
- 대화 창과 현장 서클 (플레이어와 없이) 에 영웅과 주민들에게 제공된다. 편지나 화면 밖의 대화는 아니죠. 아무도 그런 것을 안 하고 있죠.
- 모델은 `deeds.mod` 목록의 동작을 `mod:<Name>`로 선택하여 코마로 분리된 매개 변수를 나타냅니다. `"deeds": {"mod": ["mod:cast_fire,target:lord_1_1"]}` 이름은 정확히 일치합니다 (사건에 민감하지 않습니다); 첫 번째 동호가 된 모든 것은 글자 그대로 `Execute`에 도달합니다.
- `Name` — 2–40 문자: 작은 글자 라틴 문자, 숫자, `_` 모든 모드가 공유하는 이름: 다른 모드가 선택한 이름은 등록되지 않습니다.
- `Usage` — 매개 변수를 작성하는 방법 (`target:<hero_id>`). `Description` — 영어로, 그것이 무엇을 하고, 언제 어울리는지
- `Execute(call)` 선이 전달될 때 메인 스레드에서 실행됩니다. `ModActionCall`: `Action`, `Raw`, `Parameters` (하위 문자의 키), `Get("target")`, `Line` (선 자체)
- 모델은 오류를 범할 수 있습니다. `Execute`에서 매개 변수를 확인하십시오. 등록되지 않은 행위 `mod:`는 삭제하고 기록됩니다.

### 5. 답변의 동작을 편집하는 것 — `Events.ReplyReceived` (API 2)

모델의 답변이 도착했고, 아직 그 행동들은 읽히지 않았습니다. 핸들러는 `NpcReply`을 얻으며 `Commands` 목록을 변경할 수 있습니다. 액션을 추가하고, 하나를 제거 (베토) 하고, 오래된 아이디를 수정합니다. 목록은 AI Influence의 일반적인 검사를 통과하므로 허용되지 않은 동작은 여전히 떨어집니다.

- 모든 종류의 대화: 대화 창, 회로, 편지, NPC에서 NPC 대화.
- 주요 스레드 (응답을 받은 스레드) 가 아닙니다. 자신의 데이터를 읽고 목록을 편집하는 것만 하면 됩니다. 게임을 하지 마세요. 빨리 가
- `NpcReply`: `SpeakerId`, `SpeakerName`, `SpeakerIsHero`, `AddressedId`, `Text` (독독) `Commands` 지원자: `Has("accept_marriage")`, `Remove("accept_marriage")`, `ReplaceId("old_id", "new_id")`, `NpcReply.VerbOf(command)`.
- 최대 16개의 길이의 명령어; 빈 명령어들은 떨어집니다. 모든 편집은 `[MOD_API]`로 로그인되어 있습니다.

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

### 왜 다른 곳에 있지 않나요?

- AI 프롬프트의 시작, 미션, JSON 형식, 공유 규칙. 이 모든 NPC의 첫 번째 문자는: 모든 변경은 모든 AI 프롬프트의 캐시를 모든 사람에게 다시 설정합니다. 그렇기 때문에 세계 규칙은 공유된 부분의 끝에서 서 있습니다.
- 스피커의 자신의 부분 ( 여권, 브리핑, 지식) 을 삽입하면 모든 변화의 한계에 이르기까지 모든 것을 다시 쓸 수 있습니다. 그래서 캐릭터 노트는 역사의 뒤를 잇습니다.
- 대화 역사의 내부. 대화 역사는 끝에서 자라며 캐시에서 조각으로 읽습니다. 내부에 삽입하면 창이 바뀌게 됩니다. 역사에 대한 글쓰기는 첨부물일 뿐이다`AddHistoryNote`
- `response` 필드와 응답 필드 설명. 그것은 캐시 공유 부분이며 응답 형식을 변경하면 AI Influence의 자신의 분석이 깨질 것입니다.
- 서비스 명령어 (다음 스피커를 선택, 메모리 요약) 작은 캐시와 엄격한 응답 형식; 추가 모듈은 거기에있을 이유가 없습니다.

---

## 🎬 장면, 퀘스트 및 실시간 대화 (API 2)

`AIInfluenceApi.Scene` 라이브 장면 (도시, 성, 마을, 지도 대화) 에서 작업합니다. 주선만 개인 아이디: 게임 히어로 아이디 또는 `scene_agent_N`. 모든 호출은 수행할 수 없을 때 `false` 돌아옵니다 (사진이 없습니다, 사람이 여기 있지 않습니다, 싸움이 진행됩니다).

| 전화 | 그 역할은 |
|---|---|
| `Scene.ApproachPlayer(modId, personId, situation)` | 그 사람이 플레이어에게 다가와서 먼저 `situation` — 그들이 무엇을 위해 왔는지, 그들 자신의 이유 (영어) 로). |
| `Scene.StartNpcTalk(modId, personId, otherId, purpose)` | 그 사람은 다른 사람에게 가서 이야기한다 `purpose`; 플레이어는 듣게 될 수 있다. |
| `Scene.SubmitPlayerLine(modId, text)` | 플레이어의 원에 있는 플레이어에 대한 라인을 말합니다 (예를 들어 음성 입력에서). |
| `Scene.SubmitPlayerAct(modId, act)` | 플레이어의 서클에서 단어 없이 플레이어의 눈에 보이는 행동: `bows deeply`, `winks at her`. |

---

## 🦠 질병 (API 2)

`AIInfluenceApi.Diseases` 모드의 질병 시스템입니다. 정착촌에서 발병, 병든 영웅과 군인, 격리. 주선만 플레이어가 질병 시스템을 끄면 (`Features.Diseases == false`), 빈 목록을 읽고 반환 `false`/`null`. 모든 것은 모드의 자신의 규칙을 따르고 있습니다. 면역, 치료, 확산, 심각성으로 인한 사망 3+ (이 가능한 80% 진행, 100%에서 확실하다), 심각성 이후 지속적인 영향 4–5. 병원, 허브, 코스 및 효과 강도는: "병원, 허브 및 치료 (API 4)" 참조.

독서

| 전화 | 그 결과 |
|---|---|
| `Diseases.GetActive()` | 모든 활성 질병: 발병 및 계절성 질병 (`DiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity` 1–5, `SettlementId` (`null` 계절성), `SpreadRate`, `DurationDays`, `DaysLeft`, `Quarantined`). |
| `Diseases.Get(diseaseId)` | 한 가지 질병 또는 `null` 알려지지 않은 경우 또는 종전 |
| `Diseases.GetHeroDiseases(heroId)` | 게임 히어로가 지금 무슨 병에 걸렸는지 (`HeroDiseaseInfo`: `DiseaseId`, `Name`, `Severity`, `Progress` 0–100, `Treated`, `InfectedDay`). |
| `Diseases.GetPartyDiseases(partyId)` | 병병과 병병 집단의 포로 (`PartyDiseaseInfo`: `InfectedTroops`, `Progress`, `Prisoners`). |
| `Diseases.IsQuarantined(settlementId)` | 정착촌이 격리되어 있는지 (질환으로 인해 또는 명령으로) |

글쓰기

| 전화 | 그 역할은 |
|---|---|
| `Diseases.StartOutbreak(modId, new DiseaseDraft { … })` | 새로운 전염병이 정착촌에서 발생하고 그로부터 다른 지역과 같은 사람들, 군집과 근처 지역으로 퍼집니다. 필요성 `Name`, `Description`, `SettlementId`; 나머지는 선택적: `Type`, `Severity`, `DurationDays`, `SpreadRate`, 벌금 (`PhysicalSkillPenalty`, `CombatDamageModifier`, `CombatDefenseModifier`, `CombatSpeedModifier`, `MapSpeedModifier`, `MoraleModifier`), `DeathChance`. 값은 플레이어의 MCM 한계에 고정되어 있습니다. 질병 ID를 반환합니다. 전염병은 그 자체로 뉴스가 아닙니다. 사람들이 알고 싶다면 `World.ReportLocalNews` 또는 `World.PublishEvent`에 전화하십시오. |
| `Diseases.SpreadTo(modId, diseaseId, settlementId)` | 다른 거주지로 질병을 옮기는 (카라밴이 가져오는 것과 같은 질병의 새로운, 더 짧은 발병) `null` 그 장소는 이미 질병이 있을 때입니다. |
| `Diseases.InfectHero(modId, heroId, diseaseId)` | 게임 히어로에게 감염이 됩니다. `false` 어린이를 위해, 이미 가지고 있는 게임 영웅, 이전에 회복한 또는 면역력이 있는 |
| `Diseases.InfectParty(modId, partyId, diseaseId, count)` | 감염증 `count` 군집의 건강한 군대가. |
| `Diseases.CureParty(modId, partyId, diseaseId = null)` | 병병과 병병 집단의 죄수들은 다음 일간 검사에서 회복한다. |
| `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` | 이 전염병은 이제 끝나고, 마치 그 시간이 지나갔듯이, `cureEveryone` 병든 사람들도 회복됩니다. |
| `Diseases.ChangeProgress(modId, heroId, diseaseId, delta)` | 게임 영웅의 질병의 진전이 진행됩니다. 부정적인 도움이 되고, 긍정적인 것은 악화됩니다. 0에서 게임 영웅은 다음 매일 체크에서 회복합니다. 80에서 3+ 정도의 질병은 죽일 수 있습니다. 100에서 죽습니다. `diseaseId = null` — 그들의 모든 질병. 새로운 발전을 가져옵니다. |
| `Diseases.CureHero(modId, heroId, diseaseId = null)` | 자연적인 회복으로 즉시 치료: 그 질병에 대한 면역력, 심각성의 지속적인 영향 4–5 유지. |
| `Diseases.SetQuarantine(modId, settlementId, quarantined, days = 0)` | 정착지를 격리시키거나, 그것을 들어올리는 자 `days = 0` — 쏘아 올릴 때까지 |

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

## 🏥 병원, 약초 및 치료 (API 4)

`AIInfluenceApi.Hospitals` 그리고 새로운 `AIInfluenceApi.Diseases` 호출은 AI Influence 7.0.5 이후 모드의 약물을 다루고 있습니다. 주선만 질병 체계가 꺼져있는 상태에서, 읽기는 빈 상태이며 반환 `false`/`null`. 특징 플래그: `Features.Hospitals`.

어떻게 작동하는지:
- 병원. 모든 마을에는 "병원" 건물과 모든 성에는 "병병원" 수준이 있습니다 1–3. 플레이어와 인공지능이 그것들을 만들어냅니다. 새로운 게임에서 모든 왕국의 수도는 레벨 3 병원으로 시작됩니다.
- 병원 치료는 일반적인 허브 치료입니다. x1.0은 모든 곳에 있습니다. (7.1 이후 더 이상 병원 수준이나 자본에 따라 달라지지 않습니다.) 일반 허브도 없고 병원 치료도 없습니다. 코스용으로 구입한 허브만 더 낫습니다. 희귀한 x1.3, 귀중한 x1.6, 예외적인 x2.0, 전설적인 x2.5.
- 병원 수준은 의사 (의료 30/80/140, 마을 치료사 30; 주지사의 청정 인프라와 환자의 좋은 숙소가 그를 단계로 높이고, 200까지) 그리고 얼마나 많은 약초를 만들고 있는지 결정합니다. 자본은 25% 더 많은 허브를 만들고 혼자 전설적인 허브를 만듭니다 (급 3 병원으로).
- 병원 치료 는 심각성 을 치료 한다 1–3. 중성 4은 희귀한 약초나 강한 약초가 필요하고 중성 5은 예외적이거나 전설적인 약초일 뿐이다. 더 약한 과정은 질병을 억제합니다.
- 병원 치료의 가격은 그 지역의 번영과 그 종류의 다른 사람들 (x 0.7–1.6; 마을이 마을의 돈을 80% 지불) 그리고 일반적인 허브의 주식을 따른다.
- 병원은 매일 허브를 주식물로 만들어 마을은 마을에서 흔하고 희귀하고 귀중한 허브를 얻습니다. 마을의 모든 마을은 20%의 현재의 주식을 가지고 있으며 동등하게 공유합니다. 매장량은 하루에 5%로 쇠퇴하고, 도시와 마을 사람들은 그것을 사용합니다.
- 사용: 게임 영웅의 코스 또는 보호는 1 捆绑; 병사들이 병병당 0.2 捆绑. 주식은 분자형입니다. 한 허브는 코스를 덮는 동안 치료합니다. (0.9 뭉치: 네 명의 군인, 게임 영웅이 아닙니다).
- 누가 돈을 지불하죠. 인공지능은 모든 질병을 치료하고 아무도 무료로 치료되지 않습니다. 게임 영웅은 돈을 지불합니다 (주인은 부족 지도자에 의해 돕습니다), 자신의 지갑에서 카라밴, 마을 주민들은 마을의 장을 통해, 마을의 주인으로 순찰합니다.
- **허브 아이디**: `herb_common`, `herb_rare`, `herb_valuable`, `herb_exceptional`, `herb_legendary`.

독서

| 전화 | 환불 |
|---|---|
| `Hospitals.GetMedicalLevel(settlementId)` | `MedicalLevelInfo`: `MedicalLevel` (항상 1 7.1: 병원 치료의 범위), `HospitalLevel` 1–3 (0 마을), `HospitalBuildingId`, `IsCapital`, `DoctorMedicine` (박사, 주지사 펄크가 계산), `CareQuality` (항상 1.0 7.1), `CareShortOfHerbs` (항상 0.2 일반 허브: 여기 병원 치료가 없습니다). |
| `Hospitals.GetHerbs()` | 다섯 가지 허브 (`HerbInfo`): `Id`, `Name`, `Strength` 1–5, `TreatmentQuality` `CuresUpToLevel` 1–3 (이 허브로 진행되는 과정의 심각성은 치료합니다: 2 — 심각성 4, 3 — 전염병), `ImmunityBonus`, `ProtectionDays`, 기본 가격, `MadeFromHospitalLevel`. |
| `Hospitals.GetHerbStock(settlementId)` | 마을, 성 또는 마을의 주식 (`HerbStockInfo`): `Stock` 뭉치, `DailyIncome`, `Normal` (가격은 x1입니다: 마을 또는 성의 생산 10 일; 마을의 20%의 마을 주식), `Limit` `PriceFactor` (x0.8–x1.75), `ProtectionPrice`. |
| `Diseases.GetProtection(heroId)` | 현재 게임 영웅을 보호하는 허브 (`ProtectionInfo`: `HerbId`, `ImmunityBonus`, `DaysLeft`) 또는 `null`. |
| `Diseases.GetHeroEffects(heroId)` | 모든 게임 영웅의 질병이 지금 가져가는 것은, 함께 (`DiseaseEffectsInfo`: 손해, 갑옷, 전투 속도, 정확성, 지도 속도 곱셈, 도덕, 신체 기술). 각 질병은 진전만큼 강하다 (반은 0%, 전체는 100%); 심각한 질병의 지속적인 영향은 포함됩니다. |

기존 데이터에는 새로운 필드가 있습니다.
- `DiseaseInfo.RequiredMedicalLevel` 그리고 `DiseaseInfo.Effects` (완전 강도)
- `HeroDiseaseInfo` 및 `PartyDiseaseInfo`에 대해:
  - `RequiredMedicalLevel`;
  - `EffectStrength` 0.5–1;
  - `Course`: `none`, `curing`, `holding` (이 질병을 억제하는 것뿐) 또는 `aftercare`;
  - `CourseDaysLeft`, `CourseHerbId`;
- 군집단에서도 `Treated`

글쓰기

| 전화 | 그 역할은 |
|---|---|
| `Hospitals.AddHerbs(modId, settlementId, herbId, bundles)` | 한 장소로 약초를 가져옵니다 (카라밴, 약초의 탐구), 원하면 생산 한계를 넘어서서 한 번에 최대 10000개까지. 새로운 주식을 반환합니다. |
| `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` | 도난, 화재, 징발 등으로 약초 수량을 줄입니다. 보유량은 영 아래로 내려가지 않습니다. |
| `Hospitals.SetHospitalLevel(modId, settlementId, level)` | 병원 또는 병원을 1–3 구축하거나 손상된 것처럼 설정합니다. 건설 지점은 유지됩니다. `false` 마을을 위해서요. |
| `Diseases.StartTreatment(modId, heroId, diseaseId, settlementId, herbId = null, payerId = null)` | 병원이 하는 것처럼 게임 히어로의 한 병에 대한 코스를 시작합니다. `herbId = null` — 병원 치료 (공용 허브, x1.0), 또는 그 주식에서 한 허브; 코스는 그 허브의 뭉치를 취합니다 (`false` 존재하지 않는 경우). `payerId` 보통의 가격을 지불 (`false` 금이 부족하면), `null` — 무료. 병에 걸리기엔 너무 약한 허브가 그 병을 지탱하는 것뿐이죠. `false` 코스나 그 후 치료가 진행되는 동안 |
| `Diseases.StartTroopTreatment(modId, partyId, diseaseId, settlementId, herbId = null, payerId = null, prisoners = false)` | 병사 집단의 병병 (또는 포로) 에 대해서도 동일합니다. 질병의 최악의 치료되지 않은 파동에 대한 한 코스 (파는 자신의 진전을 유지하고 가입하지 않습니다), 병병 병자당 0.2 팩; `false` 물량이 전체 파동을 덮지 않는 경우. |
| `Diseases.StopTreatment(modId, heroId, diseaseId = null)` / `StopTroopTreatment(modId, partyId, diseaseId = null, prisoners = false)` | 코스와 후 치료가 이제 끝나고 있습니다. 아무것도 환불되지 않습니다. |
| `Diseases.GiveProtection(modId, heroId, herbId, days = 0)` | 게임 히어로를 풀로 보호합니다. 무료이며 주식에서 아닙니다 (하물, 모드의 약): `days` (0 = 풀의 자신의 기간, 최대 365). 오래된 보호를 대체합니다. |
| `Diseases.RemoveProtection(modId, heroId)` | 약초 보호가 없어집니다. |

```csharp
// A herbalist's caravan brings rare herbs to Pravend
AIInfluenceApi.Hospitals.AddHerbs("my_mod", "town_V1", "herb_rare", 20);

// A lord with a plague is treated with the legendary herb at his own cost, if the place has it
var plague = AIInfluenceApi.Diseases.GetHeroDiseases("lord_1_1").FirstOrDefault(d => d.Severity >= 5);
if (plague != null)
    AIInfluenceApi.Diseases.StartTreatment("my_mod", "lord_1_1", plague.DiseaseId, "town_V1", "herb_legendary", payerId: "lord_1_1");
```

---

## ⚔️ 전투 및 부대 지휘 (API 6)

현장 전투에서 (그리고 정착촌 내부의 무장 전투에서) Lords는 AI를 통해 그들의 군대를 지휘합니다 `AIInfluenceApi.Battle` 추가 모듈이 현장을 읽고 명령들을 듣고, 자신의 명령을 내리고 지휘관들에게 새로운 명령을 가르칠 수 있게 합니다.

여기 모든 것은 이런 전투 안에서만 작동하고, 주선에서만 작동합니다. 외부에서는 반환 `null` 또는 빈 목록을 읽고 반환 `false`를 작성합니다. 플레이어가 시스템을 작동하는지 여부는: `AIInfluenceApi.Features.BattleTactics`.

형성은 모든 곳에 하나의 이름을 가지고 있다: `T<team index>F<slot>` 예를 들어 `T1F2`. 전 전투에도 마찬가지입니다. 게임 객체: `Mission.Current.Teams.First(t => t.TeamIndex == info.TeamIndex).GetFormation((FormationClass)info.FormationIndex)`.

### 읽기

| 전화 | 주는 것 |
|---|---|
| `Battle.Get()` | `BattleInfo`: 시간, 팀, 각 팀의 지휘관과 구성원 |
| `Battle.GetFormation("T1F2")` | 하나의 형식 |
| `Battle.GetCommanders()` | 누가 지금 인공지능을 통해 지휘하고, 어떤 형성을, 그의 마지막 계획을 |
| `Battle.IsActive` | 인공지능 명령에 대한 전투가 진행되고 있는지 |

`BattleFormationInfo`: `Kind` `Men` `Lost`, `LostLastMinute`, `Morale`, `Tier`, `X`/`Y`, `Bowshot`, `Movement` (충전, 진전, 이동, 붙잡기, 후퇴, 후퇴), `MoveX`/`MoveY`, `TargetId`, `Arrangement`, `CustomOrder`, `HoldingFire`, `Dismounted`, `Combat` (무직하고, 함께 싸우고, 미직하고, 싸우고, 도망치고), `CaptainId`, `NearestEnemyId`, `NearestEnemyDistance`, `Word` (사령관의 서식 순서).

`Control` — 이제 결성을 결정하는 자: `player`, `ai_commander` (AI를 통해 호스트의 주인), `ai_captain` (AI를 통한 자신의 캡틴), `native` (게임의 전투 AI), `mod` (Add-on 모듈의 명령에 의해 유지됩니다).

### 명령

```csharp
// Cavalry T1F3 charges the enemy archers T0F2; for 60 seconds its own commander leaves the order alone.
bool ok = AIInfluenceApi.Battle.GiveOrder("my.mod",
    new BattleOrder { Formation = "T1F3", Movement = "charge", Target = "T0F2" },
    out string refusal, holdSeconds: 60);

// Give the formation back to its commander (or to the game's battle AI when it has none).
AIInfluenceApi.Battle.ReleaseFormation("my.mod", "T1F3");
```

단어들은 AI 지휘관들이 사용하는 단어들이다: `Movement` — `charge`, `advance`, `move` (필요 `X` 및 `Y`), `hold`, `fall_back`, `follow`, `retreat`, `auto` (게임의 전투 AI로 돌아가); `Arrangement` — `line`, `shield_wall`, `loose`, `circle`, `square`, `skein`, `column`, `scatter`; `Form` — `deep`, `wide`, `wider`; `Firing` — `fire_at_will`, `hold_fire`; `Mount` — `mount`, `dismount`. 오직 정해진 것이 변화한다.

- 모든 팀의 구성은 명령할 수 있습니다.
- `holdSeconds` 인공지능 지휘관이나 캡틴을 가진 포메이션에 있어서 중요한 것은 하나 없는 조직은 당신이 풀 때까지 순서를 유지합니다.
- 명령이 수행되지 않을 때 `GiveOrder`는 반환 `false` 및 `refusal` 왜 (분야 밖의 포인트, 통로가 없습니다, 형성은 이미 그렇게합니다, 다른 추가 모듈의 거부권).

| 전화 | 이 경우 | 다시 가져와 |
|---|---|---|
| `GiveOrder(modId, order, out refusal, holdSeconds)` | 포메이션에 명령 | `ReleaseFormation` |
| `TellCaptain(modId, formationId, text, from)` | 말 그대로 정해진 명령: 캡틴은 다음까지 직접 수행합니다. 생각하는 캡틴을 훈련시켜야 한다 | `ClearWord` |
| `SubmitPlayerCommand(modId, text)` | 플레이어의 이름으로 말하는 명령, Alt+B와 같은 | — |
| `RequestDecision(modId, heroId, reason)` | 지휘관은 자신의 차례가 아닌 지금 결정합니다. `reason` 그는 ("강호가 도착했습니다") | — |
| `Shout(modId, heroId, text)` | 경기장에서 영웅이 이런 말을 울고: 메시지 로그, 머리 위에 문자, 목소리 같은 청취 규칙을 따르고 | — |

### 지휘관들에게 알려졌던 말

| 전화 | 어디로 가는지 | 제거함 |
|---|---|---|
| `SetRules(modId, text)` | 모든 인공지능 지휘관의 전투 규칙 (영어로는 길이 제한이 없습니다), 플레이어의 규칙 파일에 따라 | `SetRules(modId, null)` |
| `SetCommanderNote(modId, heroId, text)` | 한 장군 또는 사령관의 각 결정에 표시된 노트 (장량 제한이 없습니다) | `SetCommanderNote(modId, heroId, null)` |

규칙은 사령관의 인공지능 요청의 고정된 부분입니다. 거의 변경하지 않습니다. 모든 변경은 사령관이 다시 읽게 합니다. 메모는 변하는 부분에 앉아 아무것도 깨지 않습니다.

### 누가 지휘하냐?

| 전화 | 이 경우 | 무제한 |
|---|---|---|
| `SetTeamAiCommand(modId, teamIndex, false)` | 팀에 대한 인공지능 명령을 끄습니다. 게임의 전투 인공지능은 포메이션을 이끌고, 요청이 없습니다. | `true`와 같은 호출 |
| `SetHeroAiCommand(modId, heroId, false)` | 한 게임 영웅, 지휘관 또는 캡틴도 마찬가지입니다. | `true`와 같은 호출 |
| `SetCommander(modId, teamIndex, heroId)` | 팀의 지휘관 (그 팀의 현장에서 살아있는 게임 영웅) | `SetCommander(modId, teamIndex, null)` |

이 모든 것은 전투가 끝날 때까지 지속됩니다. 플레이어의 명령은 받아들일 수 없습니다.

### 당신 자신의 명령

추가 모듈은 지휘관에게 새로운 순서를 가르칠 수 있습니다 명령은 내장된 명령에 따라 나열되어 있습니다. 인공지능 지휘관은 자신이 원하는 대로 선택하고, 당신의 코드가 실행합니다. 플레이어는 단어로 명령할 때 그것을 사용할 수 있습니다.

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

| `Kind` | 인공지능이 어떻게 작성하는지 | 이 경우 |
|---|---|---|
| `Movement` | `"movement": "feigned_retreat"` | 움직일 수 있는 방법 또는 싸우는 방법; 현행 운동 순서를 대체한다 |
| `Arrangement` | `"arrangement": "tortoise"` | 형성의 형태 |
| `Extra` | `"special": "war_cry"` | 다른 모든 것, 일반적인 필드 옆에 |

- 이름: 작은 글자, 숫자 및 `_`, 2~40개의 기호, 내장 명령과 다른 추가 모듈의 명령과는 다릅니다.
- `Description` 요구됩니다. 모델은 주문이 무엇을 하는지, 언제 적합하는지 그 자체로 학습합니다. 영어로 한 두 문장을 써라.
- `Execute` 지휘관으로부터 제공된 경우 `FormationId`, `TeamIndex`, `FormationIndex`, `CommanderId`, `Argument`, `TargetId` 및 `X`/ `Y`을 수신합니다.
- 군대가 명령을 받았을 때 귀환 `true` 거부, 반환 `false` 및 채우 `Refusal`: AI 지휘관에게 이유를 알려지고 다시 결정합니다.
- 군대를 직접 옮길 수 있어 이 행정은 시간이 걸리면, 자신의 `MissionBehavior`에서 운전하십시오; `Movement` 명령이 실행되는 동안, 지휘관의 현장 보고서는 포메이션이 "신신_퇴"를 수행하는 것으로 나타내고 `BattleFormationInfo.CustomOrder` 이름을 지고 있습니다. 다음 동작 명령은 정해집니다.
- 명령을 삭제: `UnregisterOrder(modId, name)`.

### 전투 사건

`AIInfluenceApi.Battle.<Event> += ...`로 가입하세요. 모두 주선에 도착합니다.

| 사건 | 언제 |
|---|---|
| `Started` / `Ended` | 인공지능 지휘와의 전투가 시작 / 끝났습니다 |
| `OrderChecking` | 명령은 실행될 예정입니다 (AI 지휘관, 플레이어의 말 또는 추가 모듈). `Cancel = true` 중지하고, 지휘관에게 알려진다 `CancelReason` |
| `OrderGiven` | 명령이 시행되었다; `Order` 실제로 변경된 것만이 포함됩니다 |
| `ShoutChecking` | 지휘관이 외치려고 합니다: `Text` 교체될 수 있습니다, `Cancel = true` 그를 침묵으로 유지합니다 |
| `CommanderShouted` | 지휘관이 외쳤다. `PlayerNear` |
| `CommanderChanged` | 팀의 지휘관이 바뀌었습니다. |
| `WordGiven` | 캡틴은 단어로 정적 명령을 받았습니다 (플레이어, AI 지휘관 또는 추가 모듈에 의해) |
| `PlayerCommanded` | 플레이어는 단어로 명령을 내렸다 (AI가 명령을 내리기 전에) |

```csharp
// The king forbade retreat: nobody leaves the field.
AIInfluenceApi.Battle.OrderChecking += info =>
{
    if (info.Order.Movement == "retreat") { info.Cancel = true; info.CancelReason = "the king forbade retreat"; }
};
```

## 👶 출생 및 부모 관계 (API 6)

`AIInfluenceApi.Family` 섹션 메인 스레드만; 플레이어는 `main_hero` ID에 있습니다.

어떻게 AI Influence 게임 데이터로 사람들이 알고 있는. 진실은 분리되어 어머니에게만 알려집니다.

- 결혼한 여성의 아이가 다른 남자에게 태어난 남편은 아버지로 기록되어 있고, 아이는 그들의 혈통에 살고 있습니다. 진짜 아버지를 아는 사람은 엄마뿐이야
- 결혼하지 않은 여성 (가족을 가진) — 아이는 게임의 데이터에 아버지가 없으며 어머니의 가족에 살고 있습니다. 아버지가 나타난 것은 그의 이름이 붙었을 때입니다. 어머니의 말과 남성의 동의에 의해, 그에게 아이를 주거나 어머니와 결혼함으로써.
- 아빠가 누군지 모드는 친밀감의 일정을 지고 있어요 임신 중 여성과 성관계를 맺은 남자는 `ConceptionWindowDays` 출생의 소식을 그녀의 가까운 사람으로서 듣고 아이가 그의 것일 수 있다는 것을 알고 있습니다. 오직 그러한 남자 (또는 실제 아버지) 만이 본인의 NPC에 의해 이름을 붙여질 것이다.
- 게임 속에서 태어난 아이는 죽은 상태로 죽습니다. 게임 영웅은 존재하지 않습니다. 그러한 출생의 아버지도 이름을 붙일 수 있지만, 그 기록은 21일 동안 지속됩니다.

### 읽기

| 전화 | 환불 |
|---|---|
| `Family.GetParentage(childId)` | `ParentageInfo`: `MotherId`, `FatherId` (아버지는 사람 들 이 알고 있다; `null` — 이름이 없다), `RealFatherId` (아버지는 어머니만이 알고, 다른 경우), `MaybeFatherIds` (명명 을 붙일 수 있는 사람), `ClanId`, `IsAlive`, `IsMinor` |
| `Family.GetRecentBirths()` | 지난 21일 출산과 뉴스는 "아버지가 이름이 붙었다" (`IsNaming`), 가장 최근에 처음: `BirthInfo` `MotherId`, `FatherId`, `RealFatherId`, `MaybeFatherIds`, `ChildIds`, `Stillborn`, `DaysAgo`, `SettlementId` |
| `Family.GetChildrenWithoutFather(motherId)` | 이 엄마의 살아 있는 자녀들은 아버지도 없는 사람들 앞에서 |
| `Family.GetIntimacies(womanId)` | 저널 "이 여자와 누가 누웠고 언제" (`IntimacyRecord`: `ManId`, `DaysAgo`); 임신 기간 동안 보관 |
| `Family.ConceptionWindowDays` | 임신 후 어느 쪽이든 남자 는 아이를 자기 것 이라고 생각 할 수 있는 몇 일 (3일 가 보통 36일 가 되는 임신) |

### 글쓰기

| 전화 | 그 역할은 | 다시 가져가는 것 |
|---|---|---|
| `Family.NoteIntimacy(modId, womanId, manId, daysAgo = 0)` | 저널에 친밀감을 작성합니다. 자신의 친밀감을 가진 추가 모듈 (제곱 사이의 NPCs, 예를 들어). 임신이 시작되지 않습니다. | `Family.ForgetIntimacy(modId, womanId, manId)` — 얼마나 많은 항목이 삭제되었는지 반환합니다. |
| `Family.NameFather(modId, childId, manId)` | 남자의 이름을 아버지로 남자의 앞에 붙여줍니다. 그는 게임에서 아버지로 기록되어 있고, 아이는 사는 곳에서 남아 있습니다. 추가 모듈은 살아있는 성인 남자의 이름을 붙일 수 있습니다. 만약 그가 진짜 아버지가 아니라면, 진짜 남자는 어머니와 함께 남아 있습니다. `false` 아버지가 이미 이름이 붙었을 때 | `Family.UnnameFather(modId, childId)` |
| `Family.UnnameFather(modId, childId)` | 아버지는 다시 사람들에게 알려지지 않았습니다. 기록된 사람은 어머니에게 알려진 진정한 아버지로 남아 있습니다. `false` 어머니 남편의 자녀 | `Family.NameFather` |
| `Family.SetRealFather(modId, childId, manId)` | 엄마만 아는 아빠를 설정합니다. 사람들이 알고 있는 것을 바꾸지 않는다 | `null`와 같은 호출 |
| `Family.AddMaybeFather(modId, childId, manId)` | 한 명의 아이를 낳은 아버지라고 불릴 수 있는 사람에게 | `Family.RemoveMaybeFather(modId, childId, manId)` |
| `Family.HandOver(modId, childId, toParentId)` | 어린 아이를 다른 부모의 클랜에 옮기는 것은 대화와 같은 규칙입니다. 그들은 어머니와 아버지입니다. 서로 결혼하지 않습니다. 아이는 기증자의 클랜에서 살고 있습니다. 아직 이름이 알려지지 않은 아버지가 | 다른 쪽으로 넘겨줘 |

### 사건

`AIInfluenceApi.Family.Events.<Event> += ...`로 가입하세요.

| 사건 | 언제 |
|---|---|
| `PaternityDeciding` (`BirthDecision`) | 게임은 방금 아이를 낳았고, 모드는 아직 아무것도 바꾸지 않았습니다. `Handling` 모드가 할 예정인 것을 포함합니다: `Vanilla`, `HusbandAsFather` 또는 `MotherAlone`. 게임 결정에 따라 아버지와 클랜을 유지하도록 설정 `Vanilla` 출생 소식은 어느 쪽이든 기록되어 있습니다. |
| `ChildBorn` (`BirthInfo`) | 출생은 기록되었습니다. 사람들은 아버지가 누구인지, 그가 실제로 누구인지, 아이가 자신의 것이라고 생각할 수 있는 |
| `FatherNamed` (`FatherNamedInfo`) | 아버지 이름이 사람들에게 알려졌습니다. `By`: `Word` (어머니의 말과 남성의 동의) `HandOver`, `Marriage`, `Mod`. 죽은 출생의 경우 `ChildId`는 `null`이며 `Stillborn`는 `true` |
| `ChildHandedOver` (`ChildHandOverInfo`) | 자녀가 다른 부모로 이주한 경우: `FromId`, `ToId`, `FatherNamed` |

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

## 🌍 게임 세계에서의 AI 행동 (API 8)

부문 `AIInfluenceApi.Embodiment`. 메인 스레드만; 플레이어는 `main_hero` ID에 있습니다.

> 초기 버전. 시스템은 새로운 (AI Influence 8.0) 이며 변경됩니다. 기능의 이름과 필드를 하드코드하지 마십시오. `Embodiment.GetCapabilities()`에서 읽어보십시오.

AI Influence 탐구, 세계 이벤트 또는 통치자의 진술의 텍스트는 게임에서 어떤 것이 나타나는지를 결정하는 별도의 인공지능 요청에 의해 읽는다. 그 결과 단계적인 시나리오가 됩니다.

- 존재 (`Beings`) — 본문에서 언급된 존재 게임에서 실제적인 것 (게임 영웅, 클랜, 왕국, 정착지, 은둔지, 군집) 또는 설명에서 만들어진 것: 지도에 군집, 현상의 물건, 사람이, 현상의 주민을 표시합니다.
- **행위 (`Runs`, 층 `does`) — 생물의 활동**: 여행, 순찰, 물품을 운반, 군대를 모집.
- **시계 (`Runs`, 계층 `watch`) 게임에서 주목해야 할 사항은**: 파괴된 군집, 잡은 물건, 팔린 상품, 죄수 해방. 실현된 시계는 "단계가 완료되었습니다".
- 사실 (`Facts`) 이미 일어난 일, 코드에서 작성된 라인 나중에 일어난 사건과 진술은 그것으로부터 기록되고, 등장인물들은 그것으로부터 이야기한다.

무대화된 시나리오는 어떤 일이 진행되고 있는 동안 살아가고, 그 후에 종결됩니다. 진짜 상주들은 자신의 사업으로 돌아가고, 군대의 군대를 포로로 편입하고, 사물을 무대 밖으로 꺼냅니다. 사실들은 기록되어 있습니다.

이 시스템은 절대 하지 않습니다. 그리고 당신의 무대화된 시나리오도 하지 않습니다. 그것은 전쟁이나 평화를 선언하지 않습니다. 결과는 게임에서만 나온다.

시스템이 작동하는지 여부는: `Features.WorldActions` (세계 이벤트, 진술 및 추가 모듈의 단계적 시나리오) 및 `Features.AdvancedQuests` (쿼터).

### 읽기

| 전화 | 환불 |
|---|---|
| `Embodiment.GetActive()` | 진행 중인 또는 폐지되고 있는 단계적 시나리오, 가장 오래된 시나리오 (`StagingInfo`) |
| `Embodiment.GetAll()` | 전체 기록, 완성된 기록 또한: 그들의 사실들은 보존됩니다 |
| `Embodiment.Get(stagingId)` | id (`stage_12`) 에 따라 단계별 시나리오가 하나, 완료되거나 완료되지 않은 경우 |
| `Embodiment.GetBySource(source)` | 한 소스의 활성 단계적 시나리오: `quest:<quest id>`, `event:<event id>`, 당신의 `mod:<modId>:<key>`. 한 원천은 여러 가지 있을 수 있습니다. 탐구는 업데이트마다 다시 읽습니다. |
| `Embodiment.GetOwn(modId, key = null)` | 추가 모듈의 적극적인 단계적 시나리오; 키와 함께 |
| `Embodiment.GetFor(gameId)` | 이 게임 영웅, 군집, 정착지, 부족 또는 왕국이 참여하는 적극적인 무대 시나리오 |
| `Embodiment.IsCreatedParty(partyId)` | 군집은 단계적인 시나리오로 만들어졌으며 여전히 사업에 관한 것입니다. |
| `Embodiment.IsLedParty(partyId)` | 군대의 그룹 (진짜 군주 또는 만든 군주) 은 지금 단계적인 시나리오에 의해 이끌려집니다. 인공지능을 가만히 두거나, 먼저 단계적인 시나리오를 취소해 |
| `Embodiment.GetCapabilities()` | 엔진이 실행할 수 있는 모든 것 (`does`) 과 주목할 수 있는 것 (`watch`), 필드와 의미와 함께 |
| `Embodiment.SourceOf(modId, key = null)` | 당신의 단계적 시나리오의 원천: `mod:<modId>` 또는 `mod:<modId>:<key>` |

`StagingInfo`: `Id`, `Source`, `SourceKind` (`quest`, `event`, `statement`, `mod`), `SourceId` (탐색 또는 이벤트의 아이디; 추가 모듈의 키), `ModId`, `Key`, `AuthorId`, `What`, `Words` ( 텍스트 자체), `Beings`, `Runs`, `Facts`, `CreatedDay`, `Closing`, `Done`, `Description` (영어 한 줄에서 단계적 시나리오 ∼ 이벤트, 진술 및 캐릭터에 대한 이야기 방식). 그것은 순간입니다. 당신이 그것을 얻은 후에 변하지 않습니다.

`StagedBeingInfo`: `Ref` (단계된 시나리오 내부의 짧은 이름), `Kind` (`StagedBeingKinds`), `GameId` (게임의 아이디; 여러 군대의 그룹을 가진 클랜을 위해 코마로 분리된; `null` 사물과 주민을 위해), `Created` (단계 된 시나리오 또는 실제로 만들어졌습니다), `Name`, `Count`, `SettlementId` 및 `Inside` ( 사물이 있는 곳이나 주민들이 서있는 곳), `GoodsItemId` (게임 아이템 사물이 플레이어의 손에됩니다). `Gone`

`StagedRunInfo`: `Layer` (`does` / `watch`), `Name` (능력), `Who` (존재의 `Ref`), `Label` (시계의 레이블), `State` (`waiting`, `running`, `done`, `failed`), `FailReason`, `Fields` (입문 필드 텍스트로), `Target` 및 `Progress` (시계는: 얼마나 많은 유닛을 기다리고 있으며 얼마나 많은 것이 완료되었는지 △ 물건의 조각, 동전, 남자; 일반 시계의 1 개).

### 거절 및 취소

| 전화 | 그 역할은 |
|---|---|
| `Embodiment.Events.Checking` (`StagingCheck`) | 단계적 시나리오가 받아들여질 예정입니다. `check.Refuse("reason")` 모든 것을 멈추게 합니다. 탐구, 사건 또는 진술은 단순한 단어로 유지됩니다. |
| `Embodiment.Cancel(modId, stagingId)` | 각종 시나리오를 없애버립니다. 행위는 멈추고, 주인들은 자기 사업으로 돌아가고, 군대가 집으로 걸어 갈 수 있게 하고, 모든 것이 제거됩니다. 기록된 사실이 남아있죠. 당신이 취소한 단계적 시나리오의 탐구 또는 이벤트는 단순한 텍스트로 진행됩니다. |
| `Embodiment.CancelOwn(modId, key = null)` | 추가 모듈의 단계적 시나리오를 줄이고, 얼마나 많은 |

### 당신 자신의 시나리오

두 가지 방법이 있습니다. 두 가지 모두 "세계에서 인공지능 행위" 설정이 작동하는 동안 작동합니다. 나중에 꺼지면, 단계적 시나리오는 다른 모든 것과 마찬가지로 끝납니다.

준비된, 인공지능이 없습니다 — `Embodiment.Stage(modId, draft)`. 누가 존재하는지, 무엇을 하고 있는지, 무엇을 지켜야 하는지 알려주세요. 엔진은 인공지능의 스테이지화된 시나리오를 확인하는 방식과 마찬가지로 드래프트를 확인합니다. 그것은 무엇이 진짜인지 찾아내고 나머지는 만들어내고 실행할 수 없는 것을 떨어뜨리는 이유가 있습니다. 환불 `StagingResult`: `Id` 그리고 `Accepted`, `Problems` (무엇이 떨어졌는지 그리고 왜 그런지; 단계적 시나리오를 부분적으로 받아들일 수 있습니다), `Pending` (초안에는 새로운 사람이 있습니다. 인공지능이 먼저 쓴 캐릭터입니다 `Accepted` 또는 `NotStaged`).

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

초안의 규칙:

- `Real` 게임의 진짜 존재입니다. 그 다음에는 더 이상 필요하지 않습니다. `Real` 없이는 엔진은 `party` `thing`, `person`, `resident`. 식민지, 족속, 왕국은 만들 수 없습니다.
- `Looks` `Goods`, `Carries`의 단어는 단순 영어로 되어 있습니다. 엔진은 게임의 카탈로그 (군, 사물의 모델, 상품) 에서 검색합니다. 먼저 가장 중요한 말.
- 자신의 주인을 가진 한 편의 군대의 그룹 (`Of`는 klan ID) 은 진정한 자유 주인이 수행합니다. 새로운 군대의 그룹은 존재하지 않을 때만 제기됩니다.
- 물품의 척도 (`Goods`) 로 불리는 것은 플레이어의 손에 있는 게임 아이템이 된다. 실제 물체는 이미 현장에 있는 경우에 사용된다.
- `Commands = true` (필요 `AuthorId`): 작가는 자신의 사람들에게 명령을 내리는데 있어서, 이는 선언에서 통치자가 하는 것과 같다. 그 때만 그의 사람들이 움직일 수 있습니다.
- 능력과 필드의 이름은 `GetCapabilities()`에서 나온다. 존재의 이름을 붙인 필드는 같은 드래프트의 `Ref` 또는 실제 아이디를 취합니다. 또한 모든 증서는 `days` (이 기간이 지나면 종료됩니다) 및 `until` (시계의 표지판: 그것이 실현되면 종료됩니다) 를 포함할 수 있습니다. `whom` `caravans`, `villagers`, `bandits`, `lords`, `main_hero`, 부족이나 왕국 아이디 또는 `Ref`
- 세계 이벤트, 진술 및 참여자들은 당신의 무대화된 시나리오를 알고 있습니다. 그들은 `What`, `Words` 그리고 사실들을 읽습니다.

문자에서 인공지능으로 — `Embodiment.StageText(modId, key, text, authorId = null, what = null, commands = false, knownIds = null)`. 어떤 언어로 된 텍스트는 세계 이벤트와 같은 방식으로 진행됩니다. 인공지능은 게임에서 어떤 것이 나타나는지를 결정합니다. 한 번의 짧은 요청 ( 텍스트에는 `knownIds`에 포함되지 않은 이름이 있는 경우 두 번) 의 비용이 발생합니다. `true` — 텍스트가 가져온 것; 어떻게 끝나는지는 소재와 함께 `Accepted` 또는 `NotStaged`로 표시됩니다.

```csharp
AIInfluenceApi.Embodiment.StageText("my_mod", "rumour_17",
    "They say a gang has turned up near Savent and robs the grain carts.",
    what: "A rumour spread by the mod My Mod", knownIds: new[] { "village_V3_2" });
```

당신만의 사실 — `Embodiment.AddFact(modId, stagingId, text)`: 실제로 일어난 일에 대한 한 줄입니다. 인물들은 나중에 사실에서 말하고 사건들은 그것으로부터 기록되어 있기 때문에 계획이나 추측을 넣지 마십시오. `Embodiment.RemoveFact(modId, stagingId, text)`로 다시 가져오세요.

| 추가 | 어떻게 되돌릴 수 있을까요? |
|---|---|
| `Embodiment.Stage`, `Embodiment.StageText` | `Embodiment.Cancel(modId, stagingId)` 또는 `Embodiment.CancelOwn(modId, key)` |
| `Embodiment.AddFact` | `Embodiment.RemoveFact(modId, stagingId, text)` |

### 사건

가입자: `AIInfluenceApi.Embodiment.Events.<Event> += ...`

| 사건 | 언제 |
|---|---|
| `Checking` (`StagingCheck`) | 단계적 시나리오가 받아들여지기 전에 거절할 수 있다 (이하 참조). `Staging.Id` 아직 `null`, 만들어야 할 존재들의 아이디는 아직 알려지지 않았습니다. |
| `Accepted` (`StagingInfo`) | 단계적인 시나리오가 받아들여졌습니다. 그 존재들이 존재하고, 그 행위들은 줄을 서고, 그 시계는 설정되어 있습니다. |
| `NotStaged` (`StagingRefusal`) | 텍스트가 읽혀진 후 아무것도 나오지 않았습니다. 무대에 올릴 것이 없었고, 엔진이 모든 것을 떨어뜨렸거나, 추가 모듈이 거절하거나, 인공지능 요청이 실패했습니다. `Reasons` 영어로 되어 있습니다 (공허가 될 수 있습니다) |
| `FactRecorded` (`StagingFactInfo`) | 게임에서 실제로 무슨 일이 일어났는지 기록되었습니다. |
| `RunEnded` (`StagingRunEvent`) | 엔트리 종료: 시계가 실현되었거나 행위가 수행되었다 (`done`), 또는 실패 (`failed`, 이유는 `FailReason`). 단계적 시나리오가 끝날 때까지 단축된 항목은 하나씩 보고되지 않습니다 — `Closed` 대신 들어옵니다 |
| `Closed` (`StagingInfo`) | 단계적 시나리오는 그 자체로, 탐구 또는 사건의 끝으로, 설정에 의해 또는 `Cancel` |
| `Noticed` (`WorldNotice`) | 게임이 어떤 것을 보고했습니다. 어떤 단계적 시나리오가 그것을 지켜보고 있는지 여부 |

`WorldNotice` 게임 보고의 스트림 자체, 시계 작업에서, 한 장소에서 수집: `Kind` (`WorldNoticeKinds`), `HeroId`, `PartyId`, `SettlementId`, `ItemId`, `Amount`, `What`, `Text`.

| `Kind` | 무슨 일이 있었지? |
|---|---|
| `sold`, `bought` | 플레이어는 매출시장에서 상품을 판매하거나 구매한다 (`ItemId`, `Amount`, `SettlementId`) |
| `given`, `received` | 플레이어는 금 (`ItemId` = `null`) 또는 상품을 제공하거나 받았으며: 게임 영웅, 군집, 정착지, 거주자 |
| `prisoners_handed`, `recruited` | 플레이어는 포로 또는 채용된 사람들을 정착촌에 넘겨주었다`Amount` |
| `tournament_won`, `entered` | 플레이어는 토너먼트에서 승리하고 합의에 참여한다. |
| `captured`, `freed`, `died` | 게임 영웅이 포로로 잡혔고, 다시 자유로웠어요 `Text`), 죽었어 |
| `built`, `cleared` | 한 마을에서 건물이 완공되었다`What`; 불법범들의 은신처가 청소되었다 |
| `talked`, `settled` | 플레이어는 주거에 대해 표기된 주거와 이야기했습니다. 누군가가 주거에 대한 요청에 따라 행동했습니다. |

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

## 🔔 이벤트

핸들러는 메인 스레드에서 실행된다 (이하 `ReplyReceived` 및 `DiplomacyChecking`를 제외하고). 한 핸들러의 예외는 다른 핸들 또는 모드에 영향을 미치지 않습니다 (처음 3 번 기록됩니다).

| 사건 | 언제 |
|---|---|
| `Events.NpcSpoke` (`NpcLine`) | 한 NPC 선이 전달되었습니다: 대화 창 또는 장면 순환 ( NPCs 서로 대화하는). |
| `Events.PlayerSpoke` (`PlayerLine`) | 플레이어는 창이나 둥근 둥근 곳에서 NPCs에게 무언가를 말했다. |
| `Events.WorldEventAdded` (`WorldEventInfo`) | 세계 이벤트가 추가되었습니다 (모드 또는 추가 모듈에 의해). |
| `Events.ReplyReceived` (`NpcReply`) **(API 2)** | 모델의 답이 도착했고, 그 동작은 아직 읽히지 않았습니다. 명령 목록은 편집할 수 있습니다. 주선이 아닙니다. |
| `Events.NpcLineApplied` (`NpcLine`) **(API 2)** | 라인의 효과는 적용됩니다: 관계, 전송, 결정, 내장 및 추가 모듈 액션. |
| `Events.IntimacyHappened` (`IntimacyInfo`) **(API 2)** | 플레이어가 NPC와 친밀한 상호작용이 이루어졌으며, 이미 개념이 결정되었습니다 (소연이 작성되었습니다). 두 가지 NPCs 함께 raise none — 자신의 저널에 작성 `Family.NoteIntimacy` 대화 창에서는 라인의 추가 모듈 동작이 끝나고 `NpcLineApplied` 이전에 나타난다. |
| `Events.MarriageHappened` (`MarriageInfo`) **(API 2)** | AI Influence 두 명의 영웅과 결혼했어요. |
| `Events.RequestStarted` / `Events.RequestFinished` (`AiRequestInfo`) **(API 2)** | 인공지능에 문자 요청이 보내졌습니다 / 종료되었습니다: 대화 라인, 세계 이벤트, 진술, 편지, 판결 및 그 외. |
| `Events.HeroDied` (`DeathInfo`) **(API 2)** | 게임 영웅이 죽었어 |
| `Events.BecameHero` (`PromotionInfo`) **(API 2)** | 거주자 또는 군인은 게임 영웅이되었습니다. 그들의 아이디는 `scene_agent_N`에서 게임 영웅 아이디로 변경되었습니다. |
| `Events.StatementMade` (`KingdomStatementInfo`) **(API 2)** | 통치자가 공개적으로 선언했습니다. |
| `Events.DiplomacyChecking` (`DiplomacyActionInfo`) **(API 2)** | 통치자의 인공지능은 외교적 조치를 취하고 있습니다. `Cancel = true` 이를 막기 위해 설정됩니다. 주역에서 벗어날 수도 있습니다. 자신의 데이터로 결정하세요. |
| `Events.DiplomacyTaken` (`DiplomacyActionInfo`) **(API 2)** | 통치자의 인공지능은 외교적 행동을 취했습니다. |
| `Events.LawsChanged` (`LawChangeInfo`) **(API 2)** | 통치자의 인공지능은 왕국의 법칙을 바꾸었습니다. |
| `Events.LetterDelivered` (`LetterInfo`) **(API 2)** | 한 NPC의 편지가 플레이어에게 도착했다. |
| `Events.DiseaseAppeared` (`DiseaseInfo`) **(API 2)** | 질병이 나타났습니다. `Origin`: `event` (세계 행사에서 발생한 발병), `seasonal`, `spread` (새로운 곳으로 옮겨졌다), `mod`. |
| `Events.HeroFellIll` / `Events.HeroRecovered` (`HeroDiseaseChange`) **(API 2)** | 게임 히어로가 병에 걸려 / 회복되었습니다. 질병으로 인한 사망은 `HeroDied`와 `Kind = "Disease"`로 나타난다. |
| `Events.QuarantineChanged` (`QuarantineInfo`) **(API 2)** | 격리 조치가 설정, 제거 또는 종료되었다 (`Quarantined`, `EndDay`). |
| `Events.HerbsBought` (`HerbPurchaseInfo`) **(API 4)** | 누군가가 허브를 구입했습니다: 플레이어 또는 인공지능 게임 영웅, 경, 유명 인 또는 마을 주민의 상장 (`ByAi`), 보호 또는 코스 (`Purpose`: `protection`/`treatment`), 어디서, 어떤 것, 몇 개의 뭉치 (군을 위해 둥글게) 그리고 얼마나 많은 것, 누가 치료됩니다 (`PatientId`). 재갑에서 돈을 지불하는 카라바나는 그 누구도 끌어내지 못하며 영웅이 없다 |
| `Events.TreatmentStarted` (`TreatmentStartInfo`) **(API 4)** | 코스는 시작되었다: 게임 영웅 또는 군대의 군인 / 포로, 어디, 돌봄 또는 허브, 치료 또는 단지 보유 (`HoldsOnly`), 날, 가격, 누가 시작 (`Origin`: `player`, `ai`, `mod`). |
| `Events.HospitalLevelChanged` (`HospitalLevelInfo`) **(API 4)** | 병원이나 병원은 그 수준을 바꿨습니다. |
| `Events.HerbsRanOut` (`HerbShortageInfo`) **(API 4)** | 한 잔디를 다 먹은 곳. 0.2마리의 잔디가 남아있지, 한 군인의 경로가 하나도 없다. 일반 허브 (`Strength` 1) 에 대해서는 새로운 허브가 나올 때까지 병원 치료가 없습니다. |

`NpcLine`: `SpeakerId` (게임 히어로 아이디; 레지던트 — `scene_agent_N`), `SpeakerName`, `SpeakerIsHero`, `Text`, `AddressedId`, `ListenerHeroIds`, `Place` (`DialogueWindow` / `SceneCircle`), `PlayerPresent`, `SettlementId`, `Actions` (선에 의해 명령으로 받아들여진 동작, 예를 들어 `attack:main_hero`, `mod:` 포함).

`PlayerLine`: `Text`, `AddressedId`, `ListenerHeroIds`, `Place`, `SettlementId`.

`IntimacyInfo`: `NpcId`, `PartnerId` (플레이어는 `main_hero`), `Conceived` ( 임신이 시작되었는지 여부), `MotherId`, `FatherId` (`null` 동성 커플), `SettlementId` (플레이어가 있는 곳; `null` 지도에), (API 6) `Id` (모든 상호 작용은 그 자체로, 또한 하루 한 쌍의 둘; 모든 핸들러에서 동일), `Day` (캠페인 시간은 며칠, 분자와 함께).

`MarriageInfo`: `FirstId`, `SecondId`, `PlayerInvolved`.

`AiRequestInfo`: `Id` (초와 끝에서 동일), `Kind` (`dialogue` — 대화 라인, 그렇지 않으면 작업 이름: `dynamic_event_generation`, `npc_letter_response`, `settlement_verdict`...; `raw` — 이름 없는), `Subject` ( `dialogue`: 스피커의 이름), `Success`, `Seconds`, `ReplyText` (모델의 원료 답변; 오직 `RequestFinished`에서만 성공). 인공지능 프로포트는 결코 제공되지 않습니다. 이미지, 비디오 및 음성 요청은 포함되지 않습니다.

`DeathInfo`: `HeroId`, `Kind` (`OldAge`, `Childbirth`, `Disease`, `Battle`, `Execution`, `Murder`, `Roleplay`...), `KillerId` (사람들이 알고 있는 살인자; 숨겨진 살인자는 밝혀지지 않았다), `SettlementId`, `WasRuler`, `CampaignDay`.

`PromotionInfo`: `OldId`, `HeroId`, `Name`, `SettlementId`.

`DiplomacyActionInfo`: `Action` (`DeclareWar`, `ProposePeace`, `AcceptPeace`, `ProposeAlliance`, `DemandTribute`, `ExpelClan`, `GrantFief`…), `KingdomId`, `TargetKingdomId`, `TargetClanId`, `SettlementId`, `Reason`, `Cancel`.

`LawChangeInfo`: `KingdomId`, `Changes` (`Kind`, `LawId`, `Name`). `LetterInfo`: `FromId`, `Text`.

한 줄의 이벤트 순서 `RequestStarted` → `RequestFinished` → `ReplyReceived` → `NpcSpoke` → `NpcLineApplied`. 대화 창 `NpcSpoke`에서는 선의 효과와 `NpcLineApplied` 후에 나타난다. 창문이 닫히면 시작되는 결혼식이나 싸움은 나중에 일어난다: 결혼식에는 `MarriageHappened` 원 `NpcSpoke` 및 `NpcLineApplied`에서 효과 후 둘 다 서로 이어집니다.

응답을 기다리는 타이머: 시작 `RequestStarted`, 켜지 마 `RequestFinished` 같은 `Id`.

---

## ⚠️ 규칙

- **`modId` — 1–60 기호**: 라틴 문자, 숫자, `_ . -` 당신 모드의 모든 통화도 마찬가지죠. `AIInfluenceApi.UnregisterAll(modId)` 이벤트 구독을 제외한 모든 것을 제거합니다 (규칙, 함수, 액션, 큐, 세계 데이터, 아이디 해결자, 문자 블록)
- 캠페인을 시작하기 전에 `OnSubModuleLoad` — 를 포함하여 언제든지 등록할 수 있습니다. 데이터 호출 (`Npcs`, `World`, `Scene`) 은 실행 캠페인을 필요로 한다. 게임 세션 전체에 등록이 생깁니다. 같은 이름을 다시 등록하면 오래된 이름을 대체합니다.
- 이벤트는 단순한 C# `event`s입니다. 한 번 가입하십시오 (예를 들어 `OnSubModuleLoad`). `+=`에서 `OnSessionLaunched`에서 핸들러는 두 번째 캠페인 로드 후에 두 번 실행됩니다; `UnregisterAll` 구독을 제거하지 않습니다.
- **액션은 두 종류의 대화로 제공됩니다**: `Conversation` (플레이어가 참여) 및 `Background` (NPCs 장면에서 서로 이야기, 플레이어는 가까이 있지 않습니다). 플레이어 체크에 관한 액션 `turn.PlayerPresent` `IsAvailable` 편지와 원격 회담은 아무런 행동도 받지 않습니다. 노트 및 턴 컨텍스트는 모든 종류의 경우입니다. `turn.Kind`
- 넣지 마세요 `AIInfluence.Modding.dll` 모드의 폴더에 참조만 (`Private = false`). 두 번째 로드된 복사본은 자체적으로 빈 저장소를 가지고 있습니다. 아무런 오류가 없이 인공지능 명령에 도달하는 것은 없습니다.
- 인공지능 프롬프트 기능 (`RegisterCharacterNotes`, `RegisterTurnContext`, `IsAvailable`) 및 아이디 해상기는 메인 스레드에서 종료될 수 있습니다. 읽기만, 빨리, 게임 변경은 없습니다. 그 중 예외는 단순히 텍스트를 제외하고 로그업됩니다.
- **AI의 다른 언어와 마찬가지로 영어로 AI Influence인공지능 응답**: 인공지능은 게임의 언어로 자체적으로 응답합니다.
- 라인 브레이크는 `\n`로 통일된다. 인공지능 프롬프트 텍스트 (세계 규칙, 캐릭터 노트, 턴 컨텍스트, 전투 규칙 및 노트) 는 결코 잘리지 않으며, 짧은 필드 (설명, 이유, 지역 뉴스 등) 도 없습니다. 텍스트 길이는 어디에도 제한되지 않습니다. 짧게 쓰여진 글은 플레이어의 시간과 비용을 절감합니다.
- 모드 로그 (`logs/mod_log.txt`) 에서 API과 관련된 모든 것이 태그되어 있다 `[MOD_API]`.

---

## 🧪 게임 내 확인

1. 세계 지배를 등록하고 캠페인을 시작하세요.
2. 누구든 물어봐 NPC 이 규칙에 따르면, 그들은 세상의 일부로 알고 있어야 합니다.
3. 가입하세요 `Events.NpcSpoke` 그리고 쇼 `line.Text` 과 `InformationManager.DisplayMessage` — 모든 선에 메시지가 표시됩니다.

---

## 📜 API 변경 내역

먼저 가장 새로운 것. 괄호의 숫자는 `AIInfluenceApi.Version`입니다.

API 9 · 퀘스트 라이프 사이클 및 진행 이벤트, 참가자 제어, 이동, 화물 및 실행 시간 버전 검사.

**AI Influence 8.0.1 (API 8)**
- "세계에서 인공지능 행위" (early version) 섹션 `AIInfluenceApi.Embodiment`: 스테이지 된 시나리오, 이벤트 (`Accepted`, `NotStaged`, `FactRecorded`, `RunEnded`, `Closed`), 게임의 보고서를 하나의 스트림 (`Noticed`), 거부 (`Checking`) 및 취소 (`Cancel`), 준비된 드래프트 (`Stage`) 또는 인공지능 (`StageText`) 를 통해 텍스트에서 직접 스테이지 된 상황을 읽습니다.
- `Features.WorldActions`, `Features.AdvancedQuests`.

**AI Influence 7.1.4 (API 7)**
- API 버전은 변경되지 않았습니다. API에 있는 모든 텍스트 길이 제한은 사라졌다. 명령당 300 문자의 캡 (`Actions.QueueForNextReply` 및 응답의 마지막 명령 목록 `ReplyReceived` 이후): 이전에는 긴 명령 (예컨대 긴 `reason`) 은 조용히 전체로 떨어졌습니다. 역사 메모, 게임 영웅 설명, 편지, 만남의 이유, 분위기, 지역 뉴스 및 사건, 질병, 플레이어의 라인 및 장면에서의 행동, 선장에게 말 및 전투 이유, 행동 및 순서 설명은 더 이상 삭감되지 않습니다. `Actions.Register` 더 이상 긴 `Description`/`Usage`, 또는 `World.SetDefaultData` 200000 차 이상의 데이터에 던지지 않습니다. 이름과 `modId` 형식은 변경되지 않았습니다.

**AI Influence 7.1.3 (API 7)**
- `Npcs.Initialize(modId, heroId)` — 게임 히어로가 플레이어에게 다가오는 것을 기다리지 않고, 추가 모듈이 필요할 때마다 게임 히어로의 AI Influence 데이터를 생성합니다.

**AI Influence 7.1.2 (API 6)**
- API 버전은 변경되지 않았습니다 (아직 `6`): 새로운 멤버가 없습니다. 기존 멤버들의 행동만 변경되었습니다.
- 추가 모듈의 인공지능 프롬프트 텍스트의 길이 제한은 사라졌습니다: `Prompt.SetWorldRules` (3000 차르), `Prompt.RegisterCharacterNotes` 및 `Prompt.RegisterTurnContext` (1500 차르), `Battle.SetRules` (3000 차트) 및 `Battle.SetCommanderNote` (1500차트). 글은 더 이상 잘려지지 않았습니다. 모든 NPC은 모든 요청에 대한 세계 규칙을 얻습니다. 따라서 긴 텍스트는 플레이어에게 시간과 비용을 지불합니다. 짧게 유지하십시오.
- 짧은 분야 (설명, 이유, 지역 뉴스, 게임 영웅 설명, 문자 등) 의 한계는 변하지 않습니다.

**AI Influence 7.1.1 (API 6)**
- 전투: 군대를 지휘하고, `AIInfluenceApi.Battle` 섹션.
- 출생과 유족.
- `Npcs.RequestMeeting` 거부 이유 (`MeetingRefusal`), `Npcs.HideDialogStats`
- `IntimacyInfo`: `Id` 그리고 `Day`.

**AI Influence 7.1.0 (API 5)**
- `NpcBond.Escalation` 제거: 모드는 더 이상 격화되지 않습니다.
- 모델은 `mod` 이 분야 `deeds` 양식.

**AI Influence 7.0.5 (API 4)**
- 병원, 허브 및 치료: `Hospitals`, 교육과 보호 `Diseases`
- 사건 `HerbsBought`, `TreatmentStarted`, `HospitalLevelChanged`, `HerbsRanOut`.

**AI Influence 7.0.3 (API 3)**
- 글자: `Npcs.SetAllowsLetters`, `Npcs.BlockLetters`, `NpcKnowledge.AllowsLetters`.

**API 2**
- 텍스트에 모든 것이 표시되어 있습니다 (API 2): 관계와 기분, 신뢰 글쓰기, 로맨스 및 게임 영웅의 설명, 게임 영웅의 만남 및 편지, 세계 이벤트 및 지역 뉴스, 전환에 대한 세계 데이터, 장면, 질병, 응답의 행동을 편집, 대부분의 이벤트.
- 문자 메모는 대화 역사 이후에 이동합니다. 그들은 더 이상 캐시를 만지지 않습니다.

**API 1 (AI Influence 7.0)**
- 첫 번째 버전: 읽기 NPC 및 세계 데이터, 세계 규칙, 캐릭터 노트, 턴 컨텍스트, 자신의 행동, 라인 이벤트.


## 시그니처 및 데이터 형식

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
