# 🧩 AI Influence · API 9

[Русский](MODDING_API.md) · [English](MODDING_API_EN.md) · [简体中文](MODDING_API_ZH.md) · [Deutsch](MODDING_API_DE.md) · [Français](MODDING_API_FR.md) · [Italiano](MODDING_API_IT.md) · [Español](MODDING_API_ES.md) · [Português do Brasil](MODDING_API_PT.md) · [日本語](MODDING_API_JA.md) · [한국어](MODDING_API_KO.md) · [Türkçe](MODDING_API_TR.md) · [Polski](MODDING_API_PL.md) · [Українська](MODDING_API_UK.md) · [Nederlands](MODDING_API_NL.md) · [العربية](MODDING_API_AR.md) · [हिन्दी](MODDING_API_HI.md) · [Bahasa Indonesia](MODDING_API_ID.md) · [Tiếng Việt](MODDING_API_VI.md) · [ไทย](MODDING_API_TH.md) · [繁體中文](MODDING_API_ZH_TW.md)


API ของ AI Influence ช่วยให้ม็อดอื่นอ่านบุคลิก ความทรงจำ ความสัมพันธ์ และความรู้ของ NPC รวมถึงเหตุการณ์ในโลกและบทสนทนาได้ ม็อดเสริมสามารถเพิ่มกฎของโลก ข้อมูลตัวละคร บริบท และการกระทำ แก้ไขการกระทำในคำตอบ และสร้างเหตุผลให้ NPC เข้าหาผู้เล่นหรือเขียนจดหมายถึงผู้เล่น ข้อความจะถูกแทรกในตำแหน่งที่ไม่กระทบแคชพรอมต์ของผู้ให้บริการ

Backends (Player2, OpenRouter, เป็นต้น), คีย์และคําสั่งเองไม่ได้เป็นส่วนหนึ่งของ API.

---

## 📦 การติดตั้ง

1. หมายเหตุ `Modules/AIInfluence/bin/Win64_Shipping_Client/AIInfluence.Modding.dll` ในโครงการของคุณ คุณไม่จําเป็นต้องเลียน DLL เข้าสู่โมดของคุณ: AI Influence อพาร์ทมัน.
2. ในแบบของคุณ `SubModule.xml`:

```xml
<DependedModules>
  <DependedModule Id="AIInfluence" />
</DependedModules>
```

3. namespace `AIInfluence.Modding`, entry point — สถานที่ตั้ง `AIInfluenceApi`.

`AIInfluence.Modding.dll` ไม่ระบาดและไม่มีระบับเกม: คุณสามารถเปิดมันใน decompiler ใด ๆ และสร้างขึ้นกับมันโดยไม่ต้อง Bannerlord. `AIInfluence.dll` ตัวตนเองถูกคุ้มครอง ไม่ต้องอ้างอิงมันโดยตรง หรือเรียกประเภทของมันผ่านการสะท้อน: ชื่อเปลี่ยนจากการสร้างไปยังการสร้าง

ฉบับสัญญา: `AIInfluenceApi.Version` (ปัจจุบัน `9`). สมาชิกใหม่เท่านั้นที่เพิ่มขึ้น ข้อยกเว้นคือ 7.1.0 (API 5): `NpcBond.Escalation` ถูกยกเลิก (mod ไม่มีการขยายขนาดอีกต่อไป) และรุ่นเลือกการกระทํา module add-on ในกรอบ `mod` ของฟอร์ม `deeds` (ดูส่วน 4). ทุกอย่างใหม่ในเวอร์ชั่น 2 มีเครื่องหมาย (API 2) ด้านล่าง, ในเวอร์ชัน 3 (AI Influence 7.0.3) (API 3), ในเวอร์สั่น 4 (AI Influence 7.0.5) (API 4).

---

## API 9 · ภารกิจ การเคลื่อนที่ในฉาก และขบวนขนส่ง

เรียก API ในสายการเล่นหลังจากที่โครงการถูกโหลด เผย DLL ส่งพร้อมกับ AI Influence. สําหรับการตั้งเป้าหมายการสร้าง API 9 ตรวจ `AIInfluenceApi.RuntimeVersion` และ `IsReady`. หากคุณสนับสนุนการติดตั้งเก่า, ตรวจสอบ `typeof(AIInfluenceApi).GetNestedType("Quests") != null` ก่อนการใส่วิธีที่แยกที่อ้างอิง API 9 ประเภท. คอมพิวเตอร์ตั้งค่าคงที่ `Version`

### AIInfluenceApi.Quests

API ใช้งานกับการทํางาน AI Influence รวมถึงการทํางานที่สร้างโดย mods อื่น ๆ บันทึก ID ที่ `CreateQuest` ส่งกลับ เอกสารที่มีค่าใช้จ่าย `modId` จะระบุผู้โทรหา และไม่มอบอํานาจเฉพาะของการค้นหา ใช้ตัวอักษร ASCII จํานวน 1–60 ตัว, ตัวเลข, จุด, จุดล่างหรือเส้นสลับ การโยนตัวประชากรที่ไม่เหมาะสม `ArgumentException`

| โทร | พฤติกรรม |
|---|---|
| `CreateQuest(modId, draft)` | จํากัด `Features.AdvancedQuests` ผู้ให้บริการมีชีวิต NPC ชื่อและคําอธิบาย ตัวเป้าหมายทางเลือกและตัวประชาชนที่เต็มตัวต้องระบุตัวผู้มีชีวิต NPCs รางวัล 0–50000 เป้าหมายมีเครื่องหมายเฉพาะและเป้าหมายที่ดี ส่งกลับ ID หรือ null |
| `GetActiveQuests()`, `GetQuest(id)` | รูปถ่ายของงานที่ทํางาน หรือ รูปเดียว รายการว่าง หรือไร้ค่า เมื่อไม่สามารถใช้ได้ รูปถ่ายมีคําอธิบายและคอนเตอร์ ไม่ใช่หนังสือพิมพ์ทั้งหมด |
| `UpdateQuest(modId, id, message)` | เพิ่มเติมบันทึก การสร้างและการอัพเดทข้อความใช้ท่อการค้นหาที่มีอยู่ และอาจขอฉากฉาก AI |
| `SetQuestProgress(modId, id, label, current)` | กําหนดค่าสมบูรณ์ของเป้าหมายที่มีชื่อจากศูนย์ผ่านเป้าหมายของมัน การบรรลุเป้าหมายไม่ได้เสร็จสิ้นการค้นหา |
| `CompleteQuest`, `FailQuest` | ใช้ผลการค้นหาตามปกติ บัตรประชาชนแบบผ่านบัตรประชาสัมพันธ์และเหตุผลทางเลือก ประสบความสําเร็จเต็มที่ |
| `CancelQuest`, `RemoveQuest` | จบการค้นหาที่ทํางานผ่านการยกเลิก Bannerlord และปิดฉากหลายฉากที่เกี่ยวข้อง ยกเลิกบันทึกผลในประวัติของผู้ให้ ยกออกกระโดดเข้านั้น ไม่ลบบันทึกเกมหรือบันทึกเก่า |

การเปลี่ยนแปลงที่ปฏิเสธคืน `false` สมัคร `QuestChanged` สําหรับ `created`, `updated`, `progress`, `completed`, `failed`, `timed_out`, `cancelled` และ `removed`. `QuestProgressChanged` มีเพียงการเปลี่ยนแปลงของคอนเตอร์ อ่าน `change.Quest.Goals` และ `change.Label`. คเวสต์เขียนในช่วงการเรียกกลับเหล่านี้ถูกปฏิเสธ โปรแกรมการเปลี่ยนแปลงการติดตามสําหรับเกมล่าสุด เลิกสมัครกับผู้แทนเดียวกัน ติดตามฉากหลายฉากที่เชื่อมโยงด้วย `Embodiment.GetBySource("quest:" + id)`

### AIInfluenceApi.Embodiment

สําหรับฉากละครที่สร้างโดยโมดของคุณ ใช้ `Id` และพื้นที่ `BeingDraft.Ref`. ตรวจสอบ `Pending` `Accepted` และ `Problems` ก่อนออกคําสั่ง การออกแบบสามารถยอมรับเป็นส่วนหนึ่ง ปฏิบัติการ ID ฉากฉากแยกจาก ID ภารกิจ ตัวอย่างนี้สร้างบันทึกอิสระสอง เรียก `RecordDelivery` เพียงหลังจากตรวจสอบจํานวนที่ส่ง

| โทร | พฤติกรรม |
|---|---|
| `Redirect(modId, id, reference, settlementId)` | เปลี่ยนจุดหมายของการสั่งซื้อที่ตั้งเปิดครั้งแรกและนาฬิกาที่ตรงกับการเดินทาง ขอตัวประชาชนชําระตัวจริง |
| `SetOrder(modId, id, reference, order, settlementId)` | แทนลําดับสถานที่ปัจจุบันในตักต่อไป คําสั่งที่ได้รับการสนับสนุนคือ `go_to`, `stay`, `patrol`, `defend`, `deliver`. คนเดินจะสนับสนุนสองตัวแรก การจัดส่งต้องการสินค้า |
| `SetCargo(modId, id, reference, itemId, amount)` | ส่งสินค้าหรืออาหารมาในปริมาณที่สมบูรณ์ ใช้ไอดีของเกม คานโฟว์เดียวที่สร้างขึ้น ต้องอยู่ในหมู่บ้านที่มีทรัพย์สินพอเพียง เศร้าคืนสินค้า `Cargo` มีใบแสดงสินค้าที่บันทึกไว้แล้ว สินค้าจริงสามารถบริโภคได้ |
| `RemoveBeing(modId, id, reference)` | หยุดการเดินของผู้เข้าร่วม สถานที่และเครื่องหมายที่อยู่อาศัยออกจากฉากที่จัดขึ้น พระเอกคงอยู่รอด กรุ๊ปทัพที่สร้างขึ้นอาจ `Returning` ก่อน `Gone` ไม่มีการลบฮีโร่ของเกมการแข่งขัน |
| `MoveNpc(modId, heroId, x, y, z)`, `StopNpc(modId, heroId)` | ใช้ฮีโร่เกม AI ที่มีอยู่ปัจจุบัน และจุดที่สามารถเข้าถึงได้ในสถานการณ์การปรับปรุงปัจจุบนี้ คอร์ดไนด์คือ คอร์ด ไนด์ การเดินเสร็จเมื่อการเดินทางมาถึง การตัดต่อ การทําความสะอาดสถานที่ หรือหลังจาก 120 วินาที แค่ผู้โทรหาเท่านั้นที่สามารถหยุดการเดิน |

ผลที่แท้จริงหมายความว่าคําสั่งได้รับการยอมรับ สําหรับผลจริง ตรวจสอบ `Events.RunEnded` ด้วย `Run.State == "done"` และชื่อการจับตามอง `arrives`, `destroyed`, `captured` หรือ `dies`. การแจ้งทั่วไปใช้ `Events.Noticed` กับ `captured` หรือ `died`. การยกเลิกฉากฉากที่จัดขึ้นเพียงอย่างเดียว ทําให้การค้นหาของมันมีกิจกรรม การบันทึกหนังสือพิมพ์โลกถูกจัดการแยกแยกผ่าน `World.PublishEvent` และ `World.RemoveEvent`.

### ตัวอย่าง C#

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

## ⚡ ตัวอย่างสั้น ๆ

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

## 📖 อ่านข้อมูลที่ AI รู้

การโครงการต้องมีการดําเนินงาน: เช็ค `AIInfluenceApi.IsReady` ไม่งั้นการเรียกโยน `InvalidOperationException` เรียกจากสายหลักของเกม ทุกอย่างถูกคืนเป็นสําเนา การเปลี่ยนมันไม่ได้ทําอะไรกับโมด

| โทร | การคืนเงิน |
|---|---|
| `Npcs.Get(heroId)` | เกมฮีโร่ `NpcKnowledge` หรือ `null` เมื่อ AI Influence ยังไม่มีข้อมูลสําหรับพวกเขา (ไม่มีใครพูดคุยกับพวกเขา, ไม่มีความรู้ที่สร้างขึ้น) |
| `Npcs.GetRelations(heroId)` **(API 2)** | `NpcRelations`: ความไว้วางใจและความรักของฮีโร่เกมต่อทุกคนที่พวกเขาเคยมีมือ และอารมณ์ของพวกเขากับสาเหตุของมัน `null` เมื่อไม่มีข้อมูล |
| `Npcs.GetKnownWorldEvents(heroId)` | เหตุการณ์โลกที่ฮีโร่เกมนี้รู้เกี่ยวกับ **การเลือกที่เหมือนกันกับใน AI ของพวกเขา**: ความสําคัญ 1–4 อาณาจักร, ระยะทาง, คําแถลงของผู้ปกครอง |
| `World.GetEvents(includeExpired)` | เหตุการณ์โลกทั้งหมด (วารสาร World Events) |
| `World.GetRecentStatements(count)` | คําแถลงการณ์ของผู้ปกครองล่าสุด |
| `World.GetKingdomLaws(kingdomId)` **(API 2)** | กฎหมายที่ผู้ปกครอง AI ได้ออกในราชอาณาจักรที่มีอํานาจ (`KingdomLawInfo`: `Id`, `KingdomId`, `Name`, `Description`). |
| `World.GetSettlementDiseases(settlementId)` **(API 2)** | โรคในหมู่บ้าน (`SettlementDiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity`, `Quarantined`). |
| `AIInfluenceApi.Features` **(API 2)** | ระบบที่นักพนันใช้ได้: `Enabled` (mod), `Diplomacy`, `Diseases`, `WorldEvents`, `Voice`. โดยไม่มี AI Influence — ทั้งหมด `false`. |
| `AIInfluenceApi.ModVersion` | AI Influence ฉบับตัวอย่าง `"7.0.0"` |

`NpcKnowledge` ภาค:

- ตัวละคร (ว่างจนกว่า AI จะสร้างมัน ]] โดยทั่วไปหลังจากการพูดครั้งแรก: `Personality`, `Backstory`, `SpeechQuirks`, `CognitiveStyle`, `Drives`, `Values`, `SocialBehavior`, `Religion`, `Naivety`, `Reputation`, `PersonalSecret` (ความลับของตัวละครเอง), `SampleLines`, `CharacterDescription` (คําอธิบายจาก Content Editor หรือโมดูลเพิ่มเติม)
- **อักษร (API 3)**: `AllowsLetters` — ว่าฮีโร่ของเกมเขียนไปยังนักเตะด้วยความเห็นชอบของตนเอง (กรอบ Content Editor "ส่งอักษรของนักเตะ"; ฮีโร่เกมยังสามารถเปลี่ยนมันในการพูดคุย)
- **อาร์คไตป์และไดอล**: `Archetypes` (ไอดีอาร์คไทป์จาก `archetypes.json`), `Morality`, `Profanity`, `Piety`, `Voice`.
- **ความรู้**: `KnownInformation` และ `KnownSecrets` — รายการของ `KnownFact` (`Id`, `Text` — ตามที่ AI อ่านมัน, `Category` — ประเภทข้อมูลหรือระดับการเข้าถึงลับ).
- **ความทรงจํา**: `ConversationHistory` — ประวัติการสนทนาที่เก็บไว้ בדיוקในขณะที่มันเข้าไปในออนไทย (เส้น, การพูดที่ได้ยิน `[System: …]` และ `[Event: …]` นอต); `Memories` — หน้าของหนังสือความทรงจํา; `RecentEvents` — เหตุการณ์ของการแข่งขันที่ฮีโร่เกมสังเกต; `HeardWorldEventIds` — ID ของเหตุการณ์โลกที่พวกเขาได้ยิน
- **อื่น ๆ**: `IsSick`, `Diseases`, `LastConversationDay` (วันคัมเปนการพูดครั้งสุดท้าย, `-1` — ไม่เคย).

