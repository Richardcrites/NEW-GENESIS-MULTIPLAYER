# 🧩 AI Influence · API 9

[Русский](MODDING_API.md) · [English](MODDING_API_EN.md) · [简体中文](MODDING_API_ZH.md) · [Deutsch](MODDING_API_DE.md) · [Français](MODDING_API_FR.md) · [Italiano](MODDING_API_IT.md) · [Español](MODDING_API_ES.md) · [Português do Brasil](MODDING_API_PT.md) · [日本語](MODDING_API_JA.md) · [한국어](MODDING_API_KO.md) · [Türkçe](MODDING_API_TR.md) · [Polski](MODDING_API_PL.md) · [Українська](MODDING_API_UK.md) · [Nederlands](MODDING_API_NL.md) · [العربية](MODDING_API_AR.md) · [हिन्दी](MODDING_API_HI.md) · [Bahasa Indonesia](MODDING_API_ID.md) · [Tiếng Việt](MODDING_API_VI.md) · [ไทย](MODDING_API_TH.md) · [繁體中文](MODDING_API_ZH_TW.md)


تتيح واجهة AI Influence للتعديلات الأخرى قراءة شخصيات NPC وذكرياتهم وعلاقاتهم ومعارفهم وأحداث العالم والحوارات. يمكن للإضافة تحديد قواعد العالم ومعلومات الشخصيات والسياق والأفعال وتعديل أفعال الرد وإعطاء الشخصيات سببًا لمخاطبة اللاعب أو مراسلته. يوضع النص حيث يحافظ على ذاكرة التخزين المؤقت لتعليمات المزوّد.

الخلفيات (Player2, OpenRouter, إلخ) ، المفاتيح والإشارات نفسها ليست جزءا من API.

---

## 📦 الإعداد

1. الإشارة `Modules/AIInfluence/bin/Win64_Shipping_Client/AIInfluence.Modding.dll` في مشروعك. لا تحتاج إلى نسخ DLL في مودك: AI Influence تحمله.
2. في طرازك `SubModule.xml`:

```xml
<DependedModules>
  <DependedModule Id="AIInfluence" />
</DependedModules>
```

3. مساحة الأسماء `AIInfluence.Modding` نقطة الدخول — الصف الدولي `AIInfluenceApi`.

`AIInfluence.Modding.dll` لا يضيء ولا يحتوي على إشارات لعبة: يمكنك فتحها في أي مُفكّر وتبنيها ضدّها دون Bannerlord. `AIInfluence.dll` نفسها محمية لا تشير إليها مباشرة أو تدعو أنواعها من خلال التفكير: تتغير الأسماء من بناء إلى بناء.

نسخة العقد: `AIInfluenceApi.Version` (الآن `9`). يتم إضافة أعضاء جدد فقط. الاستثناء هو 7.1.0 (API 5): `NpcBond.Escalation` تم إزالة (المود لا يحتوي على تصعيد بعد الآن) ، ويختار النموذج إجراءات وحدات إضافية في حقل `mod` من نموذج `deeds` (انظر القسم 4). كل شيء جديد في النسخة 2 يتم وضع علامة (API 2) أدناه ، في النسخه 3 (AI Influence 7.0.3) (API 3) ، في النصه 4 (AI Influence 7.0.5) (API 4).

---

## API 9 · المهام والحركة في المشاهد والقوافل

اتصل بـ API على خيط اللعبة بعد تحميل الحملة. إشارة إلى DLL المرسلة مع AI Influence. بالنسبة لتحديد الهدف في البناء API 9، تحقق `AIInfluenceApi.RuntimeVersion` و `IsReady`. إذا كنت تدعم التثبيتات القديمة، تحقق `typeof(AIInfluenceApi).GetNestedType("Quests") != null` قبل إدخال طريقة منفصلة تشير إلى API 9 أنواع. يضع المجمّع الثابت `Version`.

### AIInfluenceApi.Quests

تعمل API مع مهمات نشطة AI Influence ، بما في ذلك تلك التي أنشأتها أجهزة التجهيز الأخرى. احفظ المعرّف الذي تعيده `CreateQuest`. تُحدّد المُتصل `modId` المفعول ولا يمنح الملكية الحصرية لبحث. استخدم 1–60 حروف ASCII والأرقام والنقاط والجزء السفلي أو الصفائح. إلقاء المعرفات غير الصالحة `ArgumentException`.

| اتصل | السلوك |
|---|---|
| `CreateQuest(modId, draft)` | يتطلب `Features.AdvancedQuests` مُعطى حي NPC ، والعنوان والوصف. يجب أن يكون الهدف الاختياري والهوية المكتملة هووية لتحديد الحياة NPCs. مكافأة 0–50000 الأهداف لها علامات فريدة وأهداف إيجابية. تعيد معرّفًا أو null. |
| `GetActiveQuests()`, `GetQuest(id)` | صورة سريعة من المهمات النشطة أو صورة سريعة واحدة. قائمة فارغة أو صفراً عندما لا تكون متاحة. اللقطة تحتوي على الوصف والعدادات، وليس المجلة بأكملها. |
| `UpdateQuest(modId, id, message)` | إضافة مدخل يومية. تُستخدم تحديثات الإبداع والنص أنبوب البحث الحالي ويمكن أن تطلب سيناريوًا منقذًا من الذكاء الاصطناعي. |
| `SetQuestProgress(modId, id, label, current)` | يحدد القيمة المطلقة للهدف المسمى من الصفر عبر هدفه. الوصول إلى الهدف لا يكمل البحث |
| `CompleteQuest`, `FailQuest` | تطبيق نتائج البحث المعتادة. مرّب بطاقة الهوية، بطاقة هوية البحث، وسبب اختياري. النجاح يملأ العدادات المتبقية |
| `CancelQuest`, `RemoveQuest` | إنهاء مهمة نشطة عن طريق إلغاء Bannerlord وإغلاق سيناريوهاتها المرتبطة. إلغاء سجلات النتيجة في تاريخ المانح. إزالة القفز تلك الدخول. لا يمحو مذكرات اللعبة أو حفظات قديمة. |

يعود تغيير رفض `false`. الاشتراك في `QuestChanged` من أجل `created`, `updated`, `progress`, `completed`, `failed`, `timed_out`, `cancelled` و `removed`. `QuestProgressChanged` يحمل فقط تغييرات على العداد. اقرأ `change.Quest.Goals` و `change.Label`. كويست يكتب أثناء هذه الاتصالات الردية يتم رفضها. جدّل تغييرات متابعة لعبة لاحقة. إرفع الاشتراك مع نفس المندوب تتبع السيناريوهات المرتبطة بالمراحل مع `Embodiment.GetBySource("quest:" + id)`.

### AIInfluenceApi.Embodiment

لاستخدام السيناريو المنصوص عليه الذي أنشأه نظام التشغيل الخاص بك `Id` والمقلي `BeingDraft.Ref`. تحقق `Pending` `Accepted` و `Problems` قبل إصدار الأوامر. يمكن قبول مسودة جزئية. استمر في تعريف السيناريوهات المرحلة بشكل منفصل عن تعريف السعي. يخلق المثال اثنين من السجلات المستقلة. الاتصال `RecordDelivery` فقط بعد التحقق من الكمية المقدمة.

| اتصل | السلوك |
|---|---|
| `Redirect(modId, id, reference, settlementId)` | تغير وجهة أول ترتيب للموقع المفتوح وترتيبات الوصول المقابلة. مرر بطاقة تسوية حقيقية |
| `SetOrder(modId, id, reference, order, settlementId)` | يستبدل ترتيب الموقع الحالي في التيار التالي. الأوامر المدعومة هي `go_to` `stay`, `patrol`, `defend`, `deliver`. الشخص المشي يدعم أول اثنين. التسليم يتطلب الشحن. |
| `SetCargo(modId, id, reference, itemId, amount)` | يضع أحد تجارة السلع أو الطعام إلى كمية مطلقة. استخدم بطاقة هوية لعبة. قافلة واحدة يجب أن تكون داخل مستوطنة مع مخزون كاف صفر يعيد البضائع `Cargo` إذا كانت المذكرة مسجلة، يمكن استهلاك السلع الفعلية. |
| `RemoveBeing(modId, id, reference)` | يوقف خطوات المشارك تترك كائنات المشهد و علامات المقيمين السيناريو المخطط له. البطل الدائمين ينجوون قد تكون مجموعات القوات التي تم إنشاؤها `Returning` قبل `Gone`. لا حذف بطل لعبة الحملة |
| `MoveNpc(modId, heroId, x, y, z)`, `StopNpc(modId, heroId)` | استخدم بطل لعبة الذكاء الاصطناعي الحالي المتاحة ونقطة يمكن الوصول إليها في مشهد الاستيطان الحالي. الإحداثيات هي إحداثيات المشهد المشي ينتهي عند الوصول أو التقاطع أو تنظيف المشهد أو بعد 120 ثانية فقط المتصل يمكنه إيقاف المشي |

النتيجة الحقيقية تعني أن الأمر قد تم قبوله للتحقق من النتائج الفعلية تحقق `Events.RunEnded` مع `Run.State == "done"` وسم المراقبة `arrives`, `destroyed`, `captured` أو `dies`. استخدام الإخطارات العامة `Events.Noticed` مع `captured` أو `died`. إلغاء سيناريو مسرحي وحده يترك سعيه نشطة. يتم إدارة إدخال المجلة العالمية بشكل منفصل من خلال `World.PublishEvent` و `World.RemoveEvent`.

### مثال C#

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

## ⚡ مثال قصير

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

## 📖 قراءة معلومات الذكاء الاصطناعي

يجب أن تكون الحملة قيد التشغيل: التحقق `AIInfluenceApi.IsReady` وإلا فإن المكالمات تنطلق `InvalidOperationException`. دعوة من الخيط الرئيسي للعبة. كل شيء يعود كنسخة تغييرها لا يضر من الوضع

| اتصل | العائدات |
|---|---|
| `Npcs.Get(heroId)` | بطل اللعبة `NpcKnowledge` أو `null` عندما AI Influence ليس لديه بيانات لهم بعد (لم يتحدث أحد إليهم ، ولم يتم إنشاء أي معرفة). |
| `Npcs.GetRelations(heroId)` **(API 2)** | `NpcRelations`: ثقة بطل اللعبة والرومانسية تجاه كل من كانوا يتعاملون مع، ومزاجهم مع أسبابها. `null` عندما لا توجد بيانات |
| `Npcs.GetKnownWorldEvents(heroId)` | الأحداث العالمية التي يعرفها بطل اللعبة نفس الاختيار كما هو الحال في طلب الذكاء الاصطناعي: الأهمية 1–4 ، المملكة ، المسافة ، بيانات الحكام. |
| `World.GetEvents(includeExpired)` | جميع الأحداث العالمية (جريدة الأحداث الدولية). |
| `World.GetRecentStatements(count)` | أحدث تصريحات الحكام، أحدث أولا. |
| `World.GetKingdomLaws(kingdomId)` **(API 2)** | القوانين التي أصدرتها حاكم الذكاء الاصطناعي في المملكة والتي هي سارية العمل (`KingdomLawInfo`: `Id`, `KingdomId`, `Name`, `Description`). |
| `World.GetSettlementDiseases(settlementId)` **(API 2)** | الأمراض في مستوطنة (`SettlementDiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity`, `Quarantined`). |
| `AIInfluenceApi.Features` **(API 2)** | أية أنظمة يستخدمها اللاعب: `Enabled` (المود) ، `Diplomacy` `Diseases`, `WorldEvents`, `Voice`. بدون AI Influence — كل `false`. |
| `AIInfluenceApi.ModVersion` | AI Influence الإصدار، على سبيل المثال `"7.0.0"`. |

`NpcKnowledge` الحقول:

- شخصية (فراغة حتى يخلقها الذكاء الاصطناعي عادة بعد المحادثة الأولى): `Personality`, `Backstory`, `SpeechQuirks`, `CognitiveStyle`, `Drives`, `Values`, `SocialBehavior`, `Religion`, `Naivety`, `Reputation`, `PersonalSecret` (سر الشخصية الخاصة) ، `SampleLines` ، `CharacterDescription` (وصف من محرر المحتوى أو وحدات إضافية).
- **الرسائل (API 3)**: `AllowsLetters` — ما إذا كان بطل اللعبة يكتب إلى اللاعب بمفرده (صندوق محرر المحتوى "يُرسل رسائل اللاعب"; قد يغير بطل اللعب ذلك أيضًا في الحديث).
- **النموذج الأساسي والرقمية**: `Archetypes` (تعرفات النموذجي الأساسي من `archetypes.json`) ، `Morality` ، `Profanity` ، `Piety` ، `Voice`.
- **المعرفة**: `KnownInformation` و `KnownSecrets` قائمة من `KnownFact` (`Id` ، `Text` — كما يقرأها الذكاء الاصطناعي ، `Category` — فئة المعلومات أو مستوى الوصول السري).
- **الذاكرة**: `ConversationHistory` — تاريخ المحادثة المخزن بالضبط كما يذهب إلى استشارة الذكاء الاصطناعي (خطوط ، خطاب سمع ، `[System: …]` و `[Event: …]` ملاحظات) ؛ `Memories` — صفحات كتاب الذاكرة ؛ `RecentEvents` — أحداث الحملة لاحظ بطل اللعبة ؛ `HeardWorldEventIds` — هويات الأحداث العالمية التي سمعوها.
- **غيرها**: `IsSick` `Diseases` `LastConversationDay` (يوم الحملة في الحديث الأخير ، `-1` — أبداً).

