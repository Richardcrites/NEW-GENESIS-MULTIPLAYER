# 🧩 AI Influence · API 9

[Русский](MODDING_API.md) · [English](MODDING_API_EN.md) · [简体中文](MODDING_API_ZH.md) · [Deutsch](MODDING_API_DE.md) · [Français](MODDING_API_FR.md) · [Italiano](MODDING_API_IT.md) · [Español](MODDING_API_ES.md) · [Português do Brasil](MODDING_API_PT.md) · [日本語](MODDING_API_JA.md) · [한국어](MODDING_API_KO.md) · [Türkçe](MODDING_API_TR.md) · [Polski](MODDING_API_PL.md) · [Українська](MODDING_API_UK.md) · [Nederlands](MODDING_API_NL.md) · [العربية](MODDING_API_AR.md) · [हिन्दी](MODDING_API_HI.md) · [Bahasa Indonesia](MODDING_API_ID.md) · [Tiếng Việt](MODDING_API_VI.md) · [ไทย](MODDING_API_TH.md) · [繁體中文](MODDING_API_ZH_TW.md)


AI Influence の API を使うと、ほかの MOD から NPC の性格、記憶、人間関係、世界に関する知識、イベントや発言を参照できます。 サブ MOD は世界のルール、人物情報、状況、アクションを追加し、返答時のアクションを変更できます。NPC がプレイヤーに近づいたり手紙を書いたりする動機も設定できます。 追加したテキストは、プロバイダーのプロンプトキャッシュに影響しない位置に挿入されます。

バックエンド (Player2, OpenRouter,など),キーおよびプロンプト自体は API の一部ではありません.

---

## 📦 導入方法

1. あなたのプロジェクトにおける参照 `Modules/AIInfluence/bin/Win64_Shipping_Client/AIInfluence.Modding.dll` 複製する必要はありません DLL あなたのモッドに: AI Influence 負荷する.
2. あなたのモッドでは `SubModule.xml`:

```xml
<DependedModules>
  <DependedModule Id="AIInfluence" />
</DependedModules>
```

3. 名前空間 `AIInfluence.Modding`,エントリーポイント — 静的クラス `AIInfluenceApi`.

`AIInfluence.Modding.dll` 模糊されず,ゲーム参照がない:任意のデコンパイラで開き,それに反して構築することができます Bannerlord. `AIInfluence.dll` 直接参照したり,その種類を反射によって呼び出したりすることはありません.

契約版: `AIInfluenceApi.Version` (現在 `9`). 新しいメンバーが追加されるだけです. 例外は7.1.0 (API 5): `NpcBond.Escalation` モジュールが削除されました (モジュールにはもはやエスカレーションはありません) そしてモデルはモジュール内の追加モジュールアクションを選択します `mod` フィールド `deeds` 形式 (第4節を参照)). バージョン2の新しいものはすべてマークされています (API 2) 下のバージョン3 (AI Influence 7.0.3) (API 3), バージョン4 (AI Influence 7.0.5) (API 4).

---

## API 9 · クエスト、シーン内の移動と輸送隊

キャンペーンをロードした後,ゲームスレッドの API に電話してください. 参照 DLL 運送された AI Influence. 構築対象 API 9については, `AIInfluenceApi.RuntimeVersion` と `IsReady` をチェックする. 古い装置をサポートしている場合は, `typeof(AIInfluenceApi).GetNestedType("Quests") != null` 参照する別の方法を入力する前に API 9種類. コンパイラーは常数を内蔵する `Version`.

### AIInfluenceApi.Quests

API は他のモッドによって作成されたクエストを含むアクティブ AI Influence クエストで動作します. `CreateQuest` が返す ID を保存してください。 有効な `modId` は,呼び出し者を識別し,検索の独占所有権を授与しない. 1–60 ASCII文字,数字,点,下記またはハイフェンを使用する. 不正な識別子投げる `ArgumentException`.

| 呼び出し | 行動 |
|---|---|
| `CreateQuest(modId, draft)` | 要求する `Features.AdvancedQuests`, 稼ぐ NPC 提供者,タイトル,記述. 選択対象と補完のIDは,生きているものを識別しなければならない NPCs. 報酬 0–50000. 目標には独特の標識と ポジティブな目標があります ID または null を返します。 |
| `GetActiveQuests()`, `GetQuest(id)` | アクティブ・クエストのインシュートや 単一のインシュート 入手可能でない場合,空きリストまたは無効です. ショットには説明とカウンターが載っています 全日記ではありません |
| `UpdateQuest(modId, id, message)` | 日記のエントリを追加します. 作成とテキスト更新は既存のクエストパイプラインを使用し,AIのステージ化されたシナリオを要求することができます. |
| `SetQuestProgress(modId, id, label, current)` | 目標の絶対値をゼロから目標まで設定する. 目標に到達することは 任務を完了しません |
| `CompleteQuest`, `FailQuest` | 通常の検索結果を適用します. パスモッド ID,クエスト IDとオプションの理由 成功は残りのカウンタを満たす. |
| `CancelQuest`, `RemoveQuest` | Bannerlord キャンセルを通じてアクティブクエストを終了し,リンクされたステージ化されたシナリオを終了する. 贈与者の履歴に記録をキャンセルする. そのエントリを削除する ゲームの日記も古い保存も消さない |

拒否された変更が返されます `false`. 登録する `QuestChanged` について `created`, `updated`, `progress`, `completed`, `failed`, `timed_out`, `cancelled` そして `removed`. `QuestProgressChanged` カウンターに変更しか持たない. `change.Quest.Goals`と `change.Label` を読む. クエストが返信する際に書いたものは拒否されます. 後の試合のために フォローアップ変更を予定する. 同じ代表で登録をキャンセルします ステージに並べられたシナリオを追跡する `Embodiment.GetBySource("quest:" + id)`.

### AIInfluenceApi.Embodiment

モッドが作成した段階的なシナリオでは,その `Id` とローカル `BeingDraft.Ref` を使用します. コマンドを発行する前にチェック `Pending` `Accepted` と `Problems` 草案は部分的に受け入れられる. ステージ化されたシナリオ IDをクエスト IDから別々に保持する. この例では、独立したレコードを二つ作成します。 配送量確認後のみ電話 `RecordDelivery`

| 呼び出し | 行動 |
|---|---|
| `Redirect(modId, id, reference, settlementId)` | 最初のオープンロケーションの順序と一致する到着時計の目的地を変更します. 定居証明書を渡す |
| `SetOrder(modId, id, reference, order, settlementId)` | 次の点点に現在の位置の順序を入れ替える. サポートされた注文は `go_to`, `stay`, `patrol`, `defend`, `deliver`. 徒歩の人物には最初の二つを使用できます。 運送には貨物が必要です |
| `SetCargo(modId, id, reference, itemId, amount)` | 商品や食品の取引を絶対的な量にします ゲームアイテム ID を使って 建設されたコンボイは 十分な物資を備えた 住み区内にある必要があります ゼロが貨物を返します `Cargo` 記録された表で,実際の商品が消費される. |
| `RemoveBeing(modId, id, reference)` | 参加者の歩みを止めます シーンのオブジェクトと居住マーカーがステージ化されたシナリオを離れます 永久的な英雄は生き残る 部隊を構成するグループは `Returning` から `Gone` になる可能性があります. 選挙戦のヒーローは消えない |
| `MoveNpc(modId, heroId, x, y, z)`, `StopNpc(modId, heroId)` | 現在利用可能なAIゲームヒーローと 現場でのアクセス可能なポイントを使用します 坐標はシーン坐標です 歩行は到着,中断,現場の清掃,または120秒後に終了します 呼び出す人だけが 歩みを止められる |

正確な結果が 命令が受け入れられたことを意味します 実際の結果チェック `Events.RunEnded` と `Run.State == "done"` 腕時計の名前 `arrives`, `destroyed`, `captured` または `dies`. 一般の通知では `Events.Noticed` と `captured` または `died` を使用する. ステージ化されたシナリオをキャンセルすると 探索が活発になります 世界ジャーナルエントリは `World.PublishEvent` と `World.RemoveEvent` を介して別々に管理されます.

### C#例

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

## ⚡ 簡単な例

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

## 📖 AI が持つ情報の取得

キャンペーンが実行されている必要があります:チェック `AIInfluenceApi.IsReady`,否則,呼び出しは投げ `InvalidOperationException`. ゲームの主な線から電話する すべてがコピーとして返されます — 変更はモッドに何の影響もしません.

| 呼び出し | 返金 |
|---|---|
| `Npcs.Get(heroId)` | ゲームヒーローの `NpcKnowledge` または `null` の場合 AI Influence にはまだデータがない (誰も彼らと話していない,知識が作成されていない). |
| `Npcs.GetRelations(heroId)` **(API 2)** | `NpcRelations`: ゲームヒーローの信頼とロマンス 扱ったすべての人と 彼らの気分とその原因と `null` データがないとき |
| `Npcs.GetKnownWorldEvents(heroId)` | このゲームヒーローが知っている世界イベントは,一番前です. **AIのプロンプトと同じ選択**:重要性 1–4,王国,距離,支配者の声明. |
| `World.GetEvents(includeExpired)` | 全世界の出来事 (World Eventsジャーナル) |
| `World.GetRecentStatements(count)` | 最新の支配者の声明, 最新の最初の. |
| `World.GetKingdomLaws(kingdomId)` **(API 2)** | AIの支配者が王国で制定した法律が有効である (`KingdomLawInfo`: `Id`, `KingdomId`, `Name`, `Description`). |
| `World.GetSettlementDiseases(settlementId)` **(API 2)** | 定住所における病気 (`SettlementDiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity`, `Quarantined`). |
| `AIInfluenceApi.Features` **(API 2)** | プレイヤーが搭載しているシステム: `Enabled` (モッド), `Diplomacy`, `Diseases`, `WorldEvents`, `Voice`. 合計で AI Influence — を除く `false`. |
| `AIInfluenceApi.ModVersion` | AI Influence バージョン,例えば `"7.0.0"`. |

`NpcKnowledge` フィールド:

- **キャラクター (AIが作成するまでは空き) 通常最初のトーク後に**: `Personality`, `Backstory`, `SpeechQuirks`, `CognitiveStyle`, `Drives`, `Values`, `SocialBehavior`, `Religion`, `Naivety`, `Reputation`, `PersonalSecret` (キャラクターの秘密), `SampleLines`, `CharacterDescription` (コンテンツ編集者またはアドオンモジュールからの記述).
- **文字 (API 3)**: `AllowsLetters` — ゲームヒーローがプレイヤーに自発的に書くかどうか (コンテンツ編集者ボックス"プレイヤーの手紙を送信する";ゲームヒーローは会話でも変更することができます).
- **原型と設定値**には `Archetypes`（`archetypes.json` の原型 ID）、`Morality`、`Profanity`、`Piety`、`Voice` があります。
- **知識**: `KnownInformation` と `KnownSecrets` 列表 `KnownFact` (`Id`, `Text` — AI の読み方, `Category` — 情報のカテゴリーまたは秘密アクセスレベル).
- **メモリー**: `ConversationHistory` 記憶された会話の歴史は,AIプロンプトに入るときに (ライン,聴いたスピーチ, `[System: …]` と `[Event: …]` のメモ); `Memories` メモリーブックページ; `RecentEvents` キャンペーンイベントはゲームヒーローが気づいた; `HeardWorldEventIds` 聞いた世界イベントのID.
- **他**: `IsSick`, `Diseases`, `LastConversationDay` (最後の演説の選挙戦日, `-1` — 決して).

`NpcRelations` **(API 2)**: `HeroId`, `Bonds` (一覧 `NpcBond`), `With(id)` — 一人との絆, `Mood` と `MoodReason` (短い要約: `calm`, `grieving`, `mixed: proud and grieving`), `MoodCauses` (`Feeling`, `Reason`, `Lifts` — 気分を高め,またはそれを重く, `Strength` 1–3, `StartDay`, `Days` .

`NpcBond`: `WithId` (プレイヤーは `main_hero`), `Trust` (0–1), `Interactions`, `LastTalkDay`, `ClaimedName` (この人が与えた名前), `Romance` (0–100), `LastRomanceDay`, `LastIntimateDay`.

`WorldEventInfo`: `Id`, `Type`, `Title`, `Description`, `Importance` (1–4), `CreatedDay`, `ExpiresDay`, `IsExpired`, `PlayerInvolved`, `KingdomIds`, `HeroIds`, `SettlementIds`, `Updates` (事件がどのように展開されたか), `Statements` (裁判官の声明).

---

## ✍️ データの書き込み

主要なテーマは 選挙運動

**NPCs**

| 呼び出し | 効果は |
|---|---|
| `Npcs.Initialize(modId, heroId)` **(API 7)** | ゲームヒーローの AI Influence データ (その JSON ファイル) を現在作成します. ゲームヒーローがプレイヤー (クランメンバー,近くの部隊グループ,軍隊) に近づくと,モッドが自分で行うように: ゲームヒーローの記録,彼らが知っている情報と秘密,ファイルが保存されます. その後 `Npcs.Get` はゲームヒーローを返し, "ゲームヒーローのデータ" (`AddHistoryNote`, `AdjustTrust` など) が必要とされる方法が動作します. すでにデータを持っているゲームヒーローは そのまま残ります AIはいつものように 最初のスピーチで文字を書きます `false` — そんな生きてるゲームヒーローはいないし プレイヤーのせいじゃない 主要な糸 |
| `Npcs.AddHistoryNote(modId, heroId, text)` | ゲームヒーローの歴史の終わりに付いている`[Event: text]`. ゲームヒーローは 後で話すたびに 思い出せるでしょう `false` ゲームヒーローのデータはまだありません |
| `Npcs.AdjustTrust(modId, heroId, withId, delta)` **(API 2)** | ゲームヒーローが人に対する信頼を変化させる (結果が保持される 0–1;プレイヤーは `main_hero`). 新しい値または `null` を返します. |
| `Npcs.AdjustRomance(modId, heroId, withId, delta)` **(API 2)** | ゲームヒーローの人間に対するロマンスのレベルを変化させる0–100 . 新しい値または `null` を返します. |
| `Npcs.AddMood(modId, heroId, mood)` **(API 2)** | ゲームのヒーローに気分を与える (`MoodDraft`: `Feeling` — one or two words in English, `Reason`, `Lifts`, `Strength` 1–3, `Days` 0.25–30). `Days` 日後に自然に消えます。英雄が保持できる原因は最大五つで、弱いものから消えます。 |
| `Npcs.SetCharacterDescription(modId, heroId, text)` **(API 2)** | ゲームヒーローの記述 内容編集者が書いた同じフィールド;AIはキャラクターを構築し,それを保持します. あなたの設定のキャノンキャラクターのために ヒーローのデータを作りますが まだデータがないのです |
| `Npcs.GrantInformation(modId, heroId, infoId)` **(API 2)** | ゲームヒーローは id で `world_info.json` のエントリを学習します. `false` 入り口がない時 |
| `Npcs.GrantSecret(modId, heroId, secretId)` **(API 2)** | ゲームのヒーローは秘密を覚える `world_secrets.json` id で. |
| `Npcs.RegisterIdResolver(modId, oldId => newId)` **(API 2)** | ヒーローの名前を変更するモッドでは:モデルがゲームがもはや知らない id を名付けるとき, AI Influence 現在の ID を要求します (あなたが知らないときに返信 `null`). 自分のデータで検索するだけ. 早く. |
| `Npcs.RequestMeeting(modId, heroId, reason)` **(API 2)** | ゲームのヒーローは,あなたの理由のためにプレイヤーを探す:近くで話すために来る,そうでなければ AI Influence の自身の NPC イニシアチブのようにメッセージを送る. その理由 (英語) は,そのスピーチでのみゲームヒーローに伝えられます. `false` ゲームヒーローができないとき (死者,囚人,別の要求が待っている). (API 6) オーバーロード `RequestMeeting(modId, heroId, reason, out MeetingRefusal refusal)` は,なぜ説明する: `None` (取り上げ), `NoHero` (そのようなゲームヒーロー,またはプレイヤーはありません), `Dead` , `Prisoner`, `PlayerUnreachable` (プレイヤーは捕虜であり,このゲームヒーローのメッセージはすでにそれらを発見できなかった), `Busy` (他のゲームヒーローは,すでにプレイヤーに向かっているか,会話が開くのを待っているか;それは過ぎ,後で尋ねる) `NoReason` (空白な理由). |
| `Npcs.HideDialogStats(modId, heroId, hidden = true)` **(API 6)** | このゲームヒーローの名前付近の関係/信頼/ロマンスメーターを会話ウィンドウで隠す (または再び表示する`hidden = false`) 一つでも非表示を指定した MOD がある間は表示されません。 保存されていません 読み込み後再設定します `Npcs.AreDialogStatsHidden(heroId)` 隠されているかどうか教えてくれます どんな糸でも |
| `Npcs.SendLetter(modId, heroId, text, delayHours)` **(API 2)** | ゲームヒーローからあなたのテキストが付いた手紙は, `delayHours`時間 (0–240) 後にプレイヤーに届きます. ゲームヒーローはそれを書いたのを覚えている. |
| `Npcs.SetAllowsLetters(modId, heroId, allow)` **(API 3)** | このゲームヒーローの文字をプレイヤーにオンまたはオフにします コンテンツ編集者 (`NpcKnowledge.AllowsLetters`) のように同じ"プレイヤー文字を送信する"ボックスです. 貯蔵庫に留まった ゲームのヒーローは後回のスピーチでそれを変更するかもしれません ("私に書け" / "書くのをやめなさい"). ゲームのヒーローは,どの程度頻繁に NPC イニシティブ設定 (ゲームヒーローはプレイヤーと数回の会話が必要)). プレイヤーの手紙に答え,プレイヤーの部隊グループや軍隊のヒーロー (彼らは個人的に登場する) に触れない `SendLetter`. ヒーローのデータを作りますが まだデータがないのです `false` そんなヒーローがいない時 主要な糸 |
| `Npcs.BlockLetters(modId, block)` **(API 3)** | すべてを止めます NPCs ゲームヒーローの箱が何を言おうと プレイヤーは海にいる時や ダンジョンに出会いを求める時. すでに書面に書き込まれるイニシアチブも取り下げられています `SetAllowsLetters`と `RequestMeeting`の例外は,まだ適用されます. 保存されていません 需要に応じて読み込み後再設定します. 複数のモッドが同時にブロックできます.手紙が返ってくるのは,何もないときです. `Npcs.LettersBlocked` 誰かにブロックするかどうか教えてくれます どんな糸でも |

世界

| 呼び出し | 効果は |
|---|---|
| `World.PublishEvent(modId, draft)` | 世界イベント (`WorldEventDraft`: `Title`, `Description`, `Type`, `Importance` 1–4, `KingdomIds`, `HeroIds`, `SettlementIds`, `PlayerInvolved`) を出版する. ジャーナルに載って,その重要性によって NPCs に広がります. モッドが自己書き出すようなイベントです. IDを返します. イベントが背景に追加され, `Events.WorldEventAdded` 入っているときに発火します. |
| `World.ReportLocalNews(modId, news)` **(API 2)** | 地元のニュース: 町村で起こった事件 (`LocalNewsDraft`: `Description`, `SettlementId`, `HeroId` ]]は,トーナメントや結婚式などの最近のイベントとして,近くのヒーローに広がります. 日記には載ってない |
| `World.SetDefaultData(modId, file, text)` **(API 2)** | カラディアではなく新しいキャンペーンのための自分の世界データ 参照 |

行動

| 呼び出し | 効果は |
|---|---|
| `Actions.QueueForNextReply(modId, speakerId, command)` **(API 2)** | この NPC の次の返答にコマンドを追加します.まるでモデルが書いたかのように: `romance:flirt,target:main_hero`またはあなたのもの `mod:bless,target:main_hero`. モデルの行動と同じチェックを 通過します 待ちに待って 10 minutes, up to 4 スピーカーごとにコマンド どんな糸でも `Actions.ClearQueued(modId, speakerId)` キャンセルする |

### 追加したものを取り戻す (API 2)

アドオンモジュールが追加できるものは全て取り戻すことができます メイン糸は注記されていない限り.