`NpcRelations` **(API 2)**: `HeroId`, `Bonds` (รายการของ `NpcBond`), `With(id)` — ความผูกพันกับบุคคลคนหนึ่ง, `Mood` และ `MoodReason` (สรุปสั้น: `calm`, `grieving`, `mixed: proud and grieving`), `MoodCauses` (`Feeling`, `Reason`, `Lifts` — ยกอารมณ์ขึ้นหรือหนักมัน, `Strength` 1–3, `StartDay`, `Days`).

`NpcBond`: `WithId` (นักเตะคือ `main_hero`), `Trust` (0–1), `Interactions`, `LastTalkDay`, `ClaimedName` (ชื่อที่บุคคลนี้ให้), `Romance` (0–100), `LastRomanceDay`, `LastIntimateDay`.

`WorldEventInfo`: `Id`, `Type`, `Title`, `Description`, `Importance` (1–4) `CreatedDay`, `ExpiresDay`, `IsExpired`, `PlayerInvolved`, `KingdomIds`, `HeroIds`, `SettlementIds`, `Updates` (วิธีการเกิดเหตุ) `Statements` (การแถลงการณ์ของผู้บริหารเกี่ยวกับมัน)

---

## ✍️ การเขียนข้อมูล

สายหลัก การดําเนินการประกวด

**NPCs**

| โทร | สิ่งที่มันทํา |
|---|---|
| `Npcs.Initialize(modId, heroId)` **(API 7)** | สร้างข้อมูล AI Influence ของฮีโร่เกม (ไฟล์ JSON ของพวกเขา) ณ เวลานี้ — เหมือนกับที่โมดทําเองเมื่อฮีโร้เกมเข้ามาใกล้ผู้เล่น (สมาชิกคลาน, กลุ่มทหารและกองทัพใกล้เคียง): บันทึกของฮีโรย์เกม, ข้อมูลและความลับที่พวกเขารู้, ไฟล์ที่บันทึกไว้. หลังจากนี้ `Npcs.Get` ยืนยันฮีโร่เกม, และวิธีที่ต้องการ "ข้อมูลสําหรับฮีโร้เกม" (`AddHistoryNote`, `AdjustTrust` และอื่น ๆ) ใช้งาน. นักฮีโร่เกมที่มีข้อมูลแล้ว ก็ยังคงเป็นเช่นเดิม AI เขียนบทความของตัวละครในบทพูดแรก เหมือนปกติ `false` — ไม่มีฮีโร่เกมที่มีชีวิตแบบนั้น หรือมันคือนักพนัน สายหลัก |
| `Npcs.AddHistoryNote(modId, heroId, text)` | ติดต่อ `[Event: text]` กับปลายประวัติศาสตร์ของฮีโร่เกม หัวหอกเกมจะจําได้ในทุกครั้งหลังนี้ `false` ตอนที่ยังไม่มีข้อมูลสําหรับฮีโร่ของเกม |
| `Npcs.AdjustTrust(modId, heroId, withId, delta)` **(API 2)** | เปลี่ยนความไว้วางใจของฮีโร่ของเกมในบุคคล (ผลถูกเก็บไว้ภายใน 0–1; นักพนันคือ `main_hero`). คืนค่าใหม่ หรือ `null`. |
| `Npcs.AdjustRomance(modId, heroId, withId, delta)` **(API 2)** | เปลี่ยนระดับความรักของฮีโร่ของเกมไปยังบุคคล (0–100) คืนค่าใหม่ หรือ `null`. |
| `Npcs.AddMood(modId, heroId, mood)` **(API 2)** | ให้ฮีโร่ของเกมเป็นสาเหตุของอารมณ์ (`MoodDraft`: `Feeling` — คําเดียวหรือสองคําในภาษาอังกฤษ, `Reason`, `Lifts`, `Strength` 1–3, `Days` 0.25–30). มันหายไปเองหลังจาก `Days` วันฮีโร่เกมเก็บสูงสุดห้าสาเหตุ |
| `Npcs.SetCharacterDescription(modId, heroId, text)` **(API 2)** | คําอธิบายของฮีโร่เกม — สาขาเดียวกันที่ผู้เขียน Content Editor เขียน; AI สร้างและรักษาตัวละครรอบตัวมัน สําหรับตัวละคร Canon ของสถานที่ของคุณ สร้างข้อมูลของฮีโร่ของเกม ตอนที่ยังไม่มี |
| `Npcs.GrantInformation(modId, heroId, infoId)` **(API 2)** | พระเอกเกมเรียนรู้การเข้าของ `world_info.json` โดย id. `false` เมื่อไม่มีทางเข้า |
| `Npcs.GrantSecret(modId, heroId, secretId)` **(API 2)** | พระเอกเกมเรียนรู้ความลับของ `world_secrets.json` โดย id. |
| `Npcs.RegisterIdResolver(modId, oldId => newId)` **(API 2)** | สําหรับ mods ที่เปลี่ยนชื่อหรือเปลี่ยนชื่อฮีโร่: เมื่อตัวอย่างตั้งชื่อไอดีที่เกมไม่ทราบ AI Influence จะถามคุณสําหรับไอดีปัจจุบัน (คืน `null` เมื่อคุณไม่ทราบมัน). เรียกจากเส้นใยใดๆ เพียงค้นหามันในข้อมูลของคุณเอง |
| `Npcs.RequestMeeting(modId, heroId, reason)` **(API 2)** | พระเอกเกมหาผู้เล่นออกเพื่อเหตุผลของคุณ: มาพูดคุยเมื่อใกล้, ไม่งั้นส่งร่อซูล AI Influenceของตัวเอง NPC ประกอบการ. เหตุผล (ภาษาอังกฤษ) จะถูกบอกกับฮีโร่เกมเพียงในบทพูดนั้น `false` ตอนที่ฮีโร่เกมไม่สามารถ (ตาย, ถูกจับ, การขออื่น ๆ คอย) (API 6) ความอุ่นเกิน `RequestMeeting(modId, heroId, reason, out MeetingRefusal refusal)` บอกเหตุผลว่าทําไม: `None` (รับขึ้น), `NoHero` (ไม่มีฮีโร่เกมดังกล่าว, หรือผู้เล่น), `Dead` `Prisoner`, `PlayerUnreachable` (ผู้เล่นเป็นนักโทษและร่อซูลของฮีโร้เกมนี้ยังไม่พบพวกเขา), `Busy` (ฮีโรย์เกมอื่น ผู้นําใด ผูู้นําไหน ผู ณ ทางไปยังผู้เล่นหรือรอการเปิดการพูดคุย; มันผ่านไป, ถามต่อมา), `NoReason` (เหตุผลว่างเปล่า). |
| `Npcs.HideDialogStats(modId, heroId, hidden = true)` **(API 6)** | ปลอม (หรือแสดงอีกครั้ง `hidden = false`) การวัดความสัมพันธ์ / ความไว้วางใจ / ความรักข้างๆชื่อของฮีโร่เกมนี้ในหน้าต่างการพูดคุย ซ่อนไว้ ขณะที่อย่างน้อยมีโมดหนึ่งซ่อนไว้ ไม่บันทึก ️ตั้งมันอีกครั้งหลังจากบรรทุก `Npcs.AreDialogStatsHidden(heroId)` บอกว่าตอนนี้มันซ่อนอยู่หรือเปล่า ทุกเส้นใย |
| `Npcs.SendLetter(modId, heroId, text, delayHours)` **(API 2)** | จดหมายที่มีข้อความของคุณจากฮีโร่ของเกมจะถึงผู้เล่นหลังจาก `delayHours` ชั่วโมง (0–240). หัวหอกเกมจําได้ว่า เขียนมัน |
| `Npcs.SetAllowsLetters(modId, heroId, allow)` **(API 3)** | เปลี่ยนตัวอักษรของฮีโร่ของเกมนี้ไปยังผู้เล่น ลงหรือปิด — กล่องเดียวกัน "ส่งตัวอักษราของผู้เล่น" ใน Content Editor (`NpcKnowledge.AllowsLetters`) จัดเก็บไว้ หัวหอกเกมอาจเปลี่ยนมันในบทสนทนาหลัง ๆ ("เขียนให้ฉัน" / "หยุดเขียน") หมายถึงฮีโร่ของเกม * อาจ * เขียน; ความบ่อยของการตั้งค่า NPC องค์ประกอบการ (และฮีโร้ของเกมต้องการการพูดคุยหลายครั้งกับนักพนัน) มันไม่ได้สัมผัสอักษรที่อยู่บนทาง, ตอบอักษรของนักพนัน, พระเอกในกลุ่มทัพหรือทัพของผู้เล่น (พวกเขามาบนตัว) หรือ `SendLetter`. สร้างข้อมูลของฮีโร่ของเกม ตอนที่ยังไม่มี `false` เมื่อไม่มีฮีโร่เกมแบบนี้ สายหลัก |
| `Npcs.BlockLetters(modId, block)` **(API 3)** | หยุดทุกคน NPCs จากการเขียนไปยังนักพนันด้วยความเห็นชอบของพวกเขาเอง ในขณะที่โมดของคุณรักษาบล็อก, ไม่ว่ากล่องของฮีโร่ของเกมแต่ละคนบอกว่า: ยกตัวอย่างเช่นขณะที่นักพนองอยู่ในทะเลหรือใน dungeon ของคุณ. การเริ่มต้นที่กําลังอยู่ในทางไปถึงหนังสือก็ถูกยกเลิกด้วย ยกเว้นเช่นเดียวกับ `SetAllowsLetters` และ `RequestMeeting` ยังคงมี ไม่บันทึก ️ กําหนดมันอีกครั้งหลังจากการโหลด หากคุณต้องการ หลายแบบสามารถปิดได้ทันที: อักษรกลับเมื่อไม่มี `Npcs.LettersBlocked` บอกว่าใครจะกักขวางตอนนี้ ทุกเส้นใย |

โลก

| โทร | สิ่งที่มันทํา |
|---|---|
| `World.PublishEvent(modId, draft)` | จัดกิจกรรมโลก (`WorldEventDraft`: `Title`, `Description`, `Type`, `Importance` 1–4, `KingdomIds`, `HeroIds`, `SettlementIds`, `PlayerInvolved`). มันเข้าไปในหนังสือพิมพ์และแพร่ไปยัง NPCs โดยความสําคัญ, เหมือนกับเหตุการณ์ที่โมดเขียนเอง. ย้อนกลับไอดี; เหตุการณ์ถูกเพิ่มขึ้นในพื้นฐาน, `Events.WorldEventAdded` ไฟเมื่อมันอยู่ใน. |
| `World.ReportLocalNews(modId, news)` **(API 2)** | ข่าวท้องถิ่น: สิ่งที่เกิดขึ้นในหมู่บ้าน (`LocalNewsDraft`: `Description`, `SettlementId`, `HeroId` — ที่มันเกิดขึ้นกับใคร) โพร่ไปยังพระเอกที่ใกล้เคียงเป็นหนึ่งในเหตุการณ์ล่าสุดของพวกเขา เช่น การแข่งขันและงานแต่ง มันไม่ได้ไปในหนังสือพิมพ์ |
| `World.SetDefaultData(modId, file, text)` **(API 2)** | ข้อมูลโลกของคุณเองสําหรับการโครงการใหม่ แทนการสร้างใน Calradia ดูด้านล่าง |

การดําเนินการ

| โทร | สิ่งที่มันทํา |
|---|---|
| `Actions.QueueForNextReply(modId, speakerId, command)` **(API 2)** | เพิ่มคําสั่งต่อคําตอบต่อไปของนี้ NPC เหมือนว่าตัวอย่างเขียนมัน `romance:flirt,target:main_hero` หรือของคุณเอง `mod:bless,target:main_hero`. มันผ่านการตรวจสอบที่เหมือนกันกับการกระทําของตัวอย่าง รอได้ถึง 10 นาที มี 4 คําสั่งต่อเสียง ทุกเส้นใย `Actions.ClearQueued(modId, speakerId)` ยกเลิก |

### ยกคืนสิ่งที่คุณเพิ่ม (API 2)

ทุกอย่างที่โมดูลเสริมสามารถเพิ่มได้ สามารถเอาคืนได้ สายหลัก นอกจากที่ระบุไว้