`NpcRelations` **(API 2)**: `HeroId`, `Bonds` (قائمة `NpcBond`), `With(id)` — العلاقة مع شخص واحد, `Mood` و `MoodReason` (ملخص قصير: `calm`, `grieving`, `mixed: proud and grieving`), `MoodCauses` (`Feeling`, `Reason`, `Lifts` — يرفع المزاج أو يثقل عليه, `Strength` 1–3, `StartDay`, `Days`).

`NpcBond`: `WithId` (اللاعب هو `main_hero`) ، `Trust` (0–1) ، `Interactions` `LastTalkDay`, `ClaimedName` (الاسم الذي أعطاه هذا الشخص) ، `Romance` (0–100) ، `LastRomanceDay`, `LastIntimateDay`.

`WorldEventInfo`: `Id`, `Type`, `Title`, `Description`, `Importance` (1–4), `CreatedDay`, `ExpiresDay`, `IsExpired`, `PlayerInvolved`, `KingdomIds`, `HeroIds`, `SettlementIds`, `Updates` (كيفية تطور الحدث) ، `Statements` (بيانات الحكام حول ذلك).

---

## ✍️ كتابة البيانات

الخيط الرئيسي، تشغيل حملة.

**NPCs**

| اتصل | ما الذي تفعله |
|---|---|
| `Npcs.Initialize(modId, heroId)` **(API 7)** | يخلق بيانات بطل اللعبة AI Influence (ملفهم JSON) الآن — بالطريقة نفسها التي يقوم بها المود بنفس الطريقة عندما يقترب بطل اللعب من اللاعب (أعضاء العشائر والجماعات القريبة من القوات والجيوش): سجل بطل اللغة ، والمعلومات والأسرار التي يعرفونها ، الملف المحفوظ. بعد ذلك `Npcs.Get` يعيد بطل اللعبة ، والطرق التي تحتاج إلى "بيانات بطل اللعب" (`AddHistoryNote` ، `AdjustTrust` وغيرها) تعمل. بطل اللعبة الذي لديه بالفعل البيانات يبقى كما هو يكتب الذكاء الاصطناعي نصوص الشخصيات في المحادثة الأولى، كالمعتاد. `false` — لا يوجد بطل في اللعبة، أو هو اللاعب. الخيط الرئيسي |
| `Npcs.AddHistoryNote(modId, heroId, text)` | يرتبط `[Event: text]` بنهاية تاريخ بطل اللعبة. بطل اللعبة سوف يتذكر ذلك في كل حديث لاحق. `false` عندما لا توجد بيانات عن بطل اللعبة بعد |
| `Npcs.AdjustTrust(modId, heroId, withId, delta)` **(API 2)** | تغير ثقة بطل اللعبة في شخص (نتائج المحافظة على 0–1؛ لاعب هو `main_hero`). يعيد القيمة الجديدة أو `null`. |
| `Npcs.AdjustRomance(modId, heroId, withId, delta)` **(API 2)** | يغير مستوى حب بطل اللعبة تجاه شخص (0–100). يعيد القيمة الجديدة أو `null`. |
| `Npcs.AddMood(modId, heroId, mood)` **(API 2)** | يمنح بطل اللعبة سببًا للمزاج (`MoodDraft`: `Feeling` — كلمة واحدة أو اثنتين باللغة الإنجليزية ، `Reason` `Lifts` `Strength` 1–3 ، `Days` 0.25–30). يتلاشى بمفرده بعد `Days` أيام؛ يبقى بطل اللعبة في الحد الأقصى خمس أسباب، وأضعف يذهب أولا. |
| `Npcs.SetCharacterDescription(modId, heroId, text)` **(API 2)** | وصف بطل اللعبة نفس الحقل الذي يكتبه محرر المحتوى؛ يقوم الذكاء الاصطناعي ببناء والحفاظ على الشخصية حولها. لأشخصيات القنونية من إعدادك يخلق بيانات بطل اللعبة عندما لا توجد حتى الآن |
| `Npcs.GrantInformation(modId, heroId, infoId)` **(API 2)** | يتعلم بطل اللعبة إدخال `world_info.json` بواسطة id. `false` عندما لا يوجد مثل هذا الدخول. |
| `Npcs.GrantSecret(modId, heroId, secretId)` **(API 2)** | يتعلم بطل اللعبة سر `world_secrets.json` عن طريق id. |
| `Npcs.RegisterIdResolver(modId, oldId => newId)` **(API 2)** | بالنسبة للمودات التي تقوم بإعادة تسمية أو استبدال الأبطال: عندما يسمي النموذج هوية لم تعد اللعبة تعرفها ، AI Influence يطلب منك الهوية الحالية (العودة `null` عندما لا تعرفها). اتصل من أي خيط: فقط ابحث عنه في بياناتك الخاصة، بسرعة. |
| `Npcs.RequestMeeting(modId, heroId, reason)` **(API 2)** | بطل اللعبة يبحث عن اللاعب لسببك: يأتي للتحدث عندما يكون قريبًا ، وإلا يرسل رسالة مثل AI Influence NPC المبادرة الخاصة به. السبب (بالإنجليزية) يُخبر بطل اللعبة فقط في تلك المحادثة. `false` عندما لا يستطيع بطل اللعبة (ميت، سجين، طلب آخر ينتظر). (API 6) يوضح الحمل الزائد `RequestMeeting(modId, heroId, reason, out MeetingRefusal refusal)` لماذا: `None` (مأخوذ) ، `NoHero` (لا يوجد بطل لعبة كهذا ، أو اللاعب) ، `Dead` ، `Prisoner` ، `PlayerUnreachable` (اللاعب سجين ورسالة بطل اللعبة هذا فشل بالفعل في العثور عليهما) ، `Busy` (بطل لعبة آخر — أي — هو بالفعل في الطريق إلى اللاعب أو ينتظر محادثة لفتحها ؛ فإنه يمر ، اسأل فيما بعد) ، `NoReason` (سبب فارغ). |
| `Npcs.HideDialogStats(modId, heroId, hidden = true)` **(API 6)** | يختبئ (أو يظهر مرة أخرى ، `hidden = false`) مقياس العلاقة / الثقة / الرومانسية بجوار اسم بطل اللعبة في نافذة المحادثة مخفية بينما يختبئها أحد المودات على الأقل لم يتم حفظها ‬ أعيد تعديلها بعد التحميل. `Npcs.AreDialogStatsHidden(heroId)` يخبرنا ما إذا كان مخفياً الآن أي خيط. |
| `Npcs.SendLetter(modId, heroId, text, delayHours)` **(API 2)** | رسالة مع نصك من بطل اللعبة تصل إلى اللاعب بعد `delayHours` ساعات (0–240). بطل اللعبة يتذكر أنه كتبها |
| `Npcs.SetAllowsLetters(modId, heroId, allow)` **(API 3)** | يقوم بتحويل خطابات بطل اللعبة إلى اللاعب على أو خارج نفس مربع "يرسل رسائل اللاعب" كما هو الحال في محرر المحتوى (`NpcKnowledge.AllowsLetters`). لقد احتفظت بالخزنة قد يغير بطل اللعبة ذلك في حديث لاحق ("اكتب لي" / "توقف عن الكتابة"). على الوسائط بطل اللعبة * قد * كتابة؛ كم مرة هو حتى إعدادات المبادرة NPC (والبطل اللعبة يحتاج إلى العديد من المحادثات مع اللاعب). لا يلمس الحروف الموجودة بالفعل في الطريق ، ويجيب على رسائل اللاعب ، أو الأبطال في مجموعة قوات اللاعب أو الجيش (يأتون شخصيا) أو `SendLetter`. يخلق بيانات بطل اللعبة عندما لا توجد حتى الآن `false` عندما لا يوجد بطل مثل هذا الخيط الرئيسي |
| `Npcs.BlockLetters(modId, block)` **(API 3)** | يمنع كل NPCs من الكتابة إلى اللاعب من تلقاء نفسها بينما يحتفظ جهازك بالبلوك ، مهما قال صندوق بطل اللعبة: على سبيل المثال ، بينما يكون اللاعب في البحر أو في زنزانتك. ويتم أيضاً إسقاط مبادرة كانت في طريقها إلى رسالة. نفس الاستثناءات مثل `SetAllowsLetters` و `RequestMeeting` لا تزال سارية. لم يتم حفظه ‬ إعادة تعديله بعد التحميل إذا كنت بحاجة إليه. العديد من التغييرات يمكن أن تمنع في وقت واحد: الرسائل تعود عندما لا تفعل أي. `Npcs.LettersBlocked` يخبرني إن كان هناك أحد يمنع الآن أي خيط. |

العالم

| اتصل | ما الذي تفعله |
|---|---|
| `World.PublishEvent(modId, draft)` | ينشر حدث عالمي (`WorldEventDraft`: `Title`, `Description`, `Type`, `Importance` 1–4, `KingdomIds`, `HeroIds`, `SettlementIds`, `PlayerInvolved`). يدخل المجلة وينتشر إلى NPCs حسب الأهمية، تماما مثل الأحداث التي يكتبها المود نفسه. يعيد الهوية؛ يتم إضافة الحدث في الخلفية، `Events.WorldEventAdded` يطلق النار عندما يكون في. |
| `World.ReportLocalNews(modId, news)` **(API 2)** | الأخبار المحلية: شيء حدث في مستوطنة (`LocalNewsDraft`: `Description`, `SettlementId`, `HeroId` — الذي حدث له) ينتشر إلى الأبطال القريبين كواحد من أحداثهم الأخيرة، مثل البطولات والزفافات. لا يذهب إلى المجلة. |
| `World.SetDefaultData(modId, file, text)` **(API 2)** | بيانات عالمك الخاصة للحملات الجديدة بدلاً من كالراديا المدمجة انظر أدناه. |

الإعمال

| اتصل | ما الذي تفعله |
|---|---|
| `Actions.QueueForNextReply(modId, speakerId, command)` **(API 2)** | يضيف أمرًا إلى الجواب التالي لهذا NPC ، كما لو كان النموذج قد كتبها: `romance:flirt,target:main_hero` أو الخاص بك `mod:bless,target:main_hero`. إنه يمر بنفس التحقق من أفعال النموذج ينتظر حتى 10 دقائق، وحتى 4 أوامر لكل مكبر صوت. أي خيط. `Actions.ClearQueued(modId, speakerId)` إلغاء. |

### إعادة ما أضفتيه (API 2)

كل ما يمكن أن يضيفه الوحدة الإضافية يمكن استعادته. الخيط الرئيسي ما لم يذكر