| 追加する | 引き返して |
|---|---|
| `Npcs.Initialize` **(API 7)** | プレイヤーの近くにあるすべてのゲームヒーローに対して モッドが作成するデータと同じで モッドも削除しません |
| `Npcs.AddHistoryNote` | `Npcs.RemoveHistoryNote(modId, heroId, text)` — このテキストを正確に含む行 `[Event: text]` を削除します.ゲームヒーローはそれを忘れます. 何行が削除されたかを返します 歴史は書き直され 滅多にしない |
| `Npcs.AddMood` | `Npcs.RemoveMood(modId, heroId, feeling, reason = null)` — この感情 (そしてこの理由が与えられているとき) が,それらが自ら消える前に,気分の原因を除去します. |
| `Npcs.SetCharacterDescription` | 同じ呼び出しで `null` または空の文字列で説明をクリアする. |
| `Npcs.GrantInformation` / `Npcs.GrantSecret` | `Npcs.RevokeInformation(modId, heroId, infoId)` / `Npcs.RevokeSecret(modId, heroId, secretId)` 遊戲ヒーローはエントリーや秘密を忘れます. `false` かれらはそれを知らなかった. |
| `Npcs.AdjustTrust` / `Npcs.AdjustRomance` | 同じ呼び出しと逆の呼び出し `delta`. |
| `Npcs.RequestMeeting` | `Npcs.CancelMeeting(modId, heroId)` — 待機中に要請を撤回する. `false` 話しが始まると |
| `Npcs.SendLetter` | `Npcs.CancelLetters(modId, heroId)` — このゲームヒーローからのアドオンモジュールの手紙が到着していないのを停止します. ゲームヒーローはそれらを書き出すことを覚えていません. 何人か止められたか |
| `Npcs.SetAllowsLetters` | 古い値と同じ呼び出し (最初に `Npcs.Get(heroId).AllowsLetters` で読む). |
| `Npcs.HideDialogStats` **(API 6)** | `hidden = false` または `UnregisterAll` と同じ呼び出し |
| `Npcs.BlockLetters` | `Npcs.BlockLetters(modId, false)` または `UnregisterAll(modId)`. |
| `Npcs.RegisterIdResolver` | 同様の呼び出しは `null`. |
| `World.PublishEvent` | `World.RemoveEvent(modId, eventId)` — このイベントは日記を離れ,その経済的影響は止まり,誰もが NPC を忘れます. あなたのイベントだけでなく どんなイベントでも使える 公開されたものは 途中でまだあるかもしれない `false`. |
| `World.ReportLocalNews` | `World.RemoveLocalNews(modId, description)` — このテキストのニュースは 広がらないで 聞いたヒーローは忘れます 何人の英雄が忘れていたのか |
| `World.SetDefaultData` | 同じ呼び出しで `null` または空の文字列. キャンペーンが既に作成したファイルは触れない. |
| `Prompt.SetWorldRules` / `RegisterCharacterNotes` / `RegisterTurnContext` | 同様の呼び出しは `null`. |
| `Actions.Register` | `Actions.Unregister(modId, name)`. |
| `Actions.QueueForNextReply` | `Actions.ClearQueued(modId, speakerId)` (どんな糸でも) |
| `Diseases.StartOutbreak` / `Diseases.SpreadTo` | `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` — 疫病の流行が終わってしまい 疫病は広がり 隔離が終わってしまいます 病人は回復するまで病気に留まる. `cureEveryone = true` 英雄はすぐに回復し,次の日々のチェックで軍隊が回復する. |
| `Diseases.InfectHero` | `Diseases.CureHero(modId, heroId, diseaseId = null)`. |
| `Diseases.InfectParty` | `Diseases.CureParty(modId, partyId, diseaseId = null)` — 病院の検査で 病気の兵士と囚人が 普通の方法で 回復します |
| `Diseases.SetQuarantine(…, true)` | `Diseases.SetQuarantine(…, false)`. |
| `Hospitals.AddHerbs` **(API 4)** | `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` 同じ量で |
| `Hospitals.SetHospitalLevel` **(API 4)** | 古いレベルと同じ呼び出し (最初に読む: `Hospitals.GetMedicalLevel(…).HospitalLevel`). |
| `Diseases.StartTreatment` / `StartTroopTreatment` **(API 4)** | `Diseases.StopTreatment` / `StopTroopTreatment`. 薬草や金銭は返品されません `AddHerbs` そして,必要なら,ゲームヒーローの金. |
| `Diseases.GiveProtection` **(API 4)** | `Diseases.RemoveProtection(modId, heroId)`. |
| イベント登録 `+=` | `-=`. |
| すべてを一度に | `AIInfluenceApi.UnregisterAll(modId)` — 世界ルール,テキストプロバイダー,アクション,キュー,世界データ,ID resolver,文字ブロックを削除します (イベントサブスクリプションではなく,ゲームに既に書かれているものではありません). |

シーンの行や行為 (`Scene.*`) は一度に起こる.

### 総変換に関する世界データ — `World.SetDefaultData` (API 2)

`WorldDataFile`: `World` (`world.txt`,世界説明,簡素文), `WorldInfo` (`world_info.json`), `WorldSecrets` (`world_secrets.json`), `Religions` (`religion.json`), `CulturalTraditions` (`cultural_traditions.json`), `Archetypes` (`archetypes.json`). コンテンツ編集者が編集するファイルです

- テキストはキャンペーンがファイルを作成するときにのみ使用されますので,それを入力してください `OnSubModuleLoad`. すでにファイルを持っているキャンペーンでは保存されます. プレイヤーの編集は決して書き換えられません.
- JSON 形状は AI Influenceキャンペーン保存フォルダのファイルをサンプルとして使用します).
- 複数のモッドが同じファイルを表示すると,そのモッドの文字がアルファベット順で最初に表示されます. 記録には誰のテキストが使われたか書いてある

---

## 🧠 プロンプトとキャッシュ

提供者はPlayer2, OpenRouter, DeepSeek...) は,以前の要求に一致するAIプロンプトの開始をキャッシュから提供します. 差異は その点から最後まで 隠し庫を壊します そのため,すべてのアドオンモジュールテキストはキャッシュに触らない位置に表示されます.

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

普通の住民のプロンプトは 同じように作られています

- 境界線以降 (キャラクターノート,ターンの状況,アクション) のすべてが変わりますが,好きなように変化します. その部分はターンごとに新しいので,キャッシュに触れません.
- 世界規則はキャッシュされた部分の唯一のアドオンモジュールテキストです. これは文字列ではなく,関数です. テキストは自分で別のテキストで `SetWorldRules` を呼び出すときのみ変化します. 同じテキストが変わらないのです 読み込み時またはゲーム開始時に一度だけ設定します。
- レスポンス編集,信頼,ロマンス,歴史,イベントはモデルのレスポンス後または尾に起こります;彼らはキャッシュに触らない.

アドオンモジュールが何も登録していない場合,AIプロンプトは単一の文字で変更されません.

### 1. 世界規則 — `Prompt.SetWorldRules(modId, text)`

- 各 NPC:英雄や住民,対話,輪,手紙,スクリーン外での会話. (API 2)世界イベントや支配者の声明を書き出すAIもそれを得ます.
- 長さ制限はありませんが,すべての NPC は,このテキストをすべての要求で受け取ります. `null` あるいは空っぽがそれを取り除きます. 数つのモッドは字母順で行きます

### 2. 性格の事実は `Prompt.RegisterCharacterNotes(modId, who => …)`

- この関数は,AIプロンプトが任意の NPC に対して構築されるたびに呼び出されます. 返信テキストまたは `null`.
- `PromptSubject` 識別のみ: `Id` (ゲームヒーロー id または `scene_agent_N` の居住者), `Name`, `IsHero`, `CharacterId`, `CultureId`, `IsFemale`, `IsChild`.
- (API 2) ターンの状況の前に,歴史の後ろに立っている.テキストは何でもあり,ターンのごとに変更される. (バージョン1では,音声のキャッシュされた部分にメモが載っていました.)
- 長さ制限はない

### 3. このターンの状況 `Prompt.RegisterTurnContext(modId, turn => …)`

- 歴史を踏まえて 好きなように変えろ
- `PromptTurn`: `Speaker` (上記のように), `Kind` (`Conversation` — プレーヤーと, `Background` — NPCs 演奏者がいないシーンで, `Remote` — 地図上のオフスクリーン, `Letter` — 手紙), `InScene`, `PlayerPresent`, `SettlementId`, `ParticipantHeroIds` (プレイヤーは `main_hero`).
- 長さ制限はない

### 4. あなたの行動 `Actions.Register(modId, new ModAction { … })`

- 7.1.0 の追加モジュールアクションが `mod` ターンのフィールド `deeds` 形,歴史後:行動を示すと隠す (`IsAvailable`) キャッシュに触らない. このターンで NPC に一つ以上のアクションを提示したときだけフィールドが表示されます。各アクションは指定した `Description` とともに一行ずつ表示されます。
- ダイアログ・ウィンドウやシーン・サークル (プレイヤーとプレイヤーなし) に ヒーローや住民に提供されます. 手紙やオフスクリーンの会話では 持ち出せない
- モデルでは `deeds.mod` のリストのアクションを `mod:<Name>` として,逗号分離したパラメータで選択します: `"deeds": {"mod": ["mod:cast_fire,target:lord_1_1"]}`. 名前が正確に一致する (ケース無感覚); 最初の逗号の後はすべて書き込まれるように到達する`Execute`.
- `Name` — 2–40文字:小文字のラテン文字,数字, `_` すべてのモッドが共有する名前:別のモッドが取った名前が登録されません.
- `Usage` — パラメータの書き方 (`target:<hero_id>`). `Description` — 英語で,それが何をするか,そしてそれが何時に合っているか.
- `Execute(call)` 線が配達される時,主線で運行されます. `ModActionCall`: `Action`, `Raw`, `Parameters` (小文字のキー), `Get("target")`, `Line` (行そのものが).
- モデルがエラーを犯すことができます パラメータをチェックする `Execute`. 登録されていないアクション `mod:`は,削除され,ログインされます.

### 5. 返信のアクションを編集する `Events.ReplyReceived` (API 2)

モデルの返事は届きましたが,その行動はまだ読まれていません. 操作者は `NpcReply` を取得し,リスト `Commands` を変更することができます:アクションを追加し,削除 (ベトー),古いID を修正します. リストは AI Influence の通常のチェックを通過するので,許可されていないアクションは,依然として削除されます.

- ダイアログ・ウィンドウ, 円,手紙, NPC- そうだNPC 会話する
- 主なスレッドではない (返信を受けたもの). 自分のデータだけ読み,リストを編集するだけ. ゲームに電話しないでください. 早く
- `NpcReply`: `SpeakerId`, `SpeakerName`, `SpeakerIsHero`, `AddressedId`, `Text` (読み込みのみ) `Commands` 支援者: `Has("accept_marriage")`, `Remove("accept_marriage")`, `ReplaceId("old_id", "new_id")`, `NpcReply.VerbOf(command)`.
- 任意の長さの 16 つのコマンドまで,空っぽのコマンドは落とされます. すべての編集は `[MOD_API]`. でログインされています.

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

### なぜ他の場所では

- AI プロンプトの開始,ミッション, JSON フォーマット,共有ルール.これらはすべての NPC の最初の文字です:すべての変更はすべての AI プロンプットのキャッシュをリセットします. だから世界支配は 共有の部分の終わりに立つのです
- スピーカー自身の部分 (パスポート,説明書,知識) を入力すると,すべての変更の境界まですべてを書き直します. だから歴史の後に登場人物が記されているのです
- ストーリーはその端に成長し,キャッシュから断片的に読み取れます. ストーブは窓を切り替えるでしょう. 歴史への書き込みは添付のみ`AddHistoryNote` .
- **`response` フィールドと回答欄の説明**は共通のキャッシュに含まれます。回答形式を変えると AI Influence が回答を解析できなくなります。
- サービスプロンプト (次のスピーカーの選択,メモリ概要) 小型のキャッシュと厳格な回答形式;追加モジュールには存在する理由がありません.