| เพิ่ม | ย้อนกลับไป |
|---|---|
| `Npcs.Initialize` **(API 7)** | ไม่ถอยกลับ: มันคือข้อมูลเดียวกันที่โมดสร้างให้กับนักพนันฮีโร่ทุกๆคนใกล้ๆกับผู้เล่น และโมดไม่เคยลบมันด้วย |
| `Npcs.AddHistoryNote` | `Npcs.RemoveHistoryNote(modId, heroId, text)` — ยกออกบรรทัด `[Event: text]` โดยมีข้อความนี้; พระเอกเกมลืมมัน ย้อนกลับจํานวนเส้นที่ถอดไป ประวัติศาสตร์ถูกเขียนใหม่ |
| `Npcs.AddMood` | `Npcs.RemoveMood(modId, heroId, feeling, reason = null)` — ยกเลิกสาเหตุของอารมณ์ ด้วยความรู้สึกนี้ (และเหตุผลนี้เมื่อได้รับ) ก่อนที่พวกเขาจะหายไปโดยตัวเอง |
| `Npcs.SetCharacterDescription` | การเรียกเดียวกันกับ `null` หรือเส้นเปล่า ทําให้คําอธิบายเรียบร้อย |
| `Npcs.GrantInformation` / `Npcs.GrantSecret` | `Npcs.RevokeInformation(modId, heroId, infoId)` / `Npcs.RevokeSecret(modId, heroId, secretId)` พระเอกเกมลืมการเข้าหรือความลับ `false` และเมื่อพวกเขาไม่รู้ |
| `Npcs.AdjustTrust` / `Npcs.AdjustRomance` | โทรศัพท์เดียวกันกับที่ตรงข้าม `delta` |
| `Npcs.RequestMeeting` | `Npcs.CancelMeeting(modId, heroId)` — ถอนคําขอในขณะที่รอ `false` เมื่อการพูดเริ่ม |
| `Npcs.SendLetter` | `Npcs.CancelLetters(modId, heroId)` — หยุดจดหมายของโมดูลเสริมจากฮีโร่เกมนี้ที่ยังไม่ถึง ยืนยันว่ามีกี่คนถูกหยุด |
| `Npcs.SetAllowsLetters` | การเรียกเดียวกันกับค่าเดิม (อ่านก่อนด้วย `Npcs.Get(heroId).AllowsLetters`) |
| `Npcs.HideDialogStats` **(API 6)** | โทรศัพท์เดียวกันกับ `hidden = false` หรือ `UnregisterAll`. |
| `Npcs.BlockLetters` | `Npcs.BlockLetters(modId, false)` หรือ `UnregisterAll(modId)` |
| `Npcs.RegisterIdResolver` | โทรศัพท์เดียวกันกับ `null` |
| `World.PublishEvent` | `World.RemoveEvent(modId, eventId)` — เหตุการณ์ออกจากหนังสือพิมพ์ ผลทางเศรษฐกิจมันหยุดหมด ทุกคน NPCลืมมัน ใช้งานกับงานทุกๆครั้ง ไม่ใช่แค่งานของคุณ หนึ่งที่เพิ่งถูกตีพิมพ์อาจยังอยู่ในทางใน — แล้ว `false`. |
| `World.ReportLocalNews` | `World.RemoveLocalNews(modId, description)` — ข่าวที่มีข้อความนี้หยุดแพร่ และพระเอกที่ได้ยินมันลืมมัน ยืนยันว่ากี่ฮีโร่ได้ลืมมัน |
| `World.SetDefaultData` | การเรียกเดียวกันกับ `null` หรือเส้นว่าง ไฟล์ที่โครงการสร้างไปแล้วไม่ได้ถูกสัมผัส |
| `Prompt.SetWorldRules` / `RegisterCharacterNotes` / `RegisterTurnContext` | โทรศัพท์เดียวกันกับ `null` |
| `Actions.Register` | `Actions.Unregister(modId, name)`. |
| `Actions.QueueForNextReply` | `Actions.ClearQueued(modId, speakerId)` (ทุกเส้นใย) |
| `Diseases.StartOutbreak` / `Diseases.SpreadTo` | `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` — โรคระบาดจบลงแล้ว เหมือนเวลามันหมดแล้ว มันหยุดแพร่ระบาด และการกักตัวมันจบลง ผู้ป่วยคงป่วยจนกว่าจะหายได้ โดย `cureEveryone = true` พระเอกจะหายไปทันที และทหารในตรวจรายวันต่อไป |
| `Diseases.InfectHero` | `Diseases.CureHero(modId, heroId, diseaseId = null)`. |
| `Diseases.InfectParty` | `Diseases.CureParty(modId, partyId, diseaseId = null)` — ทหารและนักโทษที่เจ็บป่วยจะฟื้นฟูในการตรวจสอบรายวันต่อไป ตามวิธีการปกติ |
| `Diseases.SetQuarantine(…, true)` | `Diseases.SetQuarantine(…, false)`. |
| `Hospitals.AddHerbs` **(API 4)** | `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` ด้วยปริมาณเดียวกัน |
| `Hospitals.SetHospitalLevel` **(API 4)** | โทรศัพท์เดียวกันกับระดับเก่า (อ่านก่อน: `Hospitals.GetMedicalLevel(…).HospitalLevel`) |
| `Diseases.StartTreatment` / `StartTroopTreatment` **(API 4)** | `Diseases.StopTreatment` / `StopTroopTreatment`. สมุนไพรและทองคําที่ใช้จ่ายไม่ได้ถูกคืน: ให้คืนด้วยตัวเองด้วย `AddHerbs` และทองคําของฮีโร่เกมหากคุณต้องการ. |
| `Diseases.GiveProtection` **(API 4)** | `Diseases.RemoveProtection(modId, heroId)`. |
| การสมัครงาน `+=` | `-=`. |
| ทุกอย่างพร้อมกัน | `AIInfluenceApi.UnregisterAll(modId)` — ยกเลิกกฎโลก, ผู้ให้บริการข้อความ, การกระทํา, ตารางคิว, ข้อมูลโลก, รูเซลูเซอร์ไอดีและขั้นขั้นขัด (ไม่ใช่การสมัครงาน, และไม่ใช่สิ่งที่ถูกเขียนไว้ในเกม) |

เส้นและการกระทําในฉาก (`Scene.*`) เกิดขึ้นพร้อม ๆ กัน

### ข้อมูลโลกสําหรับการแปลงรวม — `World.SetDefaultData` (API 2)

`WorldDataFile`: `World` (`world.txt`, คําอธิบายโลก, ข้อความเรียบ), `WorldInfo` (`world_info.json`), `WorldSecrets` (`world_secrets.json`), `Religions` (`religion.json`), `CulturalTraditions` (`cultural_traditions.json`), `Archetypes` (`archetypes.json`). นี่คือไฟล์เดียวกัน ที่ผู้อัดเนื้อหาแก้ไข

- ข้อความจะใช้ได้เพียงเมื่อโครงการสร้างไฟล์ ดังนั้นเรียกมันใน `OnSubModuleLoad` แคมเปญที่มีไฟล์ไว้แล้ว ก็เก็บมันไว้ และการแก้ไขของผู้เล่นเองก็ไม่เคยถูกเขียนเกิน
- JSON ต้องมีรูปร่างเดียวกันกับของ AI Influence (ใช้ไฟล์จากโฟลเดอร์การบันทึกของโครงการใด ๆ เป็นตัวอย่าง)
- เมื่อหลายรุ่นให้เอกสารเดียวกัน ข้อความของรุ่นที่ ID ของมันมาก่อนเป็นอักษรชนะ หนังสือพิมพ์บอกว่าข้อความของใครถูกใช้

---

## 🧠 พรอมต์และแคช

ผู้ให้บริการ (Player2, OpenRouter, DeepSeek...) ให้บริการจาก cache ของมัน เริ่มของ AI prompt ที่ตรงกับการขอก่อนหน้านี้. ความแตกต่างใดๆ ก็ทําให้ความแตกต่างเกิดขึ้น นั่นเป็นเหตุผลว่าทําไมข้อความทั้งหมดของ module add-on จะยืนอยู่ที่ที่มันไม่สัมผัส cache:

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

สัญญาณของชาวบ้านทั่วไปถูกสร้างขึ้นในวิธีเดียวกัน

- ทุกอย่างหลังจากขอบเขต (หมายเลขตัวอักษร สถานการณ์ของหมุน การกระทํา) สามารถเปลี่ยนแปลงได้อย่างไรก็ตามและมากเท่าที่คุณต้องการ: ส่วนนั้นเป็นใหม่ทุกหมุนอย่างไรก็ตาม, มันไม่ได้สัมผัส cache
- กติกาโลกคือข้อความโหลด module เพิ่มเติมเดียวในส่วน cache มันเป็นเส้น ไม่ใช่ฟังก์ชัน: ข้อความเปลี่ยนได้เมื่อคุณเรียก `SetWorldRules` ด้วยข้อความที่แตกต่างกันเอง ข้อความเดียวกันอีกครั้ง ไม่ได้เปลี่ยนแปลง กําหนดมันครั้งเดียว (ตอนบรรทุกหรือเริ่มเกม)
- การแก้ไขคําตอบ ความเชื่อมั่น ความรัก ประวัติศาสตร์และเหตุการณ์เกิดขึ้นหลังจากคําตอบของตัวอย่างหรือในหาง พวกเขาไม่สัมผัส cache

เมื่อไม่มีโมดูลเสริมที่บันทึกอะไรแล้ว การสั่ง AI ไม่ได้เปลี่ยนแปลงด้วยตัวละครเดียว

### 1. กติกาโลก `Prompt.SetWorldRules(modId, text)`

- สําหรับทุกคน NPC: นักแสดงและชาวบ้าน, ในการสื่อสาร, ในวงกลม, ในจดหมายและในการพูดนอกจอ. (API 2) AI ที่เขียนเหตุการณ์โลกและคําแถลงการณ์ของผู้ปกครอง ก็ได้พวกเขาด้วย
- ไม่มีขีดความยาว แต่ทุก NPC ได้ข้อความนี้ในทุกคําขอ `null` หรือที่ว่างจะถอดมัน มีหลายรูปแบบ ตามลําดับอัลฟาเบตของ ID

### 2. ความรู้เกี่ยวกับตัวตน ]] `Prompt.RegisterCharacterNotes(modId, who => …)`

- ฟังก์ชันนี้ถูกเรียกทุกครั้งที่ ส่งคําสั่ง AI ให้ใช้กับอะไร NPC ย้อนกลับข้อความหรือ `null`
- `PromptSubject` เป็นตัวตนเท่านั้น `Id` (เกมฮีโร่ ID หรือ `scene_agent_N` สําหรับผู้อยู่อาศัย), `Name`, `IsHero`, `CharacterId`, `CultureId`, `IsFemale`, `IsChild`.
- (API 2) มันยืนอยู่หลังจากประวัติศาสตร์ ก่อนสถานการณ์ของหมุน: ข้อความอาจเป็นอะไรก็ได้และเปลี่ยนทุกหมุน (ในฉบับที่ 1 บทความอยู่ในส่วนที่จดจําของผู้พูด)
- ไม่มีขั้นต่ําความยาว

### 3. สถานการณ์ของหมุนนี้ ]] `Prompt.RegisterTurnContext(modId, turn => …)`

- มันยืนตามประวัติศาสตร์ เปลี่ยนมันไปตามที่คุณต้องการ
- `PromptTurn`: `Speaker` (เช่นที่ระดับต้น) `Kind` (`Conversation` — กับนักพนัน, `Background` — NPCs ในฉากที่ไม่มีนักพนอง, `Remote` — นอกจอบนแผนที่, `Letter` — ตัวอักษร), `InScene`, `PlayerPresent`, `SettlementId`, `ParticipantHeroIds` (นักพนุนคือ `main_hero`).
- ไม่มีขั้นต่ําความยาว

### 4. การกระทําของคุณ — `Actions.Register(modId, new ModAction { … })`

- เนื่องจาก 7.1.0 add-on โมดูลการกระทําเป็นสนาม `mod` ของรูปแบบของหมุน `deeds` หลังจากประวัติศาสตร์: การแสดงและซ่อนการกระทํา (`IsAvailable`) ไม่สัมผัส cache. สาขาจะปรากฏขึ้นเมื่อมีการกระทําอย่างน้อยหนึ่งที่เสนอให้กับการหมุนนี้ NPC การหมุนนี้; แต่ละครั้งถูกพิมพ์บนเส้นของตัวเองกับคุณ `Description`.
- นําเสนอในหน้าต่างการพูดคุยและในวงเวที (ด้วยและโดยไม่มีนักเล่น) ไม่ใช่ในจดหมายหรือการพูดนอกจอ ไม่มีใครจะนํามันออกไป
- ตัวอย่างนี้เลือกการกระทําในรายการ `deeds.mod` เป็น `mod:<Name>` โดยมีปารามีแยกด้วยคอม: `"deeds": {"mod": ["mod:cast_fire,target:lord_1_1"]}`. ชื่อถูกตรงกันอย่างถูกต้อง (ไม่รู้สึกต่อกรณี) ทุกอย่างหลังจากตัวกระยะแรกถึง `Execute` ตามที่เขียนไว้
- `Name` — 2–40 ตัวอักษร: ตัวอักษราเล็กๆ ภาษาลาติน, หลัก, `_` ชื่อที่แบ่งกันโดยทุก mods: ชื่อที่ได้รับโดย mods อีกคนจะไม่ลงทะเบียน
- `Usage` — วิธีการเขียนปารามีเตอร์ (`target:<hero_id>`). `Description` — ในภาษาอังกฤษ ว่ามันทํางานอย่างไร และเมื่อมันเหมาะสม
- `Execute(call)` ใช้เส้นหลักเมื่อเส้นถูกส่ง `ModActionCall`: `Action`, `Raw`, `Parameters` (กุญแจขั้นต่ํา) `Get("target")`, `Line` (เส้นเอง)
- โมเดลสามารถทําความผิดพลาด ️ ตรวจสอบปารามีเตอร์ใน `Execute` การกระทําที่ไม่มีใครลงทะเบียน `mod:` ถูกยกเลิกและบันทึก

### 5. การแก้ไขการกระทําของคําตอบ — `Events.ReplyReceived` (API 2)

คําตอบของตัวอย่างได้มาถึง และการกระทําของมันยังไม่ได้อ่าน ผู้จัดการได้รับ `NpcReply` และสามารถเปลี่ยนรายการ `Commands`: เพิ่มการกระทํา, ยกเลิกการกระทําหนึ่ง (การเวโต้), ปรับ ID หมดอายุ. รายการนี้จะผ่านการตรวจสอบตามปกติของ AI Influence ดังนั้นการกระทําที่ไม่อนุญาตยังถูกยกเลิก

- เรียกครั้งเดียวต่อคําตอบ, สําหรับทุกประเภทการพูด: ช่องทางการพูดคุย, รอบ, คําเขียน, NPC-to- NPC การพูด.
- ไม่ใช่สายหลัก (สายที่ได้รับคําตอบ) เพียงอ่านข้อมูลของคุณเองและแก้ไขรายการ; อย่าเรียกเกม เร็วเข้า
- `NpcReply`: `SpeakerId`, `SpeakerName`, `SpeakerIsHero`, `AddressedId`, `Text` (อ่านเท่านั้น) `Commands` ผู้ช่วย: `Has("accept_marriage")`, `Remove("accept_marriage")`, `ReplaceId("old_id", "new_id")`, `NpcReply.VerbOf(command)`.
- ขนาดสูงสุด 16 คําสั่ง ทุกการแก้ไขถูกบันทึกด้วย `[MOD_API]`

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

### ทําไมไม่ไปไหน

- การเริ่มต้นของโครงการอัตโนมัติ AI, โครงการ, JSON รูปแบบ, กติกาที่แบ่งปัน. นี่คือตัวอักษรแรกสําหรับทุก NPC: การเปลี่ยนแปลงใด ๆ จะตั้งค่าคอชของโครนมท์ AI ทั้งหมดให้ทุกคน นั่นเป็นเหตุผลว่าทําไมกฎของโลกจึงยืนอยู่บนปลายส่วนร่วม
- ส่วนของผู้พูดเอง (ตั๋วเดินทาง, ข้อมูล, ความรู้) การใส่ในนั้น จะเขียนทุกอย่างใหม่จนถึงขอบของการเปลี่ยนแปลงทุกครั้ง นั่นเป็นเหตุผลว่าทําไมการเขียนตัวละครจึงอยู่ข้างหลังประวัติศาสตร์
- ภายในประวัติการสนทนา ประวัติจะเติบโตขึ้นในปลายของมัน และถูกอ่านจากสมุดเก็บเงินเป็นชิ้นส่วน การเขียนในประวัติศาสตร์คือการเพิ่มเติมเท่านั้น (`AddHistoryNote`).
- การอธิบายสนาม `response` และสนามคําตอบ นั่นก็คือส่วนที่แบ่งกันใน cache และการเปลี่ยนรูปแบบคําตอบจะทําลายการพิจารณาของ AI Influence
- สัญญาณการบริการ (การเลือกผู้พูดต่อไป, สรุปความทรงจํา) คาชเล็กและรูปแบบคําตอบที่เข้มแข็ง โมดูลเสริมไม่มีเหตุผลที่จะมี

---

## 🎬 ฉาก ภารกิจ และการสนทนาสด (API 2)