| إضافة | إرجعي |
|---|---|
| `Npcs.Initialize` **(API 7)** | لا يتم استردادها: هي نفس البيانات التي يخلقها المود لكل بطل لعبة بالقرب من اللاعب، ولا يقوم المود بتحذيفها أبداً. |
| `Npcs.AddHistoryNote` | `Npcs.RemoveHistoryNote(modId, heroId, text)` — إزالة `[Event: text]` الخطوط مع هذا النص بالضبط؛ بطل اللعبة ينسى ذلك. يعيد كم عدد الخطوط التي تم إزالتها التاريخ قد أعيد كتابته |
| `Npcs.AddMood` | `Npcs.RemoveMood(modId, heroId, feeling, reason = null)` — يزيل أسباب المزاج مع هذا الشعور (وهذا السبب ، عندما يعطى) قبل أن تختفي من تلقاء نفسها. |
| `Npcs.SetCharacterDescription` | نفس المكالمة مع `null` أو سلسلة فارغة تنظف الوصف. |
| `Npcs.GrantInformation` / `Npcs.GrantSecret` | `Npcs.RevokeInformation(modId, heroId, infoId)` / `Npcs.RevokeSecret(modId, heroId, secretId)` — بطل اللعبة ينسى الدخول أو السر. `false` " عندما لم يعلموا " أي لا يعلمون ذلك . |
| `Npcs.AdjustTrust` / `Npcs.AdjustRomance` | نفس الدعوة مع العكس `delta`. |
| `Npcs.RequestMeeting` | `Npcs.CancelMeeting(modId, heroId)` — سحب الطلب بينما ينتظر. `false` عندما تبدأ المحادثة |
| `Npcs.SendLetter` | `Npcs.CancelLetters(modId, heroId)` — توقف رسائل الوحدات الإضافية من هذا بطل اللعبة التي لم تصل؛ بطل اللعب لم يعد يتذكر كتابتها. يعود كم عدد الذين تم إيقافهم |
| `Npcs.SetAllowsLetters` | نفس الدعوة مع القيمة القديمة (اقرأها أولاً مع `Npcs.Get(heroId).AllowsLetters`). |
| `Npcs.HideDialogStats` **(API 6)** | نفس الدعوة مع `hidden = false` أو `UnregisterAll`. |
| `Npcs.BlockLetters` | `Npcs.BlockLetters(modId, false)` أو `UnregisterAll(modId)`. |
| `Npcs.RegisterIdResolver` | نفس المكالمة مع `null`. |
| `World.PublishEvent` | `World.RemoveEvent(modId, eventId)` — يترك الحدث المجلة، وتوقف آثارها الاقتصادية، ينسى كل NPC يعمل لأي حدث، ليس لك فقط. قد يكون أحد المنشورات حالياً ما زال في طريقه في — بعد ذلك `false`. |
| `World.ReportLocalNews` | `World.RemoveLocalNews(modId, description)` — الأخبار مع هذا النص يتوقف عن الانتشار والبطال الذين سمعوا ذلك ننسى ذلك. يعود كم من البطل نسوا ذلك |
| `World.SetDefaultData` | نفس المكالمة مع `null` أو سلسلة فارغة. الملفات التي أنشأتها الحملة لا تُلمس. |
| `Prompt.SetWorldRules` / `RegisterCharacterNotes` / `RegisterTurnContext` | نفس المكالمة مع `null`. |
| `Actions.Register` | `Actions.Unregister(modId, name)`. |
| `Actions.QueueForNextReply` | `Actions.ClearQueued(modId, speakerId)` (أي خيط) |
| `Diseases.StartOutbreak` / `Diseases.SpreadTo` | `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` — ينتهي الانفجار الآن، كما لو أن وقته قد انتهى: يتوقف عن الانتشار و ينتهي الحجر الصحي. يبقى المرضى مرضى حتى يتعافون؛ مع `cureEveryone = true` يتعافى البطل على الفور والقوات في التحقق اليومي التالي. |
| `Diseases.InfectHero` | `Diseases.CureHero(modId, heroId, diseaseId = null)`. |
| `Diseases.InfectParty` | `Diseases.CureParty(modId, partyId, diseaseId = null)` — الجنود المرضى والسجناء يتعافون عند التحقق اليومي التالي، بالطريقة المعتادة |
| `Diseases.SetQuarantine(…, true)` | `Diseases.SetQuarantine(…, false)`. |
| `Hospitals.AddHerbs` **(API 4)** | `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` بنفس الكمية |
| `Hospitals.SetHospitalLevel` **(API 4)** | نفس المكالمة مع المستوى القديم (اقرأها أولاً: `Hospitals.GetMedicalLevel(…).HospitalLevel`). |
| `Diseases.StartTreatment` / `StartTroopTreatment` **(API 4)** | `Diseases.StopTreatment` / `StopTroopTreatment`. لا يتم إرجاع الأعشاب والذهب المفقود: أعدها بنفسك مع `AddHerbs` وذهب بطل اللعبة إذا لزم الأمر. |
| `Diseases.GiveProtection` **(API 4)** | `Diseases.RemoveProtection(modId, heroId)`. |
| الاشتراك في الحدث `+=` | `-=`. |
| كل شيء في وقت واحد | `AIInfluenceApi.UnregisterAll(modId)` — يزيل قواعد العالم، ومقدمي النص، والإجراءات، والصف، والبيانات العالمية، ومحلّل الهوية، والحروف حظر (ليس اشتراكات الحدث، وليس ما هو مكتوب بالفعل في اللعبة). |

الخطوط والأفعال في المشهد (`Scene.*`) تحدث في وقت واحد ‬ لا يوجد شيء لتحل فيه.

### بيانات عالمية عن إجمالي التحويلات — `World.SetDefaultData` (API 2)

`WorldDataFile`: `World` (`world.txt` وصف العالم، نص بسيط) ، `WorldInfo` (`world_info.json`) ، `WorldSecrets` (`world_secrets.json`) ، `Religions` (`religion.json`) ، `CulturalTraditions` (`cultural_traditions.json`) ، `Archetypes` (`archetypes.json`). هذه نفس الملفات التي يقوم محرر المحتوى بتحريرها

- يستخدم النص فقط عندما تقوم حملة بإنشاء الملف، لذلك استدعاه في `OnSubModuleLoad`. الحملة التي لديها ملفاتها بالفعل تحافظ عليها؛ تحرير اللاعب نفسه لا يتم إعادة كتابة.
- JSON يجب أن يكون لها نفس الشكل الذي يحتوي عليه AI Influence (استخدم الملفات من مجلد حفظ أي حملة كنموذج).
- عندما يعطي العديد من المودات نفس الملف، يربح نص المود الذي يأتي أولاً على النحو الأبجدي. السجل يقول من الذي استخدم النص.

---

## 🧠 التعليمات وذاكرة التخزين المؤقت

يقدم المقدم (Player2, OpenRouter, DeepSeek...) من ذاكرة التخزين بداية طلب الذكاء الاصطناعي الذي يطابق الطلب السابق. أي اختلاف يكسر الاحتفاظ من تلك النقطة حتى النهاية. هذا هو السبب في أن كل نص وحدات إضافية تقف حيث لا تلمس التخزين:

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

إشارات السكان العاديين بنيت بنفس الطريقة.

- كل شيء بعد الحدود (ملاحظات الشخصيات، وضع الجولة، الإجراءات) يمكن أن يتغير على أي حال وكلما أردت: هذا الجزء جديد في كل جولة على أي حال، فإنه لا يلمس التخزين.
- القواعد العالمية هي النص الإضافي الوحيد في الجزء المحفوظ. إنها سلسلة، وليس وظيفة: النص يتغير فقط عندما تدعو `SetWorldRules` مع نص مختلف بنفسك. نفس النص مرة أخرى لا تغيير. قم بتعيينه مرة واحدة (في الحمل أو بدء اللعبة).
- تحرير الإجابة، الثقة، الرومانسية، التاريخ والأحداث تحدث بعد إجابة النموذج أو في الذيل؛ فإنها لا تلمس الكاش.

عندما لا توجد وحدات إضافية تسجل أي شيء ، لا يتغير طلب الذكاء الاصطناعي بأحرف واحدة.

### 1. القواعد العالمية `Prompt.SetWorldRules(modId, text)`

- لكل NPC: أبطال ومواطنين، في الحوار، في الدوائر، في الرسائل وفي محادثات خارج الشاشة. (API 2) الذكاء الاصطناعي الذي يكتب الأحداث العالمية ومصادر الحكام يحصل عليها أيضًا.
- لا يوجد حد للطول، ولكن كل NPC يحصل على هذا النص في كل طلب: حافظ عليه قصيرا. `null` أو الفراغ يزيلها العديد من التغييرات تذهب في الترتيب الأبجدي للهوية.

### 2. حقائق شخصية ]] `Prompt.RegisterCharacterNotes(modId, who => …)`

- يتم استدعاء الوظيفة في كل مرة يتم فيها بناء طلب الذكاء الاصطناعي لأي NPC. إرجاع النص أو `null`.
- `PromptSubject` هو هوية فقط: `Id` (شخصية بطل اللعبة أو `scene_agent_N` للمقيم) ، `Name` `IsHero`, `CharacterId`, `CultureId`, `IsFemale`, `IsChild`.
- **(API 2) إنه يقف بعد التاريخ ، قبل حالة التحول**: يمكن أن يكون النص أي شيء ويتغير في كل دور ‬ لا يتم لمس الكاش. (في النسخة 1 كانت الملاحظات موجودة في الجزء المتخفي من المتحدث.)
- لا حد للطول

### 3. وضع هذا الجولة ]] `Prompt.RegisterTurnContext(modId, turn => …)`

- يتبع التاريخ تغيّرها كما تشاء
- `PromptTurn`: `Speaker` (كما هو موضح أعلاه) ، `Kind` (`Conversation` — مع اللاعب ، `Background` — NPCs في مشهد بدون اللاعب ، `Remote` — خارج الشاشة على الخريطة ، `Letter` — حرف) ، `InScene` ، `PlayerPresent` ، `SettlementId` ، `ParticipantHeroIds` (اللاعب هو `main_hero`).
- لا حد للطول

### 4. أفعالك — `Actions.Register(modId, new ModAction { … })`

- نظرًا لأن أفعال 7.1.0 الإضافية هي حقل `mod` من شكل التحول `deeds` ، بعد التاريخ: إظهار وإخفاء عمل (`IsAvailable`) لا يلمس التخزين الآلي. يظهر الحقل فقط عندما يتم تقديم عمل واحد على الأقل إلى هذا NPC هذا الجانب؛ يتم طباعة كل خط على خطه الخاص بك `Description`.
- يتم تقديمها في نافذة الحوار وفي دوائر المشهد (مع اللاعب وبدونها) إلى الأبطال والسكان. ليس في الرسائل أو المحادثات خارج الشاشة: لا أحد سيأخذهم هناك.
- يختار النموذج الإجراء في قائمة `deeds.mod` على أنه `mod:<Name>` مع معايير منفصلة عن القطن: `"deeds": {"mod": ["mod:cast_fire,target:lord_1_1"]}`. يطابق الاسم تمامًا (غير حساس للحالة) ؛ كل شيء بعد العطف الأول يصل إلى `Execute` كما هو مكتوب.
- `Name` — 2–40 حرف: الحروف اللاتينية الصغيرة، الأرقام، `_` يتم مشاركة الأسماء من قبل جميع المودات: لن يتم تسجيل الاسم الذي اتخذه أحد المودات الآخرين.
- `Usage` — كيفية كتابة المعلمات (`target:<hero_id>`). `Description` — باللغة الإنجليزية، ما الذي تفعله ومتى يناسب.
- `Execute(call)` يذهب على الخيط الرئيسي عندما يتم تسليم الخيط. `ModActionCall`: `Action`, `Raw`, `Parameters` (مفاتيح الحرف الأدنى) ، `Get("target")` `Line` (الخط نفسه).
- يمكن أن يرتكب النموذج أخطاء ‬ تحقق من المعايير في `Execute`. يتم إزالة `mod:` الإجراء الذي لم يتم تسجيله وتسجيله.

### 5. تحرير إجراءات الإجابة — `Events.ReplyReceived` (API 2)

لقد وصلت جواب النموذج ولم يتم قراءة خطواتها بعد. يحصل المدير على `NpcReply` ويمكنه تغيير قائمة `Commands`: إضافة عمل ، إزالة واحد (الفيتو) ، إصلاح هوية قديمة. بعد ذلك تمر القائمة بالتحقق المعتاد في AI Influence ، لذلك يتم إسقاط إجراء غير مسموح به.

- يتم الاتصال مرة واحدة لكل رد، لكل نوع من المحادثات: نافذة حوار، دوائر، رسائل، NPC إلى NPC محادثات.
- ليس الخيط الرئيسي (الذي تلقى الإجابة). فقط اقرأ بياناتك وتحرير القائمة؛ لا تدعو لعبة. كوني سريعة
- `NpcReply`: `SpeakerId`, `SpeakerName`, `SpeakerIsHero`, `AddressedId`, `Text` (قراءة فقط) ، `Commands` المساعدون: `Has("accept_marriage")` `Remove("accept_marriage")`, `ReplaceId("old_id", "new_id")`, `NpcReply.VerbOf(command)`.
- ما يصل إلى 16 أمرًا من أي طول؛ يتم إلقاء الأوامر الفارغة. يتم تسجيل كل تحرير مع `[MOD_API]`.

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

### لماذا لا في مكان آخر

- بداية عرض الذكاء الاصطناعي، مشيئة، JSON تنسيق، قواعد مشتركة. هذه هي العلامات الأولى لكل NPC: أي تغيير يقوم بإعادة تخزين طلب الذكاء العاصطنائي بأكمله للجميع. هذا هو السبب في أن قواعد العالم تقف في نهاية الجزء المشترك.
- الجزء الخاص بالمتحدث (جواز السفر، المعلومات، المعرفة) إدخالها سوف يكتب كل شيء إلى الحد على كل تغيير. ولهذا السبب، تتميز ملاحظات الشخصيات بعد التاريخ.
- داخل تاريخ المحادثة. يتزايد التاريخ في نهايته ويتم قراءته من الكاش في قطع؛ وإدخال داخل سيقوم بتحويل النافذة. الكتابة للتاريخ هي إضافة فقط (`AddHistoryNote`).
- المجال `response` وصف المجال الإجابة. هذا هو الجزء المشترك المحفوظ في الاحتفاظ، وتغيير شكل الإجابة سوف يكسر تحليل AI Influence الخاص.
- طلبات الخدمة (اختيار المتحدث التالي، ملخصات الذاكرة). الاحتياطي الصغير ومصطلح الرد الصارم؛ وحدات إضافية ليس لها سبب لتكون هناك.