---

## 🎬 シーン、クエストとリアルタイム会話 (API 2)

`AIInfluenceApi.Scene` ライブシーン (町,城,村,地図トーク) で作られています. メイン糸だけ 人名:ゲームヒーロー ID または `scene_agent_N`. 各通話が返回されるのは `false` (シーンなし,相手がいない,戦闘が始まる)

| 呼び出し | 効果は |
|---|---|
| `Scene.ApproachPlayer(modId, personId, situation)` | 演奏者の前に歩いて最初に話すのは `situation` — 彼らは何を求めて来たのか,彼らの理由として彼らに話した (英語)). |
| `Scene.StartNpcTalk(modId, personId, otherId, purpose)` | プレイヤーは他者へ行き,話をする `purpose`;プレイヤーは聴くかもしれない. |
| `Scene.SubmitPlayerLine(modId, text)` | プレイヤーの輪内のプレイヤー (例えば声入力から) に対する行を表示する. |
| `Scene.SubmitPlayerAct(modId, act)` | プレイヤーの輪に文字がないプレイヤーの可視な行為: `bows deeply` `winks at her`. |

---

## 🦠 病気 (API 2)

`AIInfluenceApi.Diseases` 流行病は 住居で発生する 病気の英雄や兵士 隔離 メイン糸だけ プレイヤーが病気システムをオフにすると (`Features.Diseases == false`),返信空きリストを読み返して返信 `false`/`null`. すべてはモッドのルールに従います:免疫,治療,拡散,重症による死亡 3+ (進行から 80% 可能, 100% に確定),重症後の持続的な影響 4–5. 病院,ハーブ,コース,効果強度: "病院,ハープ,治療 (API 4)"を参照.

読書

| 呼び出し | 返されるもの |
|---|---|
| `Diseases.GetActive()` | すべての活性疾患:流行および季節性 (`DiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity` 1–5, `SettlementId` (`null` 季節性), `SpreadRate`, `DurationDays`, `DaysLeft`, `Quarantined`). |
| `Diseases.Get(diseaseId)` | 一つの病気,または `null` 未知または終了した場合. |
| `Diseases.GetHeroDiseases(heroId)` | ゲームヒーローが今病気になったこと (`HeroDiseaseInfo`: `DiseaseId`, `Name`, `Severity`, `Progress` 0–100, `Treated`, `InfectedDay`). |
| `Diseases.GetPartyDiseases(partyId)` | 病気の軍人および軍人グループに属する囚人 (`PartyDiseaseInfo`: `InfectedTroops`, `Progress`, `Prisoners`). |
| `Diseases.IsQuarantined(settlementId)` | 定居施設が隔離されているかどうか (病気のためか命令によるか). |

書くこと

| 呼び出し | 効果は |
|---|---|
| `Diseases.StartOutbreak(modId, new DiseaseDraft { … })` | 住民の新しい流行が 広がり 住民や軍隊や周辺地域も 広がります 必要なもの `Name`, `Description`, `SettlementId`;残りのものはオプションである: `Type`, `Severity`, `DurationDays`, `SpreadRate`,罰金 (`PhysicalSkillPenalty`, `CombatDamageModifier`, `CombatDefenseModifier`, `CombatSpeedModifier`, `MapSpeedModifier`, `MoraleModifier`), `DeathChance`. プレイヤーの MCM制限に 値が固定されています 病状を返します 疫情はそれ自体でニュースではありません.人々が知る必要があるなら,電話 `World.ReportLocalNews` または `World.PublishEvent` をしてください. |
| `Diseases.SpreadTo(modId, diseaseId, settlementId)` | 別の住所へ病気を運ぶ (カラバンで運ぶように,同じ病気の新しい短期間での発生). `null` その場所には既に病気がある時 |
| `Diseases.InfectHero(modId, heroId, diseaseId)` | ゲームヒーローに感染する `false` 子供にとって,すでに感染しているゲームヒーロー,それ以前に回復したまたは免疫がある |
| `Diseases.InfectParty(modId, partyId, diseaseId, count)` | 感染者 `count` 部隊の健康な部隊. |
| `Diseases.CureParty(modId, partyId, diseaseId = null)` | 病気の兵士と兵士の囚人は 次の日々のチェックで回復します |
| `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` | 疫病の流行は,まるでその時間が過ぎたかのように,今終わります. `cureEveryone`で,病人も回復します. |
| `Diseases.ChangeProgress(modId, heroId, diseaseId, delta)` | ゲームヒーローの病気の進行を動かす: 否定的な助け,ポジティブな悪化. 0時にゲームヒーローは次の日々のチェックで回復する. 80から3+の重度の病気は殺すことができる. 100では殺す. `diseaseId = null` — 病気のすべて 新しい進歩を返します |
| `Diseases.CureHero(modId, heroId, diseaseId = null)` | 自然回復としてすぐに治る:その病気に対する免疫性,重度の持続的な影響 4–5維持. |
| `Diseases.SetQuarantine(modId, settlementId, quarantined, days = 0)` | 定居地を隔離する,またはその所有者によって引き上げられる. `days = 0` — 引き上げられるまで |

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

## 🏥 病院、薬草と治療 (API 4)

`AIInfluenceApi.Hospitals` 新しい `AIInfluenceApi.Diseases` 呼び出しは,モッドの医薬品をカバーしている AI Influence 7.0.5 から. メイン糸だけ 病気のシステムがオフになったとき,読み書きは空きで返信は書きます `false`/`null`. 特徴フラッグ: `Features.Hospitals`.

仕組みは:
- 病院.各町には"病院"の建物があり,各城には"病院",レベルがあります 1–3. プレイヤーとAIが作っています 新しいゲームで 王国の首都は3級病院から始まります
- 病院治療は一般薬草による治療です x1.0はどこにでもあります (7.1から病院レベルや資本に依存しません). 普通のハーブも 病院治療も コースに購入されたハーブのみがよりよく癒されます 希少 x1.3,貴重な x1.6,例外的な x2.0,伝説的な x2.5.
- 病院レベルは医師を決定します (メディシン30/80/140,村のヒーラー30;知事のクリーン・インフラストラクチャと患者のグッド・ロジングは,彼をステップアップし,200まで) そして何種類,どのハーブを作っているか. 首都は 25%以上のハーブを作っており,それだけで伝説的なハーブを 作っています (レベル3の病院があります).
- 何 が 治る の です.病院 の 治療 は 重度 を 治す こと です 1–3. 4度目は珍しい草や強い草を必要とし 5度目は例外的な草や伝説的な草のみです 弱った経路は 病気を抑えるだけです
- 病院治療の価格は,その地域の繁栄をその類の他者 (x 0.7–1.6;村が町の支払いを 80%) と一般的なハーブの蓄積に追及する.
- 病院は毎日 草を株にする 村は町から一般的で珍しく貴重な草を手に入れる. 町村の村は皆,現在の株の20%を平等に共有している. 株式は毎日5% 損なわれ 町人や村人がそれを利用する
- ゲームヒーローのコースや保護は1バンドルで 兵士は病んでいる兵士に0.2バンドルです 株は割れ目である. 草は経路を覆いながらも (0.9 bundle: four soldiers, not a hero).
- 誰が支払っている.AIはあらゆる病気を治療し,誰も無料で治療されない.ゲームヒーローが支払っている (主人公は部族のリーダーによって助けられる),自分の財布からカラバン,村人が村の知事を通過する, 農村の所有者を通過するパトロール.
- **草のID**: `herb_common`, `herb_rare`, `herb_valuable`, `herb_exceptional`, `herb_legendary`.

読書

| 呼び出し | 返金 |
|---|---|
| `Hospitals.GetMedicalLevel(settlementId)` | `MedicalLevelInfo`: `MedicalLevel` (常に) 1 それ以来 7.1: 病院での治療の範囲) `HospitalLevel` 1–3 (0 村の場合は, `HospitalBuildingId`, `IsCapital`, `DoctorMedicine` (医師,知事・ペークが数えた) `CareQuality` (常に) 1.0 それ以来 7.1), `CareShortOfHerbs` (以下) 0.2 一般的なハーブ: 病院での治療はありません. |
| `Hospitals.GetHerbs()` | 五種類の薬草（`HerbInfo`）の情報は `Id`、`Name`、`Strength` 1–5、`TreatmentQuality`、`CuresUpToLevel` 1–3（治療できる重症度。2 は重症度 4 まで、3 はペストまで）、`ImmunityBonus`、`ProtectionDays`、基本価格、`MadeFromHospitalLevel` です。 |
| `Hospitals.GetHerbStock(settlementId)` | 町や城や村の株式 (`HerbStockInfo`): `Stock` 束で `DailyIncome`, `Normal` (価格はそこにx1である:町や城の生産日10日;村の場合はその町の株式の20%の部分), `Limit` `PriceFactor` (x0.8–x1.75), `ProtectionPrice`. |
| `Diseases.GetProtection(heroId)` | ゲームヒーローを保護するハーブ (`ProtectionInfo`: `HerbId`, `ImmunityBonus`, `DaysLeft`) または `null`. |
| `Diseases.GetHeroEffects(heroId)` | ゲームヒーローの病気がすべて今取り除くもの (`DiseaseEffectsInfo`:ダメージ,装甲,戦闘速度,精度,地図速度倍数,モラル,身体的スキル). 各疾患は,その進行が進むほど強く (0%で半,100%で全) 及び,重症疾患の持続的な影響も含まれています. |

既存のデータには新しいフィールドが追加されました
- `DiseaseInfo.RequiredMedicalLevel` そして `DiseaseInfo.Effects` (完全な強度);
- `HeroDiseaseInfo`および `PartyDiseaseInfo`:
  - `RequiredMedicalLevel`;
  - `EffectStrength` 0.5–1;
  - `Course`: `none`, `curing`, `holding` (病気を抑制するだけ) または `aftercare`;
  - `CourseDaysLeft`, `CourseHerbId`;
- 軍隊グループにも `Treated`.

書くこと