`AIInfluenceApi.Scene` ทํางานในเวทีสด (เมือง, ปราสาท, หมู่บ้าน, การพูดคุยแผนที่) สายหลักเท่านั้น บุคลากร ID: game hero id หรือ `scene_agent_N` การเรียกทุกครั้งกลับ `false` เมื่อไม่สามารถทําได้ (ไม่มีสถานการณ์ ผู้คนไม่ได้อยู่ที่นี่ การต่อสู้กําลังเกิดขึ้น)

| โทร | สิ่งที่มันทํา |
|---|---|
| `Scene.ApproachPlayer(modId, personId, situation)` | คนเดินไปหานักเตะและพูดคุยก่อนเกี่ยวกับ `situation` — สิ่งที่พวกเขามาเพื่อ, บอกพวกเขาเป็นเหตุผลของพวกเขาเอง (ภาษาอังกฤษ). |
| `Scene.StartNpcTalk(modId, personId, otherId, purpose)` | คนไปหาคนอื่น และพวกเขาพูดคุยเกี่ยวกับ `purpose`; นักพนันอาจได้ยิน |
| `Scene.SubmitPlayerLine(modId, text)` | บอกเส้นสําหรับนักเล่นในวงของนักเล่น (เช่นจากการเข้าเสียง) |
| `Scene.SubmitPlayerAct(modId, act)` | การกระทําที่เห็นได้ชัดของนักพนันโดยไม่มีคําในวงของผู้เล่น: `bows deeply`, `winks at her`. |

---

## 🦠 โรค (API 2)

`AIInfluenceApi.Diseases` คือระบบโรคของอารมณ์ปัจจุบัน ระบาดในอําเภอท่าอากาศ พระเอกและทหารที่เจ็บป่วย การกักตัว สายหลักเท่านั้น เมื่อนักพนันปิดระบบโรค (`Features.Diseases == false`), อ่าน return รายการว่างและเขียน return `false`/`null`. ทุกอย่างตามกฎของโครงการเอง: ความคุ้มกัน, การรักษา, การแพร่ระบาด, การตายจากความรุนแรง 3+ (เป็นไปได้จาก 80% ความก้าวหน้า, แน่นอนที่ 100%), ผลต่อเนื่องหลังจากความรุนไพร 4–5. โรงพยาบาล, สมุนไพร, หลักสูตรและความแข็งแรงของผล: ดู "โรงพยาบาล , สมุนไกรและการรักษา (API 4)".

การ อ่าน

| โทร | มันตอบแทนอะไร |
|---|---|
| `Diseases.GetActive()` | โรคที่มีประสิทธิภาพทั้งหมด: ระบาดและระบาดตามฤดูกาล (`DiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity` 1–5, `SettlementId` (`null` สําหรับฤดูกาสาล), `SpreadRate`, `DurationDays`, `DaysLeft`, `Quarantined`). |
| `Diseases.Get(diseaseId)` | โรคหนึ่ง หรือ `null` เมื่อไม่ทราบหรือหายไป |
| `Diseases.GetHeroDiseases(heroId)` | สิ่งที่ฮีโร่เกมป่วยตอนนี้ (`HeroDiseaseInfo`: `DiseaseId`, `Name`, `Severity`, `Progress` 0–100, `Treated`, `InfectedDay`). |
| `Diseases.GetPartyDiseases(partyId)` | ทหารที่ป่วยและนักโทษของกลุ่มทหาร (`PartyDiseaseInfo`: `InfectedTroops`, `Progress`, `Prisoners`). |
| `Diseases.IsQuarantined(settlementId)` | ไม่ว่าสถานที่พักถูกกักตัว (เพราะโรคหรือตามคําสั่ง) |

การเขียน

| โทร | สิ่งที่มันทํา |
|---|---|
| `Diseases.StartOutbreak(modId, new DiseaseDraft { … })` | โรคระบาดใหม่ในหมู่บ้าน จากนั้นมันแพร่กระจายไปยังผู้คน กลุ่มทหาร และสถานที่ใกล้เคียง เช่นอื่นๆ ความต้องการ `Name`, `Description`, `SettlementId`; ส่วนที่เหลือเป็นทางเลือก: `Type`, `Severity`, `DurationDays`, `SpreadRate`, การลงโทษ (`PhysicalSkillPenalty`, `CombatDamageModifier`, `CombatDefenseModifier`, `CombatSpeedModifier`, `MapSpeedModifier`, `MoraleModifier`), `DeathChance`. ค่านิยมถูกจับตามขอบเขต MCM ของผู้เล่น ส่งตัวประชาชนโรคกลับ การแพร่ระบาดไม่ใช่ข่าวสารด้วยตัวตนเอง หากผู้คนควรรู้ โทร `World.ReportLocalNews` หรือ `World.PublishEvent`. |
| `Diseases.SpreadTo(modId, diseaseId, settlementId)` | ส่งโรคไปยังหมู่บ้านอื่น (การระบาดของโรคเดียวกันใหม่ที่สั้นกว่า เมื่อรถยนต์นํามันมา) `null` เมื่อที่นั่นมีโรคแล้ว |
| `Diseases.InfectHero(modId, heroId, diseaseId)` | โรคติดเชื้อฮีโร่ของเกม `false` สําหรับเด็ก นักเล่นฮีโร่ ที่มีมันอยู่แล้ว อาการหายใจจากมันมาก่อน หรือมีภูมิคุ้มกัน |
| `Diseases.InfectParty(modId, partyId, diseaseId, count)` | โรคติดเชื้อถึง `count` ทหารสุขภาพของกลุ่มทหาร |
| `Diseases.CureParty(modId, partyId, diseaseId = null)` | ทหารที่ป่วยและนักโทษของกลุ่มทหารหายไปเมื่อตรวจรายวันต่อไป |
| `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` | การระบาดจะจบลงตอนนี้ เหมือนเวลามันหมดแล้ว `cureEveryone` คนไข้ก็หายไปเหมือนกัน. |
| `Diseases.ChangeProgress(modId, heroId, diseaseId, delta)` | โรคของฮีโร่ของเกมย้ายไปข้างหน้า: ช่วยเหลือลบ, เสริมร้ายแรง ใน 0 พระเอกของเกมจะฟื้นคืนชีพในการตรวจสอบรายวันต่อไปจาก 80 โรคที่รุนแรง 3+ อาจฆ่า, ใน 100 มันทํา. `diseaseId = null` — ทุกโรคของพวกเขา ส่งผลการดําเนินงานใหม่ |
| `Diseases.CureHero(modId, heroId, diseaseId = null)` | รักษาทันที, เป็นการฟื้นฟูธรรมชาติ: ความคุ้มกันต่อโรคนั้น, ผลที่ยาวนานของความรุนแรง 4–5 อยู่. |
| `Diseases.SetQuarantine(modId, settlementId, quarantined, days = 0)` | การกักตัวถิ่นหรือการยกมันขึ้น ใครก็ตามที่เป็นเจ้าของมัน (เช่นคําสั่งของผู้ปกครอง) `days = 0` — จนกว่าจะยก |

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

## 🏥 โรงพยาบาล สมุนไพร และการรักษา (API 4)

`AIInfluenceApi.Hospitals` และการเรียกใหม่ `AIInfluenceApi.Diseases` ครอบคลุมยาของ mod ตั้งแต่ AI Influence 7.0.5. สายหลักเท่านั้น เมื่อระบบโรคปิด, การอ่านจะว่างเปล่าและเขียนกลับ `false`/`null`. สัญลักษณ์: `Features.Hospitals`

วิธีการทํางาน
- โรงพยาบาล ทุกเมืองมีอาคาร "โรงพยาบาล" และปราสาททุกปราสาทมี "อพยาบาล", ระดับ 1–3. ผู้เล่นและไอไอสร้างมัน ในเกมใหม่ เมืองหลวงแห่งราชอาณาจักรทุกคนเริ่มต้นด้วยโรงพยาบาลระดับ 3
- การรักษาที่โรงพยาบาลคือการรักษาด้วยสมุนไพรทั่วไป x1.0 ทุกที่ (ตั้งแต่ 7.1 มันไม่ขึ้นอยู่กับระดับโรงพยาบาทหรือเงินทุน) ไม่มีสมุนไพรทั่วไป ไม่มีการรักษาที่โรงพยาบาล เพียงสมุนไพรที่ซื้อสําหรับหลักสูตร รักษาได้ดีขึ้น: x1.3 น้อย, x1.6 คุ้มค่า, x2.0 น้อย, legendary x2.5.
- ระดับโรงพยาบาลกําหนดหมอ (ยา 30/80/140, คนรักษาหมู่บ้าน 30; อุปกรณ์สะอาดของผู้ว่าราชการและที่พักที่ดีของผู้ป่วยยกเขาขึ้นเป็นบันได, ถึง 200) และกี่สมุนไพรและมันผลิต. กรุงเทพมหานครผลิตสมุนไพรเพิ่มขึ้น 25% และเพียงลําพังผลิตสมองตํานาน (มีโรงพยาบาลระดับ 3)
- การ รักษา ใน โรงพยาบาล รักษา ความ รุนแรง 1–3. ความรุนแรงที่ 4 ต้องการสมุนไพรที่หายากหรือแข็งแรงกว่า ความรุนไพร 5 เป็นพิเศษหรือตํานานเท่านั้น เส้นทางที่อ่อนแอจะช่วยป้องกันโรคเท่านั้น
- ราคาการรักษาที่โรงพยาบาลตามความเจริญของสถานที่เมื่อเทียบกับชนิดอื่น ๆ ของชนิด (x0.7–1.6; หมู่บ้านจ่าย 80% ของเมืองของเขา) และ stok ของสมุนไพรทั่วไป.
- สมุนไพร โรงพยาบาลทําสมุนไพรเป็นหุ้นทุกวัน หมู่บ้านได้รับสมุนไพรทั่วไปหายากและมีค่าจากเมืองของพวกเขา: ทั้งหมดหมู่บ้านของเมืองรวมกันเก็บ 20% ของสมุทรสาครปัจจุบัน, แบ่งเท่าเทียม. หุ้นเสีย 5% ต่อวัน ชาวเมืองและชาวบ้านใช้มัน
- การใช้งาน การเล่นเกมฮีโร่ หรือการป้องกันใช้ 1 แพง ส่วนทหารใช้ 0.2 แพงต่อทหารที่เจ็บป่วย รายการเป็นส่วนแบ่ง: ผักผักผสมผักในขณะที่ครอบคลุมเส้นทาง (0.9 แพง: สี่ทหาร, ไม่ใช่ฮีโร่เกม)
- ใครจ่าย อีไอรักษาทุกโรค และไม่มีใครได้รับการรักษาฟรี: พระเอกเกมจ่าย (ลอร์ดได้รับการช่วยเหลือจากผู้นําเผ่า) คาราวานจากกระเป๋าเป้ของตัวเอง ชาวบ้านผ่านหัวหน้าหมู่บ้านของพวกเขา ทหารโดยเจ้าของหมู่บ้านของมัน
- **อีดีตสมุนไพร**: `herb_common`, `herb_rare`, `herb_valuable`, `herb_exceptional`, `herb_legendary`.

การ อ่าน

| โทร | การคืนเงิน |
|---|---|
| `Hospitals.GetMedicalLevel(settlementId)` | `MedicalLevelInfo`: `MedicalLevel` (เสมอ 1 ตั้งแต่ 7.1: ความไกลของการรักษาที่โรงพยาบาล) `HospitalLevel` 1–3 (0 สําหรับหมู่บ้าน) `HospitalBuildingId` `IsCapital`, `DoctorMedicine` (หมอ, ผู้ว่าการ perk จํานวน) `CareQuality` (เสมอ 1.0 ตั้งแต่ 7.1), `CareShortOfHerbs` (ต่ํากว่า 0.2 สมุนไพรทั่วไป: ไม่มีการรักษาที่โรงแพทย์ที่นี่). |
| `Hospitals.GetHerbs()` | สมุนไพรห้าชนิด (`HerbInfo`) มี `Id`, `Name`, `Strength` 1–5, `TreatmentQuality`, `CuresUpToLevel` 1–3 (ระดับที่รักษาได้ โดย 2 รักษาความรุนแรงระดับ 4 และ 3 รักษากาฬโรคได้), `ImmunityBonus`, `ProtectionDays`, ราคาพื้นฐาน และ `MadeFromHospitalLevel` |
| `Hospitals.GetHerbStock(settlementId)` | สต๊อกของเมือง,ปราสาทหรือหมู่บ้าน (`HerbStockInfo`): `Stock` ในกระบอก, `DailyIncome`, `Normal` (ราคาอยู่ที่ x1 ราคา: 10 วันการผลิตสําหรับเมืองหรือปราสาท; สําหรับหมู่บ้านส่วนของ 20% ของสต๊อกเมืองของเขา) `Limit`, `PriceFactor` (x0.8–x1.75), `ProtectionPrice`. |
| `Diseases.GetProtection(heroId)` | สมุนไพรที่ปกป้องฮีโร่เกมตอนนี้ (`ProtectionInfo`: `HerbId`, `ImmunityBonus`, `DaysLeft`) หรือ `null`. |
| `Diseases.GetHeroEffects(heroId)` | สิ่งที่โรคของฮีโร่ของเกมทั้งหมดจะเอาไปตอนนี้ (`DiseaseEffectsInfo`: ความเสียหาย, กระปุก, ความเร็วในการต่อสู้, ความแม่นยํา, เครื่องคูณความเร็วแผนที่, อารมณ์, ความสามารถทางกายภาพ) โรคแต่ละคนมีอาการที่แข็งแกร่งเท่าที่การปรับปรุงของมัน (ครึ่งใน 0%, ครบใน 100%) |

ข้อมูลที่มีอยู่ได้สนามใหม่
- `DiseaseInfo.RequiredMedicalLevel` และ `DiseaseInfo.Effects` (ความแข็งแรงเต็ม)
- ใน `HeroDiseaseInfo` และ `PartyDiseaseInfo`:
  - `RequiredMedicalLevel`;
  - `EffectStrength` 0.5–1;
  - `Course`: `none`, `curing`, `holding` (มันเพียงป้องกันโรคเท่านั้น) หรือ `aftercare`
  - `CourseDaysLeft`, `CourseHerbId`;
- ในกลุ่มกองทัพเช่นกัน `Treated`

การเขียน