---

## 🎬 المشاهد والمهام والمحادثات المباشرة (API 2)

`AIInfluenceApi.Scene` يعمل في مشهد مباشر (مدينة، قلعة، قرية، محادثة خريطة). الخيط الرئيسي فقط هويات الشخص: هويات بطل اللعبة أو `scene_agent_N`. كل مكالمة تعود `false` عندما لا يمكن القيام بها (لا مشهد ، الشخص ليس هنا ، هناك معركة).

| اتصل | ما الذي تفعله |
|---|---|
| `Scene.ApproachPlayer(modId, personId, situation)` | الشخص يمشي إلى اللاعب ويتحدث أولا عن `situation` — ما جاءوا من أجله ، وأخبرهم به كسببهم (بالإنجليزية). |
| `Scene.StartNpcTalk(modId, personId, otherId, purpose)` | يذهب الشخص إلى شخص آخر ويتحدثون عنه `purpose` ؛ قد يسمعه اللاعب. |
| `Scene.SubmitPlayerLine(modId, text)` | يقول خط للاعب في دائرة اللاعب (على سبيل المثال من المدخل الصوتي). |
| `Scene.SubmitPlayerAct(modId, act)` | فعل مرئي من اللاعب دون كلمات في دائرة اللاعب: `bows deeply` `winks at her`. |

---

## 🦠 الأمراض (API 2)

`AIInfluenceApi.Diseases` هو نظام المرض في العالم: تفشي في المستوطنات، أبطال وأسطولات مريضة، الحجر الصحي. الخيط الرئيسي فقط عندما يطفئ اللاعب نظام المرض (`Features.Diseases == false`) ، يقرأ قائمة العودة الفارغة ويكتب العودة `false`/`null`. يتبع كل شيء قواعد المود الخاصة به: المناعة، العلاج، الانتشار، الموت بسبب الحادة 3+ (محتمل من 80% التقدم، مؤكد في 100%) ، الآثار الدائمة بعد الحادة 4–5. المستشفيات والأعشاب والدورات وقوة التأثيرات: انظر "المستشفيات والأشجار والعلاج (API 4)".

القراءة

| اتصل | ما يعود به |
|---|---|
| `Diseases.GetActive()` | جميع الأمراض النشطة: تفشي وأمراض موسمية (`DiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity` 1–5 ، `SettlementId` (`null` للمرض الموسمي) ، `SpreadRate`, `DurationDays`, `DaysLeft` ، `Quarantined`). |
| `Diseases.Get(diseaseId)` | مرض واحد، أو `null` عندما يكون غير معروف أو أكثر. |
| `Diseases.GetHeroDiseases(heroId)` | ما هو بطل اللعبة مريض الآن (`HeroDiseaseInfo`: `DiseaseId`, `Name`, `Severity`, `Progress` 0–100, `Treated`, `InfectedDay`). |
| `Diseases.GetPartyDiseases(partyId)` | الجنود المرضى والسجناء في مجموعة من الجنود (`PartyDiseaseInfo`: `InfectedTroops`, `Progress`, `Prisoners`). |
| `Diseases.IsQuarantined(settlementId)` | ما إذا كانت المستوطنة في الحجر الصحي (بسبب مرض أو بناء على أمر). |

الكتابة

| اتصل | ما الذي تفعله |
|---|---|
| `Diseases.StartOutbreak(modId, new DiseaseDraft { … })` | وباء جديد في مستوطنة ومن هناك ينتشر إلى الناس وفرق القوات والمناطق القريبة مثل أي مكان آخر الاحتياجات `Name` `Description`, `SettlementId` ؛ الباقي اختياري: `Type`, `Severity`, `DurationDays`, `SpreadRate`, العقوبات (`PhysicalSkillPenalty`, `CombatDamageModifier`, `CombatDefenseModifier`, `CombatSpeedModifier`, `MapSpeedModifier`, `MoraleModifier`), `DeathChance`. القيم مُقرّرة على حدود الموسم المُحددة للاعب يعيد رقم الهوية للمرض إن اندلاع وباء ليس خبرًا في حد ذاته: إذا كان الناس بحاجة إلى معرفة ذلك، اتصلوا `World.ReportLocalNews` أو `World.PublishEvent`. |
| `Diseases.SpreadTo(modId, diseaseId, settlementId)` | ينقل المرض إلى مستوطنة أخرى (فاشلة جديدة أقصر من نفس المرض، كما عندما تجلبها قافلة). `null` عندما يكون هناك مرض في المكان |
| `Diseases.InfectHero(modId, heroId, diseaseId)` | يُصيب بطل اللعبة. `false` بالنسبة للطفل، بطل اللعبة الذي يعاني منه بالفعل، أو يتعافى منه من قبل أو يتعرض للعدوى نفس الاختبارات مثل العدوى الطبيعية |
| `Diseases.InfectParty(modId, partyId, diseaseId, count)` | يصاب ما يصل إلى `count` قوات صحية من مجموعة قوات. |
| `Diseases.CureParty(modId, partyId, diseaseId = null)` | الجنود المرضى والسجناء في مجموعة من الجنود يتعافون عند التحقق اليومي التالي. |
| `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` | ينتهي المرض الآن، كما لو أن وقته قد انتهى؛ مع `cureEveryone` يتعافى المرضى أيضا. |
| `Diseases.ChangeProgress(modId, heroId, diseaseId, delta)` | تحرك مرض بطل اللعبة تقدم: تساعد السلبية، تفاقم الإيجابية. عند 0 يتعافى بطل اللعبة عند التحقق اليومي التالي؛ من 80 قد يقتل مرض من شدة 3+، في 100 يفعل. `diseaseId = null` — كل أمراضهم يعيد التقدم الجديد. |
| `Diseases.CureHero(modId, heroId, diseaseId = null)` | يعالج على الفور، كالتعافي الطبيعي: المناعة لهذه المرض، والآثار الدائمة من شدة 4–5 البقاء. |
| `Diseases.SetQuarantine(modId, settlementId, quarantined, days = 0)` | يُحرّص المستوطن أو يُرْفِعُه، من يملكه (مثل أمر حاكم). `days = 0` — حتى يتم رفعها |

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

## 🏥 المستشفيات والأعشاب والعلاج (API 4)

`AIInfluenceApi.Hospitals` والمكالمات الجديدة `AIInfluenceApi.Diseases` تغطي دواء المود منذ AI Influence 7.0.5. الخيط الرئيسي فقط مع إيقاف نظام المرض، القراءة فارغة وتكتب العودة `false`/`null`. علامة الميزات: `Features.Hospitals`.

كيف يعمل:
- المستشفيات. كل بلدة لديها مبنى "المشفى" وكل قلعة "المشفى"، مستويات 1–3. اللاعب و الذكاء الاصطناعي يبنونها في لعبة جديدة كل عاصمة مملكة تبدأ بمستشفى مستوى 3
- علاج المستشفى هو علاج بالأعشاب الشائعة، x1.0 في كل مكان (منذ 7.1 لم يعد يعتمد على مستوى المستشفى أو رأس المال). لا أعشاب عاديّة، لا علاج في المستشفى. فقط الأعشاب التي تم شراؤها للدورة تعالج بشكل أفضل: نادر x1.3، قيمة x1.6, استثنائية x2.0, أسطورية x2.5.
- يحدد مستوى المستشفى الطبيب (الطب 30/80/140، طبيب قرية 30؛ البنية التحتية النظيفة للحاكم ومنازل المريض الجيدة يرفعه خطوة إلى 200) وكم وأي الأعشاب التي يصنعها. العاصمة تصنع 25% المزيد من الأعشاب وتصنع الأعشاب الأسطورية وحدها (مع مستشفى مستوى 3).
- ما هو الشفاء. العلاج في المستشفى يعالج شدة 1–3. الحادة 4 تحتاج إلى الأعشاب النادرة أو أقوى، الحادة 5 استثنائية أو أسطورية فقط. مسار ضعيف يمنع المرض فقط
- يتبع سعر العلاج المستشفى ازدهار المكان مقارنة بالآخرين من نوعه (x 0.7–1.6 ؛ تدفع القرية 80% من بلدها) ومخزون الأعشاب الشائعة.
- الأعشاب المستشفيات تجعل الأعشاب كل يوم في الأسهم. تحصل القرى على الأعشاب الشائعة والنادرة والقيمة من بلدتها: كل قرى البلدة معاً تحتفظ بـ 20% من مخزونها الحالي، وتشارك بالتساوي. المخزونات تتدهور بنسبة 5% يومياً، يستخدمها السكان والقرويون.
- استخدام. دورة بطل اللعبة أو الحماية تأخذ 1 حزمة؛ القوات تأخذ 0.2 حزمة لكل جندي مريض. الحصيلة هي جزئية: تعالج العشبة بينما تغطي المسار (0.9 حزمة: أربعة جنود ، وليس بطل لعبة).
- الذي يدفع. الذكاء الاصطناعي يعالج كل مرض ولا يتم علاج أي شخص مجانا: بطل لعبة يدفع (الرئيس يساعد اللورد) ، وقافلة من حقيبته الخاصة، القرويين من خلال رئيس قريته، دورية من خلال مالك مستوطنها.
- **هويات الأعشاب**: `herb_common`, `herb_rare`, `herb_valuable`, `herb_exceptional`, `herb_legendary`.

القراءة

| اتصل | العائدات |
|---|---|
| `Hospitals.GetMedicalLevel(settlementId)` | `MedicalLevelInfo`: `MedicalLevel` (أبداً 1 منذ 7.1: إلى أي مدى يصل العلاج المستشفى) ، `HospitalLevel` 1–3 (0 للقرية) ، `HospitalBuildingId` `IsCapital` `DoctorMedicine` (الطبيب والحاكم بيرك يحتسبون) ، `CareQuality` (أبدو 1.0 منذ 7.1) ، `CareShortOfHerbs` (أقل من 0.2 أعشاب شائعة: لا علاج مستشفى هنا). |
| `Hospitals.GetHerbs()` | الأعشاب الخمسة (`HerbInfo`): `Id`, `Name`, `Strength` 1–5 ، `TreatmentQuality` ، `CuresUpToLevel` 1–3 (التي شدة دورة مع هذا الأعشاب يشفيها: 2 — شدة 4 ، 3 — وباء) ، `ImmunityBonus` ، `ProtectionDays` ، أسعار أساسية ، `MadeFromHospitalLevel`. |
| `Hospitals.GetHerbStock(settlementId)` | مخزون بلدة أو قلعة أو قرية (`HerbStockInfo`): `Stock` في حزم ، `DailyIncome` `Normal` (السعر هو x1 هناك: 10 أيام من الإنتاج لمدينة أو قلعة ؛ بالنسبة للقرية حصته من 20% من مخزون بلدتها) ، `Limit` ، `PriceFactor` (x0.8–x1.75) ، `ProtectionPrice`. |
| `Diseases.GetProtection(heroId)` | الأعشاب التي تحمي بطل اللعبة الآن (`ProtectionInfo`: `HerbId`, `ImmunityBonus`, `DaysLeft`) أو `null`. |
| `Diseases.GetHeroEffects(heroId)` | ما يأخذه جميع أمراض بطل اللعبة الآن ، معًا (`DiseaseEffectsInfo`: الضرر ، الدروع ، سرعة المعركة ، الدقة ، مضاعفات سرعة الخريطة ، الروح المعنوية ، المهارات البدنية). كل مرض قوي بقدر تقدمه (نصف في 0، كامل في 100%) ؛ وتشمل الآثار الدائمة للأمراض الشديدة. |

البيانات القائمة حصلت على حقول جديدة:
- `DiseaseInfo.RequiredMedicalLevel` و `DiseaseInfo.Effects` (قوة كاملة)
- في `HeroDiseaseInfo` و `PartyDiseaseInfo`:
  - `RequiredMedicalLevel`;
  - `EffectStrength` 0.5–1;
  - `Course`: `none`, `curing`, `holding` (إنه يمنع المرض فقط) أو `aftercare`؛
  - `CourseDaysLeft`, `CourseHerbId`;
- في مجموعة قوات، أيضاً `Treated`.

الكتابة