| 呼び出し | 効果は |
|---|---|
| `Hospitals.AddHerbs(modId, settlementId, herbId, bundles)` | 隊商や薬草商のクエストなどで薬草を一度に最大 10000 束まで届けます。生産上限を超えることもできます。 新品を返します |
| `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` | 草を奪う (盗難,火災,要求) ゼロ以下には決してない. |
| `Hospitals.SetHospitalLevel(modId, settlementId, level)` | 病院や病院のレベルを設定する 1–3, まるで建物が建てられたり,損傷したかのように. 建設点は維持されています `false` 村の為に |
| `Diseases.StartTreatment(modId, heroId, diseaseId, settlementId, herbId = null, payerId = null)` | 病院のように ゲームヒーローの病気を治療する `herbId = null` — 病院治療 (一般薬草,x1.0),その他の薬草は,その株から採取される;コースは,その薬草の束を採取 (`false`ない場合). `payerId` 通常の価格を支払う (`false` 黄金が不足しているとき), `null` — 無料. 病気には弱すぎる草は 持ち続けます `false` 授業や後科の授業が開催される時 |
| `Diseases.StartTroopTreatment(modId, partyId, diseaseId, settlementId, herbId = null, payerId = null, prisoners = false)` | 部隊内の病兵や捕虜にも同様に適用します。未治療で最も重い流行群を一度に治療し、一人につき 0.2 束を使います。各群の進行度は別々に管理されます。全員分の在庫がない場合は `false` を返します。 |
| `Diseases.StopTreatment(modId, heroId, diseaseId = null)` / `StopTroopTreatment(modId, partyId, diseaseId = null, prisoners = false)` | コースや後介護が終わってしまいました (皆さんのためではありません) 返済はできません |
| `Diseases.GiveProtection(modId, heroId, herbId, days = 0)` | 薬草でゲームヒーローを保護します. 無料で,ストック (贈り物,あなたのモドの飲み物) でありません. `days` (0 =薬物の自己用語,最大365) の免疫ボーナス. 古い保護を入れ替える |
| `Diseases.RemoveProtection(modId, heroId)` | 草の保護を取り除きます |

```csharp
// A herbalist's caravan brings rare herbs to Pravend
AIInfluenceApi.Hospitals.AddHerbs("my_mod", "town_V1", "herb_rare", 20);

// A lord with a plague is treated with the legendary herb at his own cost, if the place has it
var plague = AIInfluenceApi.Diseases.GetHeroDiseases("lord_1_1").FirstOrDefault(d => d.Severity >= 5);
if (plague != null)
    AIInfluenceApi.Diseases.StartTreatment("my_mod", "lord_1_1", plague.DiseaseId, "town_V1", "herb_legendary", payerId: "lord_1_1");
```

---

## ⚔️ 戦闘と部隊指揮 (API 6)

田舎の戦いで (そして定住地の内での武力戦闘では) 領主たちはAIを通して軍隊を指揮します "戦闘戦術AI"の設定. `AIInfluenceApi.Battle` 追加モジュールは フィールドを読み,命令を聞き,命令を与え,司令官に新しい命令を教えます.

ここでのことは 戦闘の内側だけで 機能し 主要な線上でのみ 外は返信 `null` または空きリストを読み返して返信 `false` と書く. プレイヤーのシステムがオンされているかどうか: `AIInfluenceApi.Features.BattleTactics`.

形成はどこにでも同じ名前を持っています: `T<team index>F<slot>` ,例えば `T1F2`. 戦闘中でも同じです ゲームオブジェクト: `Mission.Current.Teams.First(t => t.TeamIndex == info.TeamIndex).GetFormation((FormationClass)info.FormationIndex)`.

### 読書

| 呼び出し | 与える |
|---|---|
| `Battle.Get()` | `BattleInfo`: 時間,チーム,それぞれ指揮官と部隊 |
| `Battle.GetFormation("T1F2")` | 一つの部隊編成 |
| `Battle.GetCommanders()` | 誰がAIを指揮する? どんな組織? |
| `Battle.IsActive` | AI コマンドとの戦いが進行しているかどうか |

`BattleFormationInfo`: `Kind` (歩兵,弓箭手...), `Men`, `Lost`, `LostLastMinute`, `Morale`, `Tier`, `X`/`Y`, `Bowshot`, `Movement` (充電,進出,移動,保持,落_back,フォロー,撤退), `MoveX`/`MoveY`, `TargetId`, `Arrangement`, `CustomOrder`, `HoldingFire`, `Dismounted`, `Combat` (無力,交戦,低級,戦闘,逃亡), `CaptainId`, `NearestEnemyId`, `NearestEnemyDistance`, `Word` (キャプテンの常態順序).

`Control` — 結成を決定する人: `player`, `ai_commander` (AIを通じてホストの主), `ai_captain` (AIを通じて独自のキャプテン), `native` (ゲームの戦闘AI), `mod` (アドオンモジュールの命令によって保持されます).

### 命令

```csharp
// Cavalry T1F3 charges the enemy archers T0F2; for 60 seconds its own commander leaves the order alone.
bool ok = AIInfluenceApi.Battle.GiveOrder("my.mod",
    new BattleOrder { Formation = "T1F3", Movement = "charge", Target = "T0F2" },
    out string refusal, holdSeconds: 60);

// Give the formation back to its commander (or to the game's battle AI when it has none).
AIInfluenceApi.Battle.ReleaseFormation("my.mod", "T1F3");
```

AI コマンダーが使用する単語は: `Movement` `charge` `advance`, `move` (ニーズ `X` と `Y`), `hold`, `fall_back`, `follow`, `retreat`, `auto` (ゲームの戦闘AIに戻る); `Arrangement` — `line`, `shield_wall`, `loose`, `circle`, `square`, `skein`, `column`, `scatter`; `Form` — `deep`, `wide`, `wider`; `Firing` — `fire_at_will`, `hold_fire`; `Mount` — `mount`, `dismount`. 設定されたものだけが変化する.

- チームを組むよう命じられる.
- `holdSeconds` AIの指揮官や船長を持つ 組織にとって重要なことですが 命令を長時間放置します 一人なしの組織は 命令を守ります
- 命令が実行されない場合, `GiveOrder` は返信 `false` と `refusal` はなぜ (フィールドの外にある点,通路がない,形成はすでにそれを実行している,別の追加モジュールの拒否権) と言います.

| 呼び出し | している | 引き返して |
|---|---|---|
| `GiveOrder(modId, order, out refusal, holdSeconds)` | 部隊への命令 | `ReleaseFormation` |
| `TellCaptain(modId, formationId, text, from)` | 次の命令までキャプテン自身が実行します. 考える船長を訓練する | `ClearWord` |
| `SubmitPlayerCommand(modId, text)` | Alt+Bのようなプレイヤーの代表で語られた命令 | — |
| `RequestDecision(modId, heroId, reason)` | 司令官は今,自分の番ではなく,決定する. `reason` (補強が到着した) | — |
| `Shout(modId, heroId, text)` | フィールドにいるゲームヒーローは この言葉を叫ぶ. メッセージログ,テキストが頭上に,そして声は同じ聴覚規則に従う. | — |

### 司令官に言われたこと

| 呼び出し | どこに行くか | 削除する |
|---|---|---|
| `SetRules(modId, text)` | すべてのAI司令官のための戦いのルール (英語では長さの制限はありません),プレイヤーのルールファイルにしたがって | `SetRules(modId, null)` |
| `SetCommanderNote(modId, heroId, text)` | 指揮官または隊長一人に向けたメモ。意思決定のたびに表示され、文字数の制限はありません。 | `SetCommanderNote(modId, heroId, null)` |

規則は司令官のAIプロンプトの 固定な部分にあります 規則はめったに変更されず 変更ごとに司令官が読み返します 音符は変化する部分に座って 何も壊さない.

### 誰が命令する

| 呼び出し | している | 解消する |
|---|---|---|
| `SetTeamAiCommand(modId, teamIndex, false)` | ゲームの戦いのAIは, 構成をリードし,要求はありません. | 同じ呼び出しで `true` |
| `SetHeroAiCommand(modId, heroId, false)` | 同じゲームヒーロー,指揮官,船長 | 同じ呼び出しで `true` |
| `SetCommander(modId, teamIndex, heroId)` | チームの指揮官 (そのチームのフィールドで生きているゲームヒーロー) の名前 | `SetCommander(modId, teamIndex, null)` |

すべては戦いが終わるまで続く. プレイヤーの命令は受けられない.

### 自分の命令で

アドオンモジュールは,司令官に新しい命令を教えます. 演技,形成形,その他のもの. 命令は内蔵された命令の隣に 命令は AI コマンドが自分で選んでおり あなたのコードが実行します プレイヤーは言葉を使って命令をする時も 使うことができます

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

| `Kind` | AIがどのように書くか | について |
|---|---|---|
| `Movement` | `"movement": "feigned_retreat"` | 移動または戦う方法;現在の動きの順序を置き換える |
| `Arrangement` | `"arrangement": "tortoise"` | 形成の形状 |
| `Extra` | `"special": "war_cry"` | 普通のフィールドの隣にあるもの |

- 名前:小文字,数字,および `_`,内蔵の順序および他の追加モジュール順序とは異なる2~40文字.
- `Description` 要求される:モデルが注文の機能とそれだけで適合する時期を学ぶ. 英語で一文か二文にまとめてください。
- `Execute` 司令官が渡したときは `FormationId`, `TeamIndex`, `FormationIndex`, `CommanderId`, `Argument`,および `TargetId` および `X`/ `Y` を受け取る.
- 軍隊が命令を取ったときに帰還 `true` 拒否するなら 返還する `false` 満たす `Refusal`: AI司令官に理由を告げられ また決定する.
- 軍隊を自分で移動する マネーブが時間がかかる場合は,自分の `MissionBehavior` から運転する. `Movement`命令が実行されている間に,司令官のフィールドレポートは,訓練が"偽り_撤退"を実行していると示し, `BattleFormationInfo.CustomOrder` の名前を保持する. 次の動き命令は 解消します
- 命令を削除する: `UnregisterOrder(modId, name)`.

### 戦闘事件

`AIInfluenceApi.Battle.<Event> += ...`で署名する. 全員が主線で到着する

| イベント | いつ |
|---|---|
| `Started` / `Ended` | AI コマンドとの戦いは始まった/終了 |
| `OrderChecking` | 命令が実行される即ち (AI コマンド,プレイヤーが話す命令,追加モジュール). `Cancel = true` 停止する.司令官に通知される `CancelReason` |
| `OrderGiven` | 命令が実行された `Order` は,実際に変更されたもののみを保持している |
| `ShoutChecking` | 司令官が叫ぶ即ち: `Text` 置き換えられる, `Cancel = true` 沈黙させられる |
| `CommanderShouted` | 司令官は叫んだ. `PlayerNear` 選手が聞いたかどうか |
| `CommanderChanged` | チームの指揮官が変わった |
| `WordGiven` | キャプテンに文字で常時命令を与えられた (プレイヤー,AI司令官またはアドオンモジュールによって) |
| `PlayerCommanded` | プレイヤーは言葉によって命令を与えました (AIが命令に変換する前に) |