| โทร | สิ่งที่มันทํา |
|---|---|
| `Hospitals.AddHerbs(modId, settlementId, herbId, bundles)` | นําสมุนไพรไปยังสถานที่หนึ่ง (รถยนต์, การค้นหาของนักพยาบาล) ถึง 10000 รายการพร้อมกัน, ขึ้นไปกว่าขั้นต่ําการผลิตถ้าคุณต้องการ. ส่งสินค้าใหม่คืน |
| `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` | ยกสมุนไพรออกไป (การขโมย, ไฟไหม้, การสั่งซื้อ) ไม่เคยต่ํากว่าศูนย์ |
| `Hospitals.SetHospitalLevel(modId, settlementId, level)` | เตรียมโรงพยาบาลหรือโรงพยายาบาลระดับ 1–3 เหมือนว่ามันถูกสร้างขึ้นหรือเสียหาย สถานที่ก่อสร้างถูกรักษาไว้ `false` สําหรับหมู่บ้าน |
| `Diseases.StartTreatment(modId, heroId, diseaseId, settlementId, herbId = null, payerId = null)` | เริ่มต้นการรักษาโรคหนึ่งของฮีโร่เกม ในสถานที่หนึ่ง เหมือนที่โรงพยาบาล `herbId = null` — การรักษาในโรงพยาบาล (สมุนไพรทั่วไป, x1.0), หรือสมุนไพจากสมุนไห์ของมัน; การเรียนการสอนจะใช้พัสดุสมุนไหลของมัน (`false` เมื่อไม่มี). `payerId` จ่ายราคาปกติ (`false` เมื่อขาดทอง) `null` ️ฟรี ยาที่อ่อนแอเกินไปสําหรับโรคจะเก็บมันไว้ได้ `false` ขณะที่การเรียนหรือการดูแลหลังการเรียน |
| `Diseases.StartTroopTreatment(modId, partyId, diseaseId, settlementId, herbId = null, payerId = null, prisoners = false)` | เช่นเดียวกับสําหรับทหาร (หรือนักโทษ) ของกลุ่มทหารที่ป่วย: คอร์สเดียวสําหรับคลื่นที่ไม่รักษาของโรคที่แย่ที่สุด (คลื่นรักษาความก้าวหน้าของพวกเขาเองและไม่เข้าร่วม), 0.2 แพงต่อทหารที่เจ็บ; `false` เมื่อทรัพย์สินไม่ครอบคลุมคลื่นทั้งหมด. |
| `Diseases.StopTreatment(modId, heroId, diseaseId = null)` / `StopTroopTreatment(modId, partyId, diseaseId = null, prisoners = false)` | จบการเรียนและการดูแลหลังการรักษาตอนนี้ (ไม่เพียงแค่ของคุณ) ไม่มีเงินคืน |
| `Diseases.GiveProtection(modId, heroId, herbId, days = 0)` | ป้องกันฮีโร่ของเกมด้วยสมุนไพร, ฟรีและไม่ใช่จากตลาด (ของขวัญ, ยาของโมดของคุณ): โบนัสภูมิคุ้มกันของเขาสําหรับ `days` (0 = ระยะเวลาของสมุนไกรเอง, อัตราสูงสุด 365). แทนการคุ้มครองเก่า |
| `Diseases.RemoveProtection(modId, heroId)` | ทําให้ความคุ้มกันจากสมุนไพรหายไป |

```csharp
// A herbalist's caravan brings rare herbs to Pravend
AIInfluenceApi.Hospitals.AddHerbs("my_mod", "town_V1", "herb_rare", 20);

// A lord with a plague is treated with the legendary herb at his own cost, if the place has it
var plague = AIInfluenceApi.Diseases.GetHeroDiseases("lord_1_1").FirstOrDefault(d => d.Severity >= 5);
if (plague != null)
    AIInfluenceApi.Diseases.StartTreatment("my_mod", "lord_1_1", plague.DiseaseId, "town_V1", "herb_legendary", payerId: "lord_1_1");
```

---

## ⚔️ การต่อสู้และการบัญชาการทหาร (API 6)

ในการต่อสู้ในสนาม (และในการต่อสู้อาวุธภายในหมู่บ้าน) เจ้าหน้าที่บัญชาการทหารของพวกเขาผ่าน AI ′′ การตั้งค่า Battle Tactics AI " `AIInfluenceApi.Battle` ทําให้โมดูลเพิ่มเติมอ่านสนาม ฟังคําสั่ง ให้คําสั่งของตัวเอง และสอนผู้บัญชาการคําสั่งใหม่

ทุกอย่างที่นี่ทํางานได้แค่ภายในการต่อสู้แบบนี้ และเพียงแค่ในเส้นใยหลักเท่านั้น ภายนอกมันอ่าน return `null` หรือรายการว่างและเขียน return `false`. ไม่ว่านักพนันมีระบบติดต่อหรือไม่: `AIInfluenceApi.Features.BattleTactics`

การก่อสร้างมีชื่อเดียวกันทุกที่: `T<team index>F<slot>` เช่น `T1F2` มันยังคงเหมือนเดิมตลอดสงคราม กลุ่มของเกม: `Mission.Current.Teams.First(t => t.TeamIndex == info.TeamIndex).GetFormation((FormationClass)info.FormationIndex)`

### การ อ่าน

| โทร | ส่ง |
|---|---|
| `Battle.Get()` | `BattleInfo`: เวลา, ทีม, แต่ละทีมมีผู้บัญชาการและกองกําลัง |
| `Battle.GetFormation("T1F2")` | การก่อสร้างหนึ่ง |
| `Battle.GetCommanders()` | ใครสั่งใช้ผ่าน AI ตอนนี้ องค์กรใด, แผนสุดท้ายของเขา |
| `Battle.IsActive` | ไม่ว่าการต่อสู้กับบัญชาการ AI กําลังเกิดขึ้นหรือไม่ |

`BattleFormationInfo`: `Kind` (กองทัพราบ, นักดง...), `Men`, `Lost`, `LostLastMinute`, `Morale`, `Tier`, `X`/`Y`, `Bowshot`, `Movement` (ชาร์จ, เดินหน้า, ขยับ, จับ, กลับ, ติดตาม, ยกถอน), `MoveX`/`MoveY`, `TargetId`, `Arrangement`, `CustomOrder`, `HoldingFire`, `Dismounted`, `Combat` (ว่างเปล่า, ร่วมทัพ, ต่ําระดับ, การต่อสู้, การหลบหนี), `CaptainId`, `NearestEnemyId`, `NearestEnemyDistance`, `Word` (ลําดับยืนของนายกัปตันในคําพูด).

`Control` — ผู้ตัดสินใจสําหรับการก่อสร้างตอนนี้: `player`, `ai_commander` (พระเจ้าของเจ้าบ้านผ่าน AI), `ai_captain` (กัปตันของตัวเองผ่าน AI), `native` (เกมที่ต่อสู้ AI), `mod` (ถือโดยการสั่งของโมดูลเพิ่มเติม).

### คําสั่ง

```csharp
// Cavalry T1F3 charges the enemy archers T0F2; for 60 seconds its own commander leaves the order alone.
bool ok = AIInfluenceApi.Battle.GiveOrder("my.mod",
    new BattleOrder { Formation = "T1F3", Movement = "charge", Target = "T0F2" },
    out string refusal, holdSeconds: 60);

// Give the formation back to its commander (or to the game's battle AI when it has none).
AIInfluenceApi.Battle.ReleaseFormation("my.mod", "T1F3");
```

คําเหล่านี้คือคําที่ผู้บัญชาการ AI ใช้: `Movement` `charge` `advance`, `move` (ความต้องการ `X` และ `Y`), `hold`, `fall_back`, `follow`, `retreat`, `auto` (กลับไปที่ AI ในเกมต่อสู้); `Arrangement` — `line`, `shield_wall`, `loose`, `circle`, `square`, `skein`, `column`, `scatter`; `Form` — `deep`, `wide`, `wider`; `Firing` — `fire_at_will`, `hold_fire`; `Mount` — `mount`, `dismount`. แค่สิ่งที่กําหนดจะเปลี่ยนแปลง

- สร้างทีมใดๆ ก็ได้
- `holdSeconds` มันสําคัญสําหรับกองกําลังที่มีผู้บัญชาการ AI หรือ กัปตันของมันเอง เขาทิ้งระเบียบไว้คนเดียวนานขนาดนั้น การก่อสร้างที่ไม่มีคนดูแลการสั่งซื้อ จนกว่าคุณจะปล่อยมัน
- เมื่อคําสั่งไม่ได้ดําเนินการ `GiveOrder` ย้อนกลับ `false` และ `refusal` บอกว่าทําไม (จุดนอกสนาม ไม่มีทางผ่าน การสร้างทําไปแล้ว, โมดูลเพิ่มเติมอื่น ๆ ยกเวโต้).

| โทร | ได้หรือไม่ | รับกลับด้วย |
|---|---|---|
| `GiveOrder(modId, order, out refusal, holdSeconds)` | คําสั่งให้กองกําลัง | `ReleaseFormation` |
| `TellCaptain(modId, formationId, text, from)` | คําสั่งยืนในคําว่า กัปตันดําเนินงานมันเอง จนกระทั่งครั้งต่อไป ต้องมีคณะที่มีนายทหารที่คิด | `ClearWord` |
| `SubmitPlayerCommand(modId, text)` | คําสั่งพูดในนามผู้เล่น เช่น Alt+B | — |
| `RequestDecision(modId, heroId, reason)` | ผู้บัญชาการตัดสินใจตอนนี้ แทนที่จะเป็นครั้งของเขา `reason` คือสิ่งที่เขาได้รับการบอก ("การเสริมกําลังมา") | — |
| `Shout(modId, heroId, text)` | พระเอกเกมบนสนามร้องไห้คําดังนี้ ลงทะเบียนข้อความ ข้อความบนหัวของเขา และเสียงปฏิบัติตามกฎเดียวกัน | — |

### สิ่งที่ผู้บัญชาการได้รับการบอก

| โทร | ที่มันไป | ถอดด้วย |
|---|---|---|
| `SetRules(modId, text)` | กติกาการต่อสู้สําหรับผู้บัญชาการ AI ทั้งหมด (ในภาษาอังกฤษ ไม่มีขั้นต่ําระยะยาว) ตามไฟล์กฎของผู้เล่นเอง | `SetRules(modId, null)` |
| `SetCommanderNote(modId, heroId, text)` | เบอร์สําหรับผู้บัญชาการหรือผู้บัญชากับทหาร (ไม่มีขีดยาว) | `SetCommanderNote(modId, heroId, null)` |

กติกาอยู่ในส่วนที่คงที่ของคําสั่ง AI ของผู้บัญชาการ: เปลี่ยนมันไม่ค่อยมาก ทุกๆการเปลี่ยนแปลงทําให้ผู้บัญชัติอ่านมันใหม่ จดหมายอยู่ในส่วนที่เปลี่ยนและไม่แตกอะไร

### ใครสั่ง

| โทร | ได้หรือไม่ | ยกเลิก |
|---|---|---|
| `SetTeamAiCommand(modId, teamIndex, false)` | ปิดคําสั่ง AI ให้กับทีมงาน: เกมการต่อสู้ AI นําการจัดตั้งของมัน ไม่มีคําขอ | โทรศัพท์เดียวกันกับ `true` |
| `SetHeroAiCommand(modId, heroId, false)` | เหมือนกันสําหรับฮีโร่เกมหนึ่ง ผู้บัญชาการหรือกัปตัน | โทรศัพท์เดียวกันกับ `true` |
| `SetCommander(modId, teamIndex, heroId)` | ชื่อผู้บัญชาการของทีม (ฮีโร่เกมที่อยู่บนสนามในทีมนั้น) | `SetCommander(modId, teamIndex, null)` |

ทั้งหมดนี้ยาวจนจบสงคราม ผู้เล่นไม่ได้รับคําสั่งของตัวเอง

### คําสั่งของคุณเอง

โมดูลเพิ่มเติมสามารถสอนผู้บัญชาการลําดับใหม่ หน่วยการเคลื่อนไหว, รูปแบบการก่อสร้าง หรืออะไรก็ตาม คําสั่งถูกประกอบไว้ข้างๆ คําสั่งในตัว ผู้บัญชาการ AI จะเลือกมันเอง เมื่อเขาเห็นว่าเหมาะสม และรหัสของคุณจะดําเนินการ ผู้เล่นก็สามารถใช้มันได้ด้วยเมื่อเขาสั่งใช้คําพูด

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

| `Kind` | วิธีที่ AI เขียนมัน | สําหรับ |
|---|---|---|
| `Movement` | `"movement": "feigned_retreat"` | วิธีการเคลื่อนไหวหรือต่อสู้; แทนลําดับการเคลื่อนที่ปัจจุบัน |
| `Arrangement` | `"arrangement": "tortoise"` | รูปแบบของการสร้าง |
| `Extra` | `"special": "war_cry"` | สิ่งอื่นๆ ใกล้กับสนามธรรมดา |

- ชื่อ: ตัวอักษรตัวเล็ก, หลักและ `_`, 2 ถึง 40 ตัวอักษาร, ต่างจากคําสั่งในตัวและคําสั่งของโมดูลเพิ่มเติมอื่น ๆ
- `Description` จําเป็นต้อง: ตัวอย่างจะเรียนรู้สิ่งที่สั่งทําและเมื่อมันเหมาะสมจากมันเพียงอย่างเดียว เขียนมันด้วยภาษาอังกฤษ ประโยคหนึ่งหรือสองประโยค
- `Execute` ได้รับ `FormationId`, `TeamIndex`, `FormationIndex`, `CommanderId`, `Argument`, และ `TargetId` และ `X`/ `Y` เมื่อผู้บัญชาการให้พวกเขา
- กลับ `true` เมื่อทหารรับคําสั่ง การปฏิเสธ, ย้อนกลับ `false` และเติม `Refusal`: ผู้บัญชาการ AI บอกเหตุผลและตัดสินใจอีกครั้ง.
- คุณย้ายกองทัพเอง ถ้าการเคลื่อนไหวใช้เวลา, ขับมันจากของคุณ `MissionBehavior`; ในขณะที่ `Movement` คําสั่งกําลังดําเนินการ, รายงานสนามของผู้บัญชาการแสดงให้เห็นการก่อสร้างเป็นการดําเนินงาน "ปลอม_ถอนถอนถอย" และ `BattleFormationInfo.CustomOrder` มีชื่อของมัน. คําสั่งการเคลื่อนไหวต่อไปจะทําให้มันเรียบร้อย
- ยกเลิกคําสั่ง: `UnregisterOrder(modId, name)`

### เหตุการณ์ในสงคราม

สมัครด้วย `AIInfluenceApi.Battle.<Event> += ...` ทุกคนถึงทางสายหลัก

| เหตุการณ์ | เมื่อไหร่ |
|---|---|
| `Started` / `Ended` | การต่อสู้กับบัญชาการ AI เริ่ม / จบ |
| `OrderChecking` | คําสั่งกําลังจะดําเนิน (ของผู้บัญชาการ AI, ผู้เล่นพูดหรือโมดูลเพิ่มเติม) `Cancel = true` หยุดมัน; ผู้บัญชาการได้รับแจ้ง `CancelReason` |
| `OrderGiven` | มีคําสั่งถูกดําเนินงาน `Order` มีแต่สิ่งที่เปลี่ยนแปลงจริงๆ |
| `ShoutChecking` | ผู้บัญชาการกําลังจะร้องไห้ว่า `Text` อาจถูกเปลี่ยน `Cancel = true` ทําให้เขาเงียบ |
| `CommanderShouted` | ผู้บัญชาการร้องไห้ว่า `PlayerNear` — ผู้เล่นได้ยินหรือไม่ |
| `CommanderChanged` | ผู้บัญชาการของทีมเปลี่ยน |
| `WordGiven` | กัปตันได้รับคําสั่งยืนด้วยคําพูด (โดยผู้เล่น, ผู้บัญชาการ AI หรือโมดูลเพิ่มเติม) |
| `PlayerCommanded` | ผู้เล่นให้คําสั่งด้วยคําพูด (ก่อนที่ AI เปลี่ยนมันเป็นคําสั่ง) |