| اتصل | ما الذي تفعله |
|---|---|
| `Hospitals.AddHerbs(modId, settlementId, herbId, bundles)` | يحضر الأعشاب إلى مكان واحد (قافلة، بحث العلماء) ، حتى 10000 في وقت واحد، فوق الحد الإنتاج إذا كنت ترغب. يعيد الأسهم الجديدة |
| `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` | يأخذ الأعشاب بعيداً (سرقة، حريق، استدعاء) ، أبداً أقل من الصفر. |
| `Hospitals.SetHospitalLevel(modId, settlementId, level)` | يضع مستوى المستشفى أو المستشفى 1–3 كما لو كان قد تم بناؤه أو تلفه. نقاط البناء تحتفظ بها. `false` في قرية |
| `Diseases.StartTreatment(modId, heroId, diseaseId, settlementId, herbId = null, payerId = null)` | يبدأ دورة لمرض واحد من بطل اللعبة في مكان ما، كما يفعل المستشفى. `herbId = null` — علاج المستشفى (أعشاب شائعة، x1.0) ، أو عشبة من مخزونها؛ والدورة تأخذ مجموعات من عشبها (`false` عندما لا توجد أي منها). `payerId` يدفع السعر المعتاد (`false` عندما يكون هناك نقص في الذهب) ، `null` — مجانا. عشب ضعيف جداً للمرض يحتفظ به فقط `false` أثناء تدريب أو رعاية لاحقة |
| `Diseases.StartTroopTreatment(modId, partyId, diseaseId, settlementId, herbId = null, payerId = null, prisoners = false)` | نفس الشيء بالنسبة للقوات المرضية (أو الأسرى) في مجموعة قوات: دورة واحدة لموجة المرض الأسوأ غير المعالجة (تحتفظ الموجات بتقدمها الخاصة ولا تنضم) ، 0.2 حزمة لكل جندي مريض ؛ `false` عندما لا تغطي المخزون الموجة بأكملها. |
| `Diseases.StopTreatment(modId, heroId, diseaseId = null)` / `StopTroopTreatment(modId, partyId, diseaseId = null, prisoners = false)` | إنهاء الدورة والرعاية اللاحقة الآن (أيّاً، ليس فقط لك). لا شيء يعود |
| `Diseases.GiveProtection(modId, heroId, herbId, days = 0)` | يحمي بطل اللعبة بأعشاب ، مجاناً وليس من مخزون (وهدية ، جرعة من مودك): مكافأة الحصانة له `days` (0 = مدة الأعشاب الخاصة ، أقصى 365). يحل محل الحماية القديمة |
| `Diseases.RemoveProtection(modId, heroId)` | يزيل الحماية من الأعشاب |

```csharp
// A herbalist's caravan brings rare herbs to Pravend
AIInfluenceApi.Hospitals.AddHerbs("my_mod", "town_V1", "herb_rare", 20);

// A lord with a plague is treated with the legendary herb at his own cost, if the place has it
var plague = AIInfluenceApi.Diseases.GetHeroDiseases("lord_1_1").FirstOrDefault(d => d.Severity >= 5);
if (plague != null)
    AIInfluenceApi.Diseases.StartTreatment("my_mod", "lord_1_1", plague.DiseaseId, "town_V1", "herb_legendary", payerId: "lord_1_1");
```

---

## ⚔️ المعارك وقيادة القوات (API 6)

في المعارك الميدانية ( وفي المواجهات المسلحة داخل المستوطنات) يأمر اللوردون بقواتهم من خلال AI ‬ إعداد "تكتيكات المعركة AI". `AIInfluenceApi.Battle` يسمح لـ (مودول إضافي) بقراءة الحقل، والاستماع إلى الأوامر، وإعطاء أوامر خاصة به وتعليم القادة الأوامر الجديدة.

كل شيء هنا يعمل فقط داخل مثل هذه المعركة و فقط على الخيط الرئيسي. خارجها تقرأ العودة `null` أو قائمة فارغة وتكتب العودة `false`. ما إذا كان اللاعب لديه النظام على: `AIInfluenceApi.Features.BattleTactics`.

التكوين له اسم واحد في كل مكان: `T<team index>F<slot>` ، على سبيل المثال `T1F2`. ستبقى نفسها طوال المعركة كائن اللعبة: `Mission.Current.Teams.First(t => t.TeamIndex == info.TeamIndex).GetFormation((FormationClass)info.FormationIndex)`.

### القراءة

| اتصل | يمنح |
|---|---|
| `Battle.Get()` | `BattleInfo`: الوقت، الفرق، كل مع قائدها والتشكيلات |
| `Battle.GetFormation("T1F2")` | تشكيل واحد |
| `Battle.GetCommanders()` | من يقود من خلال الذكاء الاصطناعي الآن، أي تشكيلات، خطته الأخيرة |
| `Battle.IsActive` | ما إذا كانت معركة مع القيادة الذكية يجري |

`BattleFormationInfo`: `Kind` (مشاة، قوسين), `Men`, `Lost`, `LostLastMinute`, `Morale`, `Tier`, `X`/`Y`, `Bowshot`, `Movement` (التشغيل، التقدم، التحرك، الإحتفاظ، الانسحاب، المتابعة، التراجع), `MoveX`/`MoveY`, `TargetId`, `Arrangement`, `CustomOrder`, `HoldingFire`, `Dismounted`, `Combat` (العاطل، المتشاجر، المتخلف، القتال، الهروب), `CaptainId`, `NearestEnemyId`, `NearestEnemyDistance`, `Word` (النظام الدائم للقائد في الكلمات).

`Control` — الذي يقرر التشكيل الآن: `player` `ai_commander` (سيد المضيف من خلال الذكاء الاصطناعي) ، `ai_captain` (قائدها الخاص من خلال الذكي) ، `native` (معركة AI اللعبة) ، `mod` (محتفظ بها من قبل نظام إضافي).

### الأوامر

```csharp
// Cavalry T1F3 charges the enemy archers T0F2; for 60 seconds its own commander leaves the order alone.
bool ok = AIInfluenceApi.Battle.GiveOrder("my.mod",
    new BattleOrder { Formation = "T1F3", Movement = "charge", Target = "T0F2" },
    out string refusal, holdSeconds: 60);

// Give the formation back to its commander (or to the game's battle AI when it has none).
AIInfluenceApi.Battle.ReleaseFormation("my.mod", "T1F3");
```

الكلمات هي تلك التي يستخدمها قادة الذكاء الاصطناعي: `Movement` `charge` `advance` `move` (الحاجة `X` و `Y`) ، `hold`, `fall_back`, `follow`, `retreat`, `auto` (العودة إلى معركة AI في اللعبة) ؛ `Arrangement` — `line`, `shield_wall`, `loose`, `circle`, `square`, `skein`, `column`, `scatter`; `Form` — `deep`, `wide`, `wider`; `Firing` — `fire_at_will`, `hold_fire`; `Mount` — `mount`, `dismount`. فقط ما هو محدد يتغير

- أي تشكيل من أي فريق يمكن أن يطلب.
- `holdSeconds` ما يهم في التشكيل الذي لديه قائد الذكاء الاصطناعي أو كابتن خاص به: هو يترك النظام وحده لمدة طويلة. التشكيل بدون واحد يحافظ على النظام حتى تطلق عليه.
- عندما لا يتم تنفيذ الأمر ، `GiveOrder` يعود `false` و `refusal` يقول لماذا (نقطة خارج الحقل ، لا طريق من خلال ، تشكيل يفعل ذلك بالفعل ، حق النقض من وحدات إضافية أخرى).

| اتصل | هل | إرجع مع |
|---|---|---|
| `GiveOrder(modId, order, out refusal, holdSeconds)` | أوامر إلى التشكيل | `ReleaseFormation` |
| `TellCaptain(modId, formationId, text, from)` | أمر ثابت في الكلمات: الكابتن يقوم به بنفسه حتى القادم. يحتاج لتشكيل مع كابتن يفكر | `ClearWord` |
| `SubmitPlayerCommand(modId, text)` | أمر متكلم نيابة عن اللاعب، مثل Alt+B | — |
| `RequestDecision(modId, heroId, reason)` | القائد يقرر الآن بدلاً من دوره ؛ `reason` هو ما يقال له ("لقد وصلت تعزيزات") | — |
| `Shout(modId, heroId, text)` | بطل اللعبة في الميدان يصرخ بهذه الكلمات: سجل الرسالة، النص فوق رأسه وصوت يتبع نفس قواعد الاستماع | — |

### ما يقوله القادة

| اتصل | إلى أين يذهب | إزالة مع |
|---|---|---|
| `SetRules(modId, text)` | قواعد المعركة لجميع قادة الذكاء الاصطناعي (باللغة الإنجليزية، لا يوجد حد للطول) ، بعد ملف قواعد اللاعب نفسه | `SetRules(modId, null)` |
| `SetCommanderNote(modId, heroId, text)` | ملاحظة لقيادة أو قائد واحد، تظهر في كل قرار (لا حدود في الطول) | `SetCommanderNote(modId, heroId, null)` |

القواعد تقع في الجزء الثابت من طلب القائد الذاتي: تغييرها نادراً، كل تغيير يجعل القادة يقرأونها مرة أخرى. الملاحظات تجلس في الجزء المتغيّر ولا تكسر شيئاً

### من يقود

| اتصل | هل | إزالة مع |
|---|---|---|
| `SetTeamAiCommand(modId, teamIndex, false)` | يطفئ أمر الذكاء الاصطناعي للفريق: معركة اللعبة الذكاء العصبي يقود تشكيلاته، لا طلب | نفس المكالمة مع `true` |
| `SetHeroAiCommand(modId, heroId, false)` | نفس الشيء بالنسبة لبطل اللعبة أو قائد أو كابتن | نفس المكالمة مع `true` |
| `SetCommander(modId, teamIndex, heroId)` | أسماء قائد الفريق (بطل اللعبة على قيد الحياة في الميدان في ذلك الفريق) | `SetCommander(modId, teamIndex, null)` |

كل هذا يستمر حتى تنتهي المعركة القيادة الخاصة باللاعب لا يمكن أخذها.

### أوامرك الخاصة

ويمكن أن يعلم القادة نظامًا جديدًا أو مناورة أو شكل تشكيل أو أي شيء آخر. يتم سرد الطلب بجانب الطلبات المضمنة، قائد الذكاء الاصطناعي يختارها بنفسه عندما يراه مناسبًا، ويقوم رمزك بتنفيذه. يمكن للاعب استخدامه أيضاً عندما يأمر بكلمات.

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

| `Kind` | كيف يكتبه الذكاء الاصطناعي | ل: |
|---|---|---|
| `Movement` | `"movement": "feigned_retreat"` | طريقة للتحرك أو القتال؛ تحل محل ترتيب الحركة الحالي |
| `Arrangement` | `"arrangement": "tortoise"` | شكل التشكيل |
| `Extra` | `"special": "war_cry"` | أي شيء آخر، بالقرب من الحقول المعتادة |

- الاسم: حروف صغيرة، أرقام، `_` 2 إلى 40 حرف، مختلفة عن ترتيبات المدمجة وغيرها من وحدات الإضافة.
- `Description` مطلوب: يتعلم النموذج ما يفعله الطلب ومتى يتناسب منه وحده. اكتبها باللغة الإنجليزية، جملة أو جملتين.
- `Execute` تتلقى `FormationId`, `TeamIndex`, `FormationIndex`, `CommanderId`, `Argument`, و `TargetId` و `X`/ `Y` عندما أعطاها القائد.
- العودة `true` عندما أخذ القوات الأوامر. لرفض، العودة `false` والملء `Refusal`: يتم إخبار قائد الذكاء الاصطناعي بالسبب ويقرر مرة أخرى.
- أنت تنقل القوات بنفسك إذا استغرق المناورة وقتًا ، قم بتشغيله من نفسك `MissionBehavior` ؛ بينما يتم تشغيل أمر `Movement` ، يظهر تقرير الميدان للقائد أن التشكيل يقوم بـ "التراجع المزيف" و `BattleFormationInfo.CustomOrder` يحمل اسمه. أمر الحركة التالي يطهر الأمر
- إزالة أمر: `UnregisterOrder(modId, name)`.

### أحداث المعركة

الاشتراك مع `AIInfluenceApi.Battle.<Event> += ...`. الجميع يصلون على الخيط الرئيسي

| الحدث | عندما |
|---|---|
| `Started` / `Ended` | بدأت / انتهت معركة مع قيادة الذكاء الاصطناعي |
| `OrderChecking` | أمر على وشك أن يتم تنفيذه (قائد الذكاء الاصطناعي أو المتحدث أو الوحدة الإضافية لللاعب). `Cancel = true` يوقفها، يتم إخبار القائد `CancelReason` |
| `OrderGiven` | تم تنفيذ أمر؛ `Order` يحتوي فقط على ما تغير حقا |
| `ShoutChecking` | قائد على وشك الصراخ: `Text` قد يتم استبداله ، `Cancel = true` يبقيه صامتًا |
| `CommanderShouted` | صرخ قائد ؛ `PlayerNear` — ما إذا كان اللاعب سمع |
| `CommanderChanged` | قائد فريق تغير |
| `WordGiven` | أعطى القبطان أمرًا دائمًا بالكلمات (من قبل اللاعب أو قائد الذكاء الاصطناعي أو وحدات إضافية) |
| `PlayerCommanded` | أعطى اللاعب أمرًا بالكلمات (قبل أن تحولت الذكاء الاصطناعي إلى أوامر) |

```csharp
// The king forbade retreat: nobody leaves the field.
AIInfluenceApi.Battle.OrderChecking += info =>
{
    if (info.Order.Movement == "retreat") { info.Cancel = true; info.CancelReason = "the king forbade retreat"; }
};
```