```csharp
// The king forbade retreat: nobody leaves the field.
AIInfluenceApi.Battle.OrderChecking += info =>
{
    if (info.Order.Movement == "retreat") { info.Cancel = true; info.CancelReason = "the king forbade retreat"; }
};
```

## 👶 出生と親子関係 (API 6)

セクション `AIInfluenceApi.Family` メインスレッドのみ;プレイヤーは `main_hero` のID にあります.

どのようにして AI Influence ゲームのデータは,人々が知っているものです. 真実は分かれ 母親にのみ伝えられます

- 結婚した女性の子女が別人の男によって 旦那が父親として書き込まれています 子供は彼らの部族で暮らしています 真の父親は母親だけが知っている.
- 遊戯のデータでは未婚女性 (氏族を持っている) 赤ちゃんは父親を持たないし,母親の氏族に住んでいる. 父は母親の言葉と男性の同意によって,子供を与え,母親と結婚することで,名前が出現します.
- 父は誰なのか? モッドは親密性の日記を記している. 妊娠中の女性と寝る男性は `ConceptionWindowDays` 生まれたときの話を親しい人として聞いており,子供が彼のものかもしれないことを知っています. そのような男性 (または本当の父親) だけが自発的に NPC で名付けられる.
- 子供はゲームで死んだまま死ぬ.ゲームヒーローは存在しない. 記録は21日生息している間,そのような出産の父親も名前で挙げられる.

### 読書

| 呼び出し | 返金 |
|---|---|
| `Family.GetParentage(childId)` | `ParentageInfo`: `MotherId`, `FatherId` (父親は知っている; `null` 名前はない), `RealFatherId` (父親は母親だけが知っている,異なる場合), `MaybeFatherIds` (誰に名前があるか), `ClanId`, `IsAlive`, `IsMinor` |
| `Family.GetRecentBirths()` | 過去21日の出生と"父親が名付けられた"のニュース (`IsNaming`),最新の最初の: `BirthInfo` `MotherId`, `FatherId`, `RealFatherId`, `MaybeFatherIds`, `ChildIds`, `Stillborn`, `DaysAgo`, `SettlementId` |
| `Family.GetChildrenWithoutFather(motherId)` | 父がいないこの母親の生きた子供 |
| `Family.GetIntimacies(womanId)` | "誰がこの女性と寝ているか,いつ寝ているか" (`IntimacyRecord`: `ManId`, `DaysAgo`);妊娠の期間中に保存される |
| `Family.ConceptionWindowDays` | 胎児が自分のものだと考える場合 (3 いつものこと 36-妊娠日) |

### 書くこと

| 呼び出し | 効果は | 返還する |
|---|---|---|
| `Family.NoteIntimacy(modId, womanId, manId, daysAgo = 0)` | NPC 同士など、独自の親密な交流を実装するサブ MOD がその交流を日誌に記録します。 妊娠が始まらない | `Family.ForgetIntimacy(modId, womanId, manId)` — どれだけのエントリが削除されたかを返信します |
| `Family.NameFather(modId, childId, manId)` | 男は父親と 呼ばれる.彼はゲームで父親として書かれています. 子供は住んでいる場所にとどまります. アドオンモジュールは,生きている成人男性に名前を与えることができます. もし彼が本当の父親でないなら,本当の男は母親と一緒にいます. `false` 父が既に名前のついたとき | `Family.UnnameFather(modId, childId)` |
| `Family.UnnameFather(modId, childId)` | 父は再び人びとに知られず 書き留まった人は 母に知られる真の父として残っています `false` 母親の夫の子供 | `Family.NameFather` |
| `Family.SetRealFather(modId, childId, manId)` | 父は母親にしか知られていない 人々が知っていることに何も変化しません | 同様の電話 `null` |
| `Family.AddMaybeFather(modId, childId, manId)` | 男を男に加え 子どもの父親と称える | `Family.RemoveMaybeFather(modId, childId, manId)` |
| `Family.HandOver(modId, childId, toParentId)` | 幼少児を他の親の部族に 話すことと同じルールで 移転させます 両親は母親であり お互いとは結婚していない 子供はギバーの部族に住んでいます まだ名前のない父親は | 逆の方向に渡して |

### 出来事

`AIInfluenceApi.Family.Events.<Event> += ...`で署名する.

| イベント | いつ |
|---|---|
| `PaternityDeciding` (`BirthDecision`) | ゲームは赤ちゃん (または死産児) を産んだばかりで モッドはまだ何も変わっていない. `Handling` モッドがこれから行うことを保持する: `Vanilla`, `HusbandAsFather`または `MotherAlone`. セット `Vanilla`は,ゲームが決定したように父と部族を保持する. 誕生のニュースは,いずれも記録されています |
| `ChildBorn` (`BirthInfo`) | 出産が記録されました. 父は誰なのか,本当の父親は誰なのか. |
| `FatherNamed` (`FatherNamedInfo`) | 父は人の前に名付けられました `By`: `Word` (母親の言葉と男性の同意) `HandOver`, `Marriage`, `Mod`. 死児の場合 `ChildId` は `null` と `Stillborn` は `true` |
| `ChildHandedOver` (`ChildHandOverInfo`) | 他の親に移住した子ども: `FromId`, `ToId`, `FatherNamed` |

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

## 🌍 ゲーム世界での AI の行動 (API 8)

セクション `AIInfluenceApi.Embodiment`. メインスレッドのみ;プレイヤーは `main_hero` のID にあります.

> 初期バージョン.システムは新しいAI Influence 8.0) で変更されます. 能力の名前とそのフィールドをハードコードしないでください `Embodiment.GetCapabilities()`.

AI Influence 任务,世界イベントまたは支配者の声明のテキストは,ゲームで何が現れるかを決定する別のAI要求によって読み取られます. 結果は 段階的なシナリオです

- 生物 (`Beings`) 文献は誰と何について語っています. ゲームから本物 (ゲームヒーロー,部族,王国,定住所,隠れ地,軍隊グループ) または記述から作られたもの:地図上の軍隊グループ,シーンの中の物,人,シーンの住人を標識する.
- **行為 (`Runs`,層 `does`) 存在が行うこと**:旅,巡回,貨物運び,軍隊を集める.
- **腕時計 (`Runs`,層 `watch`) 遊戯に注意すべきこと**: 軍隊が破壊された,物事が拾われた,商品が売られた,囚人が解放された. 実現した時計は"ステップが完成した"です
- 事実は (`Facts`) 已ったこと,コードによって書かれた行 後に起こった出来事や発言は,それらの話から書かれ,登場人物が話している.

舞台化されたシナリオは 何かが進んでいる間に 生まれてしまい 終わりにします 真の主人は自分の仕事に戻り 兵隊を兵隊に加わさせ 舞台から物事が取り除かれます 事実は記録に残ります

制度は決してやらないし ステージ化されたシナリオもやらない 戦争や平和を宣言したり 安定や食料や忠誠を 変えたり 戦闘や捕虜や死の結果を決定したりしません 結果は試合からのみ得られる.

システムが起動しているかどうか: `Features.WorldActions` (世界イベント,声明,追加モジュールのステージ化されたシナリオ) と `Features.AdvancedQuests` (クエスト).

### 読書

| 呼び出し | 返金 |
|---|---|
| `Embodiment.GetActive()` | 進行中のまたは終了中のステージ化されたシナリオ,最古の最初の`StagingInfo` |
| `Embodiment.GetAll()` | 全記録,完成した記録も保存されています |
| `Embodiment.Get(stagingId)` | One staging by id (`stage_12`),完成したかどうか |
| `Embodiment.GetBySource(source)` | 一つのソースのアクティブ・ステージ化されたシナリオ: `quest:<quest id>`, `event:<event id>`,あなたの `mod:<modId>:<key>`. 同じ発生源に複数の演出が対応する場合があります。クエストは更新のたびに読み直されます。 |
| `Embodiment.GetOwn(modId, key = null)` | アドオンモジュールのアクティブ・ステージ化されたシナリオ; キーで |
| `Embodiment.GetFor(gameId)` | このゲームヒーロー,部隊グループ,定住,部族または王国が参加するアクティブ・ステージ化されたシナリオ |
| `Embodiment.IsCreatedParty(partyId)` | 軍隊は ステージ化されたシナリオで 出来上がった |
| `Embodiment.IsLedParty(partyId)` | 軍隊のグループ (本物の主人のもの,または作られたもの) は 現時点では ステージ化されたシナリオによって導かれています AIを放置するか ステージ化されたシナリオを最初にキャンセルするか |
| `Embodiment.GetCapabilities()` | エンジンが動かすことができるすべて (`does`) そして通知 (`watch`), フィールドと意味を持つ AIが与えられたリストです |
| `Embodiment.SourceOf(modId, key = null)` | ステージ化されたシナリオの源: `mod:<modId>`または `mod:<modId>:<key>` |

`StagingInfo`: `Id`, `Source`, `SourceKind` (`quest`, `event`, `statement`, `mod`), `SourceId` (クエストまたはイベントのID;アドオンモジュールのキー), `ModId`, `Key`, `AuthorId`, `What`, `Words` (テキスト自体), `Beings`, `Runs`, `Facts`, `CreatedDay`, `Closing`, `Done`, `Description` (一つの英語行でステージ化されたシナリオ 事件,声明,文字が語られる方法). 瞬間の写真です 受け取った後も変わっていません

`StagedBeingInfo`: `Ref` (ステージ化されたシナリオ内の短い名前), `Kind` (`StagedBeingKinds`), `GameId` (ゲーム内のID;いくつかの部隊グループを持つ部族のためのコマ分離; `null` 物のためにおよび住民のために), `Created` (ステージされたシナリオによって作られた,または現実), `Name`, `Count`, `SettlementId`および `Inside` (物体が横たわる場所または住民が立っている場所), `GoodsItemId` (ゲームアイテム物体がプレイヤーの手に変わる) `Gone`.

`StagedRunInfo`: `Layer` (`does` / `watch`), `Name` (能力), `Who` (ある存在の `Ref`), `Label` (時計のラベル), `State` (`waiting`, `running`, `done`, `failed`), `FailReason`, `Fields` (エントリーのテキストのフィールド), `Target` と `Progress` (時計:何台待っていて何台完成したもの,コイン,男; 普通の時計の1枚).

### 拒否及びキャンセル