```csharp
// The king forbade retreat: nobody leaves the field.
AIInfluenceApi.Battle.OrderChecking += info =>
{
    if (info.Order.Movement == "retreat") { info.Cancel = true; info.CancelReason = "the king forbade retreat"; }
};
```

## 👶 การเกิดและความเป็นพ่อแม่ (API 6)

ส่วน `AIInfluenceApi.Family` สายหลักเท่านั้น นักพนันมี `main_hero` ใน IDs

วิธีการ AI Influence รักษามัน. ข้อมูลของเกมนั้นคือสิ่งที่คนรู้ ความจริงถูกเก็บแยกกันและบอกกับแม่คนเดียว

- ลูกของผู้หญิงที่แต่งงานกับผู้ชายคนอื่น สามีของเธอถูกเขียนเป็นพ่อ เด็กอยู่ในเผ่าของพวกเขา แค่แม่เท่านั้นที่รู้จักพ่อจริง
- ผู้หญิงที่ยังไม่ได้แต่งงาน (ที่มีลูกหลาน) เด็กไม่มีพ่อในข้อมูลของเกมและอยู่ในลูกหลานของแม่ พ่อจะปรากฏขึ้นเมื่อเขาได้รับชื่อ: จากคําพูดของแม่และความยินยอมของผู้ชาย, โดยการให้ลูกของเขา, หรือโดยการแต่งงานกับแม่
- ใครอาจเป็นพ่อ โมดเก็บบันทึกความใกล้ชิด ผู้ชายที่นอนกับผู้หญิงภายใน `ConceptionWindowDays` การตั้งครรภ์ได้ยินการเกิดเป็นคนที่ใกล้ชิดกับเธอและรู้ว่าเด็กอาจเป็นของเขา เพียงคนดังกล่าว (หรือพ่อจริง) จะถูกตั้งชื่อด้วยตัวอย่าง NPC ของตนเอง
- เด็กตายในเกมเพียงเมื่อเกิดตาย ไม่มีฮีโร่ในเกม พ่อของการเกิดเช่นนั้นสามารถเรียกชื่อได้เช่นกัน ขณะที่บันทึกของมันมีอายุ (21 วัน)

### การ อ่าน

| โทร | การคืนเงิน |
|---|---|
| `Family.GetParentage(childId)` | `ParentageInfo`: `MotherId`, `FatherId` (พ่อคนรู้; `null` — ไม่มีชื่อ), `RealFatherId` (พ่อมีชื่อเพียงแม่เท่านั้น, เมื่อแตกต่างกัน), `MaybeFatherIds` (ใครอาจมีชื่อ), `ClanId`, `IsAlive`, `IsMinor` |
| `Family.GetRecentBirths()` | การเกิดของ 21 วันที่ผ่านมาและข่าว "พ่อได้รับชื่อ" (`IsNaming`), ล่าสุดแรก: `BirthInfo` กับ `MotherId`, `FatherId`, `RealFatherId`, `MaybeFatherIds`, `ChildIds`, `Stillborn`, `DaysAgo`, `SettlementId` |
| `Family.GetChildrenWithoutFather(motherId)` | ลูกที่อยู่ของแม่ที่ไม่มีพ่อชื่อ |
| `Family.GetIntimacies(womanId)` | หนังสือพิมพ์ "ใครนอนกับผู้หญิงคนนี้และเมื่อ" (`IntimacyRecord`: `ManId`, `DaysAgo`); จัดไว้ประมาณช่วงเวลาการตั้งครรภ์ |
| `Family.ConceptionWindowDays` | กี่วันจากการตั้งครรภ์ ผู้ชายอาจคิดว่าเด็กเป็นของเขา (3 กับการตั้งครครรภณาการปกติ 36 วัน) |

### การเขียน

| โทร | สิ่งที่มันทํา | รับมันคืน |
|---|---|---|
| `Family.NoteIntimacy(modId, womanId, manId, daysAgo = 0)` | เขียนความใกล้ชิดในหนังสือพิมพ์: สําหรับโมดูลเพิ่มเติมที่มีความใกล้ชิงของตัวเอง (ระหว่างสอง NPCs, เช่น) ไม่เริ่มตั้งครรภ์ | `Family.ForgetIntimacy(modId, womanId, manId)` — ส่งข้อมูลจํานวนการลบ |
| `Family.NameFather(modId, childId, manId)` | ชื่อชายเป็นพ่อก่อนหน้าคน เขาถูกเขียนเป็นพ่อในเกม เด็กอยู่ตรงที่เขาอยู่ โมดูลเพิ่มเติมอาจมีชื่อของผู้ชายผู้ใหญ่ที่อยู่รอด หากเขาไม่ใช่พ่อจริง คนจริงจะอยู่กับแม่ `false` เมื่อพ่อมีชื่อแล้ว | `Family.UnnameFather(modId, childId)` |
| `Family.UnnameFather(modId, childId)` | พ่อของคนนั้น ไม่ทราบกันอีกแล้ว คนที่เขียนไว้อยู่เหมือนพ่อที่แท้จริง ผู้ที่รู้จักกับแม่ `false` สําหรับลูกของสามีของแม่ | `Family.NameFather` |
| `Family.SetRealFather(modId, childId, manId)` | เตรียมให้พ่อมีแต่แม่รู้ ไม่เปลี่ยนอะไรในสิ่งที่คนรู้ | โทรศัพท์เดียวกันกับ `null` |
| `Family.AddMaybeFather(modId, childId, manId)` | เพิ่มเติมชายกับคนที่อาจเรียกว่าพ่อของเด็กที่ไม่มี | `Family.RemoveMaybeFather(modId, childId, manId)` |
| `Family.HandOver(modId, childId, toParentId)` | ขยับเด็กน้อยไปในคันของผู้ปกครองคนอื่นด้วยกฎเดียวกับที่พูด: พวกเขาคือแม่และพ่อของเขา, ไม่แต่งงานกัน, เด็กอยู่ในคันผู้ให้. กำหนดชื่อบิดาด้วยวิธีนี้หากยังไม่ได้ระบุบิดา | ส่งให้ทางอื่น |

### เหตุการณ์

สมัครด้วย `AIInfluenceApi.Family.Events.<Event> += ...`

| เหตุการณ์ | เมื่อไหร่ |
|---|---|
| `PaternityDeciding` (`BirthDecision`) | เกมนี้เพิ่งจะกําเนิดลูก (หรือลูกตาย) และโหมดยังไม่ได้เปลี่ยนแปลงอะไรเลย `Handling` จัดสิ่งที่mod กําลังจะทํา: `Vanilla`, `HusbandAsFather` หรือ `MotherAlone`. เซต `Vanilla` เพื่อเก็บพ่อและเผ่าพันธุ์ตามที่เกมตัดสินใจ ข่าวแห่งการเกิดนั้นถูกบันทึกไว้ในแต่ละทาง |
| `ChildBorn` (`BirthInfo`) | การเกิดถูกบันทึกไว้ว่า ผู้คนคิดว่าพ่อเป็นใคร เขาเป็นใครจริงๆ ใครอาจคิดว่าเด็กเป็นพ่อของเขา |
| `FatherNamed` (`FatherNamedInfo`) | พ่อคนหนึ่งถูกตั้งชื่อไว้ในหน้าคน `By`: `Word` (คําพูดของแม่และความยินยอมของชาย) `HandOver`, `Marriage`, `Mod`. สําหรับเด็กที่เกิดตาย `ChildId` คือ `null` และ `Stillborn` คือ `true` |
| `ChildHandedOver` (`ChildHandOverInfo`) | เด็กที่ย้ายไปอยู่กับผู้ปกครองคนอื่น: `FromId`, `ToId`, `FatherNamed` |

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

## 🌍 การกระทำของ AI ในโลกเกม (API 8)

ภาค `AIInfluenceApi.Embodiment` สายหลักเท่านั้น นักพนันมี `main_hero` ใน IDs

> รุ่นแรก ระบบใหม่ (AI Influence 8.0) และจะเปลี่ยน ไม่ต้องตั้งรหัสชื่อความสามารถและสนามของพวกเขา `Embodiment.GetCapabilities()`.

วิธีการทํางานใน AI Influence ข้อความของการค้นหา, เหตุการณ์โลกหรือคําแถลงของผู้ปกครองถูกอ่านโดยการขอ AI ที่แยกแยกที่ตัดสินใจสิ่งที่มันปรากฏในเกม. ผลคือฉากละเอียด ′′ รายการเดียวสําหรับบทความเดียว

- สัตว์ (`Beings`) — ใครและสิ่งที่บทความพูดถึง ไม่ว่าจะเป็นตัวจริงจากเกมส์ (ฮีโร่เกมส์, คลาน, อาณาจักร, ตําบล, ที่ซ่อนตัว, กลุ่มทัพ) หรือที่ทําจากคําอธิบาย: กลุ่มทหารบนแผนที่, สิ่งในสถานการณ์, คน, ผู้อยู่อาศัยที่ระบุในสถานการณ์
- กิจกรรม (`Runs`, ชั้น `does`) — สิ่งที่สิ่งมีชีวิตทํา: เดินทาง, ทหารเรือ, ส่งสินค้า, รวมทัพ.
- นาฬิกา (`Runs`, ชั้น `watch`) — สิ่งที่เกมต้องสังเกต: กลุ่มทหารถูกทําลาย, สิ่งหนึ่งถูกเก็บ, สินค้าถูกขาย, นักโทษอิสระ. นาฬิกาที่เกิดขึ้นคือ "ขั้นตอนถูกทํา"
- ความจริง (`Facts`) — สิ่งที่เกิดขึ้นแล้ว, เส้นที่เขียนโดยรหัส. เหตุการณ์และคําพูดในอนาคตถูกเขียนจากพวกเขา และตัวละครพูดจากพวกเขา

ภาพยนตร์ที่วางแผนอยู่ระหว่างที่บางอย่างอยู่ในนั้น กําลังเกิดขึ้น แล้วมันจะล่มสลายลง ลอร์ดจริงกลับไปที่ธุรกิจของพวกเขาเอง ทําให้กลุ่มทหารเข้าร่วมกองทัพ ความเป็นจริงจะอยู่ในบันทึก

สิ่งที่ระบบนี้ไม่เคยทํา ครับ และฉากฉากของคุณก็ไม่ทําเช่นกัน มันไม่ประกาศสงครามหรือสันติภาพ ไม่เปลี่ยนแปลงความเจริญรุ่งเรือง ของสถานที่ตั้ง อาหารหรือความจงรักภักดี และไม่ตัดสินผลของการต่อสู้ ผลได้จากเกมเท่านั้น

ไม่ว่าระบบจะทํางานหรือไม่: `Features.WorldActions` (กิจกรรมโลก, คําแถลงและฉากละครของโมดูลเสริม) และ `Features.AdvancedQuests` (การสอบ)

### การ อ่าน

| โทร | การคืนเงิน |
|---|---|
| `Embodiment.GetActive()` | เฉพาะสถานการณ์ที่อยู่ในระหว่างการดําเนินงาน หรือเสร็จสิ้น (`StagingInfo`) |
| `Embodiment.GetAll()` | บทบันทึกทั้งหมด, คนเสร็จด้วย: ความจริงของพวกเขาถูกรักษา |
| `Embodiment.Get(stagingId)` | สนารภาพหนึ่งที่เรียงตาม id (`stage_12`), สร้างแล้วหรือไม่ |
| `Embodiment.GetBySource(source)` | ฉากที่ยังทำงานจากแหล่งเดียวกัน ได้แก่ `quest:<quest id>`, `event:<event id>` หรือ `mod:<modId>:<key>` ของม็อดคุณ แหล่งหนึ่งอาจมีหลายแหล่ง: การค้นหาถูกอ่านอีกครั้งในแต่ละการอัพเดทของมัน |
| `Embodiment.GetOwn(modId, key = null)` | ภาพฉากในระยะที่ทํางานของโมดูลเพิ่มของคุณ; ด้วยกุญแจ — เพียงคนที่อยู่ภายใต้มัน |
| `Embodiment.GetFor(gameId)` | สถานการณ์ที่จัดขึ้นอย่างมีประสิทธิภาพ โดยฮีโร่เกมนี้, กลุ่มทัพ, ตําบล, คลานหรืออาณาจักรจะเข้าร่วม |
| `Embodiment.IsCreatedParty(partyId)` | กลุ่มกองทัพนั้นถูกสร้างขึ้นโดยฉากฉาก และยังคงเกี่ยวกับธุรกิจของมัน |
| `Embodiment.IsLedParty(partyId)` | กลุ่มทหาร (ของลอร์ดจริงหรือที่สร้างขึ้น) ถูกนําโดยฉากที่วางแผนในขณะนี้: คําสั่งของมันไม่ใช่ของตัวเอง ปล่อยไอไอไว้ก่อน หรือยกเลิกฉากที่วางแผนก่อน |
| `Embodiment.GetCapabilities()` | ทุกอย่างที่เครื่องยนต์สามารถทํางาน (`does`) และสังเกต (`watch`), โดยมีสนามและความหมาย |
| `Embodiment.SourceOf(modId, key = null)` | แหล่งฉากที่วางแผนของคุณ: `mod:<modId>` หรือ `mod:<modId>:<key>` |

`StagingInfo`: `Id`, `Source`, `SourceKind` (`quest`, `event`, `statement`, `mod`), `SourceId` (ไอดีของการค้นหาหรือเหตุการณ์; หลักของโมดูลเสริม), `ModId`, `Key`, `AuthorId`, `What`, `Words` (บทความเอง), `Beings`, `Runs`, `Facts`, `CreatedDay`, `Closing`, `Done`, `Description` (ฉากละครในเส้นภาษาอังกฤษเดียว — วิธีการเล่าเหตุการณ์, คําแถลงและตัวละครเกี่ยวกับมัน). มันคือภาพรวดเร็ว มันไม่ได้เปลี่ยนแปลงหลังจากที่คุณได้รับมัน

`StagedBeingInfo`: `Ref` (ชื่อสั้นภายในฉากบันทึก), `Kind` (`StagedBeingKinds`), `GameId` (ไอดีในเกม; คอมมาแยกสําหรับสายพันธุ์ที่มีหลายกลุ่มทัพ; `null` สําหรับสิ่งหนึ่งและสําหรับผู้อยู่อาศัย), `Created` (ทําโดยฉากบันเทิง, หรือจริง), `Name`, `Count`, `SettlementId` และ `Inside` (ที่สิ่งหนึ่งอยู่หรือผู้อยู่อิสัยยืน), `GoodsItemId` (ของเกมของสิ่งหนึ่งกลายเป็นในมือของผู้เล่น), `Gone`

`StagedRunInfo`: `Layer` (`does` / `watch`), `Name` (ความสามารถ), `Who` (ของตัวตน `Ref`), `Label` (ตราของนาฬิกา), `State` (`waiting`, `running`, `done`, `failed`), `FailReason`, `Fields` (สนามการบันทึกเป็นข้อความ), `Target` และ `Progress` (นาฬิกะ: มันรอกี่หน่วยและกี่ชิ้นของสิ่งหนึ่ง, เหรียญเหรียญ, ผู้ชาย; 1 สําหรับนาฬิกาสังกัด)

### การปฏิเสธและยกเลิก