## 👶 الولادة والنسب (API 6)

القسم `AIInfluenceApi.Family` الخيط الرئيسي فقط؛ اللاعب هو `main_hero` في الهويات.

كيف AI Influence يعالج ذلك. بيانات اللعبة هي ما يعرفه الناس. الحقيقة تم تبديلها وتخبرها للأم وحدها

- طفل امرأة متزوجة من رجل آخر زوجها مكتوب باسم الأب، الطفل يعيش في قبيلتهم. فقط الأم تعرف الأب الحقيقي.
- امرأة غير متزوجة (والتي لديها عشيرة) ‬الطفل ليس لديه أب في بيانات اللعبة ويعيش في عشيرة الأم. يظهر الأب عندما يُسمى: بكلمة الأم وموافقة الرجل، عن طريق إعطائه الطفل، أو عن طريق الزواج من الأم.
- الذي قد يكون والده، ويقوم المود بحفظ مذكرات الحميمية الرجل الذي ينام مع المرأة داخل `ConceptionWindowDays` من الحمل يسمع عن الولادة كشخص قريب منها ويعرف أن الطفل قد يكون له. فقط مثل هذا الرجل (أو والده الحقيقي) سيتم تسميته بواسطة NPC بمفرده.
- **الطفل يموت في اللعبة فقط عندما يولد ميتًا**: لا يوجد بطل لعبة. والد مثل هذا الولادة يمكن أن يكون أيضا اسم، بينما سجلها يعيش (21 يوما).

### القراءة

| اتصل | العائدات |
|---|---|
| `Family.GetParentage(childId)` | `ParentageInfo`: `MotherId`, `FatherId` (الأب يعرف الناس ؛ `null` — لا أحد يسميه) `RealFatherId` (الأب لا يعرفه إلا الأم ، عندما يكون مختلفًا) `MaybeFatherIds` (من يمكن تسميته) `ClanId` `IsAlive` ، `IsMinor` |
| `Family.GetRecentBirths()` | المواليد من الـ 21 يوما الماضية والخبر "أُطلق على الأب اسم" (`IsNaming`) ، أحدث أولاً: `BirthInfo` مع `MotherId`, `FatherId`, `RealFatherId`, `MaybeFatherIds`, `ChildIds`, `Stillborn`, `DaysAgo`, `SettlementId` |
| `Family.GetChildrenWithoutFather(motherId)` | أطفال أحياء من هذه الأم بدون أب يُسمّى أمام الناس |
| `Family.GetIntimacies(womanId)` | مذكرات "من و متى كان ينام مع هذه المرأة" (`IntimacyRecord`: `ManId`, `DaysAgo`); تم الاحتفاظ بها لمدة الحمل تقريبًا |
| `Family.ConceptionWindowDays` | كم يوم من الحمل يمكن للرجل أن يعتقد أن الطفل له (3 مع الحمل المعتاد 36 يوما) |

### الكتابة

| اتصل | ما الذي تفعله | أخذها مرة أخرى |
|---|---|---|
| `Family.NoteIntimacy(modId, womanId, manId, daysAgo = 0)` | يكتب صداقة في المجلة: لمودول إضافي ذو صداقة خاصة به (بين اثنين NPCs ، على سبيل المثال). لا تبدأ الحمل | `Family.ForgetIntimacy(modId, womanId, manId)` — يعود عدد الإدخالات التي تم إزالتها |
| `Family.NameFather(modId, childId, manId)` | يسمي الرجل الأب أمام الناس: هو مكتوب كأب في اللعبة، الطفل يبقى حيث يعيش. ويمكن أن يُسمّي الوحدة الإضافية أيّ رجل بالغ حيّ؛ إذا لم يكن هو الأب الحقيقيّ، فإنّ الشخص الحقيقيّ يبقى مع الأمّ. `false` عندما يكون اسم الأب مسبقًا | `Family.UnnameFather(modId, childId)` |
| `Family.UnnameFather(modId, childId)` | والده غير معروف للناس مرة أخرى، الرجل الذي كتب يبقى مثل الأب الحقيقي، معروفة للأم. `false` لطفله من زوج الأم | `Family.NameFather` |
| `Family.SetRealFather(modId, childId, manId)` | يضع الأب الذي لا يعرفه إلا الأم لا تغير شيئاً في ما يعرفه الناس | نفس المكالمة مع `null` |
| `Family.AddMaybeFather(modId, childId, manId)` | يضيف رجل إلى أولئك الذين يمكن أن يسمى أب طفل دون واحد | `Family.RemoveMaybeFather(modId, childId, manId)` |
| `Family.HandOver(modId, childId, toParentId)` | ينقل الطفل إلى عشيرة الوالد الآخر بنفس القواعد التي تطبقها الحديث: هما والده والمهما، ليسا متزوجين من بعضهم البعض، يعيش الطفل في عشيرة المانح. والد الذي لم يُسمّي بعد يُسمى بهذا | أعطني إياها في الطريق الآخر |

### الأحداث

الاشتراك مع `AIInfluenceApi.Family.Events.<Event> += ...`.

| الحدث | عندما |
|---|---|
| `PaternityDeciding` (`BirthDecision`) | لقد ولدت اللعبة طفلًا (أو ولادة ميتة) والتنمية لم تغير شيئاً بعد. `Handling` يحتوي على ما هو على وشك القيام به الوسيط: `Vanilla`, `HusbandAsFather` أو `MotherAlone`. تعيين `Vanilla` للحفاظ على الأب والعائلة كما قررت اللعبة. أخبار الولادة مسجلة على أي حال |
| `ChildBorn` (`BirthInfo`) | تم تسجيل الولادة: من يأخذ الناس الأب، من هو حقا، من قد يعتقد الطفل |
| `FatherNamed` (`FatherNamedInfo`) | أُطلق على الأب اسم أمام الناس. `By`: `Word` (كلمة الأم وموافقة الرجل) ، `HandOver` `Marriage`, `Mod`. بالنسبة للطفل الميت `ChildId` هو `null` و `Stillborn` هو `true` |
| `ChildHandedOver` (`ChildHandOverInfo`) | الطفل ينتقل إلى والده الآخر: `FromId` `ToId`, `FatherNamed` |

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

## 🌍 أفعال الذكاء الاصطناعي في عالم اللعبة (API 8)

القسم `AIInfluenceApi.Embodiment`. الخيط الرئيسي فقط؛ اللاعب هو `main_hero` في الهويات.

> الإصدار المبكر. النظام جديد (AI Influence 8.0) وسيتغير. لا تشعّر أسماء القدرات وحقولها بثقة ‬اقرأها من `Embodiment.GetCapabilities()`.

كيف يعمل في AI Influence يتم قراءة نص مهمة أو حدث عالمي أو بيان حاكم بواسطة طلب AI منفصل الذي يقرر ما يظهر منه في اللعبة. النتيجة هي سيناريو متسلسل

- الكائنات (`Beings`) — من وما يتحدث عنه النص. إما أن تكون حقيقية من اللعبة (بطل اللعبة، عشيرة، مملكة، مستوطنة، مخبأ، مجموعة من القوات) أو تلك التي صنعت من وصف: مجموعة من القوة على الخريطة، شيء في مشهد، شخص، علامة السكان من مشهد.
- الأفعال (`Runs` ، الطبقة `does`) — ما يفعله الكائن: السفر ، الدوريات ، حمل البضائع ، جمع جيش.
- ساعات (`Runs`، طبقة `watch`) — ما يجب أن يلاحظ اللعبة: مجموعة من القوات المدمرة، شيء تم التقاطها، البضائع المباعة، سجين حر. ساعة قد تحققت هي "الخطوة قد انتهت".
- الحقائق (`Facts`) — ما حدث بالفعل، الخطوط التي كتبها الرمز. الأحداث والبيانات اللاحقة تُكتب منها، والشخصيات تتحدث منها.

السيناريو المخطط يعيش بينما هناك شيء ما يجري، ثم ينتهي: السادة الحقيقيون يعودون إلى أعمالهم الخاصة، وجعل مجموعات القوات تنضم إلى قوات حرسية، يتم إخراج الأشياء من المشهد. الحقائق تبقى في السجل.

ما لا يفعله النظام أبداً و لا يفعله سيناريوك المُخطط: لا يعلن الحرب أو السلام، لا يغير رفاهية المستوطنة أو الغذاء أو الولاء، ولا يقرر نتيجة معركة أو أسير أو موت. النتائج تأتي فقط من اللعبة.

ما إذا كان النظام يعمل على: `Features.WorldActions` (حوادث العالمية والبيانات والسيناريوهات المرحلية لمودولات إضافية) و `Features.AdvancedQuests` (المهام).

### القراءة

| اتصل | العائدات |
|---|---|
| `Embodiment.GetActive()` | سيناريوهات مسرحية جارية أو تنتهي، أقدم أولها `StagingInfo` |
| `Embodiment.GetAll()` | كل السجلات، والتي انتهت أيضاً: حقائقها تحتفظ بها |
| `Embodiment.Get(stagingId)` | سيناريو واحد من المراحل حسب id (`stage_12`) ، قد انتهى أو لا |
| `Embodiment.GetBySource(source)` | السيناريوهات النشطة المرحلة من مصدر واحد: `quest:<quest id>`, `event:<event id>`, `mod:<modId>:<key>` الخاص بك. مصدر واحد قد يكون عدة: يتم قراءة البحث مرة أخرى في كل تحديث |
| `Embodiment.GetOwn(modId, key = null)` | المشاهد النشطة التي أنشأها تعديلك. عند تحديد مفتاح تظهر المشاهد التابعة له فقط. |
| `Embodiment.GetFor(gameId)` | السيناريوهات النشطة التي يشارك فيها بطل اللعبة أو مجموعة قوات أو مستوطنة أو عشيرة أو مملكة |
| `Embodiment.IsCreatedParty(partyId)` | مجموعة القوات تم بناؤها من خلال سيناريو مسرحي ومازال حول عمله |
| `Embodiment.IsLedParty(partyId)` | مجموعة القوات (الرب الحقيقي أو المُصنّع) تقودها سيناريو مسرحي في الوقت الحالي: أوامرها ليست أمرها. أترك الذكاء الاصطناعي وحده أو إلغاء السيناريو المُخطط أولاً |
| `Embodiment.GetCapabilities()` | كل ما يمكن أن يعمل المحرك (`does`) ولاحظ (`watch`) ، مع الحقول والمعاني — القائمة نفس الذكاء الاصطناعي يعطى |
| `Embodiment.SourceOf(modId, key = null)` | مصدر السيناريوهات التي تم ترتيبها: `mod:<modId>` أو `mod:<modId>:<key>` |

`StagingInfo`: `Id`, `Source`, `SourceKind` (`quest`, `event`, `statement`, `mod`) ، `SourceId` (تعرف المسألة أو الحدث؛ مفتاح وحدات إضافية) ، `ModId`, `Key`, `AuthorId`, `What`, `Words` (النص نفسه) ، `Beings`، `Runs`، `Facts`، `CreatedDay`, `Closing`, `Done`, `Description` (السيناريو المنصوص عليه في سطر واحد باللغة الإنجليزية — الطريقة التي يتم بها إخبار الأحداث والبيانات والشخصيات عنها). إنها صورة سريعة: لا تتغير بعد أن تحصل عليها.

`StagedBeingInfo`: `Ref` (اسم قصير داخل السيناريو المنصوص عليه) ، `Kind` (`StagedBeingKinds`) ، `GameId` (السم في اللعبة ؛ مفصلة العطف لعشيرة مع العديد من مجموعات القوات ؛ `null` لشيء وللسكان) ، `Created` (صنع من السيناريوس المنصوص عليها ، أو الحقيقي) ، `Name` ، `Count` ، `SettlementId` و `Inside` (حيث يكمن شيء أو يقفون السكان) ، `GoodsItemId` (إن عنصر اللعبة شيء يصبح في أيدي اللاعب) ، `Gone`.

`StagedRunInfo`: `Layer` (`does` / `watch`) ، `Name` (القدرة) ، `Who` (كائن `Ref`) ، `Label` (تسمية ساعة) ، `State` (`waiting`, `running`, `done`, `failed`), `FailReason`, `Fields` (حقول الإدخال كنص) ، `Target` و `Progress` (الساعة: كم وحدة تنتظر وكيف عدد قطعة من الشيء ، العملات ، الرجال ؛ 1 لساعة عادية).

### الرفض والإلغاء