| 呼び出し | 効果は |
|---|---|
| `Embodiment.Events.Checking` (`StagingCheck`) | 段階的なシナリオが 受け入れられようとしている. モデルのまたはアドオンモジュールの. まだ何も作られていない. `check.Refuse("reason")` すべてを止めます: 任务,出来事,声明は,単純に語られ続けます |
| `Embodiment.Cancel(modId, stagingId)` | 劇場的なシナリオは 止まり 諸侯が自分の仕事に戻り 軍隊を帰宅させ 物事は取り除かれます 記録された事実は残る あなたがキャンセルした ステージ化されたシナリオが シンプルなテキストとして続きます |
| `Embodiment.CancelOwn(modId, key = null)` | アドオンモジュールのステージ化されたシナリオをダウンします. |

### 自分の舞台のシナリオ

二つの方法があります。 両方とも"世界におけるAI行為"の設定がオンである間に動作します 後でオフにすると ステージ化されたシナリオは他のどのシナリオと同様に終了します

完成済み,AIなし — `Embodiment.Stage(modId, draft)`. 誰がいるのか 何をしてるのか 何のために注意すべきか エンジンはAIのステージ化されたシナリオをチェックするように 草案をチェックします リアルなものを発見し 残りを作り 実行できないものを理由を持って落とします 返信 `StagingResult`: `Id` と `Accepted`, `Problems` (何が落とされたのか,なぜか; 段階化されたシナリオは部分的に受け入れられる) `Pending` (草案には新しい人物が登場し,AIが最初に文字を書くと,結果が `Accepted` または `NotStaged` と表示されます).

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

草案の規則:

- `Real` 遊びの本物であり,それ以外は何も必要ない. `Real`なしではエンジンは: `party`, `thing`, `person`, `resident`. 和解や部族や王国はできない.
- `Looks` `Goods` `Carries` の単語は,英語で単純です. エンジンはゲームのカタログ (軍隊,モノのモデル,商品) で検索します. まず最も伝わってくる言葉です
- 部族名である`Of`) の主人がいる一方の一団は,真の自由主によって実行される.新しい軍団は,存在しない場合にのみ,作られる.
- 商品の量 (`Goods`) と呼ばれるものは,プレイヤーの手にあるゲームアイテムになります. 本物の物体は 現場で既に物があるときに使用されます
- `Commands = true` (ニーズ `AuthorId`): 作者は,宣言の中で支配者のように,自分の国民に命令を与える. その時に彼の民だけが動かすことができる.
- 能力とフィールドの名称は `GetCapabilities()`. 存在の名前を付けているフィールドは,同じドラフトまたは実際のIDの `Ref` を取ります. また,いかなる公約も `days` (その長い期間後に終了) と `until` (時計のラベル:それが真実になったら終了) を含む. `whom` `caravans`, `villagers`, `bandits`, `lords`, `main_hero`,氏族または王国ID,または `Ref`.
- 世界的な出来事や声明や参加者は,あなたの舞台化されたシナリオを知っています:彼らは `What`, `Words`と事実を読んでいます.

テキストから AI — `Embodiment.StageText(modId, key, text, authorId = null, what = null, commands = false, knownIds = null)` を通じて どんな言語でも テキストは世界イベントと同じです AIがゲームで何が現れるかを決めるのです 短いリクエストを一回送信します。本文に `knownIds` にない名前が含まれる場合は二回です。 `true` — テキストが取り上げられたり,どのように終わったかを,あなたの情報源に `Accepted` または `NotStaged` と記載します.

```csharp
AIInfluenceApi.Embodiment.StageText("my_mod", "rumour_17",
    "They say a gang has turned up near Savent and robs the grain carts.",
    what: "A rumour spread by the mod My Mod", knownIds: new[] { "village_V3_2" });
```

自分の事実は ↓ `Embodiment.AddFact(modId, stagingId, text)`:実際に起こったことについての一行. 登場人物たちは後に事実から語られ 出来事がそこから書かれていますので 計画や推測を入れないでください `Embodiment.RemoveFact(modId, stagingId, text)`で返してください.

| 追加 | どうやって取り戻すか |
|---|---|
| `Embodiment.Stage`, `Embodiment.StageText` | `Embodiment.Cancel(modId, stagingId)` または `Embodiment.CancelOwn(modId, key)` |
| `Embodiment.AddFact` | `Embodiment.RemoveFact(modId, stagingId, text)` |

### 出来事

登録: `AIInfluenceApi.Embodiment.Events.<Event> += ...`

| イベント | いつ |
|---|---|
| `Checking` (`StagingCheck`) | 段階的なシナリオが受け入れられる前に,拒否される (上記を参照). `Staging.Id` まだ `null`,作成する生物の識別子はまだ知られていない |
| `Accepted` (`StagingInfo`) | ステージ化されたシナリオが受け入れられた. その存在は存在し, その行動は排列され, その時計は設定された. |
| `NotStaged` (`StagingRefusal`) | テキストが読み取られても 何も出てきませんでした エンジンは全部落下し 追加モジュールが拒否し AIの要求が失敗しました `Reasons` 英語で書かれている (空いているかもしれない) |
| `FactRecorded` (`StagingFactInfo`) | 記録された事実: ゲームで本当に何かが起こった |
| `RunEnded` (`StagingRunEvent`) | エントリが終了した:時計が実現するか,行為が実行されたか (`done`),または失敗した (`failed`,理由は `FailReason`). 段階化されたシナリオの終わりまでに短縮されたエントリは,一つずつ報告されません — `Closed` 代わりに来る |
| `Closed` (`StagingInfo`) | ステージ化されたシナリオは,その自己,任务またはイベントの終わり,設定によって,または通過 `Cancel` |
| `Noticed` (`WorldNotice`) | 舞台のシナリオが監視されているか否か |

`WorldNotice` は,時計が働くゲームのレポートの流れです. `Kind` (`WorldNoticeKinds`), `HeroId`, `PartyId`, `SettlementId`, `ItemId`, `Amount`, `What`, `Text`.

| `Kind` | 何が起こったのか |
|---|---|
| `sold`, `bought` | プレイヤーは決済市場の商品を販売または購入する (`ItemId`, `Amount`, `SettlementId`) |
| `given`, `received` | プレイヤーは金 (`ItemId` = `null`) や商品を贈与または受け取る.ゲームヒーロー,部隊グループ,和解,居住者 |
| `prisoners_handed`, `recruited` | プレイヤーは,定居所で捕虜や徴兵された男を交付する`Amount` |
| `tournament_won`, `entered` | 選手はトーナメントに勝利し,決済に参加する |
| `captured`, `freed`, `died` | ゲームヒーローが捕虜となり,再び自由になった (どうして? `Text`),死亡 |
| `built`, `cleared` | 町で建物が完成した`What`;不法行為者の隠れ家が清掃された |
| `talked`, `settled` | プレイヤーは,問題のためにマークされた居住者と話し,誰かが質問されたことをした |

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

## 🔔 イベント

ハンドラーは主線で動作する (以下の `ReplyReceived` と `DiplomacyChecking` を除く). 一つのハンドルでの例外は他のハンドルやモッドに影響を与えません (最初の 3 回記録されています).

| イベント | いつ |
|---|---|
| `Events.NpcSpoke` (`NpcLine`) | ア NPC 線が送られた:対話窓またはシーン・サークル (包括) NPCs 互いに話し合う). |
| `Events.PlayerSpoke` (`PlayerLine`) | プレイヤーは窓や輪の中で NPCs に何かを言った. |
| `Events.WorldEventAdded` (`WorldEventInfo`) | 世界イベントが追加されました (モッドまたはアドオンモジュールによって). |
| `Events.ReplyReceived` (`NpcReply`) **(API 2)** | モデルの返事は届きました. その行動はまだ読み取れていません. コマンドリストは編集できます. 主要な糸じゃない |
| `Events.NpcLineApplied` (`NpcLine`) **(API 2)** | ラインの効果は関係,移転,決定,組み込みおよび追加モジュールのアクションが適用されます. |
| `Events.IntimacyHappened` (`IntimacyInfo`) **(API 2)** | プレイヤーと NPC の親密な相互作用が起こった.概念は既に決定されている (ロマンスは書かれています). 二つの NPCs 共に raise none — 記号に自分のものを書いてください `Family.NoteIntimacy`. ダイアログウィンドウでは,ラインのアドオンモジュールのアクションの後,そして前に `NpcLineApplied`. |
| `Events.MarriageHappened` (`MarriageInfo`) **(API 2)** | AI Influence が二人の英雄を結婚させました。 |
| `Events.RequestStarted` / `Events.RequestFinished` (`AiRequestInfo`) **(API 2)** | AIにテキストリクエストが送信/終了されました: 話し言葉,世界イベント,声明,手紙,判決など. |
| `Events.HeroDied` (`DeathInfo`) **(API 2)** | ゲームヒーローが死んだ |
| `Events.BecameHero` (`PromotionInfo`) **(API 2)** | 住民または兵士はゲームヒーローになった:彼らのIDは `scene_agent_N` からゲームヒーローID に変更された. |
| `Events.StatementMade` (`KingdomStatementInfo`) **(API 2)** | 統治者が公然と宣言した. |
| `Events.DiplomacyChecking` (`DiplomacyActionInfo`) **(API 2)** | 統治者のAIは外交行動をとろうとしている.それを止めるために設定 `Cancel = true` 自分のデータから判断する |
| `Events.DiplomacyTaken` (`DiplomacyActionInfo`) **(API 2)** | 統治者のAIは外交行動をとった |
| `Events.LawsChanged` (`LawChangeInfo`) **(API 2)** | 統治者のAIが王国の法則を変えた |
| `Events.LetterDelivered` (`LetterInfo`) **(API 2)** | プレイヤーは NPC の手紙が届いた. |
| `Events.DiseaseAppeared` (`DiseaseInfo`) **(API 2)** | 病気が現れました `Origin`: `event` (世界イベントによる流行), `seasonal`, `spread` (新しい場所へ運ばれた), `mod`. |
| `Events.HeroFellIll` / `Events.HeroRecovered` (`HeroDiseaseChange`) **(API 2)** | ゲームヒーローが病気になった/回復した. 病気による死亡は `HeroDied` と `Kind = "Disease"` と同じである. |
| `Events.QuarantineChanged` (`QuarantineInfo`) **(API 2)** | 隔離が設定され,解除され,または終了 (`Quarantined`, `EndDay`). |
| `Events.HerbsBought` (`HerbPurchaseInfo`) **(API 4)** | 誰かがハーブを買った:プレイヤーやAIゲームヒーロー,Lord,名人,または村人 (`ByAi`),保護のためにまたはコース (`Purpose`: `protection`/`treatment`),どこで,何,何枚 (軍隊のために丸められる) と何枚,誰が治療される (`PatientId`). 財布から支払ったカランは,誰も引き上げない. |
| `Events.TreatmentStarted` (`TreatmentStartInfo`) **(API 4)** | コースが始まりました:ゲームヒーローまたは部隊の兵士/囚人,どこで,ケアまたはハーブ,治療またはただ保持 (`HoldsOnly`),日,価格,誰がそれを始めた (`Origin`: `player`, `ai`, `mod`). |
| `Events.HospitalLevelChanged` (`HospitalLevelInfo`) **(API 4)** | 病院や病院は レベルを変えた: 築き上げられた, 包囲で損傷した, モッドによって設定された. |
| `Events.HerbsRanOut` (`HerbShortageInfo`) **(API 4)** | 草を消した場所 わずか0.2本も残った 兵士のコースも残っていない 一般的なハーブ (`Strength` 1) では,新しいハーブが来るまで病院治療は行われません. |