| โทร | สิ่งที่มันทํา |
|---|---|
| `Embodiment.Events.Checking` (`StagingCheck`) | ภาพยนตร์ที่จัดขึ้นในระยะทางกําลังจะถูกยอมรับ ครับ ครับ หมวดหมู่ของโหมดหรือโหมดเพิ่มเติม ไม่มีอะไรที่ทํามาเลย `check.Refuse("reason")` หยุดมันทั้งหมด: การค้นหา, เหตุการณ์หรือคําพูดยังคงเป็นคําเรียบง่าย |
| `Embodiment.Cancel(modId, stagingId)` | ทําให้เวทีที่วางแผนหมด การกระทําหยุด เจ้าหน้าที่กลับไปที่ธุรกิจของตัวเอง ทําให้กลุ่มทหารเดินกลับบ้าน สิ่งต่างๆถูกถอด ข้อมูลที่บันทึกไว้อยู่ การค้นหาหรือเหตุการณ์ที่ฉากฉากที่คุณยกเลิกจะดําเนินต่อไปเป็นข้อความเรียบ |
| `Embodiment.CancelOwn(modId, key = null)` | ลดรูปแบบของโมดูลเพิ่มเติมของคุณ |

### ฉากฉากของคุณเอง

ทางเข้าสองทาง ทั้งสองทํางานในขณะที่การตั้งค่า "AI Acts in the World" เปิด; หากปิดมันในภายหลัง, ฉากที่วางแผนจะจบลงเหมือนอื่น ๆ

สร้างพร้อม ไม่มี AI — `Embodiment.Stage(modId, draft)` คุณชื่อว่ามีใคร มีอะไร ทําอะไร และต้องระวังอะไร เครื่องยนต์ตรวจสอบร่างงานในแบบที่มันตรวจสอบฉากฉากของ AI: มันค้นหาสิ่งที่เป็นจริง, ทําส่วนที่เหลือ, และทิ้งสิ่งที่มันไม่สามารถทํางาน, ด้วยเหตุผล กลับ `StagingResult`: `Id` และ `Accepted`, `Problems` (สิ่งที่ถูกทิ้งและทําไม; ภาพฉากที่วางแผนสามารถยอมรับเป็นส่วนหนึ่ง) `Pending` (ร่างนี้มีบุคคลใหม่, ตัวละครของ AI เขียนก่อน — ผลปรากฏว่า `Accepted` หรือ `NotStaged`).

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

กติกาของร่าง:

- `Real` เป็นตัวจริงของเกมส์ ไม่มีอะไรอื่นที่จําเป็นแล้ว โดยไม่มี `Real` เครื่องยนต์ทํามัน: `party`, `thing`, `person`, `resident`. การตั้งตกลง บุคลากร และอาณาจักรไม่สามารถทําได้
- คําใน `Looks` `Goods`, `Carries` เป็นภาษาอังกฤษเรียบง่าย: เครื่องค้นหาพวกเขาในคาตาล็อกของเกม (กองทัพ, รูปแบบของสิ่งหนึ่ง, สินค้า) คําที่บอกมากที่สุดก่อน
- กลุ่มทหารของฝ่ายที่มีเจ้าของตัวเอง (`Of` เป็นรุ่น ID) ถูกดําเนินการโดยเจ้าของอิสระจริง; กลุ่มทัพใหม่ถูกยกขึ้นเพียงเมื่อไม่มี.
- สิ่งหนึ่งที่เรียกว่าวัดของสินค้า (`Goods`) จะกลายเป็นของเกมในมือของผู้เล่น. สถานที่จริงถูกใช้เมื่อที่เกิดเหตุมีแล้ว
- `Commands = true` (ความต้องการ `AuthorId`): ผู้เขียนให้คําสั่งแก่ประชาชนของเขาเอง เช่นผู้ปกครองในประกาศ แค่คนของเขาเท่านั้นที่สามารถเคลื่อนไหวได้
- ชื่อของความสามารถและสนามมาจาก `GetCapabilities()` สาขาที่ตั้งชื่อสิ่งมีชีวิตได้ `Ref` ของร่างเดียวกันหรือตัวประจําตัวจริง เอกสารใด ๆ ก็สามารถนําไป `days` (มันจบลงหลังจากนั้น) และ `until` (ตราของนาฬิกา: มันจบลงเมื่อมันเกิดขึ้น) `whom` มีชื่อ `caravans`, `villagers`, `bandits`, `lords`, `main_hero`, ชื่อเผ่าหรืออาณาจักร หรือชื่อ `Ref`.
- เหตุการณ์ในโลก คําแถลง และผู้ที่เข้าร่วมรู้เรื่องฉากฉากของคุณ: พวกเขาอ่าน `What` `Words` และความจริง

จากข้อความ, ผ่าน AI — `Embodiment.StageText(modId, key, text, authorId = null, what = null, commands = false, knownIds = null)`. ข้อความในภาษาใดๆ ก็เหมือนกับเหตุการณ์ในโลก AI ตัดสินใจว่าอะไรจะปรากฏในเกม ราคาการขอครั้งเดียว (สองครั้งเมื่อข้อความมีชื่อที่ไม่อยู่ใน `knownIds`) `true` — ข้อความถูกนําไปใช้; วิธีที่มันจบมาคือ `Accepted` หรือ `NotStaged` กับแหล่งของคุณ.

```csharp
AIInfluenceApi.Embodiment.StageText("my_mod", "rumour_17",
    "They say a gang has turned up near Savent and robs the grain carts.",
    what: "A rumour spread by the mod My Mod", knownIds: new[] { "village_V3_2" });
```

ความจริงของตัวเอง ]] `Embodiment.AddFact(modId, stagingId, text)`: เส้นเดียวเกี่ยวกับสิ่งที่เกิดขึ้นจริงๆ ตัวละครในอนาคตพูดจากความจริงและเหตุการณ์ถูกเขียนจากพวกเขา ดังนั้นอย่าวางแผนหรือคาดเดาในนั้น เอามันกลับไปด้วย `Embodiment.RemoveFact(modId, stagingId, text)`

| รวม | วิธีการที่จะนํามันกลับ |
|---|---|
| `Embodiment.Stage`, `Embodiment.StageText` | `Embodiment.Cancel(modId, stagingId)` หรือ `Embodiment.CancelOwn(modId, key)` |
| `Embodiment.AddFact` | `Embodiment.RemoveFact(modId, stagingId, text)` |

### เหตุการณ์

สมัคร: `AIInfluenceApi.Embodiment.Events.<Event> += ...`

| เหตุการณ์ | เมื่อไหร่ |
|---|---|
| `Checking` (`StagingCheck`) | ก่อนที่จะยอมรับฉากในระยะละเอียด มันสามารถปฏิเสธได้ (ดูด้านบน) `Staging.Id` ยังเป็น `null` ตัวประจําตัวของสิ่งมีชีวิตที่ต้องทํา ยังไม่ทราบ |
| `Accepted` (`StagingInfo`) | ภาพยนตร์ที่ถูกยอมรับเป็นฉาก: สัตว์ของมันมี, กิจกรรมของมันมีแถว, นาฬิกาของมันตั้ง |
| `NotStaged` (`StagingRefusal`) | มีข้อความถูกอ่านและไม่มีอะไรเกิดขึ้น ไม่มีอะไรที่จะจัดขึ้น เครื่องยนต์ได้ทิ้งมันทั้งหมด โมดูลเพิ่มเติมปฏิเสธมัน หรือการขอ AI ล้มเหลว `Reasons` เป็นภาษาอังกฤษ (อาจว่างเปล่า) |
| `FactRecorded` (`StagingFactInfo`) | มีข้อเท็จจริงที่บันทึกไว้ว่า มีบางอย่างเกิดขึ้นจริงในเกม |
| `RunEnded` (`StagingRunEvent`) | การบันทึกจบลง: นาฬิกาเกิดขึ้นจริงหรือการกระทําถูกดําเนิน (`done`), หรือมันล้มเหลว (`failed`, เหตุผลอยู่ใน `FailReason`). การรายงานรายงานที่ตัดขั้นตอนตอนตอนสุดท้ายของฉากละครไม่ได้รายงานรายละเอียด — `Closed` มาแทน |
| `Closed` (`StagingInfo`) | สนิทรรศนะที่วางแผนเริ่มลมลง: ด้วยตนเอง, กับการสิ้นสุดของการค้นหาหรือเหตุการณ์, โดยการตั้งค่า, หรือผ่าน `Cancel` |
| `Noticed` (`WorldNotice`) | เกมนี้รายงานอะไรบางอย่าง ครับ ไม่ว่าจะเป็นฉากที่วางแผน |

`WorldNotice` คือการกระแสของรายงานของเกมส์ที่นาฬิกาทํางานจาก, รวมกันในสถานที่เดียว: `Kind` (`WorldNoticeKinds`), `HeroId`, `PartyId`, `SettlementId`, `ItemId`, `Amount`, `What`, `Text`.

| `Kind` | เกิดอะไรขึ้น |
|---|---|
| `sold`, `bought` | ผู้เล่นขายหรือซื้อสินค้าในตลาดการเจรจา (`ItemId`, `Amount`, `SettlementId`) |
| `given`, `received` | นักพนันได้มอบหรือได้รับทอง (`ItemId` = `null`) หรือสินค้า: พระเอกเกม, กลุ่มทัพ, บัญชากร, ผู้อยู่อาศัย |
| `prisoners_handed`, `recruited` | นักพนันส่งตัวนักโทษหรือคนรับสมัครในหมู่บ้าน (`Amount`) |
| `tournament_won`, `entered` | นักเตะชนะการแข่งขัน |
| `captured`, `freed`, `died` | พระเอกของเกมถูกจับเป็นนักโทษ, เป็นอิสระอีกครั้ง (วิธีการ — ใน `Text`), เสียชีวิต |
| `built`, `cleared` | อาคารถูกเสร็จในเมือง (`What`); ที่หลบภัยของคนนอกกฎหมายถูกทําความสะอาด |
| `talked`, `settled` | นักพนันพูดกับผู้อยู่อาศัยที่กําหนดไว้สําหรับเรื่องหนึ่ง มีใครสักคนทําสิ่งที่เรื่องหนึ่งขอให้พวกเขา |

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

## 🔔 เหตุการณ์

แฮนเลอร์ทํางานบนสายหลัก (ยกเว้น `ReplyReceived` และ `DiplomacyChecking` ดูด้านล่าง) การยกเว้นในมือหนึ่ง ไม่ได้มีผลกระทบต่ออื่น ๆ หรือการย้าย (มันถูกบันทึก, ครั้งแรก 3 ครั้ง).

| เหตุการณ์ | เมื่อไหร่ |
|---|---|
| `Events.NpcSpoke` (`NpcLine`) | สาย NPC ส่งออก: ติดหน้าต่างการโต้ตอบหรือวงกลมฉาก (รวมถึง NPCs การพูดคุยระหว่างกัน) |
| `Events.PlayerSpoke` (`PlayerLine`) | นักพนันพูดอะไรกับ NPCs ในหน้าต่างหรือในวง |
| `Events.WorldEventAdded` (`WorldEventInfo`) | มีเหตุการณ์โลกเพิ่มขึ้น (โดยโมดหรือโมดูลเพิ่มเติม) |
| `Events.ReplyReceived` (`NpcReply`) **(API 2)** | ตอบของตัวอย่างได้มาถึง การกระทําของมันยังไม่ได้อ่าน ไม่ใช่สายหลัก |
| `Events.NpcLineApplied` (`NpcLine`) **(API 2)** | การใช้ผลงานของเส้น: ความสัมพันธ์, การโอน, การตัดสินใจ, การกระทําในโหลดและการเพิ่มเติม |
| `Events.IntimacyHappened` (`IntimacyInfo`) **(API 2)** | การปฏิสัมพันธ์ของนักพนันที่ใกล้ชิดกับ NPC เกิดขึ้น; การตั้งครรภ์ได้ตัดสินใจไปแล้ว (การเขียนโรแมนซ์). สอง NPCs รวมกันไม่ยก ลงหนังสือพิมพ์ของคุณด้วย `Family.NoteIntimacy` ในหน้าต่างการโต้ตอบ มันเกิดขึ้นหลังจากการกระทําของโหลด add-on ของเส้น และก่อน `NpcLineApplied`. |
| `Events.MarriageHappened` (`MarriageInfo`) **(API 2)** | AI Influence แต่งงานกับฮีโร่สองคน |
| `Events.RequestStarted` / `Events.RequestFinished` (`AiRequestInfo`) **(API 2)** | การขอข้อความที่ AI ได้ถูกส่ง / จบ: เส้นพูด, เหตุการณ์โลก, คําแถลง, คําจดหมาย, คําตัดสินและอื่นๆ |
| `Events.HeroDied` (`DeathInfo`) **(API 2)** | หัวหอกเกมตาย |
| `Events.BecameHero` (`PromotionInfo`) **(API 2)** | ผู้อยู่อาศัยหรือทหารกลายเป็นฮีโร่ของเกม: ID ของพวกเขาเปลี่ยนจาก `scene_agent_N` เป็นฮีโร้ของเกม |
| `Events.StatementMade` (`KingdomStatementInfo`) **(API 2)** | ผู้ปกครองได้ออกประกาศสาธารณะ |
| `Events.DiplomacyChecking` (`DiplomacyActionInfo`) **(API 2)** | AI ของผู้ปกครองกําลังจะดําเนินการทางการทูต; ตั้ง `Cancel = true` เพื่อหยุดมัน. อาจไม่เป็นเรื่องหลักเลย เลือกจากข้อมูลของคุณเอง |
| `Events.DiplomacyTaken` (`DiplomacyActionInfo`) **(API 2)** | AI ของผู้ปกครองได้ดําเนินการทางการทูต |
| `Events.LawsChanged` (`LawChangeInfo`) **(API 2)** | AI ของผู้ปกครองเปลี่ยนกฎของอาณาจักร |
| `Events.LetterDelivered` (`LetterInfo`) **(API 2)** | จดหมายจาก NPC ได้ถึงนักเตะ |
| `Events.DiseaseAppeared` (`DiseaseInfo`) **(API 2)** | โรคปรากฏ `Origin`: `event` (ระบาดจากเหตุการณ์โลก) `seasonal`, `spread` (ถูกนําไปยังสถานที่ใหม่) `mod`. |
| `Events.HeroFellIll` / `Events.HeroRecovered` (`HeroDiseaseChange`) **(API 2)** | พระเอกเกมตกป่วย / กลับคืนดี การตายจากโรคเกิดขึ้น `HeroDied` กับ `Kind = "Disease"` |
| `Events.QuarantineChanged` (`QuarantineInfo`) **(API 2)** | การกักตัวถูกกําหนด, ยกเลิกหรือหมด (`Quarantined`, `EndDay`). |
| `Events.HerbsBought` (`HerbPurchaseInfo`) **(API 4)** | ใครบางคนซื้อสมุนไพร: นักพนันหรือฮีโร่เกม AI, ลอร์ด, คนสําคัญหรือหัวหน้าสําหรับชาวบ้านของเขา (`ByAi`), เพื่อการปกป้องหรือหลักสูตร (`Purpose`: `protection`/`treatment`), ที่, อะไร, จํานวนจํานวนของ (กลมสําหรับทหาร) และจํานวนมาก, ใครได้รับการรักษา (`PatientId`). คาราวานที่จ่ายเงินจากกระเป๋าเป๋าของเขา จะไม่ยกมันขึ้นมา |
| `Events.TreatmentStarted` (`TreatmentStartInfo`) **(API 4)** | การเริ่มต้นหลักสูตร: ทหารของฮีโร่เกมหรือกลุ่มกองทัพ / นักโทษ, ที่, การดูแลหรือสมุนไพร, การรักษาหรือเพียงถือ (`HoldsOnly`), วัน, ราคา, ใครเริ่มต้นมัน (`Origin`: `player`, `ai`, `mod`). |
| `Events.HospitalLevelChanged` (`HospitalLevelInfo`) **(API 4)** | โรงพยาบาลหรือโรงพยาบาลเปลี่ยนระดับของมัน: สร้างขึ้น, เสียหายในการล้อม, ตกแต่งโดยคนใหม่ |
| `Events.HerbsRanOut` (`HerbShortageInfo`) **(API 4)** | สถานที่ที่กินสมุนไพร: เหลือไม่ถึง 0.2 แพง, แม้แต่เส้นทางของทหาร สําหรับสมุนไพรทั่วไป (`Strength` 1) ไม่มีการรักษาที่โรงพยาบาล จนกว่าจะมาใหม่ |