| اتصل | ما الذي تفعله |
|---|---|
| `Embodiment.Events.Checking` (`StagingCheck`) | سيناريو مرحلي على وشك أن يتم قبوله ‬ ‬ من الوحدة الوسائطية أو من الوحدة الإضافية؛ لم يتم إنشاء شيء بعد. `check.Refuse("reason")` توقف كل شيء: السعي أو الحدث أو البيان يبقى كلمات بسيطة |
| `Embodiment.Cancel(modId, stagingId)` | يُسقط أي سيناريو مسرحيّ: توقف الأعمال، يعود السادة إلى أعمالهم الخاصة، وجعل مجموعات القوات تمشي إلى المنزل، يتمّ إزالة الأشياء. البيانات المسجلة ستبقى المسعى أو الحدث الذي تم إلغاء سيناريوه يذهب على النحو الرئيسي |
| `Embodiment.CancelOwn(modId, key = null)` | يقلل من السيناريوهات المخطط لها في الوحدة الإضافية الخاصة بك؛ يعيد كم عدد |

### سيناريوك المُخطَّط

هناك طريقتان للدخول يعمل كلاهما أثناء تشغيل إعداد "عملات الذكاء الاصطناعي في العالم"، وإذا تم إيقافه في وقت لاحق، فإن السيناريو المُخطَّط ينتهي مثل أي سيناريو آخر.

جاهز، لا ذكاء اصطناعي — `Embodiment.Stage(modId, draft)`. أنتِ تحددين من هم وماذا يفعلون وماذا يجب أن نراقب يقوم المحرك بتحقق من المسودة بالطريقة التي يتحقق بها من سيناريوهات الذكاء الاصطناعي: فإنه يجد ما هو حقيقي، ويجعل الباقي، ويترك ما لا يمكن تشغيله، مع سبب. العائدات `StagingResult`: `Id` و `Accepted`, `Problems` (ما الذي تم إسقاطه ولماذا ؛ يمكن قبول سيناريو مرحلي جزئيا), `Pending` (المخطط لديه شخص جديد ، الذي يكتب الشخصية الذكاء الاصطناعي أولاً `Accepted` أو `NotStaged`).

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

قواعد مشروع:

- `Real` هو كائن حقيقي في اللعبة، لا حاجة إلى شيء آخر إذاً. بدون `Real` يصنع المحرك: `party`, `thing`, `person`, `resident`. مستوطنة، عشيرة ومملكة لا يمكن أن يتم.
- الكلمات في `Looks` `Goods` `Carries` هي لغة إنجليزية بسيطة: البحث عن المحرك في الكتالوجات الخاصة باللعبة (القوات، نموذج شيء، السلع). الكلمة الأكثر إثارة أولاً
- يتم تنفيذ مجموعة قوات من جانب لديه سادة خاصة به (`Of` هو اسم العشيرة) من قبل سادة حرة حقيقيين؛ يتم رفع مجموعة قوات جديدة فقط عندما لا يكون هناك أي.
- شيء يسمى كقياس للسلع (`Goods`) يصبح عنصر اللعبة في أيدي اللاعب. يتم استخدام كائن حقيقي عندما يكون للمشهد بالفعل كائن حقيقي
- `Commands = true` (احتياجات `AuthorId`): يقدم المؤلف أوامر لشعبه ، مثل الحاكم في بيان. فقط قومه يمكن أن تتحرك حينها.
- تأتي أسماء القدرات والحقول من `GetCapabilities()`. الحقل الذي يطلق على كائن يأخذ `Ref` من نفس المسودة أو الهوية الحقيقية. يمكن لأي عمل أن يحمل أيضًا `days` (يتوقف بعد ذلك) و `until` (تسمية الساعة: تنتهي عندما يصبح ذلك صحيحًا). `whom` يأخذ `caravans`, `villagers`, `bandits`, `lords`, `main_hero`, اسم العائلة أو المملكة، أو `Ref`.
- الأحداث العالمية والبيانات والذين يشاركون يعرفون السيناريو الذي تم ترشيحه: يقرأون `What` `Words` والحقيقة.

من النص، من خلال الذكاء الاصطناعي — `Embodiment.StageText(modId, key, text, authorId = null, what = null, commands = false, knownIds = null)`. النص في أي لغة يذهب بنفس الطريقة التي حدث العالم: يقرر الذكاء الاصطناعي ما يظهر منه في اللعبة. تكلفة طلب قصير واحد (ثنين عندما يكون في النص أسماء غير موجودة في `knownIds`). `true` — تم أخذ النص؛ كيف انتهى يأتي مثل `Accepted` أو `NotStaged` مع المصدر الخاص بك.

```csharp
AIInfluenceApi.Embodiment.StageText("my_mod", "rumour_17",
    "They say a gang has turned up near Savent and robs the grain carts.",
    what: "A rumour spread by the mod My Mod", knownIds: new[] { "village_V3_2" });
```

حقيقة خاصة بك — `Embodiment.AddFact(modId, stagingId, text)`: سطر واحد حول ما حدث حقا. الشخصيات تتحدث لاحقاً من الحقائق والأحداث مكتوبة منها، لذا لا تضع خططاً أو تخمينات هناك. إرجعها مع `Embodiment.RemoveFact(modId, stagingId, text)`.

| إضافة | كيفية إرجاعها |
|---|---|
| `Embodiment.Stage`, `Embodiment.StageText` | `Embodiment.Cancel(modId, stagingId)` أو `Embodiment.CancelOwn(modId, key)` |
| `Embodiment.AddFact` | `Embodiment.RemoveFact(modId, stagingId, text)` |

### الأحداث

التوقيع: `AIInfluenceApi.Embodiment.Events.<Event> += ...`

| الحدث | عندما |
|---|---|
| `Checking` (`StagingCheck`) | قبل قبول السيناريو المتمركز؛ يمكن رفضه (انظر أعلاه). `Staging.Id` لا يزال `null` لا يزال لا يعرفون هويات الكائنات التي سيتم إصدارها |
| `Accepted` (`StagingInfo`) | تم قبول سيناريو مسرحي: وجود كائناتها، أعمالها في الصف، ساعاتها محددة |
| `NotStaged` (`StagingRefusal`) | تم قراءة نص ولم يأتي أي شيء منه: لا شيء لتحقيقه، أسقطت المحرك كل شيء، رفضها وحدات إضافية، أو فشل طلب الذكاء الاصطناعي. `Reasons` هي باللغة الإنجليزية (قد تكون فارغة) |
| `FactRecorded` (`StagingFactInfo`) | تم تسجيل حقيقة: حدث شيء حقيقي في اللعبة |
| `RunEnded` (`StagingRunEvent`) | انتهت إدخال: تحقق ساعة أو تم تنفيذ عمل (`done`) ، أو فشل (`failed` ، والسبب في `FailReason`). لا يتم الإبلاغ عن الإدخالات التي تم قصفها بحلول نهاية السيناريو المتمركز واحد تلو الآخر — `Closed` يأتي بدلاً من ذلك |
| `Closed` (`StagingInfo`) | بدأ السيناريو المُخطَّط إلى الانتهاء: بمفرده، مع نهاية مسعى أو حدثه، من خلال الإعدادات، أو من خلال `Cancel` |
| `Noticed` (`WorldNotice`) | اللعبة ذكرت شيئاً ما سواء كان هناك سيناريوهات مسرحية أو لا |

`WorldNotice` هو التدفق نفسه من تقارير اللعبة التي تعمل الساعات من ، وجمعت في مكان واحد: `Kind` (`WorldNoticeKinds`) `HeroId` ، `PartyId` ، `SettlementId` ، `ItemId`, `Amount`, `What`, `Text`.

| `Kind` | ماذا حدث ؟ |
|---|---|
| `sold`, `bought` | لاعب يبيع أو يشتري السلع في سوق التسوية (`ItemId`, `Amount`, `SettlementId`) |
| `given`, `received` | أعطى اللاعب أو تلقى الذهب (`ItemId` = `null`) أو السلع: بطل لعبة، مجموعة من القوات، مستوطنة، مقيم |
| `prisoners_handed`, `recruited` | يسلم اللاعب أسرى أو رجالا تجنيدين في مستوطنة `Amount` |
| `tournament_won`, `entered` | فاز اللاعب في بطولة، وقدم تسوية |
| `captured`, `freed`, `died` | بطل اللعبة أُخذ سجيناً، هو حر مرة أخرى (كيف — في `Text`) ، مات |
| `built`, `cleared` | تم الانتهاء من بناء في بلدة `What` ؛ تم تنظيف مخبأ للمخالفين |
| `talked`, `settled` | كان اللاعب يتحدث إلى أحد المقيمين المشارك في المسألة؛ شخص ما فعل ما طلب منه المسألة |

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

## 🔔 الأحداث

تعمل المعاملات على الخيط الرئيسي (باستثناء `ReplyReceived` و `DiplomacyChecking` ، انظر أدناه). الاستثناء في عامل واحد لا يؤثر على الآخرين أو الوسيلة (يتم تسجيله ، أولاً 3 مرات).

| الحدث | عندما |
|---|---|
| `Events.NpcSpoke` (`NpcLine`) | تم تقديم خط NPC: نافذة حوار أو دائرة مشهد (بما في ذلك NPCs التحدث بينهم). |
| `Events.PlayerSpoke` (`PlayerLine`) | قال اللاعب شيئاً إلى NPCs في النافذة أو في دائرة. |
| `Events.WorldEventAdded` (`WorldEventInfo`) | تم إضافة حدث عالمي (من خلال الوحدة أو إضافة إضافية). |
| `Events.ReplyReceived` (`NpcReply`) **(API 2)** | لقد وصلت رد النموذج، لم يتم قراءة أفعاله بعد، ويمكن تعديل قائمة الأوامر. ليس الخيط الرئيسي |
| `Events.NpcLineApplied` (`NpcLine`) **(API 2)** | يتم تطبيق تأثيرات خط: العلاقات، التحويلات، القرارات، الإجراءات المدمجة والإضافية لمودول. |
| `Events.IntimacyHappened` (`IntimacyInfo`) **(API 2)** | حدثت تفاعل حميم بين اللاعب مع NPC ؛ تم بالفعل اتخاذ قرار بشأن التصور. اثنان NPCs معا لا تجمع أي كتابة الخاص بك في المجلة مع `Family.NoteIntimacy`. في نافذة الحوار تأتي بعد إجراءات وحدات إضافية الخط وقبل `NpcLineApplied`. |
| `Events.MarriageHappened` (`MarriageInfo`) **(API 2)** | AI Influence تزوجت بطلانين |
| `Events.RequestStarted` / `Events.RequestFinished` (`AiRequestInfo`) **(API 2)** | تم إرسال طلب نصي إلى الذكاء الاصطناعي / إنهاء: خطوط الحديث ، الأحداث العالمية ، البيانات ، الرسائل ، الأحكام والباقي. |
| `Events.HeroDied` (`DeathInfo`) **(API 2)** | بطل لعبة مات |
| `Events.BecameHero` (`PromotionInfo`) **(API 2)** | أصبح المقيم أو الجندي بطلاً في اللعبة: تغير هويةهم من `scene_agent_N` إلى هوية بطل في اللعبة. |
| `Events.StatementMade` (`KingdomStatementInfo`) **(API 2)** | حاكم أعلن علناً |
| `Events.DiplomacyChecking` (`DiplomacyActionInfo`) **(API 2)** | الذكاء الاصطناعي للحاكم على وشك اتخاذ إجراء دبلوماسي؛ وضعت `Cancel = true` لوقف ذلك. **قد تكون خارج الخيط الرئيسي**: تقرر من بياناتك الخاصة. |
| `Events.DiplomacyTaken` (`DiplomacyActionInfo`) **(API 2)** | استخبارات الذكاء الاصطناعية للحاكم اتخذت إجراء دبلوماسي |
| `Events.LawsChanged` (`LawChangeInfo`) **(API 2)** | ذكاء الذكاء الاصطناعي الحاكم تغير قوانين مملكة |
| `Events.LetterDelivered` (`LetterInfo`) **(API 2)** | وصلت رسالة من NPC إلى اللاعب. |
| `Events.DiseaseAppeared` (`DiseaseInfo`) **(API 2)** | ظهر مرض `Origin`: `event` (انتفاضة من حدث عالمي) ، `seasonal` `spread` (تم نقلها إلى مكان جديد) ، `mod`. |
| `Events.HeroFellIll` / `Events.HeroRecovered` (`HeroDiseaseChange`) **(API 2)** | بطل اللعبة أصيب بالمرض / تعافى الموت من المرض يأتي كما `HeroDied` مع `Kind = "Disease"`. |
| `Events.QuarantineChanged` (`QuarantineInfo`) **(API 2)** | تم تعيين الحجر الصحي أو رفعها أو انتهاءها (`Quarantined` `EndDay`). |
| `Events.HerbsBought` (`HerbPurchaseInfo`) **(API 4)** | شخص ما اشترى الأعشاب: اللاعب أو بطل لعبة الذكاء الاصطناعي ، والرب ، أو شخص بارز أو رئيس لسكان قريته (`ByAi`) ، للحماية أو المسار (`Purpose`: `protection`/`treatment`) ، أين ، أي ، كم حزم (مجمدة للقوات) وكم ، من يعالج (`PatientId`). القافلة التي تدفع من محفظتها لا ترفع أي شيء، ليس لديها بطل للعبة. |
| `Events.TreatmentStarted` (`TreatmentStartInfo`) **(API 4)** | بدأ دورة: بطل اللعبة أو قوات / سجناء مجموعة من القوات ، حيث ، الرعاية أو العشب ، العلاج أو الحفاظ فقط (`HoldsOnly`) ، الأيام ، السعر ، من بدأها (`Origin`: `player`, `ai`, `mod`). |
| `Events.HospitalLevelChanged` (`HospitalLevelInfo`) **(API 4)** | المستشفى أو المستشفى تغير مستواه: تم بناؤه، تدميره في حصار، |
| `Events.HerbsRanOut` (`HerbShortageInfo`) **(API 4)** | مكان استنفد عشب: أقل من 0.2 حزمة بقيت، حتى دورة جندي واحد. بالنسبة للأعشاب الشائعة (`Strength` 1) لا توجد هناك علاج مستشفى حتى تأتي الأعشاب الجديدة. |