`NpcLine`: `SpeakerId` (ゲームヒーロー id; 居住者向けに — `scene_agent_N`), `SpeakerName`, `SpeakerIsHero`, `Text`, `AddressedId`, `ListenerHeroIds`, `Place` (`DialogueWindow` / `SceneCircle`), `PlayerPresent`, `SettlementId`, `Actions` (ラインの命令として受け入れられたアクション,例えば `attack:main_hero`, `mod:` を含む).

`PlayerLine`: `Text`, `AddressedId`, `ListenerHeroIds`, `Place`, `SettlementId`.

`IntimacyInfo`: `NpcId`, `PartnerId` （プレイヤーは `main_hero`）、`Conceived`（妊娠の有無）、`MotherId`、`FatherId`（同性同士なら `null`）、`SettlementId`（プレイヤーの所在地。マップ上では `null`）、(API 6) `Id`（同じ組み合わせで同じ日でも交流ごとに異なり、全ハンドラーで共通）、`Day`（小数部を含むキャンペーン経過日数）。

`MarriageInfo`: `FirstId`, `SecondId`, `PlayerInvolved`.

`AiRequestInfo`: `Id` (始まりと終わりに同じ), `Kind` (`dialogue` — 会話の行,否ならタスク名: `dynamic_event_generation`, `npc_letter_response`, `settlement_verdict`...; `raw` — 名無し), `Subject` (ため `dialogue`:スピーカーの名前), `Success`, `Seconds`, `ReplyText` (モデルの原始回答; 唯一の `RequestFinished` で,成功のみ). AIのプロンプトは 決して出ません 画像,ビデオ,音声要求は含まれていません.

`DeathInfo`: `HeroId`, `Kind` (`OldAge`, `Childbirth`, `Disease`, `Battle`, `Execution`, `Murder`, `Roleplay`...), `KillerId` (人びとは知っている殺人者;隠された殺人者については明らかにされていない), `SettlementId`, `WasRuler`, `CampaignDay`.

`PromotionInfo`: `OldId`, `HeroId`, `Name`, `SettlementId`.

`DiplomacyActionInfo`: `Action` (`DeclareWar`, `ProposePeace`, `AcceptPeace`, `ProposeAlliance`, `DemandTribute`, `ExpelClan`, `GrantFief`…), `KingdomId`, `TargetKingdomId`, `TargetClanId`, `SettlementId`, `Reason`, `Cancel`.

`LawChangeInfo`: `KingdomId`, `Changes` (`Kind`, `LawId`, `Name`). `LetterInfo`: `FromId`, `Text`.

一行でのイベント順序 `RequestStarted` → `RequestFinished` → `ReplyReceived` → `NpcSpoke` → `NpcLineApplied`. ダイアログウィンドウ `NpcSpoke` では,行の効果の前に,そして `NpcLineApplied` の後に表示されます. 窓が閉ざされたときに始まる結婚式や喧嘩は,後で起こる `MarriageHappened`. 円では `NpcSpoke` と `NpcLineApplied` が互いに次々と,両者は効果の後で来ます.

"応答を待機する"タイマー: 起動する `RequestStarted`, 止めて `RequestFinished` 同じもの `Id`.

---

## ⚠️ 規則

- **`modId` — 1–60文字**:ラテン文字,数字, `_ . -`. あなたのモッドの通話ごとに同じです `AIInfluenceApi.UnregisterAll(modId)` イベントのサブスクリプションを除いて,あなたのすべてのものを削除します (ルール,機能,アクション,キュー,世界データ,ID resolver,文字ブロック)
- キャンペーン開始前には `OnSubModuleLoad` ️でもいつでも登録できます. データコール (`Npcs`, `World`, `Scene`) は,実行キャンペーンが必要です. 登録はゲームセッション全体に有効です 同じ名前で登録すれば旧名を置き換えるのです
- イベントはC# `event`sです.一度登録してください (例えば `OnSubModuleLoad`). `+=` を `OnSessionLaunched` 内で使うと、二度目のキャンペーン読み込み後にハンドラーが二回実行されます。`UnregisterAll` はイベント購読を解除しません。
- **アクションを提示する会話は二種類です。** `Conversation`（プレイヤーが参加）と `Background`（プレイヤーが近くにいないシーンでの NPC 同士の会話）です。 プレイヤーのチェックに関するアクション `turn.PlayerPresent` を `IsAvailable`. 手紙やリモート・スピーチには行動が取れない.メモや文脈の回転はあらゆる種類に行われます (参照 `turn.Kind`).
- モッドのフォルダに `AIInfluence.Modding.dll` を入れないでください 参照のみ (`Private = false`). 二つ目の DLL は独立した空のストレージを使うため、エラーが出ないままプロンプトに何も反映されなくなります。
- AIプロンプト機能 (`RegisterCharacterNotes`, `RegisterTurnContext`, `IsAvailable`) と id 解析器はメインスレッドから消すことができます. 読み込みのみ 速やかに ゲーム変更はありません テキストを抜き出し,ログインします.
- 英語で AIのプロンプトテキストを書いてください AI InfluenceAIはゲーム言語で自力で答えます.
- 線間断は `\n` に一致する. AIのプロンプトテキスト (世界ルール,キャラクターノート,ターンコンテキスト,戦闘ルール,ノート) は決してカットされず,短いフィールド (記述,理由,地元のニュースなど) もありません. 短く 長いテキストはプレイヤーの時間とお金にかかる.
- モッドログ (`logs/mod_log.txt`) では,すべて API に関連するものがタグ付けされている `[MOD_API]`.

---

## 🧪 ゲーム内での動作確認

1. 世界統治を登録して キャンペーンを開始する
2. 誰にも聞いてみてください NPC ルールが何を言っているか 知っているべきだと.
3. `Events.NpcSpoke`にサインして `line.Text` を表示すると `InformationManager.DisplayMessage` — でメッセージが各行で表示されます.

---

## 📜 API 変更履歴

最新の先だ 括弧の番号は `AIInfluenceApi.Version`.

API 9 · クエストライフサイクルおよび進歩イベント,参加者制御,移動,貨物および実行時間のバージョンチェック.

**AI Influence 8.0.1 (API 8)**
- "世界におけるAI行為"のセクション `AIInfluenceApi.Embodiment` (初期バージョン):ステージ化されたシナリオ,イベント (`Accepted`, `NotStaged`, `FactRecorded`, `RunEnded`, `Closed`),ゲームのレポートをストリームとして読む (`Noticed`),拒否する (`Checking`) とキャンセルする (`Cancel`),準備されたドラフト (`Stage`) からまたはAI (`StageText`) によるテキストから,自分の事実.
- `Features.WorldActions`, `Features.AdvancedQuests`.

**AI Influence 7.1.4 (API 7)**
- API バージョンは変わらない. API のすべてのテキスト長さの制限は消えた. コマンドごとに300文字のキャップ (`Actions.QueueForNextReply`および回答の最終コマンドリストは `ReplyReceived` 以降):以前,長いコマンド (例えば,長い命令 `reason`) は静かに整体に落とされた. 歴史記号,ゲームヒーローの記述,手紙,出会いの理由,気分,地元のニュースや出来事,病気,プレイヤーのラインやシーンでの行動,キャプテンへの言葉や戦闘理由,アクションや順序の記述はもはやカットされません. `Actions.Register` もはや長 `Description`/ `Usage` に投げ出さないし,また `World.SetDefaultData` のデータにも 200000 のチャールに投げ出さない. 名前と `modId` 形式は変更されていません.

**AI Influence 7.1.3 (API 7)**
- `Npcs.Initialize(modId, heroId)` — ゲームヒーローがプレイヤーに近づくのを待つことなく,アドオンモジュールに必要なときにゲームヒーローの AI Influence データを作成します.

**AI Influence 7.1.2 (API 6)**
- APIバージョンは変わっていない (まだ `6`):新しいメンバーはなく,既存のメンバーの行動のみが変わっている.
- アドオンモジュールのAIプロンプトテキストの長さの制限は終了しました: `Prompt.SetWorldRules` (3000カールであった), `Prompt.RegisterCharacterNotes`および `Prompt.RegisterTurnContext` (1500であった), `Battle.SetRules` (3000であった) と `Battle.SetCommanderNote` (1500だった). テキストはもう切れない. すべての NPC 長いテキストは,プレイヤーの時間とお金にかかる.
- 短い領域の制限 (記述,理由,地元のニュース,ゲームヒーローの記述,文字等) は変わらない.

**AI Influence 7.1.1 (API 6)**
- 戦闘:指揮部隊,セクション `AIInfluenceApi.Battle`
- 出生と親族
- `Npcs.RequestMeeting` 拒否理由 (`MeetingRefusal`), `Npcs.HideDialogStats`.
- `IntimacyInfo`: `Id` そして `Day`.

**AI Influence 7.1.0 (API 5)**
- `NpcBond.Escalation` モッドはもはやエスカレートしていません
- モデルでは,追加モジュールアクションを `mod` フィールド `deeds` 形式.

**AI Influence 7.0.5 (API 4)**
- 病院,ハーブ,治療: `Hospitals`,コース,保護 `Diseases`
- イベント `HerbsBought`, `TreatmentStarted`, `HospitalLevelChanged`, `HerbsRanOut`.

**AI Influence 7.0.3 (API 3)**
- 文字: `Npcs.SetAllowsLetters`, `Npcs.BlockLetters`, `NpcKnowledge.AllowsLetters`.

**API 2**
- すべて記号 (API 2) テキスト:関係と気分,信任の書き方,ロマンスとゲームヒーローの記述,ゲームヒーローの会議と手紙,世界イベントと地元のニュース,世界変換データ,シーン,病気,返信のアクション編集,ほとんどのイベント.
- 文字メモは会話の歴史の後移転し,もはやキャッシュに触れない.

**API 1 (AI Influence 7.0)**
- 最初のバージョン:読み取り NPCと世界データ,世界ルール,文字メモ,ターンコンテキスト,独自のアクション,ラインイベント.


## シグネチャとデータ型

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