`NpcLine`: `SpeakerId` (เกมฮีโร่ ID; สําหรับผู้อยู่อาศัย — `scene_agent_N`), `SpeakerName`, `SpeakerIsHero`, `Text`, `AddressedId`, `ListenerHeroIds`, `Place` (`DialogueWindow` / `SceneCircle`), `PlayerPresent`, `SettlementId`, `Actions` (การกระทําที่ได้รับการยอมรับของเส้นเป็นคําสั่ง, เช่น `attack:main_hero`, `mod:` รวม).

`PlayerLine`: `Text`, `AddressedId`, `ListenerHeroIds`, `Place`, `SettlementId`.

`IntimacyInfo`: `NpcId`, `PartnerId` (ผู้เล่นคือ `main_hero`), `Conceived` (ไม่ว่าการตั้งครรภ์เริ่มหรือไม่), `MotherId`, `FatherId` (`null` สําหรับคู่ของเพศเดียวกัน), `SettlementId` (ที่ผู้เล่นอยู่ที่; `null` บนแผนที่), (API 6) `Id` (แต่ละปฏิสัมพันธ์เป็นของตัวเอง, อีกทั้งสองคู่ในวันเดียวกัน; เดียวในทุกผู้จัดการ), `Day` (เวลาการแข่งขันในวัน, ด้วยส่วนแยก).

`MarriageInfo`: `FirstId`, `SecondId`, `PlayerInvolved`.

`AiRequestInfo`: `Id` (เหมือนกันในตอนเริ่มต้นและตอนจบ), `Kind` (`dialogue` — เส้นพูด, ไม่งั้นชื่องาน: `dynamic_event_generation`, `npc_letter_response`, `settlement_verdict`...; `raw` — ไม่มีชื่อ), `Subject` (สําหรับ `dialogue`: ชื่อผู้พูด), `Success`, `Seconds`, `ReplyText` (คําตอบสดของแบบ; เพียงใน `RequestFinished` และเพียงเกี่ยวกับความสําเร็จ). การส่งข้อมูล AI ในตัวนั้นไม่เคยถูกให้ออก การขอภาพ, วีดีโอและเสียงไม่ได้รวม

`DeathInfo`: `HeroId`, `Kind` (`OldAge`, `Childbirth`, `Disease`, `Battle`, `Execution`, `Murder`, `Roleplay`...), `KillerId` (ฆาตกรดังที่คนรู้จัก; ผู้ฆาตกรที่ซ่อนอยู่ไม่ได้เปิดเผย), `SettlementId`, `WasRuler`, `CampaignDay`.

`PromotionInfo`: `OldId`, `HeroId`, `Name`, `SettlementId`.

`DiplomacyActionInfo`: `Action` (`DeclareWar`, `ProposePeace`, `AcceptPeace`, `ProposeAlliance`, `DemandTribute`, `ExpelClan`, `GrantFief`…), `KingdomId`, `TargetKingdomId`, `TargetClanId`, `SettlementId`, `Reason`, `Cancel`.

`LawChangeInfo`: `KingdomId`, `Changes` (`Kind`, `LawId`, `Name`). `LetterInfo`: `FromId`, `Text`.

ตําแหน่งเหตุการณ์สําหรับเส้นเดียว `RequestStarted` → `RequestFinished` → `ReplyReceived` → `NpcSpoke` → `NpcLineApplied`. ในหน้าต่างการโต้ตอบ `NpcSpoke` จะมีก่อนผลของเส้น และ `NpcLineApplied` หลังจากพวกเขา การแต่งงานหรือการต่อสู้ที่เริ่มเมื่อหน้าต่างปิดเกิดขึ้นในช่วงหลัง: สําหรับงานแต่งงานมี `MarriageHappened` ในวงกลม `NpcSpoke` และ `NpcLineApplied` จะมีแต่ละวงตามหลังกัน ทั้งสองวงกลมหลังจากผล

"รอคําตอบ": เริ่มเปิด `RequestStarted`, หยุดเปิด `RequestFinished` ด้วยวิธีเดียวกัน `Id`.

---

## ⚠️ กฎ

- **`modId` — 1–60 ตัวอักษร**: อักษรลาติน, หลัก, `_ . -` เหมือนกับทุกครั้งที่โทรมา `AIInfluenceApi.UnregisterAll(modId)` ยกเลิกทุกอย่างของคุณ (กฎฟังก์ชัน การกระทํา ตารางคิว ข้อมูลโลก รูเซลูเซอร์ไอดี แบล็อกอักษร) ยกเว้นการสมัครงาน
- คุณสามารถลงทะเบียนได้ตลอดเวลา รวมทั้งใน `OnSubModuleLoad` — ก่อนโครงการ การเรียกข้อมูล (`Npcs`, `World`, `Scene`) จําเป็นต้องมีการดําเนินการโครงการ การลงทะเบียนเป็นจริงสําหรับการเล่นทั้งเกม การลงทะยานชื่อเดียวกันอีกครั้งแทนที่เก่า
- กิจกรรมเป็น C# `event` ธรรมดา สมัครสมาชิกครั้งเดียว (เช่นใน `OnSubModuleLoad`) ด้วย `+=` ใน `OnSessionLaunched` การจัดการทํางานสองครั้งหลังจากโครงการโครงงานครั้งที่สอง; `UnregisterAll` ไม่ลบสมัครสมาชิก.
- **การกระทํามีการเสนอในสองประเภทการพูด**: `Conversation` (ผู้เล่นมีส่วนร่วม) และ `Background` (NPCs พูดกันในสถานการณ์ผู้เล่นไม่ได้ใกล้) การกระทําเกี่ยวกับผู้เล่นตรวจสอบ `turn.PlayerPresent` ใน `IsAvailable`. จดหมายและการพูดจากระยะไกลไม่ได้มีการกระทํา; บทความและปรับเนื้อหาไปทุกชนิด (ดู `turn.Kind`).
- อย่าใส่ `AIInfluence.Modding.dll` ใส่ในโฟลเดอร์ของ mod ของคุณ (`Private = false`). สําเนาที่ติดตั้งครั้งที่สอง มีความเก็บของว่างของมันเอง ไม่มีอะไรที่ถึงจุดสั่ง AI โดยไม่มีความผิดพลาด
- ฟังก์ชันการตอบสนอง AI (`RegisterCharacterNotes`, `RegisterTurnContext`, `IsAvailable`) และเครื่องแก้ไข ID อาจถูกยกเลิกจากเส้นหลัก เพียงอ่านเท่านั้น รวดเร็ว ไม่มีการเปลี่ยนแปลงเกม การยกเว้นในพวกเขา เพียงแค่ทิ้งข้อความออกและถูกบันทึก
- เขียนบทความในภาษาอังกฤษ เช่นเดียวกับที่เหลือของ AI AI Influenceคําถามของ AI: AI ตอบในภาษาของเกมเอง.
- การหยุดเส้นได้รวมกันถึง `\n` ข้อความแบบ AI prompt (กฎโลก หมายเลขตัวอักษร สถานการณ์หมุน กฎสงคราม และหมายเลข) ไม่เคยถูกตัด และยังไม่มีสนามสั้น (คําอธิบาย เหตุผล ข่าวท้องถิ่น และอื่น ๆ เช่นนั้น) ความยาวข้อความไม่จํากัดที่ไหน ทําให้มันสั้น ลงมา ลงมานาน จะทําให้นักพนันเสียเวลาและเงิน
- ในโน้ตบันทึกแบบ (`logs/mod_log.txt`) ทุกอย่างที่เกี่ยวข้องกับ API มีตั๊ก `[MOD_API]`.

---

## 🧪 การตรวจสอบในเกม

1. จดทะเบียนการปกครองโลกและเริ่มการโครงการ
2. ถามใครสักคน NPC ว่ากฎว่าอะไร เขาควรรู้มันเป็นส่วนหนึ่งของโลก
3. สมัครสมาชิก `Events.NpcSpoke` และแสดง `line.Text` ด้วย `InformationManager.DisplayMessage` — ข้อความจะปรากฏกับทุกแถว.

---

## 📜 ประวัติการเปลี่ยนแปลง API

ใหม่ที่สุดก่อน เลขในหมวก คือ `AIInfluenceApi.Version`

API 9 · กิจกรรมรอบชีวิต Quest และการพัฒนา, การควบคุมผู้เข้าร่วมการแข่งขัน, การตรวจสอบการเคลื่อนไหว, การตรวจรับสินค้าและการตรวจสอบการทํางาน

**AI Influence 8.0.1 (API 8)**
- "AI Acts in the World" ภาค `AIInfluenceApi.Embodiment` (ฉบับต้น): การอ่านฉากละครต่างๆ, เหตุการณ์ (`Accepted`, `NotStaged`, `FactRecorded`, `RunEnded`, `Closed`), รายงานของเกมส์เป็นกระแสเดียว (`Noticed`), การปฏิเสธ (`Checking`) และยกเลิก (`Cancel`), ฉากละครของตัวเองจากร่างที่พร้อม (`Stage`) หรือจากข้อความผ่าน AI (`StageText`), ความจริงของตัวเอง.
- `Features.WorldActions`, `Features.AdvancedQuests`.

**AI Influence 7.1.4 (API 7)**
- API รูปแบบไม่เปลี่ยนแปลง ความยาวข้อความทั้งหมดใน API ได้หายไป ติดขั้นตอน 300 ตัวต่อคําสั่ง (`Actions.QueueForNextReply` และรายการคําสั่งสุดท้ายของคําตอบหลังจาก `ReplyReceived`): ก่อนหน้านี้คําสั่งยาว (บอกด้วยคําสั่งยืด `reason`) ถูกทิ้งเป็นทั้งสิ้นโดยเงียบ บันทึกประวัติศาสตร์ บันทึกพระเอกของเกม บันทึกจดหมาย เหตุผลการพบกัน ความอารมณ์ ข่าวและเหตุการณ์ในท้องถิ่น โรค เส้นทางและการกระทําของนักเตะในสถานการณ์ คําพูดกับกัปตันและเหตุผลการต่อสู้ การอธิบายการกระทําและลําดับ `Actions.Register` ไม่สามารถโยนลงในระยะยาว `Description` / `Usage` หรือ `World.SetDefaultData` บนข้อมูลมากกว่า 200000 chars ชื่อและรูปแบบ `modId` ไม่เปลี่ยนแปลง

**AI Influence 7.1.3 (API 7)**
- `Npcs.Initialize(modId, heroId)` — สร้างข้อมูลของฮีโร่ของเกม AI Influence ทุกครั้งที่โมดูลเสริมต้องการมัน โดยไม่ต้องรอให้ฮีโร้เกมเข้ามาใกล้นักพนัน

**AI Influence 7.1.2 (API 6)**
- เวอร์ชั่น API ไม่เปลี่ยนแปลง (ยังคง `6`): ไม่มีสมาชิกใหม่ มีแต่การพฤติกรรมของสมาชິກที่มีอยู่เปลี่ยน
- ขั้นต่ําความยาวของข้อความอ้างอิง AI ของโมดูลเพิ่มเติมหายไป: `Prompt.SetWorldRules` (คือ 3000 chars), `Prompt.RegisterCharacterNotes` และ `Prompt.RegisterTurnContext` (คือ 1500), `Battle.SetRules` (คือ 3000) และ `Battle.SetCommanderNote` (คือ 1500). ข้อความไม่ได้ตัดแล้ว ทุกคน NPC ได้กฎโลกในทุกคําขอ, ดังนั้นข้อความยาวนานต้องใช้เวลาและเงินของนักพนัน: ทําให้มันสั้น.
- ขอบเขตในสนามสั้น (การอธิบาย เหตุผล ข่าวในพื้นที่ การอธิบายฮีโร่เกม อักษร และอื่น ๆ) ไม่เปลี่ยนแปลง

**AI Influence 7.1.1 (API 6)**
- การต่อสู้: กองบัญชาการทหาร, ส่วน `AIInfluenceApi.Battle`
- การเกิดและการเป็นพ่อแม่
- `Npcs.RequestMeeting` ด้วยเหตุผลการปฏิเสธ (`MeetingRefusal`), `Npcs.HideDialogStats`.
- `IntimacyInfo`: `Id` และ `Day`

**AI Influence 7.1.0 (API 5)**
- `NpcBond.Escalation` ยกเลิก: โมดไม่มีการขยายตัวอีกต่อไป
- รูปแบบเลือกการกระทําของโมดูลเสริมในกรอบ `mod` ของฟอร์ม `deeds`

**AI Influence 7.0.5 (API 4)**
- โรงพยาบาล, สมุนไพรและการรักษา: `Hospitals` คอร์สและการคุ้มครองใน `Diseases`.
- เหตุการณ์ `HerbsBought`, `TreatmentStarted`, `HospitalLevelChanged`, `HerbsRanOut`.

**AI Influence 7.0.3 (API 3)**
- อักษร: `Npcs.SetAllowsLetters`, `Npcs.BlockLetters`, `NpcKnowledge.AllowsLetters`.

**API 2**
- ทุกอย่างที่ระบุ (API 2) ในบทความ: ความสัมพันธ์และอารมณ์, การเขียนความไว้วางใจ, ความรักและการอธิบายของฮีโร่เกม, การพบและจดหมายจากฮีโร้เกม, เหตุการณ์โลกและข่าวในท้องถิ่น, ข้อมูลโลกสําหรับการแปลง, สถานที่, โรค, การแก้ไขการกระทําของคําตอบ, เหตุการณ์ส่วนใหญ่.
- หมายเลขตัวอักษรเคลื่อนที่หลังจากประวัติการพูดคุย: พวกเขาไม่สัมผัส cache อีกต่อไป

**API 1 (AI Influence 7.0)**
- ฉบับแรก: การอ่าน NPC และข้อมูลโลก กติกาโลก หมายเหตุตัวละคร สถานการณ์หมุน การกระทําของตัวเอง เหตุการณ์เส้น


## ลายเซ็นและชนิดข้อมูล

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