`NpcLine`: `SpeakerId` (شخصية بطل اللعبة ؛ بالنسبة للمقيم — `scene_agent_N`) ، `SpeakerName` `SpeakerIsHero`, `Text`, `AddressedId`, `ListenerHeroIds`, `Place` (`DialogueWindow` / `SceneCircle`), `PlayerPresent`, `SettlementId` ، `Actions` (تشمل أفعال الخط المقبولة كأوامر ، على سبيل المثال `attack:main_hero` ، `mod:`).

`PlayerLine`: `Text`, `AddressedId`, `ListenerHeroIds`, `Place`, `SettlementId`.

`IntimacyInfo`: `NpcId`, `PartnerId` (اللاعب هو `main_hero`) ، `Conceived` (سواء بدأ الحمل) ، `MotherId` `FatherId` (`null` بالنسبة لزوج من نفس الجنس) ، `SettlementId` (حيث يكون اللاعب ؛ `null` على الخريطة) ، (API 6) `Id` (كل تفاعل خاص به ، أيضًا اثنين من زوج واحد في يوم واحد ؛ نفس الشيء في كل عامل) ، `Day` (وقت الحملة في أيام ، مع الكسر).

`MarriageInfo`: `FirstId`, `SecondId`, `PlayerInvolved`.

`AiRequestInfo`: `Id` (المثل في البداية وفي النهاية) ، `Kind` (`dialogue` — خط من المحادثات، وإلا اسم المهمة: `dynamic_event_generation`, `npc_letter_response`, `settlement_verdict`...؛ `raw` — غير المسمى) ، `Subject` (ل `dialogue`: اسم المتحدث) ، `Success`, `Seconds`, `ReplyText` (جواب نموذج الخام؛ فقط في `RequestFinished` و فقط على النجاح). لم يتم إعطاء طلب الذكاء الاصطناعي نفسه لا تتضمن طلبات الصور والفيديو والخطاب.

`DeathInfo`: `HeroId`, `Kind` (`OldAge`, `Childbirth`, `Disease`, `Battle`, `Execution`, `Murder`, `Roleplay`...) ، `KillerId` (المقتل كما يعرفه الناس ؛ لا يتم الكشف عن قاتل مخفي) ، `SettlementId`, `WasRuler`, `CampaignDay`.

`PromotionInfo`: `OldId`, `HeroId`, `Name`, `SettlementId`.

`DiplomacyActionInfo`: `Action` (`DeclareWar`, `ProposePeace`, `AcceptPeace`, `ProposeAlliance`, `DemandTribute`, `ExpelClan`, `GrantFief`…), `KingdomId`, `TargetKingdomId`, `TargetClanId`, `SettlementId`, `Reason`, `Cancel`.

`LawChangeInfo`: `KingdomId`, `Changes` (`Kind`, `LawId`, `Name`). `LetterInfo`: `FromId`, `Text`.

ترتيب الأحداث لخط واحد. `RequestStarted` → `RequestFinished` → `ReplyReceived` → `NpcSpoke` → `NpcLineApplied`. في نافذة الحوار `NpcSpoke` يأتي قبل تأثيرات الخط و `NpcLineApplied` بعدها. الزفاف أو القتال الذي يبدأ عندما يغلق النافذة يحدث في وقت لاحق: بالنسبة للزفاف هناك `MarriageHappened`. في الدوائر `NpcSpoke` و `NpcLineApplied` يأتي واحد بعد الآخر ، كلاهما بعد الآثار.

توقيت "انتظار الإجابة": تشغيله `RequestStarted`, توقف `RequestFinished` بنفس `Id`

---

## ⚠️ القواعد

- **`modId` — 1–60 الرموز**: الحروف اللاتينية، الأرقام، `_ . -`. نفس الشيء في كل مكالمة من مود. `AIInfluenceApi.UnregisterAll(modId)` يزيل كل شيء الخاص بك (القواعد، الوظائف، الإجراءات، الصف، بيانات العالم، حل الهوية، حظر الحروف) باستثناء اشتراكات الحدث.
- يمكنك التسجيل في أي وقت ، بما في ذلك في `OnSubModuleLoad` before قبل الحملة. تحتاج مكالمات البيانات (`Npcs` `World` `Scene`) إلى حملة تشغيل. التسجيلات تعيش طوال جلسة اللعبة، وتستبدل تسجيل نفس الاسم مرة أخرى الاسم القديم.
- الأحداث هي C# `event`s بسيطة. الاشتراك مرة واحدة (على سبيل المثال في `OnSubModuleLoad`). مع `+=` في `OnSessionLaunched` يتم تشغيل المعاملة مرتين بعد حملة حملة ثانية ؛ `UnregisterAll` لا يزيل الاشتراكات.
- **يتم تقديم الإجراءات في نوعين من المحادثات**: `Conversation` (يتشارك اللاعب) و `Background` (NPCs يتحدثون فيما بينهم في مشهد ، لا يوجد اللاعب بالقرب). إجراء حول الفاعل التحقق `turn.PlayerPresent` في `IsAvailable`. الرسائل والمحادثات عن بعد لا تحصل على أي إجراءات؛ الملاحظات وتحويل السياق تذهب إلى جميع أنواع (انظر `turn.Kind`).
- لا تضع `AIInfluence.Modding.dll` في مجلد الوسائل التشغيلية الخاصة بك إشارة فقط (`Private = false`). النسخة الثانية المحملة لديها مخزنها الفارغ: لا شيء يصل إلى طلب الذكاء الاصطناعي، دون أي خطأ.
- يمكن إيقاف وظائف الإرسال الذكي (`RegisterCharacterNotes` `RegisterTurnContext` `IsAvailable`) ومحلول الهوية من الخيط الرئيسي. القراءة فقط، سريعة، لا تغيير لعبة. استثناء في هذه النصات يترك النص خارجها ويتم تسجيله.
- اكتب نصًا مفاجئًا باللغة الإنجليزية ، مثل بقية طلبات الذكاء الاصطناعي في AI Influence: يرد الذكاء العصبي في لغة اللعبة بمفرده.
- يتم توحيد انقطاع الخط إلى `\n`. لا يتم قطع النص السريع الذكية (قواعد العالم، ملاحظات الشخصيات، سياق التحول، قواعد المعركة والملاحظات) أبدًا، ولا تكون الحقول القصيرة (الوصفات، والأسباب، والاخبار المحلية وما شابه ذلك): لا يحدد طول النص في أي مكان. أبقيه قصيراً يكلّف النص الطويل اللاعب بالوقت والمال.
- في سجل المود (`logs/mod_log.txt`) يتم وضع علامة على كل شيء مرتبط API `[MOD_API]`.

---

## 🧪 اختبار سريع داخل اللعبة

1. تسجيل حكم العالم وبدء حملة.
2. اسأل أي شخص NPC عن ما تقول القاعدة يجب أن يعرفه كجزء من العالم.
3. الاشتراك في `Events.NpcSpoke` وإظهار `line.Text` مع `InformationManager.DisplayMessage` — سوف تظهر رسالة مع كل سطر.

---

## 📜 سجل تغييرات الواجهة

أحدث أولاً الرقم في الصفائح هو `AIInfluenceApi.Version`.

API 9 · أحداث دورة حياة المسابقة وتقدمها، ومراقبة المشاركين، ومراقبات الحركة، والشحن، والإصدار في الوقت المناسب.

**AI Influence 8.0.1 (API 8)**
- "عملات الذكاء الاصطناعي في العالم" قسم `AIInfluenceApi.Embodiment` (إصدار مبكر): قراءة السيناريوهات المنصوصة ، والأحداث (`Accepted` ، `NotStaged` ، `FactRecorded` ، `RunEnded` ، `Closed` ، تقارير اللعبة على أنها سلسلة واحدة (`Noticed`) ، والرفض (`Checking`) ، والإلغاء (`Cancel`) ، والسيناريو المنصوص الخاص بك من مسودة جاهزة (`Stage`) أو من نص من خلال الذكاء القصير (`StageText`) ، حقائق الخاصة بك.
- `Features.WorldActions`, `Features.AdvancedQuests`.

**AI Influence 7.1.4 (API 7)**
- API الإصدار غير متغير جميع حدود طول النص في API قد اختفت. الحد الأقصى من 300 حرف لكل أمر (`Actions.QueueForNextReply` وقائمة الأوامر النهائية للرد بعد `ReplyReceived`): قبل ذلك ، تم إسقاط أمر طويل (قول ، مع أمر طويل `reason`) بصمت كامل. ملاحظات التاريخ، وصف بطل اللعبة، رسائل، أسباب الاجتماع، المزاجات، الأخبار والحوادث المحلية، الأمراض، خطوط اللاعب والعمل في المشهد، الكلمات إلى القائد وأسباب المعركة، وصف العمل والنظام لم يعد مقطوعا. `Actions.Register` لم يعد يرمي على البيانات الطويلة `Description` / `Usage` ، ولا `World.SetDefaultData` على البيانة التي تزيد عن 200000 chars. الاسم والصيغ `modId` غير متغيرة.

**AI Influence 7.1.3 (API 7)**
- `Npcs.Initialize(modId, heroId)` — إنشاء بيانات بطل اللعبة AI Influence عندما يحتاجها الوحدة الإضافية ، دون الانتظار حتى يقترب بطل اللعب من اللاعب.

**AI Influence 7.1.2 (API 6)**
- الإصدار API لم يتغير (لا يزال `6`): لا يوجد أعضاء جدد، فقط سلوك الأعضاء القائمين تغير.
- اختفت حدود الطول على النص السريع الذكوي لل وحدات الإضافية: `Prompt.SetWorldRules` (كان 3000 شار) ، `Prompt.RegisterCharacterNotes` و `Prompt.RegisterTurnContext` (كان 1500) ، `Battle.SetRules` (كان 3000) و `Battle.SetCommanderNote` (كان 1500). النص لم يعد مقطوعاً كل NPC يحصل على قواعد العالم في كل طلب ، لذلك تكلف النص الطويل اللاعب الوقت والمال: حافظ عليه قصيرًا.
- الحدود على الحقول القصيرة (الوصف والأسباب والأخبار المحلية وصف بطل اللعبة والحروف وما شابه) لا تتغير.

**AI Influence 7.1.1 (API 6)**
- المعركة: قوات القيادة، القسم `AIInfluenceApi.Battle` .
- الولادة والإنجاب
- `Npcs.RequestMeeting` مع سبب الرفض (`MeetingRefusal`) ، `Npcs.HideDialogStats`.
- `IntimacyInfo`: `Id` و `Day`

**AI Influence 7.1.0 (API 5)**
- `NpcBond.Escalation` تم إزالة: لم يعد هناك تصعيد في المود
- يختار النموذج أفعال الوحدة الإضافية في حقل `mod` من النموذغ `deeds`.

**AI Influence 7.0.5 (API 4)**
- المستشفيات والأعشاب والعلاج: `Hospitals` دورات وحماية في `Diseases`
- الأحداث `HerbsBought` `TreatmentStarted`, `HospitalLevelChanged`, `HerbsRanOut`.

**AI Influence 7.0.3 (API 3)**
- الرسائل: `Npcs.SetAllowsLetters` `Npcs.BlockLetters`, `NpcKnowledge.AllowsLetters`.

**API 2**
- كل شيء يقع علامة (API 2) في النص: العلاقات والمزاج، الكتابة الثقة، الرومانسية وصف بطل اللعبة، الاجتماعات والرسائل من بطل اللعب، الأحداث العالمية والأخبار المحلية، بيانات العالم للتحولات، المشهد، الأمراض، تحرير إجراءات الإجابة، معظم الأحداث.
- تحرك ملاحظات الشخصيات بعد تاريخ المحادثة: لم تعد تلمس الكاش.

**API 1 (AI Influence 7.0)**
- النسخة الأولى: القراءة NPC والبيانات العالمية، وقواعد العالم، ملاحظات الشخصيات، السياق المنحني، الإجراءات الخاصة، الأحداث الخطية.


## التواقيع وأنواع البيانات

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
