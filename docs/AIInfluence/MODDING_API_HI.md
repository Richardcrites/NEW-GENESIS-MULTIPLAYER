# 🧩 AI Influence · API 9

[Русский](MODDING_API.md) · [English](MODDING_API_EN.md) · [简体中文](MODDING_API_ZH.md) · [Deutsch](MODDING_API_DE.md) · [Français](MODDING_API_FR.md) · [Italiano](MODDING_API_IT.md) · [Español](MODDING_API_ES.md) · [Português do Brasil](MODDING_API_PT.md) · [日本語](MODDING_API_JA.md) · [한국어](MODDING_API_KO.md) · [Türkçe](MODDING_API_TR.md) · [Polski](MODDING_API_PL.md) · [Українська](MODDING_API_UK.md) · [Nederlands](MODDING_API_NL.md) · [العربية](MODDING_API_AR.md) · [हिन्दी](MODDING_API_HI.md) · [Bahasa Indonesia](MODDING_API_ID.md) · [Tiếng Việt](MODDING_API_VI.md) · [ไทย](MODDING_API_TH.md) · [繁體中文](MODDING_API_ZH_TW.md)


AI Influence का API अन्य मॉड को NPC के स्वभाव, यादों, रिश्तों, जानकारी, दुनिया की घटनाओं और संवादों तक पहुँच देता है। अतिरिक्त मॉड दुनिया के नियम, पात्रों के तथ्य, संदर्भ और क्रियाएँ जोड़ सकता है, उत्तर की क्रियाएँ बदल सकता है और NPC को खिलाड़ी के पास आने या पत्र लिखने का कारण दे सकता है। पाठ ऐसी जगह जोड़ा जाता है जहाँ सेवा प्रदाता का प्रॉम्प्ट कैश सुरक्षित रहता है।

बैकेंड (Player2, OpenRouter, आदि), कुंजी और संकेत स्वयं API. का हिस्सा नहीं हैं।

---

## 📦 सेटअप

1. अपनी परियोजना में संदर्भ `Modules/AIInfluence/bin/Win64_Shipping_Client/AIInfluence.Modding.dll`। आपको अपने मॉड में DLL को कॉपी करने की आवश्यकता नहीं हैः AI Influence इसे लोड करता है।
2. अपने मॉड में `SubModule.xml`:

```xml
<DependedModules>
  <DependedModule Id="AIInfluence" />
</DependedModules>
```

3. नामस्थान `AIInfluence.Modding`, प्रविष्टि बिंदु — स्थैतिक वर्ग `AIInfluenceApi`.

`AIInfluence.Modding.dll` यह अस्पष्ट नहीं है और इसमें कोई गेम संदर्भ नहीं हैंः आप इसे किसी भी डिकोम्पाइलर में खोल सकते हैं और इसके खिलाफ बना सकते हैं Bannerlord. `AIInfluence.dll` स्वयं की रक्षा की जाती है — इसका सीधा संदर्भ न दें और न ही प्रतिबिंब के माध्यम से इसके प्रकारों को कॉल करेंः नाम निर्माण से निर्माण में बदलते हैं।

अनुबंध संस्करणः `AIInfluenceApi.Version` (अब `9`). केवल नए सदस्य जोड़े जाते हैं। अपवाद 7.1.0 (API 5): `NpcBond.Escalation` हटा दिया गया था (मोड में अब कोई वृद्धि नहीं है), और मॉडल चयन करता है अतिरिक्त मॉड्यूल कार्यों में `mod` क्षेत्र `deeds` फॉर्म (धारा 4 देखें)). संस्करण 2 में नया सब कुछ नीचे चिह्नित किया गया है (API 2), संस्करण 3 (AI Influence 7.0.3) (API 3), संस्करण 4 (AI Influence 7.0.5) (API 4).

---

## API 9 · मिशन, दृश्य में आवाजाही और काफ़िले

फोन करें API अभियान लोड करने के बाद गेम थ्रेड पर. संदर्भ DLL साथ जहाज किया गया AI Influence. एक बिल्ड लक्षित API 9 के लिए, जांच `AIInfluenceApi.RuntimeVersion` और `IsReady`. यदि आप पुराने इंस्टॉलेशन का समर्थन करते हैं, तो एक अलग विधि दर्ज करने से पहले जांचें `typeof(AIInfluenceApi).GetNestedType("Quests") != null` जो API 9 प्रकारों का संदर्भ देता है। कंपाइलर में निरंतरता को अंतर्निहित किया गया है `Version`.

### AIInfluenceApi.Quests

API सक्रिय AI Influence खोजों के साथ काम करता है, जिसमें अन्य मॉड्स द्वारा बनाए गए शामिल हैं। `CreateQuest` से मिली ID सहेजें। एक वैध `modId` कॉल करने वाले की पहचान करता है और खोज का विशेष स्वामित्व प्रदान नहीं करता है। उपयोग 1–60 ASCII अक्षर, अंक, अंक, रेखांकित या हाइफन। अवैध पहचानकर्ता फेंक `ArgumentException`.

| कॉल | व्यवहार |
|---|---|
| `CreateQuest(modId, draft)` | `Features.AdvancedQuests` एक जीवित NPC दाता, शीर्षक और विवरण की आवश्यकता होती है। वैकल्पिक लक्ष्य और पूर्ण आईडी को जीवित की पहचान करनी चाहिए NPCs. पुरस्कार 0–50000 लक्ष्यों के अद्वितीय लेबल और सकारात्मक लक्ष्य होते हैं। ID या null मिलता है। |
| `GetActiveQuests()`, `GetQuest(id)` | सक्रिय अभियानों या एक ही स्नैपशॉट का स्नैपचॉट। खाली सूची या अनुपलब्ध होने पर शून्य। इस स्नैपशॉट में विवरण और काउंटर हैं, पूरे जर्नल में नहीं। |
| `UpdateQuest(modId, id, message)` | एक डायरी प्रविष्टि जोड़ता है। निर्माण और पाठ अद्यतन मौजूदा खोज पाइपलाइन का उपयोग करते हैं और एआई चरणबद्ध परिदृश्य का अनुरोध कर सकते हैं। |
| `SetQuestProgress(modId, id, label, current)` | किसी नामित लक्ष्य का निरपेक्ष मूल्य शून्य से उसके लक्ष्य के माध्यम से निर्धारित करता है। लक्ष्य तक पहुँचने से खोज पूरी नहीं होती है। |
| `CompleteQuest`, `FailQuest` | सामान्य खोज परिणाम लागू करें। पास मोड आईडी, खोज आईडी और एक वैकल्पिक कारण। सफलता शेष काउंटरों को भर देती है। |
| `CancelQuest`, `RemoveQuest` | Bannerlord रद्द करके एक सक्रिय खोज को समाप्त करें और इसके जुड़े चरणबद्ध परिदृश्यों को बंद करें। दाता के इतिहास में परिणाम के रिकॉर्ड को रद्द करें। उस प्रविष्टि को छोड़ दें। न तो खेल का जर्नल मिटाता है और न ही पुराने बचत करता है। |

अस्वीकृत परिवर्तन लौटाता है `false`. सदस्यता लें `QuestChanged` के लिए `created`, `updated`, `progress`, `completed`, `failed`, `timed_out`, `cancelled` और `removed`. `QuestProgressChanged` केवल एक काउंटर में परिवर्तन ले जाता है। `change.Quest.Goals` और `change.Label` पढ़ें। इन कॉलबैक के दौरान क्वेस्ट लिखता है अस्वीकार कर दिया जाता है। बाद के खेल के लिए अनुवर्ती परिवर्तनों का समय निर्धारित करें। उसी प्रतिनिधि के साथ सदस्यता समाप्त करें। चरणबद्ध परिदृश्यों को ट्रैक करें जो `Embodiment.GetBySource("quest:" + id)`. से जुड़े हैं।

### AIInfluenceApi.Embodiment

अपने मॉड द्वारा बनाई गई एक चरणबद्ध परिदृश्य के लिए इसके `Id` और स्थानीय `BeingDraft.Ref` का उपयोग करें। आदेश जारी करने से पहले `Pending`, `Accepted` और `Problems` की जांच करें। एक मसौदा आंशिक रूप से स्वीकार किया जा सकता है। चरणबद्ध परिदृश्य आईडी को खोज आईडी से अलग रखें। उदाहरण दो स्वतंत्र रिकॉर्ड बनाता है। कॉल `RecordDelivery` केवल वितरित मात्रा की पुष्टि करने के बाद.

| कॉल | व्यवहार |
|---|---|
| `Redirect(modId, id, reference, settlementId)` | पहले खुले स्थान आदेश और संबंधित आगमन घड़ियों के गंतव्य को बदलता है। एक वास्तविक निपटान आईडी पारित करें. |
| `SetOrder(modId, id, reference, order, settlementId)` | अगले टिक पर वर्तमान स्थान क्रम को प्रतिस्थापित करता है। समर्थित आदेश हैं `go_to`, `stay`, `patrol`, `defend`, `deliver`. एक पैदल व्यक्ति पहले दो का समर्थन करता है। डिलीवरी के लिए माल की आवश्यकता होती है। |
| `SetCargo(modId, id, reference, itemId, amount)` | एक व्यापार वस्तु या भोजन को एक पूर्ण मात्रा पर सेट करता है। खेल आइटम आईडी का उपयोग करें. एक एकल बनाई गई काफिले को पर्याप्त स्टॉक वाली बस्ती के अंदर होना चाहिए। शून्य माल लौटा देता है। `Cargo` पंजीकृत प्रपत्र है, वास्तविक वस्तुओं का उपभोग किया जा सकता है। |
| `RemoveBeing(modId, id, reference)` | प्रतिभागी के कदमों को रोकता है। दृश्य वस्तुएं और निवासी मार्कर स्टेज किए गए परिदृश्य को छोड़ देते हैं। स्थायी नायक जीवित रहते हैं। बनाए गए सैनिक समूह `Returning` से पहले `Gone` हो सकते हैं। कोई अभियान खेल नायक को हटाने के लिए नहीं. |
| `MoveNpc(modId, heroId, x, y, z)`, `StopNpc(modId, heroId)` | एक वर्तमान, उपलब्ध एआई गेम हीरो और वर्तमान निपटान दृश्य में एक पहुंच योग्य बिंदु का उपयोग करें। निर्देशांक दृश्य निर्देशांक हैं। आगमन, विराम, दृश्य सफाई या 120 सेकंड के बाद चलना समाप्त होता है। केवल कॉल करने वाले ही अपने चलने को रोक सकते हैं। |

एक सही परिणाम का मतलब है कि आदेश स्वीकार किया गया था. वास्तविक परिणामों की जांच के लिए `Events.RunEnded` के साथ `Run.State == "done"` और घड़ी का नाम `arrives`, `destroyed`, `captured` या `dies`. सामान्य सूचनाओं में `Events.Noticed` के साथ `captured` या `died`. केवल एक मंचित परिदृश्य को रद्द करने से उसकी खोज सक्रिय हो जाती है। एक विश्व पत्रिका प्रविष्टि को अलग से `World.PublishEvent` और `World.RemoveEvent` के माध्यम से प्रबंधित किया जाता है।

### C# उदाहरण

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

## ⚡ छोटा उदाहरण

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

## 📖 AI की जानकारी पढ़ना

एक अभियान चल रहा होना चाहिएः जांच `AIInfluenceApi.IsReady`, अन्यथा कॉल फेंकें `InvalidOperationException`. खेल के मुख्य धागे से कॉल. सब कुछ एक प्रति के रूप में लौटाया जाता है इसे बदलने से मॉड को कुछ नहीं होता है।

| कॉल | रिटर्न |
|---|---|
| `Npcs.Get(heroId)` | गेम हीरो का `NpcKnowledge`, या `null` जब AI Influence के पास अभी तक उनके लिए कोई डेटा नहीं है (किसी ने उनसे बात नहीं की, कोई ज्ञान नहीं बनाया गया था) । |
| `Npcs.GetRelations(heroId)` **(API 2)** | `NpcRelations`: खेल के नायक का विश्वास और रोमांस उन सभी के प्रति जो उन्होंने सामना किया है, और उनके कारणों के साथ उनका मूड। `null` जब कोई डेटा नहीं है। |
| `Npcs.GetKnownWorldEvents(heroId)` | विश्व घटनाओं के बारे में इस खेल नायक जानता है, सबसे पहले निकटतम. उनके एआई प्रॉम्प्ट के समान ही चयनः महत्व 1–4, राज्य, दूरी, शासकों के बयान। |
| `World.GetEvents(includeExpired)` | विश्व घटनाक्रम (विश्व घटनाक्रम पत्रिका) । |
| `World.GetRecentStatements(count)` | नवीनतम शासकों के बयान, सबसे नया पहले। |
| `World.GetKingdomLaws(kingdomId)` **(API 2)** | कानूनों को एक एआई शासक ने राज्य में लागू किया है जो लागू हैं (`KingdomLawInfo`: `Id`, `KingdomId`, `Name`, `Description`). |
| `World.GetSettlementDiseases(settlementId)` **(API 2)** | एक बस्ती में रोग (`SettlementDiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity`, `Quarantined`). |
| `AIInfluenceApi.Features` **(API 2)** | कौन से सिस्टम खिलाड़ी पर हैः `Enabled` (मॉड), `Diplomacy`, `Diseases`, `WorldEvents`, `Voice`. बिना AI Influence — सभी `false`. |
| `AIInfluenceApi.ModVersion` | AI Influence संस्करण, उदाहरण के लिए `"7.0.0"`. |

`NpcKnowledge` फ़ील्डः

- चरित्र (शून्य तब तक जब तक एआई इसे नहीं बनाता — आमतौर पर पहली बातचीत के बाद): `Personality`, `Backstory`, `SpeechQuirks`, `CognitiveStyle`, `Drives`, `Values`, `SocialBehavior`, `Religion`, `Naivety`, `Reputation`, `PersonalSecret` (वर्ण का अपना रहस्य), `SampleLines`, `CharacterDescription` (सामग्री संपादक या एक ऐड-ऑन मॉड्यूल से विवरण) ।
- **पत्र (API 3)**: `AllowsLetters` — क्या गेम हीरो अपने आप खिलाड़ी को लिखता है (सामग्री संपादक बॉक्स "खिलाड़ी को पत्र भेजता है"; गेम हीरो इसे बातचीत में भी बदल सकता है) ।
- आर्कटाइप और डायलः `Archetypes` (आर्कटाइप आईडी से `archetypes.json`), `Morality`, `Profanity`, `Piety`, `Voice`.
- ज्ञानः `KnownInformation` और `KnownSecrets` `KnownFact` की सूची (`Id`, `Text` — जैसा कि एआई इसे पढ़ता है, `Category` — सूचना श्रेणी या गुप्त पहुंच स्तर) ।
- मेमोरीः `ConversationHistory` — संचयित वार्तालाप इतिहास ठीक उसी समय जब यह एआई प्रॉम्प्ट में जाता है (लाइन, ओवरहेड स्पीच, `[System: …]` और `[Event: …]` नोट्स); `Memories` — मेमोरी बुक पृष्ठ; `RecentEvents` — अभियान की घटनाएं जो गेम हीरो ने देखी; `HeardWorldEventIds` — दुनिया की घटनाओं की पहचान जो उन्होंने सुनी है।
- अन्यः `IsSick`, `Diseases`, `LastConversationDay` (पिछले भाषण का अभियान दिवस, `-1` — कभी नहीं) ।

`NpcRelations` **(API 2)**: `HeroId`, `Bonds` (एक सूची `NpcBond`), `With(id)` — एक व्यक्ति के साथ संबंध, `Mood` और `MoodReason` (एक संक्षिप्त सारांशः `calm`, `grieving`, `mixed: proud and grieving`), `MoodCauses` (`Feeling`, `Reason`, `Lifts` — मूड को बढ़ाता है या उस पर वजन करता है, `Strength` 1–3, `StartDay`, `Days` ।

`NpcBond`: `WithId` (खिलाड़ी `main_hero`), `Trust` (0–1), `Interactions`, `LastTalkDay`, `ClaimedName` (इस व्यक्ति ने दिया नाम), `Romance` (0–100), `LastRomanceDay`, `LastIntimateDay`.

`WorldEventInfo`: `Id`, `Type`, `Title`, `Description`, `Importance` (1–4), `CreatedDay`, `ExpiresDay`, `IsExpired`, `PlayerInvolved`, `KingdomIds`, `HeroIds`, `SettlementIds`, `Updates` (घटना का विकास कैसे हुआ), `Statements` (सत्तारूढ़ों के इस बारे में बयान) ।

---

## ✍️ डेटा लिखना

मुख्य विषय, अभियान चल रहा है।

**NPCs**

| कॉल | यह क्या करता है |
|---|---|
| `Npcs.Initialize(modId, heroId)` **(API 7)** | गेम हीरो के AI Influence डेटा (उनकी JSON फ़ाइल) को अभी बनाता है — जिस तरह से गेम हीरो अपने आप ही करता है जब गेम हीरो खिलाड़ी के पास आता है (क्लिन सदस्य, पास के सैनिक समूह और सेना): गेम हीरो का रिकॉर्ड, जानकारी और रहस्य जो वे जानते हैं, फ़ाइल सहेजी गई है। इसके बाद `Npcs.Get` गेम हीरो लौटाता है, और उन तरीकों को काम करता है जिन्हें "गेम हीरो के लिए डेटा" की आवश्यकता होती है (`AddHistoryNote`, `AdjustTrust` और अन्य) । एक खेल नायक जो पहले से ही डेटा है वह जैसा है वैसा ही रह जाता है। एआई पहले भाषण में चरित्र पाठ लिखता है, हमेशा की तरह। `false` — ऐसा कोई जीवित खेल नायक नहीं है, या यह खिलाड़ी है। मुख्य धागा। |
| `Npcs.AddHistoryNote(modId, heroId, text)` | खेल के नायक के इतिहास के अंत `[Event: text]` से संबंधित है। खेल के नायक को बाद के हर भाषण में याद होगा। `false` जब खेल नायक के लिए कोई डेटा अभी तक नहीं है. |
| `Npcs.AdjustTrust(modId, heroId, withId, delta)` **(API 2)** | एक व्यक्ति में गेम हीरो का विश्वास बदलता है (परिणाम 0–1 के भीतर रखा जाता है; खिलाड़ी `main_hero` है) । नया मान या `null` लौटाता है। |
| `Npcs.AdjustRomance(modId, heroId, withId, delta)` **(API 2)** | एक व्यक्ति के प्रति गेम हीरो के रोमांस स्तर को बदलता है (0–100). नया मान या `null` लौटाता है। |
| `Npcs.AddMood(modId, heroId, mood)` **(API 2)** | खेल नायक को मूड का कारण देता है (`MoodDraft`: `Feeling` — अंग्रेजी में एक या दो शब्द, `Reason`, `Lifts`, `Strength` 1–3, `Days` 0.25 30). यह `Days` दिनों के बाद अपने आप फीका हो जाता है; एक खेल नायक अधिकतम पांच कारणों को रखता है, सबसे कमजोर पहले जाता है। |
| `Npcs.SetCharacterDescription(modId, heroId, text)` **(API 2)** | गेम हीरो का विवरण — उसी फ़ील्ड को कंटेंट एडिटर लिखता है; एआई इसके आसपास चरित्र का निर्माण और रखती है। आपकी सेटिंग के कैनन पात्रों के लिए। खेल नायक के डेटा बनाता है जब वहाँ अभी तक कोई नहीं है. |
| `Npcs.GrantInformation(modId, heroId, infoId)` **(API 2)** | खेल नायक id द्वारा `world_info.json` का एक प्रविष्टि सीखता है। `false` जब ऐसा प्रवेश न हो। |
| `Npcs.GrantSecret(modId, heroId, secretId)` **(API 2)** | खेल नायक आईडी द्वारा `world_secrets.json` का एक रहस्य सीखता है। |
| `Npcs.RegisterIdResolver(modId, oldId => newId)` **(API 2)** | नायकों का नाम बदलने या बदलने वाले मॉड के लिएः जब मॉडल एक आईडी का नाम लेता है तो खेल अब नहीं जानता है, AI Influence आपको वर्तमान आईडी (रिटर्न) के लिए पूछता है `null` जब तुम नहीं जानते). किसी भी धागे से बुलायाः केवल अपने स्वयं के डेटा में खोजें, जल्दी से। |
| `Npcs.RequestMeeting(modId, heroId, reason)` **(API 2)** | गेम हीरो आपके कारण के लिए खिलाड़ी को ढूंढता हैः पास में होने पर बात करने के लिए आता है, अन्यथा AI Influence की अपनी NPC पहल के रूप में एक दूत भेजता है। कारण (अंग्रेजी) खेल के नायक को केवल उस भाषण में बताया जाता है। `false` जब खेल नायक नहीं कर सकता (मृत, कैदी, एक और अनुरोध इंतजार कर रहा है) । (API 6) ओवरलोड `RequestMeeting(modId, heroId, reason, out MeetingRefusal refusal)` बताता है कि क्योंः `None` (अप), `NoHero` (ऐसा कोई गेम हीरो नहीं है, या खिलाड़ी), `Dead`, `Prisoner`, `PlayerUnreachable` (खिलाड़ी एक कैदी है और इस गेम हीरो का दूत पहले से ही उन्हें खोजने में विफल रहा है), `Busy` (एक अन्य गेम हीरो — कोई — पहले से ही खिलाड़ी के रास्ते में है या वार्ता के उद्घाटन की प्रतीक्षा कर रहा है; यह गुजरता है, बाद में पूछें), `NoReason` (खाली कारण) । |
| `Npcs.HideDialogStats(modId, heroId, hidden = true)` **(API 6)** | छिपाता है (या फिर से दिखाता है), `hidden = false`) इस खेल के बगल में रिश्ते / विश्वास / रोमांस गेज वार्तालाप विंडो में नायक का नाम के लिए एक मॉड जो अपने नायक के लिए अपने स्वयं के पैनल दिखाता है. जबकि कम से कम एक मोड इसे छिपाता है. सहेजे नहीं गए — लोड होने के बाद इसे फिर से सेट करें। `Npcs.AreDialogStatsHidden(heroId)` बताता है कि क्या यह अब छिपा हुआ है। किसी भी धागे. |
| `Npcs.SendLetter(modId, heroId, text, delayHours)` **(API 2)** | खेल के नायक से आपके पाठ के साथ एक पत्र `delayHours` घंटे (0–240) के बाद खिलाड़ी तक पहुंचता है। खेल के नायक को याद है कि उन्होंने इसे लिखा था। |
| `Npcs.SetAllowsLetters(modId, heroId, allow)` **(API 3)** | इस खेल के नायक के अपने अक्षरों को खिलाड़ी को चालू या बंद करता है — सामग्री संपादक (`NpcKnowledge.AllowsLetters`) में के रूप में एक ही "खिलाड़ी पत्र भेजता है" बॉक्स। बचत में रखा गया। खेल के नायक इसे बाद में एक भाषण में बदल सकते हैं ("मुझे लिखें" / "लिखना बंद करें") । खेल के नायक * लिख सकते हैं; कितनी बार पहल सेटिंग्स NPC तक है (और खेल नायक को खिलाड़ी के साथ कई वार्ता की आवश्यकता होती है) । यह पहले से ही रास्ते में अक्षरों को स्पर्श नहीं करता है, खिलाड़ी के पत्रों का जवाब देता है, खिलाड़ी की सेना समूह या सेना में नायक (वे व्यक्तिगत रूप से आते हैं) या `SendLetter`. खेल नायक के डेटा बनाता है जब वहाँ अभी तक कोई नहीं है. `false` जब ऐसा कोई खेल नायक नहीं है। मुख्य धागा। |
| `Npcs.BlockLetters(modId, block)` **(API 3)** | सभी NPCs को अपने आप से खिलाड़ी को लिखने से रोकता है जबकि आपका मॉड ब्लॉक रखता है, जो भी प्रत्येक गेम हीरो की खुद की बॉक्स कहती हैः उदाहरण के लिए जब खिलाड़ी समुद्र में है या आपकी गुफा में है। पहले से ही एक पत्र के लिए एक पहल को भी छोड़ दिया जाता है। `SetAllowsLetters` और `RequestMeeting` के समान अपवाद अभी भी लागू हैं। सहेजे नहीं गए — यदि आपको इसकी आवश्यकता हो तो लोड होने के बाद इसे फिर से सेट करें। कई मॉड एक ही बार में ब्लॉक कर सकते हैंः पत्र वापस आते हैं जब कोई नहीं करता है। `Npcs.LettersBlocked` बताता है कि क्या कोई अब ब्लॉक करता है। किसी भी धागे. |

विश्व

| कॉल | यह क्या करता है |
|---|---|
| `World.PublishEvent(modId, draft)` | एक विश्व घटना प्रकाशित करता है (`WorldEventDraft`: `Title`, `Description`, `Type`, `Importance` 1–4, `KingdomIds`, `HeroIds`, `SettlementIds`, `PlayerInvolved`). यह पत्रिका में प्रवेश करता है और महत्व के अनुसार NPCs तक फैलता है, ठीक उसी तरह जैसे घटनाएं मॉड खुद लिखता है। आईडी लौटाता है; घटना पृष्ठभूमि में जोड़ा जाता है, `Events.WorldEventAdded` जब यह अंदर है तो फायर करता है। |
| `World.ReportLocalNews(modId, news)` **(API 2)** | स्थानीय समाचारः एक बस्ती में कुछ ऐसा हुआ (`LocalNewsDraft`: `Description`, `SettlementId`, `HeroId` — जिस पर यह हुआ) उनके हालिया घटनाओं में से एक के रूप में आसपास के नायकों तक फैलता है, जैसे टूर्नामेंट और शादी। यह पत्रिका में नहीं जाता है। |
| `World.SetDefaultData(modId, file, text)` **(API 2)** | अंतर्निहित कैलाडिया के बजाय नए अभियानों के लिए अपने स्वयं के विश्व डेटा नीचे देखें। |

कार्रवाई

| कॉल | यह क्या करता है |
|---|---|
| `Actions.QueueForNextReply(modId, speakerId, command)` **(API 2)** | इस NPC के अगले उत्तर में एक कमांड जोड़ता है, जैसे कि मॉडल ने इसे लिखा होः `romance:flirt,target:main_hero` या आपका खुद का `mod:bless,target:main_hero`. यह मॉडल के कार्यों के समान जांच पास करता है। 10 मिनट तक इंतजार करता है, प्रति स्पीकर 4 कमांड तक। किसी भी धागे. `Actions.ClearQueued(modId, speakerId)` रद्द करता है। |

### आपके द्वारा जोड़ा गया है उसे वापस लेना (API 2)

जो कुछ भी एक अतिरिक्त मॉड्यूल जोड़ सकता है उसे वापस लिया जा सकता है। मुख्य धागा जब तक उल्लेख नहीं किया जाता।

| जोड़ें | वापस ले लो |
|---|---|
| `Npcs.Initialize` **(API 7)** | वापस नहीं लिया गयाः यह वही डेटा है जो मॉड खिलाड़ी के पास प्रत्येक गेम हीरो के लिए बनाता है, और मॉड इसे कभी नहीं हटाता है। |
| `Npcs.AddHistoryNote` | `Npcs.RemoveHistoryNote(modId, heroId, text)` — इस पाठ के साथ लाइनों `[Event: text]` को हटा देता है; खेल नायक इसे भूल जाता है। वापस कितनी लाइनों को हटाया गया है। इतिहास को फिर से लिखा गया है  |
| `Npcs.AddMood` | `Npcs.RemoveMood(modId, heroId, feeling, reason = null)` — इससे पहले कि वे अपने आप विलुप्त हो जाएं, यह भावना (और यह कारण, जब दिया जाता है) के साथ मूड के कारणों को हटा देता है। |
| `Npcs.SetCharacterDescription` | `null` या एक खाली स्ट्रिंग के साथ एक ही कॉल विवरण को साफ करता है। |
| `Npcs.GrantInformation` / `Npcs.GrantSecret` | `Npcs.RevokeInformation(modId, heroId, infoId)` / `Npcs.RevokeSecret(modId, heroId, secretId)` — खेल नायक प्रविष्टि या रहस्य भूल जाता है। `false` जब वे इसके बारे में नहीं जानते थे |
| `Npcs.AdjustTrust` / `Npcs.AdjustRomance` | विपरीत के साथ एक ही कॉल `delta`. |
| `Npcs.RequestMeeting` | `Npcs.CancelMeeting(modId, heroId)` — प्रतीक्षा करते समय अनुरोध वापस ले लेता है। `false` जब बात शुरू हो जाए। |
| `Npcs.SendLetter` | `Npcs.CancelLetters(modId, heroId)` — इस खेल नायक से add-on मॉड्यूल के पत्रों को रोकता है जो अभी तक नहीं पहुंचे हैं; खेल नायक उन्हें लिखना अब याद नहीं करता है। यह दर्शाता है कि कितने को रोका गया था। |
| `Npcs.SetAllowsLetters` | पुराने मूल्य के साथ वही कॉल (पहले इसे `Npcs.Get(heroId).AllowsLetters` के साथ पढ़ें) । |
| `Npcs.HideDialogStats` **(API 6)** | `hidden = false` या `UnregisterAll` के साथ एक ही कॉल। |
| `Npcs.BlockLetters` | `Npcs.BlockLetters(modId, false)` या `UnregisterAll(modId)`. |
| `Npcs.RegisterIdResolver` | `null` के साथ एक ही कॉल। |
| `World.PublishEvent` | `World.RemoveEvent(modId, eventId)` — घटना पत्रिका छोड़ देती है, इसके आर्थिक प्रभाव रुक जाते हैं, हर NPC इसे भूल जाता है। किसी भी घटना के लिए काम करता है, न केवल आपके लिए। हाल ही में प्रकाशित एक अभी भी अपने रास्ते पर हो सकता है — तब `false`. |
| `World.ReportLocalNews` | `World.RemoveLocalNews(modId, description)` — इस पाठ के साथ खबर फैलाना बंद कर देती है और जो नायक इसे सुनते हैं वे इसे भूल जाते हैं। यह दर्शाता है कि कितने नायक इसे भूल गए। |
| `World.SetDefaultData` | `null` या एक खाली स्ट्रिंग के साथ एक ही कॉल। अभियान द्वारा पहले से बनाए गए फ़ाइलों को छुआ नहीं जाता है। |
| `Prompt.SetWorldRules` / `RegisterCharacterNotes` / `RegisterTurnContext` | `null` के साथ एक ही कॉल। |
| `Actions.Register` | `Actions.Unregister(modId, name)`. |
| `Actions.QueueForNextReply` | `Actions.ClearQueued(modId, speakerId)` (किसी भी धागा) । |
| `Diseases.StartOutbreak` / `Diseases.SpreadTo` | `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` — प्रकोप अब समाप्त हो जाता है, जैसे कि उसका समय समाप्त हो गया हैः यह फैलना बंद कर देता है और उसका संगरोध समाप्त होता है। बीमार तब तक बीमार रहते हैं जब तक वे ठीक नहीं होते; `cureEveryone = true` नायक तुरंत ठीक होते हैं और अगले दैनिक चेक पर सैनिक। |
| `Diseases.InfectHero` | `Diseases.CureHero(modId, heroId, diseaseId = null)`. |
| `Diseases.InfectParty` | `Diseases.CureParty(modId, partyId, diseaseId = null)` — बीमार सैनिकों और कैदियों को अगले दैनिक चेक में सामान्य तरीके से ठीक किया जाता है। |
| `Diseases.SetQuarantine(…, true)` | `Diseases.SetQuarantine(…, false)`. |
| `Hospitals.AddHerbs` **(API 4)** | `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` समान मात्रा के साथ। |
| `Hospitals.SetHospitalLevel` **(API 4)** | पुराने स्तर के साथ एक ही कॉल (पहले इसे पढ़ेंः `Hospitals.GetMedicalLevel(…).HospitalLevel`). |
| `Diseases.StartTreatment` / `StartTroopTreatment` **(API 4)** | `Diseases.StopTreatment` / `StopTroopTreatment`. खर्च की गई जड़ी बूटियों और सोने को वापस नहीं किया जाता हैः यदि आवश्यक हो तो उन्हें अपने आप को `AddHerbs` और गेम हीरो के सोने के साथ वापस दें। |
| `Diseases.GiveProtection` **(API 4)** | `Diseases.RemoveProtection(modId, heroId)`. |
| घटना की सदस्यता `+=` | `-=`. |
| सब कुछ एक बार में | `AIInfluenceApi.UnregisterAll(modId)` — दुनिया के नियमों, पाठ प्रदाताओं, कार्यों, कतार, दुनिया डेटा, आईडी रिज़ॉल्वर और अक्षर ब्लॉक को हटा देता है (इवेंट सदस्यता नहीं, और पहले से ही खेल में लिखा गया नहीं) । |

एक दृश्य (`Scene.*`) में पंक्तियां और कार्य एक ही समय में होते हैं 

### कुल रूपांतरणों के लिए विश्व डेटा — `World.SetDefaultData` (API 2)

`WorldDataFile`: `World` (`world.txt`, विश्व विवरण, सादा पाठ), `WorldInfo` (`world_info.json`), `WorldSecrets` (`world_secrets.json`), `Religions` (`religion.json`), `CulturalTraditions` (`cultural_traditions.json`), `Archetypes` (`archetypes.json`) । ये वही फ़ाइलें हैं जिन्हें सामग्री संपादक संपादित करता है।

- पाठ का उपयोग केवल तब किया जाता है जब एक अभियान फ़ाइल बनाता है, इसलिए इसे कॉल करें `OnSubModuleLoad`. एक अभियान जो पहले से ही अपनी फ़ाइलें रखता है उन्हें रखता है; खिलाड़ी के स्वयं के संपादन कभी ओवरराइट नहीं होते हैं।
- JSON AI Influence के समान आकार होना चाहिए (किसी भी अभियान के सहेजने वाले फ़ोल्डर से फ़ाइलों का नमूना के रूप में उपयोग करें) ।
- जब कई मॉड एक ही फ़ाइल देते हैं, तो मॉड का पाठ जिसका आईडी पहले वर्णमाला में आता है जीतता है। लॉग का कहना है कि किसका पाठ इस्तेमाल किया गया था।

---

## 🧠 प्रॉम्प्ट और कैश

प्रदाता (Player2, OpenRouter, DeepSeek...) अपने कैश से एक एआई प्रॉम्प्ट की शुरुआत प्रदान करता है जो पिछले अनुरोध से मेल खाता है। कोई भी अंतर उस बिंदु से अंत तक कैश को तोड़ता है। यही कारण है कि सभी ऐड-ऑन मॉड्यूल पाठ खड़े जहां यह कैश को स्पर्श नहीं करता हैः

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

आम निवासियों के संकेत उसी तरह बनाए जाते हैं।

- सीमा के बाद सब कुछ (चरित्र नोट, बारी की स्थिति, कार्य) बदल सकता है हालांकि और जितनी बार आप चाहते हैंः वह भाग हर बारी में नया है वैसे भी, यह कैश को नहीं छूता है।
- विश्व नियम कैश किए गए भाग में एकमात्र ऐड-ऑन मॉड्यूल पाठ हैं। यह एक स्ट्रिंग है, फ़ंक्शन नहींः पाठ तभी बदलता है जब आप स्वयं किसी अन्य पाठ के साथ कॉल करते हैं `SetWorldRules`। एक ही पाठ फिर से परिवर्तन नहीं है। इसे एक बार (लोड या गेम स्टार्ट पर) सेट करें।
- प्रतिक्रिया संपादन, विश्वास, रोमांस, इतिहास और घटनाएं मॉडल के उत्तर के बाद या पूंछ में होती हैं; वे कैश को स्पर्श नहीं करते हैं।

जब किसी भी ऐड-ऑन मॉड्यूल ने कुछ भी पंजीकृत नहीं किया है, तो एआई प्रॉम्प्ट एक भी वर्ण द्वारा नहीं बदलता है।

### 1. विश्व नियम — `Prompt.SetWorldRules(modId, text)`

- प्रत्येक NPC के लिएः नायक और निवासी, संवाद में, मंडलों में, पत्रों में और स्क्रीन से बाहर की बातचीत में। (API 2) दुनिया की घटनाओं और शासकों के बयानों को लिखने वाला एआई उन्हें भी प्राप्त करता है।
- लंबाई की कोई सीमा नहीं है, लेकिन प्रत्येक NPC को प्रत्येक अनुरोध में यह पाठ मिलता हैः इसे छोटा रखें। `null` या खाली इसे हटा देता है। कई मॉड अक्षरशः आईडी के क्रम में जाते हैं।

### 2. चरित्र तथ्य — `Prompt.RegisterCharacterNotes(modId, who => …)`

- फ़ंक्शन को हर बार बुलाया जाता है जब किसी भी के लिए एआई प्रॉम्प्ट बनाया जाता है NPC. पाठ लौटाएँ या `null`.
- `PromptSubject` केवल पहचान हैः `Id` (गेम हीरो आईडी या `scene_agent_N` एक निवासी के लिए), `Name`, `IsHero`, `CharacterId`, `CultureId`, `IsFemale`, `IsChild`.
- (API 2) यह इतिहास के बाद खड़ा है, बारी की स्थिति से पहलेः पाठ कुछ भी हो सकता है और हर मोड़ पर बदल सकता है। (संस्करण 1 में टिप्पणी स्पीकर के कैश किए गए भाग में थी।)
- लंबाई की कोई सीमा नहीं है।

### 3. इस मोड़ की स्थिति — `Prompt.RegisterTurnContext(modId, turn => …)`

- इतिहास के पीछे खड़ा है। आप इसे बदलना चाहते हैं.
- `PromptTurn`: `Speaker` (जैसा कि ऊपर), `Kind` (`Conversation` — खिलाड़ी के साथ, `Background` — NPCs खिलाड़ी के बिना एक दृश्य में, `Remote` — नक्शे पर स्क्रीन से बाहर, `Letter` — एक पत्र), `InScene`, `PlayerPresent`, `SettlementId`, `ParticipantHeroIds` (खिलाड़ी `main_hero` है) ।
- लंबाई की कोई सीमा नहीं है।

### 4. आपकी क्रियाएँ — `Actions.Register(modId, new ModAction { … })`

- चूंकि 7.1.0 अतिरिक्त मॉड्यूल कार्यों `mod` बारी का क्षेत्र `deeds` इतिहास के पश्चात्, रूपः एक क्रिया को दिखाना और छिपाना (`IsAvailable`) कैश को छूता नहीं है. फ़ील्ड केवल तभी दिखाई देता है जब इस मोड़ पर कम से कम एक क्रिया की पेशकश की जाती है NPC इस मोड़ को; प्रत्येक को आपकी `Description` के साथ अपनी लाइन पर मुद्रित किया जाता है।
- संवाद खिड़की में और दृश्य वृत्तों में (खिलाड़ी के साथ और उसके बिना) वीरों और निवासियों को प्रदान किया जाता है। पत्रों में नहीं, या स्क्रीन से बाहर की बातचीत में नहीं। कोई भी उन्हें वहां नहीं ले जाएगा।
- मॉडल `deeds.mod` सूची में क्रिया को `mod:<Name>` के रूप में चुनता है, जिसमें अल्पविराम से अलग पैरामीटर हैंः `"deeds": {"mod": ["mod:cast_fire,target:lord_1_1"]}`. नाम सटीक रूप से मेल खाता है (केस-असंवेदनशील); पहले अल्पविराम के बाद सब कुछ `Execute` जैसा लिखा गया है।
- `Name` — 2–40 अक्षरः छोटे अक्षर वाले लैटिन अक्षर, अंक, `_` सभी मॉड द्वारा नाम साझा किए जाते हैंः किसी अन्य मॉड द्वारा लिया गया नाम पंजीकृत नहीं होगा।
- `Usage` — पैरामीटर कैसे लिखें (`target:<hero_id>`) । `Description` — अंग्रेजी में, यह क्या करता है और जब यह फिट बैठता है।
- `Execute(call)` मुख्य धागे पर चलाता है जब लाइन वितरित की जाती है। `ModActionCall`: `Action`, `Raw`, `Parameters` (कम अक्षर की कुंजी), `Get("target")`, `Line` (सीमा स्वयं) ।
- मॉडल त्रुटियां कर सकता है — में पैरामीटर की जांच करें `Execute`. कोई पंजीकृत नहीं किया गया एक्शन `mod:` छोड़ दिया जाता है और लॉग इन किया जाता है।

### 5. उत्तर की क्रियाओं को संपादित करना — `Events.ReplyReceived` (API 2)

मॉडल का जवाब आया है और उसकी कार्रवाई अभी तक नहीं पढ़ी गई है। हैंडलर एक `NpcReply` प्राप्त करता है और सूची `Commands` बदल सकता हैः एक कार्रवाई जोड़ें, एक हटाएं (वेटो), एक पुराने आईडी को ठीक करें। सूची तब AI Influence के सामान्य चेक को पारित करती है, इसलिए एक कार्रवाई जो अनुमति नहीं है, अभी भी छोड़ दी जाती है।

- प्रत्येक प्रकार की बातचीत के लिए प्रति उत्तर एक बार बुलाया जाता हैः संवाद खिड़की, मंडल, पत्र, NPC-से-NPC वार्ता।
- मुख्य धागा नहीं (जो उत्तर प्राप्त किया था) । केवल अपने स्वयं के डेटा को पढ़ें और सूची को संपादित करें; खेल को कॉल न करें। जल्दी करो।
- `NpcReply`: `SpeakerId`, `SpeakerName`, `SpeakerIsHero`, `AddressedId`, `Text` (केवल पढ़ने के लिए), `Commands` सहायक: `Has("accept_marriage")`, `Remove("accept_marriage")`, `ReplaceId("old_id", "new_id")`, `NpcReply.VerbOf(command)`.
- किसी भी लंबाई के 16 आदेश तक; खाली छोड़ दिए जाते हैं। प्रत्येक संपादन के साथ लॉग इन किया गया है `[MOD_API]`.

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

### कहीं और क्यों नहीं

- एआई प्रॉम्प्ट की शुरुआत, मिशन, JSON प्रारूप, साझा नियम। ये प्रत्येक NPC के लिए पहले वर्ण हैंः कोई भी परिवर्तन सभी के लिए पूरे एआई प्रॉंप्ट के कैश को रीसेट करता है। यही कारण है कि साझा भाग के अंत में विश्व शासन है।
- इसमें डालने से हर बदलाव की सीमा तक सब कुछ फिर से लिखा जाएगा। यही कारण है कि इतिहास के पीछे चरित्र नोट हैं।
- वार्तालाप इतिहास के अंदर। इतिहास इसके अंत में बढ़ता है और इसे टुकड़ों में कैश से पढ़ा जाता है; अंदर डालने से विंडो बदल जाएगी। इतिहास में लिखना केवल अनुलग्नक है (`AddHistoryNote`).
- फ़ील्ड `response` और उत्तर फ़ील्ड विवरण। यह कैश साझा भाग है, और उत्तर प्रारूप को बदलना AI Influence के स्वयं के पार्सिंग को तोड़ देगा।
- सेवा संकेत (अगले स्पीकर का चयन, स्मृति सारांश) । छोटा कैश और एक सख्त उत्तर प्रारूप; अतिरिक्त मॉड्यूल वहाँ होने का कोई कारण नहीं है।

---

## 🎬 दृश्य, मिशन और सीधी बातचीत (API 2)

`AIInfluenceApi.Scene` एक लाइव दृश्य (शहर, महल, गांव, नक्शा वार्ता) में काम करता है। केवल मुख्य धागा। व्यक्ति आईडीः गेम हीरो आईडी या `scene_agent_N`. प्रत्येक कॉल वापस आता है `false` जब यह नहीं किया जा सकता है (कोई दृश्य नहीं, व्यक्ति यहां नहीं है, एक लड़ाई चल रही है) ।

| कॉल | यह क्या करता है |
|---|---|
| `Scene.ApproachPlayer(modId, personId, situation)` | व्यक्ति खिलाड़ी के पास जाता है और पहले बात करता है `situation` — वे क्या के लिए आए थे, उन्हें बताया उनके अपने कारण के रूप में (अंग्रेजी). |
| `Scene.StartNpcTalk(modId, personId, otherId, purpose)` | व्यक्ति दूसरे व्यक्ति के पास जाता है और वे इसके बारे में बात करते हैं `purpose`; खिलाड़ी सुन सकता है। |
| `Scene.SubmitPlayerLine(modId, text)` | प्लेयर के सर्कल में प्लेयर के लिए एक पंक्ति कहती है (जैसे आवाज इनपुट से) । |
| `Scene.SubmitPlayerAct(modId, act)` | खिलाड़ी के सर्कल में शब्दों के बिना खिलाड़ी का एक दृश्यमान कार्यः `bows deeply`, `winks at her`. |

---

## 🦠 बीमारियाँ (API 2)

`AIInfluenceApi.Diseases` यह आधुनिकता की बीमारी प्रणाली हैः बस्तियों में प्रकोप, बीमार नायक और सैनिक, संगरोध। केवल मुख्य धागा। जब खिलाड़ी ने रोग प्रणाली को बंद कर दिया है (`Features.Diseases == false`), रिक्त सूचियों को पढ़ता है और रिटर्न लिखता है `false`/`null`. सब कुछ मॉड के अपने नियमों का पालन करता हैः प्रतिरक्षा, उपचार, प्रसार, गंभीरता से मृत्यु 3+ (प्रगति से 80% संभव, निश्चित रूप से 100%), गंभीरता के बाद स्थायी प्रभाव 4–5. अस्पतालों, जड़ी बूटियों, पाठ्यक्रमों और प्रभाव की ताकतः "अस्पतालों, हर्बल और उपचार (API 4)" देखें।

पढ़ना

| कॉल | यह क्या लौटाता है |
|---|---|
| `Diseases.GetActive()` | सभी सक्रिय रोगः प्रकोप और मौसमी (`DiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity` 1–5, `SettlementId` (`null` के लिए मौसमी), `SpreadRate`, `DurationDays`, `DaysLeft`, `Quarantined`) । |
| `Diseases.Get(diseaseId)` | एक रोग, या `null` जब अज्ञात या समाप्त हो गया हो। |
| `Diseases.GetHeroDiseases(heroId)` | खेल नायक अब क्या बीमार है (`HeroDiseaseInfo`: `DiseaseId`, `Name`, `Severity`, `Progress` 0–100, `Treated`, `InfectedDay`). |
| `Diseases.GetPartyDiseases(partyId)` | बीमार सैनिक और सैनिक समूह के कैदी (`PartyDiseaseInfo`: `InfectedTroops`, `Progress`, `Prisoners`) । |
| `Diseases.IsQuarantined(settlementId)` | क्या बस्ती को क्वारंटीन में रखा गया है (एक बीमारी के कारण या आदेश द्वारा) । |

लेखन

| कॉल | यह क्या करता है |
|---|---|
| `Diseases.StartOutbreak(modId, new DiseaseDraft { … })` | एक बस्ती में एक नया प्रकोप; वहां से यह किसी भी अन्य की तरह लोगों, सैनिक समूहों और आसपास के स्थानों पर फैलता है। आवश्यकताएं `Name`, `Description`, `SettlementId`; बाकी वैकल्पिक हैंः `Type`, `Severity`, `DurationDays`, `SpreadRate`, दंड (`PhysicalSkillPenalty`, `CombatDamageModifier`, `CombatDefenseModifier`, `CombatSpeedModifier`, `MapSpeedModifier`, `MoraleModifier`), `DeathChance`. मानों को खिलाड़ी के MCM सीमाओं पर चिपकाया जाता है। रोग आईडी लौटाता है। एक प्रकोप अपने आप में कोई खबर नहीं हैः यदि लोगों को पता होना चाहिए, तो कॉल करें `World.ReportLocalNews` या `World.PublishEvent`. |
| `Diseases.SpreadTo(modId, diseaseId, settlementId)` | एक बीमारी को दूसरे बस्ती में ले जाता है (एक नई, एक ही बीमारी का एक छोटा प्रकोप, जब एक कारवां इसे लाता है) । `null` जब जगह पहले से ही एक बीमारी है। |
| `Diseases.InfectHero(modId, heroId, diseaseId)` | खेल के नायक को संक्रमित करता है। `false` एक बच्चे के लिए, एक खेल नायक जो पहले से ही इसे है, इससे पहले ठीक हो गया है या प्रतिरक्षा है |
| `Diseases.InfectParty(modId, partyId, diseaseId, count)` | एक सैनिक समूह के स्वस्थ सैनिकों तक `count` को संक्रमित करता है। |
| `Diseases.CureParty(modId, partyId, diseaseId = null)` | रोगी सैनिक और एक सैनिक समूह के कैदी अगले दैनिक चेक पर ठीक हो जाते हैं। |
| `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` | प्रकोप अब समाप्त हो जाता है, जैसे कि इसका समय समाप्त हो गया; के साथ `cureEveryone` बीमार भी ठीक हो जाते हैं. |
| `Diseases.ChangeProgress(modId, heroId, diseaseId, delta)` | एक खेल नायक की बीमारी प्रगति को स्थानांतरित करता हैः नकारात्मक मदद करता है, सकारात्मक बिगड़ता है। 0 पर खेल के नायक अगले दैनिक चेक पर ठीक हो जाता है; 80 से गंभीरता 3+ की बीमारी मार सकती है, 100 पर यह मारती है। `diseaseId = null` — उनकी सभी बीमारियों। नई प्रगति को लौटाता है। |
| `Diseases.CureHero(modId, heroId, diseaseId = null)` | प्राकृतिक वसूली के रूप में तुरंत ठीक करता हैः उस रोग के प्रति प्रतिरक्षा, गंभीरता के स्थायी प्रभाव 4–5 बने रहना। |
| `Diseases.SetQuarantine(modId, settlementId, quarantined, days = 0)` | किसी बस्ती को क्वारंटीन कर देता है या उसे उठाता है, जो भी उसका मालिक हो (शासक के आदेश की तरह) `days = 0` — जब तक उठाया नहीं जाता। |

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

## 🏥 अस्पताल, जड़ी-बूटियाँ और उपचार (API 4)

`AIInfluenceApi.Hospitals` और नई `AIInfluenceApi.Diseases` कॉल मॉड की दवा को कवर करते हैं क्योंकि AI Influence 7.0.5. केवल मुख्य धागा। रोग प्रणाली बंद होने के साथ, रीड्स खाली हैं और रिटर्न लिखते हैं `false`/`null`. विशेषता ध्वजः `Features.Hospitals`.

यह कैसे काम करता हैः
- अस्पताल. प्रत्येक शहर में एक "अस्पताल" भवन है और प्रत्येक महल में एक "इंफेक्ट्री", स्तर 1–3 है। खिलाड़ी और एआई उन्हें बनाते हैं। एक नए खेल में हर राज्य की राजधानी एक स्तर 3 अस्पताल के साथ शुरू होता है.
- अस्पताल उपचार सामान्य जड़ी बूटियों के साथ उपचार है, x1.0 हर जगह (7.1 के बाद से यह अस्पताल के स्तर या पूंजी पर निर्भर नहीं करता है) । कोई आम जड़ी बूटियां नहीं, कोई अस्पताल उपचार नहीं। केवल इस कोर्स के लिए खरीदी गई जड़ी बूटियां ही बेहतर होती हैंः दुर्लभ x1.3, मूल्यवान x1.6, असाधारण x2.0, पौराणिक x2.5.
- अस्पताल का स्तर डॉक्टर को निर्धारित करता है (मेडिसिन 30/80/140, एक गांव के चिकित्सक 30; गवर्नर के स्वच्छ बुनियादी ढांचे और रोगी के अच्छे आवास उसे एक कदम बढ़ाते हैं, 200 तक) और यह कितनी और कौन सी जड़ी बूटियां बनाता है। एक राजधानी 25% अधिक जड़ी बूटियां बनाती है और अकेले पौराणिक (स्तरीय 3 अस्पताल के साथ) बनाती है।
- क्या ठीक हो जाता है। अस्पताल में इलाज गंभीरता को ठीक करता है 1–3. गंभीरता 4 दुर्लभ जड़ी बूटियों या मजबूत की जरूरत है, गंभीरता 5 केवल असाधारण या पौराणिक है। कमज़ोर रुख से बीमारी रोक जाती है।
- अस्पताल उपचार की कीमत अपनी तरह के अन्य लोगों (x 0.7–1.6; एक गांव अपने शहर का भुगतान करता है 80%) और आम जड़ी बूटियों के स्टॉक की तुलना में जगह की समृद्धि का अनुसरण करती है।
- अस्पताल हर दिन जड़ी बूटियों को स्टॉक में बदल देते हैं। गांवों को अपने शहर से आम, दुर्लभ और मूल्यवान जड़ी बूटियां मिलती हैंः शहर के सभी गांवों को एक साथ अपने वर्तमान स्टॉक का 20% रखना पड़ता है, समान रूप से साझा किया जाता है। स्टॉक एक दिन में 5% खराब हो जाते हैं; शहर के लोग और गाँव के लोग उनका उपयोग करते हैं।
- एक खेल नायक के पाठ्यक्रम या एक सुरक्षा 1 बंडल लेता है; सैनिकों प्रति बीमार सैनिक 0.2 बंडल लेते हैं। स्टॉक अंशात्मक हैः एक जड़ी बूटी पाठ्यक्रम को कवर करते हुए इलाज करती है (0.9 बंडलः चार सैनिक, एक खेल नायक नहीं) ।
- AI हर बीमारी का इलाज करता है और कोई भी मुफ्त में इलाज नहीं किया जाता हैः एक खेल नायक भुगतान करता है (एक प्रभु को अपने ही बटुए से मदद मिलती है), एक कारवां, अपने गांव के प्रमुख के माध्यम से ग्रामीण, अपनी बस्ती के मालिक के माध्यम से एक गश्ती।
- जड़ी बूटी की पहचानः `herb_common`, `herb_rare`, `herb_valuable`, `herb_exceptional`, `herb_legendary`.

पढ़ना

| कॉल | रिटर्न |
|---|---|
| `Hospitals.GetMedicalLevel(settlementId)` | `MedicalLevelInfo`: `MedicalLevel` (हमेशा 1.7.1 के बाद सेः अस्पताल में उपचार कितनी दूर तक पहुंचता है), `HospitalLevel` 1–3 (0 एक गांव के लिए), `HospitalBuildingId`, `IsCapital`, `DoctorMedicine` (डॉक्टर, गवर्नर पर्क गिनती), `CareQuality` (हमेसा 1.0 से 7.1), `CareShortOfHerbs` (0.2 सामान्य जड़ी बूटियों के तहतः यहां कोई अस्पताल उपचार नहीं है) । |
| `Hospitals.GetHerbs()` | पांच जड़ी-बूटियों (`HerbInfo`): `Id`, `Name`, `Strength` 1–5, `TreatmentQuality`, `CuresUpToLevel` 1–3 (जिसकी गंभीरता इस जड़ी-बुटी के साथ उपचार करता हैः 2 — गंभीरता 4, 3 — एक प्लेग), `ImmunityBonus`, `ProtectionDays`, आधार मूल्य, `MadeFromHospitalLevel`. |
| `Hospitals.GetHerbStock(settlementId)` | एक शहर, महल या गांव का स्टॉक (`HerbStockInfo`): `Stock` बंडलों में, `DailyIncome`, `Normal` (इसकी कीमत वहां x1 हैः एक शहर या महल के लिए 10 उत्पादन दिन; एक गांव के लिए उसके शहर के 20% स्टॉक का हिस्सा), `Limit`, `PriceFactor` (x0.8–x1.75), `ProtectionPrice`. |
| `Diseases.GetProtection(heroId)` | एक खेल नायक की रक्षा करने वाली जड़ी बूटी अब (`ProtectionInfo`: `HerbId`, `ImmunityBonus`, `DaysLeft`) या `null`. |
| `Diseases.GetHeroEffects(heroId)` | एक खेल नायक की सभी बीमारियां अब क्या ले जाती हैं, एक साथ (`DiseaseEffectsInfo`: क्षति, कवच, लड़ाई की गति, सटीकता, नक्शे की गति गुणक, मनोबल, शारीरिक कौशल) । प्रत्येक रोग उतना ही मजबूत होता है जितना उसकी प्रगति होती है (आधे 0%, 100% पूर्ण); गंभीर रोगों के स्थायी प्रभाव शामिल हैं। |

मौजूदा आंकड़ों में नए फ़ील्ड मिले:
- `DiseaseInfo.RequiredMedicalLevel` और `DiseaseInfo.Effects` (पूर्ण शक्ति);
- पर `HeroDiseaseInfo` और `PartyDiseaseInfo`:
  - `RequiredMedicalLevel`;
  - `EffectStrength` 0.5–1;
  - `Course`: `none`, `curing`, `holding` (यह केवल रोग को रोकता है) या `aftercare`;
  - `CourseDaysLeft`, `CourseHerbId`;
- एक सैनिक समूह पर, भी `Treated`.

लेखन

| कॉल | यह क्या करता है |
|---|---|
| `Hospitals.AddHerbs(modId, settlementId, herbId, bundles)` | एक जगह (एक कारवां, एक जड़ी बूटियों की खोज) में जड़ी बटियों को लाता है, एक बार में 10000 तक, यदि आप चाहते हैं तो उत्पादन सीमा से ऊपर। नया स्टॉक लौटाता है। |
| `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` | जड़ी बूटियों को दूर ले जाता है (एक चोरी, आग, एक आवंटन), कभी भी शून्य से नीचे नहीं। |
| `Hospitals.SetHospitalLevel(modId, settlementId, level)` | अस्पताल या नर्सरी का स्तर 1–3 सेट करता है, जैसे कि यह बनाया गया हो या क्षतिग्रस्त हो गया हो। निर्माण स्थलों को बनाए रखा गया है। `false` एक गांव के लिए। |
| `Diseases.StartTreatment(modId, heroId, diseaseId, settlementId, herbId = null, payerId = null)` | एक जगह पर एक खेल नायक की एक बीमारी के लिए एक कोर्स शुरू करता है, जैसा कि अस्पताल करेगा। `herbId = null` — अस्पताल उपचार (सामान्य जड़ी बूटियों, x1.0), अन्यथा अपने स्टॉक से एक जड़ी-बूटी; पाठ्यक्रम अपने जड़ी-बुटी के बंडल लेता है (`false` जब कोई नहीं है) । `payerId` सामान्य मूल्य (`false` जब सोने की कमी होती है), `null` — मुफ्त में भुगतान करता है। बीमारी के लिए बहुत कमजोर जड़ी बूटी केवल इसे पकड़ती है। `false` एक कोर्स या उसके बाद की देखभाल चल रही है। |
| `Diseases.StartTroopTreatment(modId, partyId, diseaseId, settlementId, herbId = null, payerId = null, prisoners = false)` | एक सैनिक समूह के बीमार सैनिकों (या कैदियों) के लिए भी ऐसा ही हैः बीमारी की सबसे खराब अप्रचलित लहर के लिए एक कोर्स (लहरें अपनी प्रगति को बनाए रखती हैं और शामिल नहीं होती हैं), 0.2 बंडल प्रति बीमार सैनिक; `false` जब स्टॉक पूरी लहर को कवर नहीं करता है। |
| `Diseases.StopTreatment(modId, heroId, diseaseId = null)` / `StopTroopTreatment(modId, partyId, diseaseId = null, prisoners = false)` | पाठ्यक्रम और देखभाल के बाद अब समाप्त हो गया है (कोई भी, केवल आपका नहीं) । कुछ भी वापस नहीं किया जाता है। |
| `Diseases.GiveProtection(modId, heroId, herbId, days = 0)` | एक जड़ी बूटी के साथ एक खेल नायक की रक्षा करता है, मुक्त और एक स्टॉक से नहीं (एक उपहार, आपके मॉड का एक दवाई): `days` (0 = जड़ी बूट्टी की अपनी अवधि, अधिकतम 365) के लिए उसके प्रतिरक्षा बोनस। पुरानी सुरक्षा को बदल देता है। |
| `Diseases.RemoveProtection(modId, heroId)` | जड़ी बूटी की सुरक्षा दूर ले जाता है। |

```csharp
// A herbalist's caravan brings rare herbs to Pravend
AIInfluenceApi.Hospitals.AddHerbs("my_mod", "town_V1", "herb_rare", 20);

// A lord with a plague is treated with the legendary herb at his own cost, if the place has it
var plague = AIInfluenceApi.Diseases.GetHeroDiseases("lord_1_1").FirstOrDefault(d => d.Severity >= 5);
if (plague != null)
    AIInfluenceApi.Diseases.StartTreatment("my_mod", "lord_1_1", plague.DiseaseId, "town_V1", "herb_legendary", payerId: "lord_1_1");
```

---

## ⚔️ युद्ध और सेना की कमान (API 6)

मैदान की लड़ाई में (और बस्तियों के भीतर सशस्त्र लड़ाई में) लॉर्ड्स एआई के माध्यम से अपने सैनिकों का आदेश देते हैं "बैटल रणनीति एआई" सेटिंग। `AIInfluenceApi.Battle` एक अतिरिक्त मॉड्यूल क्षेत्र को पढ़ने, आदेशों को सुनने, अपना खुद का देने और कमांडरों को नए आदेश सिखाने देता है।

यहाँ सब कुछ केवल इस तरह की लड़ाई के भीतर काम करता है और केवल मुख्य धागे पर। बाहर यह रिटर्न `null` या एक खाली सूची पढ़ता है और रिटर्न `false` लिखता है। क्या खिलाड़ी के पास सिस्टम पर हैः `AIInfluenceApi.Features.BattleTactics`

एक संरचना का हर जगह एक नाम हैः `T<team index>F<slot>`, उदाहरण के लिए `T1F2`. यह पूरी लड़ाई के लिए एक ही रहता है. खेल वस्तुः `Mission.Current.Teams.First(t => t.TeamIndex == info.TeamIndex).GetFormation((FormationClass)info.FormationIndex)`.

### पढ़ना

| कॉल | देता है |
|---|---|
| `Battle.Get()` | `BattleInfo`: समय, टीमें, प्रत्येक अपने कमांडर और संरचनाओं के साथ |
| `Battle.GetFormation("T1F2")` | एक संरचना |
| `Battle.GetCommanders()` | कौन अब एआई के माध्यम से कमांड करता है, कौन से गठन, उसकी अंतिम योजना |
| `Battle.IsActive` | क्या एआई कमांड के साथ लड़ाई चल रही है |

`BattleFormationInfo`: `Kind` (पैदल सेना, तीरंदासियों ...), `Men`, `Lost`, `LostLastMinute`, `Morale`, `Tier`, `X`/`Y`, `Bowshot`, `Movement` (चार्ज, आगे बढ़ें, आगे बढ़ो, पकड़ो, वापस गिरो, पीछे हटो), `MoveX`/`MoveY`, `TargetId`, `Arrangement`, `CustomOrder`, `HoldingFire`, `Dismounted`, `Combat` (बंद, संग्राम, अंडर-रेंज, लड़ो, भागो), `CaptainId`, `NearestEnemyId`, `NearestEnemyDistance`, `Word` (कप्तान के शब्द में स्थायी क्रम) ।

`Control` — जो अब गठन के लिए निर्णय लेता हैः `player`, `ai_commander` (एआई के माध्यम से मेजबान का स्वामी), `ai_captain` (एआई द्वारा अपना खुद का कप्तान), `native` (खेल की लड़ाई एआई), `mod` (एक ऐड-ऑन मॉड्यूल के आदेश द्वारा आयोजित) ।

### आदेश

```csharp
// Cavalry T1F3 charges the enemy archers T0F2; for 60 seconds its own commander leaves the order alone.
bool ok = AIInfluenceApi.Battle.GiveOrder("my.mod",
    new BattleOrder { Formation = "T1F3", Movement = "charge", Target = "T0F2" },
    out string refusal, holdSeconds: 60);

// Give the formation back to its commander (or to the game's battle AI when it has none).
AIInfluenceApi.Battle.ReleaseFormation("my.mod", "T1F3");
```

शब्द वे हैं जिनका उपयोग एआई कमांडर करते हैंः `Movement` — `charge`, `advance`, `move` (आवश्यकताएं `X` और `Y`), `hold`, `fall_back`, `follow`, `retreat`, `auto` (खेल की लड़ाई एआई पर लौटें); `Arrangement` — `line`, `shield_wall`, `loose`, `circle`, `square`, `skein`, `column`, `scatter`; `Form` — `deep`, `wide`, `wider`; `Firing` — `fire_at_will`, `hold_fire`; `Mount` — `mount`, `dismount`. केवल जो कुछ निर्धारित है वह बदलता है।

- किसी भी टीम के किसी भी गठन का आदेश दिया जा सकता है।
- `holdSeconds` एक गठन के लिए मायने रखता है जिसके पास अपना स्वयं का एआई कमांडर या कप्तान हैः वह आदेश को इतने लंबे समय तक अकेला छोड़ देता है। बिना एक गठन आदेश को तब तक बनाए रखता है जब तक आप इसे जारी नहीं करते।
- जब आदेश निष्पादित नहीं होता है, `GiveOrder` रिटर्न `false` और `refusal` क्यों कहता है (क्षेत्र के बाहर एक बिंदु, कोई रास्ता नहीं है, गठन पहले से ही ऐसा करता है, एक और ऐड-ऑन मॉड्यूल का वीटो) ।

| कॉल | क्या | वापस ले लो |
|---|---|---|
| `GiveOrder(modId, order, out refusal, holdSeconds)` | एक गठबंधन को आदेश | `ReleaseFormation` |
| `TellCaptain(modId, formationId, text, from)` | शब्द में एक स्थायी आदेशः कप्तान इसे अगले तक खुद करता है। एक सोचने वाले कप्तान के साथ एक गठन की जरूरत है | `ClearWord` |
| `SubmitPlayerCommand(modId, text)` | खिलाड़ी की ओर से बोलने वाला आदेश, जैसे Alt+B | — |
| `RequestDecision(modId, heroId, reason)` | कमांडर अपनी बारी के बजाय अब निर्णय लेता है; `reason` यह वही है जो उसे बताया जाता है ("बढ़ावा आ गया है") | — |
| `Shout(modId, heroId, text)` | मैदान पर एक खेल नायक इन शब्दों को चिल्लाता हैः संदेश लॉग, उसके सिर पर पाठ और आवाज एक ही सुनवाई नियमों का पालन करते हैं | — |

### कमांडरों को क्या बताया जाता है

| कॉल | जहां यह जाता है | के साथ हटाएं |
|---|---|---|
| `SetRules(modId, text)` | सभी एआई कमांडरों के लिए लड़ाई के नियम (अंग्रेजी में, कोई लंबाई सीमा नहीं), खिलाड़ी के अपने नियम फ़ाइल के बाद | `SetRules(modId, null)` |
| `SetCommanderNote(modId, heroId, text)` | एक कमांडर या कप्तान के लिए एक नोट, उसके प्रत्येक निर्णय पर दिखाया गया (लंबाई सीमा नहीं) | `SetCommanderNote(modId, heroId, null)` |

नियम कमांडर के एआई प्रॉम्प्ट के निश्चित भाग में बैठते हैंः उन्हें शायद ही कभी बदल दें, हर बदलाव कमांडरों को इसे पूरा फिर से पढ़ना पड़ता है। नोट बदलते भाग में बैठते हैं और कुछ नहीं तोड़ते हैं।

### कौन कमांड करता है

| कॉल | क्या | के साथ रद्द |
|---|---|---|
| `SetTeamAiCommand(modId, teamIndex, false)` | एक टीम के लिए एआई कमांड को बंद करता हैः खेल की लड़ाई एआई अपनी संरचनाओं का नेतृत्व करता है, कोई अनुरोध नहीं | उसी कॉल के साथ `true` |
| `SetHeroAiCommand(modId, heroId, false)` | एक ही खेल नायक, कमांडर या कप्तान के लिए समान | उसी कॉल के साथ `true` |
| `SetCommander(modId, teamIndex, heroId)` | एक टीम के कमांडर का नाम (उस टीम में मैदान पर जीवित खेल नायक) | `SetCommander(modId, teamIndex, null)` |

यह सब लड़ाई समाप्त होने तक चलता है। खिलाड़ी का आदेश नहीं लिया जा सकता है।

### अपने आदेश

एक एड-ऑन मॉड्यूल कमांडरों को एक नया आदेश सिखा सकता है - एक चाल, एक गठन आकार या कुछ और। आदेश अंतर्निहित लोगों के बगल में सूचीबद्ध है, एक AI कमांडर इसे स्वयं चुनता है जब वह उपयुक्त लगता है, और आपका कोड इसे निष्पादित करता है। खिलाड़ी भी इसका प्रयोग कर सकता है जब वह शब्दों में आदेश देता है।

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

| `Kind` | AI इसे कैसे लिखता है | के लिए |
|---|---|---|
| `Movement` | `"movement": "feigned_retreat"` | आंदोलन या लड़ाई का एक तरीका; वर्तमान आंदोलन क्रम की जगह लेता है |
| `Arrangement` | `"arrangement": "tortoise"` | गठन का आकार |
| `Extra` | `"special": "war_cry"` | सामान्य क्षेत्रों के बगल में कुछ और |

- नामः छोटे अक्षर, अंक और `_`, 2 से 40 अक्षर, अंतर्निहित आदेशों और अन्य अतिरिक्त मॉड्यूल के आदेशों से भिन्न।
- `Description` आवश्यक हैः मॉडल सीखता है कि आदेश क्या करता है और यह अकेले उसी से कब फिट होता है। इसे अंग्रेजी में लिखिए, एक या दो वाक्य।
- `Execute` कमांडर द्वारा दिए जाने पर `FormationId`, `TeamIndex`, `FormationIndex`, `CommanderId`, `Argument`, और `TargetId` और `X`/`Y` प्राप्त करता है।
- वापसी `true` जब सैनिकों ने आदेश लिया. अस्वीकार करने के लिए, वापस `false` और भरें `Refusal`: एआई कमांडर को कारण बताया जाता है और फिर से निर्णय लेता है।
- आप स्वयं सैनिकों को स्थानांतरित करते हैं। यदि चाल में समय लगता है, तो इसे अपने से चलाएं `MissionBehavior`; जबकि एक `Movement` आदेश चल रहा है, कमांडर की फील्ड रिपोर्ट में यह दर्शाया गया है कि प्रशिक्षण "झूठ_पछाड़" कर रहा है और `BattleFormationInfo.CustomOrder` इसका नाम है। अगले आंदोलन आदेश इसे साफ करता है।
- आदेश हटाएँः `UnregisterOrder(modId, name)`

### युद्ध की घटनाएँ

`AIInfluenceApi.Battle.<Event> += ...` के साथ साइन अप करें। सभी मुख्य धागे पर आते हैं।

| घटना | जब |
|---|---|
| `Started` / `Ended` | एआई कमांड के साथ एक लड़ाई शुरू / समाप्त |
| `OrderChecking` | एक आदेश (एआई कमांडर का, खिलाड़ी का बोलने वाला या एक अतिरिक्त मॉड्यूल का) निष्पादित होने वाला है। `Cancel = true` इसे रोकता है; कमांडर को सूचित किया जाता है `CancelReason` |
| `OrderGiven` | एक आदेश निष्पादित किया गया था; `Order` केवल वही है जो वास्तव में बदल गया है |
| `ShoutChecking` | एक कमांडर चिल्ला रहा हैः `Text` बदला जा सकता है, `Cancel = true` उसे चुप रखता है |
| `CommanderShouted` | एक कमांडर ने चिल्लाया; `PlayerNear` — क्या खिलाड़ी ने सुना |
| `CommanderChanged` | एक टीम का कमांडर बदल गया |
| `WordGiven` | एक कप्तान को शब्दों में एक स्थायी आदेश दिया गया था (खिलाड़ी, एआई कमांडर या एक अतिरिक्त मॉड्यूल द्वारा) |
| `PlayerCommanded` | खिलाड़ी ने शब्दों में एक आदेश दिया (एआई इसे आदेश में बदलने से पहले) |

```csharp
// The king forbade retreat: nobody leaves the field.
AIInfluenceApi.Battle.OrderChecking += info =>
{
    if (info.Order.Movement == "retreat") { info.Cancel = true; info.CancelReason = "the king forbade retreat"; }
};
```

## 👶 जन्म और माता-पिता का संबंध (API 6)

खंड `AIInfluenceApi.Family`। केवल मुख्य धागा; प्लेयर `main_hero` आईडी में है।

कैसे AI Influence खेल के डेटा के बारे में लोग क्या जानते हैं. सत्य को अलग रखा जाता है और केवल माँ को बताया जाता है।

- एक विवाहित महिला का दूसरे पुरुष से बच्चा उसके पति के रूप में पिता के रूप में लिखा जाता है, बच्चा उनके वंश में रहता है। केवल माँ असली पिता को जानती है।
- एक अविवाहित महिला (जिसके पास एक वंश है) — खेल के आंकड़ों में बच्चे का कोई पिता नहीं है और वह मां के वंश में रहता है। एक पिता तब प्रकट होता है जब उसका नाम दिया जाता हैः माँ के वचन से और पुरुष की सहमति से, उसे बच्चे को देकर, या माँ से विवाह करके।
- जो पिता हो सकता है. मॉड अंतरंगता की एक पत्रिका रखता है. गर्भधारण के दौरान`ConceptionWindowDays` महिला के साथ यौन संबंध रखने वाला पुरुष जन्म के बारे में उसके निकटतम व्यक्ति के रूप में सुनता है और जानता है कि बच्चा उसका हो सकता है। केवल ऐसे व्यक्ति (या वास्तविक पिता) का नाम अपने आप में एक NPC द्वारा रखा जाएगा।
- खेल में एक बच्चा केवल मृत जन्म के रूप में मर जाता हैः कोई खेल नायक मौजूद नहीं है। इस तरह के जन्म के पिता का नाम भी कहा जा सकता है, जबकि इसका रिकॉर्ड 21 दिनों का है।

### पढ़ना

| कॉल | रिटर्न |
|---|---|
| `Family.GetParentage(childId)` | `ParentageInfo`: `MotherId`, `FatherId` (पिता को लोग जानते हैं; `null` — कोई नाम नहीं), `RealFatherId` (पिता को केवल माँ जानती है, जब अलग हो), `MaybeFatherIds` (किसे नाम दिया जा सकता है), `ClanId`, `IsAlive`, `IsMinor` |
| `Family.GetRecentBirths()` | पिछले 21 दिनों के जन्म और समाचार "एक पिता का नाम लिया गया था" (`IsNaming`), सबसे नया पहलाः `BirthInfo` के साथ `MotherId`, `FatherId`, `RealFatherId`, `MaybeFatherIds`, `ChildIds`, `Stillborn`, `DaysAgo`, `SettlementId` |
| `Family.GetChildrenWithoutFather(motherId)` | इस माँ के जीवित बच्चे जिनके पिता का नाम नहीं है |
| `Family.GetIntimacies(womanId)` | जर्नल "कौन इस महिला के साथ सोया और कब" (`IntimacyRecord`: `ManId`, `DaysAgo`); लगभग गर्भावस्था की लंबाई के लिए रखा गया |
| `Family.ConceptionWindowDays` | गर्भधारण के बाद से कितने दिन एक पुरुष को लगता है कि बच्चा उसका है (3 सामान्य 36 दिन की गर्भावस्था के साथ) |

### लेखन

| कॉल | यह क्या करता है | इसे वापस ले जा रहा है |
|---|---|---|
| `Family.NoteIntimacy(modId, womanId, manId, daysAgo = 0)` | पत्रिका में एक अंतरंगता लिखता हैः एक अतिरिक्त मॉड्यूल के लिए अपनी अंतरंगता के साथ (दो के बीच NPCs, कहते हैं) । कोई गर्भावस्था शुरू नहीं होती | `Family.ForgetIntimacy(modId, womanId, manId)` — कितनी प्रविष्टियों को हटाया गया है |
| `Family.NameFather(modId, childId, manId)` | लोगों के सामने एक आदमी को पिता का नाम देता हैः वह खेल में पिता के रूप में लिखा जाता है, बच्चा वहीं रहता है जहां वह रहता है। एक अतिरिक्त मॉड्यूल किसी भी जीवित वयस्क पुरुष का नाम ले सकता है; यदि वह वास्तविक पिता नहीं है, तो वास्तविक व्यक्ति मां के साथ रहता है। `false` जब कोई पिता पहले से ही नामित है | `Family.UnnameFather(modId, childId)` |
| `Family.UnnameFather(modId, childId)` | पिता को फिर से लोग नहीं जानते हैं; जो व्यक्ति लिखा गया है वह वास्तविक पिता के रूप में रहता है, जो मां को ज्ञात है। `false` माता के पति के बच्चे के लिए | `Family.NameFather` |
| `Family.SetRealFather(modId, childId, manId)` | केवल माँ ही पिता को जानती है। जो लोग जानते हैं उसमें कुछ भी नहीं बदलता | `null` के साथ एक ही कॉल |
| `Family.AddMaybeFather(modId, childId, manId)` | बिना किसी बच्चे के पिता के नाम पर जाने वाले लोगों में एक पुरुष को जोड़ता है | `Family.RemoveMaybeFather(modId, childId, manId)` |
| `Family.HandOver(modId, childId, toParentId)` | एक नाबालिग बच्चे को अपने दूसरे माता-पिता के वंश में एक ही नियम के अनुसार ले जाता हैः वे उसकी माँ और पिता हैं, एक-दूसरे से शादी नहीं करते हैं, बच्चा दाता के वंश में रहता है। एक पिता का नाम अभी तक नहीं रखा गया है इस नाम से है | इसे दूसरी तरफ दे दो |

### घटनाएँ

`AIInfluenceApi.Family.Events.<Event> += ...` के साथ साइन अप करें।

| घटना | जब |
|---|---|
| `PaternityDeciding` (`BirthDecision`) | खेल ने अभी एक बच्चे को जन्म दिया है (या एक मृत जन्म) और मॉड ने अभी तक कुछ भी नहीं बदला है। `Handling` इसमें वह है जो मॉड करने जा रहा हैः `Vanilla`, `HusbandAsFather` या `MotherAlone`. सेट `Vanilla` खेल के निर्णय के अनुसार पिता और वंश को रखने के लिए। जन्म की खबर किसी भी तरह से दर्ज की जाती है |
| `ChildBorn` (`BirthInfo`) | एक जन्म दर्ज किया गया थाः जो लोग पिता के लिए लेते हैं, वह वास्तव में कौन है, जो बच्चे को अपने |
| `FatherNamed` (`FatherNamedInfo`) | एक पिता का नाम लोगों के सामने रखा गया था। `By`: `Word` (माँ का शब्द और पुरुष की सहमति), `HandOver`, `Marriage`, `Mod`. मृत जन्म वाले बच्चे के लिए `ChildId` `null` है और `Stillborn` `true` है |
| `ChildHandedOver` (`ChildHandOverInfo`) | एक बच्चा अपने दूसरे माता-पिता के पास स्थानांतरित हो गयाः `FromId`, `ToId`, `FatherNamed` |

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

## 🌍 गेम की दुनिया में AI की गतिविधियाँ (API 8)

खंड `AIInfluenceApi.Embodiment` केवल मुख्य धागा; प्लेयर `main_hero` आईडी में है।

> प्रारम्भिक संस्करण। प्रणाली नई हैAI Influence 8.0 और बदल जाएगी। क्षमताओं के नाम और उनके फ़ील्ड को हार्ड-कोड न करें — उन्हें `Embodiment.GetCapabilities()`. से पढ़ें।

यह कैसे काम करता है AI Influence. एक खोज, एक विश्व घटना या एक शासक के बयान का पाठ एक अलग एआई अनुरोध द्वारा पढ़ा जाता है जो यह तय करता है कि गेम में इसका क्या दिखाई देता है। परिणाम एक चरणबद्ध परिदृश्य है एक पाठ के लिए एक रिकॉर्डः

- प्राणी (`Beings`) — कौन और पाठ किस बारे में बात करता है। या तो खेल से वास्तविक (एक खेल नायक, एक कुल, एक राज्य, एक बस्ती, एक छिपाने की जगह, एक सैनिक समूह) या वे जो एक विवरण से बने हैंः नक्शे पर एक सैनिक समूह, एक दृश्य में एक चीज, एक व्यक्ति, एक दृश्य के चिह्नित निवासियों।
- क्रियाएँ (`Runs`, परत `does`) — एक प्राणी क्या करता हैः यात्रा करता है, गश्त करता है, माल ले जाता है, एक सेना एकत्र करता है।
- घड़ी (`Runs`, परत `watch`) — क्या खेल ध्यान देना चाहिएः एक सैनिक समूह नष्ट, एक चीज उठाया, माल बेचा, एक कैदी मुक्त। एक घड़ी जो सच हो गई है वह है "चरण किया गया है।
- तथ्य (`Facts`) — जो पहले ही हुआ है, कोड द्वारा लिखी गई पंक्तियां। बाद की घटनाओं और बयानों को उन से लिखा जाता है, और पात्र उन से बोलते हैं।

एक मंचित परिदृश्य तब रहता है जब उसमें कुछ चल रहा है, फिर समाप्त हो जाता हैः वास्तविक लॉर्ड्स अपने व्यवसाय में वापस जाते हैं, सैनिक समूहों को एक गैरिज़ोन में शामिल करते हैं, चीजों को दृश्यों से हटा दिया जाता है। तथ्यों को रिकॉर्ड में रखा जाता है।

जो सिस्टम कभी नहीं करता है और न ही आपका मंचित परिदृश्यः यह युद्ध या शांति की घोषणा नहीं करता है, एक बस्ती की समृद्धि, भोजन या वफादारी को नहीं बदलता है, और लड़ाई, कैद या मौत के परिणाम का फैसला नहीं करता है। परिणाम केवल खेल से आते हैं।

सिस्टम चालू है या नहींः `Features.WorldActions` (विश्व घटनाओं, बयानों और अतिरिक्त मॉड्यूल के चरणबद्ध परिदृश्य) और `Features.AdvancedQuests` (प्रश्न) ।

### पढ़ना

| कॉल | रिटर्न |
|---|---|
| `Embodiment.GetActive()` | चरणबद्ध परिदृश्य जो चल रहे हैं या समाप्त हो रहे हैं, सबसे पुराने पहले`StagingInfo` |
| `Embodiment.GetAll()` | पूरा रिकॉर्ड, समाप्त भीः उनके तथ्यों को रखा जाता है |
| `Embodiment.Get(stagingId)` | id (`stage_12`) द्वारा एक चरणबद्ध परिदृश्य, समाप्त या नहीं |
| `Embodiment.GetBySource(source)` | एक स्रोत के सक्रिय चरणबद्ध परिदृश्यः `quest:<quest id>`, `event:<event id>`, आपका `mod:<modId>:<key>`. एक स्रोत में कई हो सकते हैंः एक खोज को उसके प्रत्येक अद्यतन पर फिर से पढ़ा जाता है |
| `Embodiment.GetOwn(modId, key = null)` | अपने अतिरिक्त मॉड्यूल के सक्रिय चरणबद्ध परिदृश्य; एक कुंजी के साथ केवल उसके नीचे उन |
| `Embodiment.GetFor(gameId)` | सक्रिय चरणबद्ध परिदृश्य जिसमें यह खेल नायक, सैनिक समूह, बस्ती, कुल या राज्य भाग लेता है |
| `Embodiment.IsCreatedParty(partyId)` | सेना समूह एक चरणबद्ध परिदृश्य द्वारा बनाया गया था और अभी भी अपने व्यवसाय के बारे में है |
| `Embodiment.IsLedParty(partyId)` | सैनिक समूह (वास्तविक प्रभु या एक बनाया गया) का नेतृत्व अभी एक मंचित परिदृश्य द्वारा किया जाता हैः उसके आदेश उसके स्वयं के नहीं हैं। अपने एआई को अकेला छोड़ दें, या चरणबद्ध परिदृश्य को पहले रद्द करें |
| `Embodiment.GetCapabilities()` | सब कुछ इंजन चल सकता है (`does`) और नोटिस (`watch`), के साथ क्षेत्रों और अर्थ — बहुत ही सूची एआई दिया गया है |
| `Embodiment.SourceOf(modId, key = null)` | आपके मंचित परिदृश्यों का स्रोतः `mod:<modId>` या `mod:<modId>:<key>` |

`StagingInfo`: `Id`, `Source`, `SourceKind` (`quest`, `event`, `statement`, `mod`), `SourceId` (क्वेस्ट या इवेंट का आईडी; एक ऐड-ऑन मॉड्यूल की कुंजी), `ModId`, `Key`, `AuthorId`, `What`, `Words` (पाठ स्वयं), `Beings`, `Runs`, `Facts`, `CreatedDay`, `Closing`, `Done`, `Description` (एक अंग्रेजी पंक्ति में चरणबद्ध परिदृश्य — जिस तरह से घटनाओं, बयानों और पात्रों को बताया जाता है) । यह एक स्नैपशॉट हैः जब आप इसे प्राप्त करते हैं तो यह बदलता नहीं है।

`StagedBeingInfo`: `Ref` (स्टेज किए गए परिदृश्य के भीतर एक छोटा नाम), `Kind` (`StagedBeingKinds`), `GameId` (खेल में आईडी; कई सैनिक समूहों वाले एक कुल के लिए अल्पविराम से अलग; `null` एक चीज के लिए और निवासियों के लिए), `Created` (स्टेज वाले परिदृश्य द्वारा बनाया गया, या वास्तविक), `Name`, `Count`, `SettlementId` और `Inside` (जहां एक चीज खड़ी है या निवासियों खड़े हैं), `GoodsItemId` (खेल आइटम एक चीज खिलाड़ी के हाथों में बन जाती है), `Gone`।

`StagedRunInfo`: `Layer` (`does` / `watch`), `Name` (क्षमता), `Who` (एक प्राणी का `Ref`), `Label` (एक घड़ी का लेबल), `State` (`waiting`, `running`, `done`, `failed`), `FailReason`, `Fields` (प्रवेश के पाठ के रूप में क्षेत्र), `Target` और `Progress` (एक घड़ीः यह कितनी इकाइयों के लिए इंतजार करता है और कितने किए जाते हैं ️ एक चीज के टुकड़े, सिक्के, पुरुष; एक साधारण घड़ी के लिए 1।)

### अस्वीकार और रद्द करना

| कॉल | यह क्या करता है |
|---|---|
| `Embodiment.Events.Checking` (`StagingCheck`) | एक चरणबद्ध परिदृश्य को स्वीकार करने के बारे में है mod या एक अतिरिक्त मॉड्यूल का; अभी तक कुछ भी नहीं किया गया है। `check.Refuse("reason")` सभी को रोकता हैः खोज, घटना या कथन सरल शब्दों में रहता है |
| `Embodiment.Cancel(modId, stagingId)` | किसी भी चरणबद्ध परिदृश्य को कम करता हैः कार्य रुक जाते हैं, लॉर्ड्स अपने स्वयं के व्यवसाय में वापस जाते हैं, सैनिकों के समूहों को घर चलना पड़ता है, चीजों को हटा दिया जाता है। रिकॉर्ड किए गए तथ्य बने रहें। खोज या घटना जिसका मंचित परिदृश्य आप रद्द किया है सादा पाठ के रूप में जारी है |
| `Embodiment.CancelOwn(modId, key = null)` | अपने ऐड-ऑन मॉड्यूल के चरणबद्ध परिदृश्यों को कम करता है; वापस करता है कि कितने |

### अपने स्वयं के मंचन परिदृश्य

प्रवेश करने के लिए दो तरीके. दोनों "एआई एक्ट्स इन द वर्ल्ड" सेटिंग चालू होने के दौरान काम करते हैं; यदि इसे बाद में बंद कर दिया जाता है, तो चरणबद्ध परिदृश्य किसी भी अन्य की तरह समाप्त होता है।

तैयार, कोई एआई नहीं — `Embodiment.Stage(modId, draft)`. आप नाम है कि कौन मौजूद है, वे क्या करते हैं और क्या देखने के लिए. इंजन ड्राफ्ट की जांच उसी तरह करता है जैसे यह एआई के स्टेज किए गए परिदृश्यों की जांच करता हैः यह वास्तविकता को ढूंढता है, बाकी बनाता है, और एक कारण के साथ वह नहीं चला सकता है। रिटर्न `StagingResult`: `Id` और `Accepted`, `Problems` (क्या गिरा दिया गया था और क्यों; एक चरणबद्ध परिदृश्य को आंशिक रूप से स्वीकार किया जा सकता है), `Pending` (मसौदा में एक नया व्यक्ति है, जिसका चरित्र एआई पहले लिखता है `Accepted` या `NotStaged`).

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

मसौदा के नियमः

- `Real` खेल का एक वास्तविक प्राणी है; तब और कुछ भी आवश्यक नहीं है। `Real` के बिना इंजन इसे बनाता हैः `party`, `thing`, `person`, `resident`. एक बस्ती, एक कुल और एक राज्य नहीं बनाया जा सकता है।
- `Looks`, `Goods`, `Carries` में शब्द सरल अंग्रेजी हैंः इंजन उन्हें खेल के स्वयं के कैटलॉग (सैन्य, एक चीज का मॉडल, सामान) में खोजता है। सबसे अधिक बताता शब्द पहले।
- एक पक्ष का एक सैनिक समूह जिसका अपना स्वामी है (`Of` एक वंश पहचान है) एक वास्तविक स्वतंत्र स्वामी द्वारा किया जाता है; एक नया सैनिक समूह केवल तभी उठाया जाता है जब कोई नहीं होता है।
- माल के उपाय के रूप में नामित एक चीज (`Goods`) खिलाड़ी के हाथों में उस खेल आइटम बन जाती है। एक वास्तविक वस्तु का उपयोग तब किया जाता है जब दृश्य में पहले से ही एक है।
- `Commands = true` (आवश्यकताएं `AuthorId`): लेखक अपने स्वयं के लोगों को आदेश देता है, एक बयान में एक शासक की तरह। केवल उसके लोग ही तब स्थानांतरित हो सकते हैं।
- क्षमताओं और क्षेत्रों के नाम `GetCapabilities()` से आते हैं। एक क्षेत्र जो एक प्राणी का नाम लेता है उसी ड्राफ्ट का एक `Ref` या एक वास्तविक आईडी लेता है। किसी भी अधिनियम में `days` (यह उस लंबे समय के बाद समाप्त होता है) और `until` (घड़ी का लेबलः यह समाप्त होता है जब यह सच होता है) भी हो सकता है। `whom` `caravans`, `villagers`, `bandits`, `lords`, `main_hero`, एक कुल या राज्य आईडी, या एक `Ref` लेता है।
- विश्व की घटनाएं, बयान और जो लोग भाग लेते हैं वे आपके मंचित परिदृश्य के बारे में जानते हैंः वे `What`, `Words` और तथ्यों को पढ़ते हैं।

एक पाठ से, एआई के माध्यम से — `Embodiment.StageText(modId, key, text, authorId = null, what = null, commands = false, knownIds = null)`. किसी भी भाषा में एक पाठ एक विश्व घटना के समान होता हैः एआई तय करता है कि गेम में इसका क्या दिखाई देता है। एक छोटा अनुरोध (जब पाठ में ऐसे नाम होते हैं जो `knownIds` में नहीं होते हैं तो दो) की लागत होती है। `true` — पाठ लिया गया था; यह कैसे समाप्त हुआ है वह आपके स्रोत के साथ आता है `Accepted` या `NotStaged`.

```csharp
AIInfluenceApi.Embodiment.StageText("my_mod", "rumour_17",
    "They say a gang has turned up near Savent and robs the grain carts.",
    what: "A rumour spread by the mod My Mod", knownIds: new[] { "village_V3_2" });
```

एक तथ्य जो आप खुद के लिए है — `Embodiment.AddFact(modId, stagingId, text)`: वास्तव में क्या हुआ है के बारे में एक पंक्ति. पात्र बाद में तथ्यों से बात करते हैं और घटनाएं उनसे लिखी जाती हैं, इसलिए योजनाएं या अनुमान न लगाएं। इसे वापस ले लो `Embodiment.RemoveFact(modId, stagingId, text)`.

| जोड़ा गया | कैसे इसे वापस ले |
|---|---|
| `Embodiment.Stage`, `Embodiment.StageText` | `Embodiment.Cancel(modId, stagingId)` या `Embodiment.CancelOwn(modId, key)` |
| `Embodiment.AddFact` | `Embodiment.RemoveFact(modId, stagingId, text)` |

### घटनाएँ

सदस्यता लें: `AIInfluenceApi.Embodiment.Events.<Event> += ...`

| घटना | जब |
|---|---|
| `Checking` (`StagingCheck`) | चरणबद्ध परिदृश्य को स्वीकार करने से पहले; इसे अस्वीकार किया जा सकता है (उपरोक्त देखें) । `Staging.Id` अभी भी `null`, बनाने वाले जीवों की पहचान अभी तक ज्ञात नहीं है |
| `Accepted` (`StagingInfo`) | एक चरणबद्ध परिदृश्य को स्वीकार किया गया थाः उसके अस्तित्व, उसके कार्यों की कतार में, उसके घड़ियों सेट |
| `NotStaged` (`StagingRefusal`) | एक पाठ पढ़ा गया और इससे कुछ भी नहीं निकलाः मंचन करने के लिए कुछ भी नहीं, इंजन ने इसे सब छोड़ दिया, एक ऐड-ऑन मॉड्यूल ने इसे अस्वीकार कर दिया, या एआई अनुरोध विफल रहा। `Reasons` अंग्रेजी में हैं (खाली हो सकती है) |
| `FactRecorded` (`StagingFactInfo`) | एक तथ्य दर्ज किया गया थाः खेल में वास्तव में कुछ हुआ |
| `RunEnded` (`StagingRunEvent`) | एक प्रविष्टि समाप्त हो गईः एक घड़ी सच हो गई या एक कार्य किया गया (`done`), या यह विफल रहा (`failed`, कारण `FailReason` में है। चरणबद्ध परिदृश्य के अंत तक कटौती की गई प्रविष्टियों को एक-एक करके रिपोर्ट नहीं किया जाता है — `Closed` इसके बजाय आता है |
| `Closed` (`StagingInfo`) | एक चरणबद्ध परिदृश्य समाप्त होने लगाः अपने आप में, अपनी खोज या घटना के अंत के साथ, सेटिंग्स द्वारा, या के माध्यम से `Cancel` |
| `Noticed` (`WorldNotice`) | खेल कुछ रिपोर्ट — चाहे कोई मंचन परिदृश्य इसके लिए देखता है या नहीं |

`WorldNotice` खेल की रिपोर्टों की धारा है जो घड़ियों से काम करती है, एक ही स्थान पर एकत्र की जाती हैः `Kind` (`WorldNoticeKinds`), `HeroId`, `PartyId`, `SettlementId`, `ItemId`, `Amount`, `What`, `Text`.

| `Kind` | क्या हुआ |
|---|---|
| `sold`, `bought` | खिलाड़ी ने एक निपटान के बाजार में माल बेचा या खरीदा (`ItemId`, `Amount`, `SettlementId`) |
| `given`, `received` | खिलाड़ी ने सोना (`ItemId` = `null`) या माल दिया या प्राप्त कियाः एक खेल नायक, एक सैनिक समूह, एक निपटान, एक निवासी |
| `prisoners_handed`, `recruited` | खिलाड़ी ने एक बस्ती में कैदियों या भर्ती पुरुषों को सौंप दिया`Amount` |
| `tournament_won`, `entered` | खिलाड़ी ने एक टूर्नामेंट जीता; एक निपटान में प्रवेश किया |
| `captured`, `freed`, `died` | एक खेल नायक को कैद कर लिया गया था, फिर से मुक्त है (कैसे — में `Text`), मर गया |
| `built`, `cleared` | एक शहर में एक इमारत को पूरा किया गया था`What`; एक बेकायदा लोगों के छिपने की जगह को खाली कर दिया गया था |
| `talked`, `settled` | खिलाड़ी किसी विषय के लिए चिह्नित रहने वाले से बात करता है; किसी ने वह किया जो उनसे पूछा गया था |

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

## 🔔 इवेंट

हैंडलर मुख्य धागे पर चलते हैं (बाहर `ReplyReceived` और `DiplomacyChecking`, नीचे देखें) । एक हैंडल में एक अपवाद अन्यों या मॉड को प्रभावित नहीं करता है (यह लॉग इन किया गया है, पहले 3 बार) ।

| घटना | जब |
|---|---|
| `Events.NpcSpoke` (`NpcLine`) | एक NPC रेखा दी गई थीः संवाद विंडो या दृश्य वृत्त (सहित) NPCs आपस में बात करते हैं). |
| `Events.PlayerSpoke` (`PlayerLine`) | खिलाड़ी ने खिड़की में या एक वृत्त में NPCs से कुछ कहा। |
| `Events.WorldEventAdded` (`WorldEventInfo`) | एक विश्व घटना जोड़ी गई (मॉड या एक अतिरिक्त मॉड्यूल द्वारा) । |
| `Events.ReplyReceived` (`NpcReply`) **(API 2)** | मॉडल का जवाब आया है, इसकी कार्रवाई अभी तक नहीं पढ़ी गई है; कमांड सूची को संपादित किया जा सकता है। मुख्य धागा नहीं। |
| `Events.NpcLineApplied` (`NpcLine`) **(API 2)** | एक पंक्ति के प्रभावों को लागू किया जाता हैः संबंध, हस्तांतरण, निर्णय, अंतर्निहित और अतिरिक्त मॉड्यूल क्रियाएं। |
| `Events.IntimacyHappened` (`IntimacyInfo`) **(API 2)** | एक NPC के साथ खिलाड़ी का अंतरंग बातचीत हुई; अवधारणा पहले से ही तय की गई है (रोमान्स लिखा गया है) । दो NPCs एक साथ कोई नहीं उठाएं अपने स्वयं के जर्नल में लिखें `Family.NoteIntimacy` के साथ। संवाद विंडो में यह लाइन के ऐड-ऑन मॉड्यूल कार्यों के बाद और इससे पहले आता है `NpcLineApplied`. |
| `Events.MarriageHappened` (`MarriageInfo`) **(API 2)** | AI Influence दो नायकों से शादी की। |
| `Events.RequestStarted` / `Events.RequestFinished` (`AiRequestInfo`) **(API 2)** | एआई को पाठ अनुरोध भेजा गया/समाप्त किया गयाः वार्ता लाइनें, विश्व घटनाक्रम, बयान, पत्र, निर्णय और बाकी। |
| `Events.HeroDied` (`DeathInfo`) **(API 2)** | एक खेल नायक मर गया। |
| `Events.BecameHero` (`PromotionInfo`) **(API 2)** | एक निवासी या एक सैनिक एक खेल नायक बन गयाः उनकी आईडी खेल नायक आईडी से बदल गया `scene_agent_N` । |
| `Events.StatementMade` (`KingdomStatementInfo`) **(API 2)** | एक शासक ने सार्वजनिक बयान दिया। |
| `Events.DiplomacyChecking` (`DiplomacyActionInfo`) **(API 2)** | एक शासक की एआई एक राजनयिक कार्रवाई करने के लिए तैयार है; इसे रोकने के लिए सेट `Cancel = true`। मुख्य विषय से बाहर हो सकता हैः अपने स्वयं के आंकड़ों से निर्णय लें। |
| `Events.DiplomacyTaken` (`DiplomacyActionInfo`) **(API 2)** | एक शासक के एआई ने एक राजनयिक कार्रवाई की। |
| `Events.LawsChanged` (`LawChangeInfo`) **(API 2)** | एक शासक की एआई ने एक राज्य के कानूनों को बदल दिया। |
| `Events.LetterDelivered` (`LetterInfo`) **(API 2)** | एक NPC से एक पत्र खिलाड़ी तक पहुंच गया। |
| `Events.DiseaseAppeared` (`DiseaseInfo`) **(API 2)** | एक बीमारी दिखाई दी; `Origin`: `event` (एक विश्व घटना से एक प्रकोप), `seasonal`, `spread` (नए स्थान पर ले जाया गया), `mod`. |
| `Events.HeroFellIll` / `Events.HeroRecovered` (`HeroDiseaseChange`) **(API 2)** | एक खेल नायक बीमार पड़ गया / ठीक हो गया। बीमारी से मृत्यु `HeroDied` से `Kind = "Disease"` के साथ आती है। |
| `Events.QuarantineChanged` (`QuarantineInfo`) **(API 2)** | एक संगरोध स्थापित किया गया था, उठाया गया था या समाप्त हो गया था (`Quarantined`, `EndDay`). |
| `Events.HerbsBought` (`HerbPurchaseInfo`) **(API 4)** | किसी ने जड़ी बूटियां खरीदीः खिलाड़ी या एआई गेम हीरो, एक प्रभु, एक उल्लेखनीय या अपने ग्रामीणों के लिए एक प्रमुख (`ByAi`), सुरक्षा या एक कोर्स के लिए (`Purpose`: `protection`/`treatment`), कहां, कौन, कितने बंडल (सैनिकों के लिए गोल) और कितना, कौन इलाज किया जाता है (`PatientId`) । एक कारवां जो अपने बटुए से भुगतान करता है, उसे कोई नहीं उठाता। उसके पास कोई खेल नायक नहीं है। |
| `Events.TreatmentStarted` (`TreatmentStartInfo`) **(API 4)** | एक पाठ्यक्रम शुरू हुआः एक खेल नायक या एक सैनिक समूह के सैनिकों / कैदियों, जहां, देखभाल या जड़ी बूटी, उपचार या केवल पकड़ (`HoldsOnly`), दिन, कीमत, जिसने इसे शुरू किया (`Origin`: `player`, `ai`, `mod`). |
| `Events.HospitalLevelChanged` (`HospitalLevelInfo`) **(API 4)** | एक अस्पताल या नर्सरी ने अपना स्तर बदल दियाः एक घेराबंदी में बनाया गया, क्षतिग्रस्त हो गया, एक मॉड द्वारा स्थापित किया गया। |
| `Events.HerbsRanOut` (`HerbShortageInfo`) **(API 4)** | एक जगह एक जड़ी बूटी का उपयोग कियाः 0.2 से कम बंडल छोड़ दिया, एक भी सैनिक के पाठ्यक्रम नहीं. आम जड़ी बूटियों (`Strength` 1) के लिए नए आने तक वहां कोई अस्पताल उपचार नहीं है। |

`NpcLine`: `SpeakerId` (गेम हीरो आईडी; एक निवासी के लिए — `scene_agent_N`), `SpeakerName`, `SpeakerIsHero`, `Text`, `AddressedId`, `ListenerHeroIds`, `Place` (`DialogueWindow` / `SceneCircle`), `PlayerPresent`, `SettlementId`, `Actions` (लाइन के आदेशों के रूप में स्वीकार किए गए कार्य शामिल हैं, उदाहरण के लिए `attack:main_hero`, `mod:` शामिल हैं) ।

`PlayerLine`: `Text`, `AddressedId`, `ListenerHeroIds`, `Place`, `SettlementId`.

`IntimacyInfo`: `NpcId`, `PartnerId` (खिलाड़ी `main_hero`), `Conceived` (चाहे गर्भावस्था शुरू हो), `MotherId`, `FatherId` (`null` एक ही लिंग के जोड़े के लिए), `SettlementId` (जहां खिलाड़ी है; `null` नक्शे पर), (API 6) `Id` (प्रत्येक बातचीत का अपना, एक दिन में एक जोड़ी के दो भी; प्रत्येक हैंडलर में समान), `Day` (दिनों में अभियान समय, अंश के साथ) ।

`MarriageInfo`: `FirstId`, `SecondId`, `PlayerInvolved`.

`AiRequestInfo`: `Id` (शुरुआत और अंत में एक ही), `Kind` (`dialogue` — एक वार्तालाप लाइन, अन्यथा कार्य नामः `dynamic_event_generation`, `npc_letter_response`, `settlement_verdict`...; `raw` — अज्ञात), `Subject` (के लिए `dialogue`: वक्ता का नाम), `Success`, `Seconds`, `ReplyText` (मॉडल का कच्चा उत्तर; केवल `RequestFinished` में और केवल सफलता पर) । स्वयं एआई प्रॉम्प्ट कभी नहीं दिया जाता है। छवि, वीडियो और भाषण अनुरोध शामिल नहीं हैं।

`DeathInfo`: `HeroId`, `Kind` (`OldAge`, `Childbirth`, `Disease`, `Battle`, `Execution`, `Murder`, `Roleplay`...), `KillerId` (मर्डर जैसा कि लोग इसे जानते हैं; एक छिपा हुआ हत्यारा खुलासा नहीं किया गया है), `SettlementId`, `WasRuler`, `CampaignDay`।

`PromotionInfo`: `OldId`, `HeroId`, `Name`, `SettlementId`.

`DiplomacyActionInfo`: `Action` (`DeclareWar`, `ProposePeace`, `AcceptPeace`, `ProposeAlliance`, `DemandTribute`, `ExpelClan`, `GrantFief`…), `KingdomId`, `TargetKingdomId`, `TargetClanId`, `SettlementId`, `Reason`, `Cancel`.

`LawChangeInfo`: `KingdomId`, `Changes` (`Kind`, `LawId`, `Name`). `LetterInfo`: `FromId`, `Text`.

एक पंक्ति के लिए घटनाओं का क्रम `RequestStarted` → `RequestFinished` → `ReplyReceived` → `NpcSpoke` → `NpcLineApplied`. संवाद विंडो `NpcSpoke` में रेखा के प्रभावों से पहले और `NpcLineApplied` के बाद आता है। एक शादी या झगड़ा जो खिड़की बंद होने पर शुरू होता है, बाद में भी होता हैः एक शादी के लिए वहाँ है `MarriageHappened`. सर्कल `NpcSpoke` और `NpcLineApplied` में प्रभावों के बाद दोनों एक दूसरे के बाद आते हैं।

"उत्तर की प्रतीक्षा" टाइमरः इसे चालू करें `RequestStarted`, इसे बंद करो `RequestFinished` साथ ही `Id`.

---

## ⚠️ नियम

- `modId` — 1–60 चार्टः लैटिन अक्षर, अंक, `_ . -`. अपने मॉड के हर कॉल में एक ही। `AIInfluenceApi.UnregisterAll(modId)` घटना सदस्यता को छोड़कर अपने सब कुछ (नियमों, कार्यों, कार्यों, कतार, दुनिया डेटा, आईडी रिज़ॉल्वर, अक्षर ब्लॉक) को हटा देता है।
- आप किसी भी समय पंजीकरण कर सकते हैं, जिसमें अभियान से पहले `OnSubModuleLoad` — भी शामिल है। डेटा कॉल (`Npcs`, `World`, `Scene`) को चल रहे अभियान की आवश्यकता होती है। पूरे गेम सत्र के लिए पंजीकरण सक्रिय हैं; एक ही नाम का पंजीकरण फिर से पुराने नाम की जगह लेता है।
- घटनाएं साधारण सी# `event` हैं। एक बार (जैसे `OnSubModuleLoad` में) सदस्यता लें। `+=` में `OnSessionLaunched` के साथ, संचालक दूसरे अभियान लोड के बाद दो बार चलाता है; `UnregisterAll` सदस्यता को नहीं हटाता है।
- दो प्रकार की बातचीत में कार्रवाई की पेशकश की जाती हैः `Conversation` (खिलाड़ी भाग लेता है) और `Background` (NPCs एक दृश्य में एक-दूसरे के साथ बात करते हैं, खिलाड़ी निकट नहीं है) । प्लेयर चेक के बारे में एक कार्रवाई `turn.PlayerPresent` में `IsAvailable`. पत्रों और दूरस्थ भाषणों में कोई कार्रवाई नहीं होती है; नोट्स और टर्न संदर्भ सभी प्रकार के लिए जाते हैं (देखें `turn.Kind`) ।
- अपने मॉड के फ़ोल्डर में `AIInfluence.Modding.dll` न डालें — इसे केवल संदर्भित करें (`Private = false`). दूसरे लोड किए गए कॉपी का अपना खाली भंडारण होता हैः कोई भी त्रुटि के बिना एआई प्रॉम्प्ट तक नहीं पहुंचता है।
- एआई प्रॉम्प्ट फ़ंक्शंस (`RegisterCharacterNotes`, `RegisterTurnContext`, `IsAvailable`) और आईडी रिज़ॉल्वर मुख्य धागे से रद्द किए जा सकते हैं। केवल पढ़ने के लिए, तेजी से, कोई खेल परिवर्तन नहीं. उनमें एक अपवाद केवल पाठ को बाहर छोड़ देता है और लॉग इन किया जाता है।
- एआई प्रॉम्प्ट पाठ अंग्रेजी में लिखें, जैसे कि बाकी एआई प्रॉंप्ट AI Influence मेंः एआई अपने आप में गेम की भाषा में जवाब देता है।
- लाइन ब्रेक को `\n` में एकीकृत किया गया है। एआई शीघ्र पाठ (विश्व नियम, वर्ण नोट्स, मोड़ संदर्भ, युद्ध नियम और नोट्स) कभी भी कट नहीं होता है, और न ही छोटे क्षेत्र (वर्णन, कारण, स्थानीय समाचार और इसी तरह): कोई पाठ लंबाई कहीं भी सीमित नहीं है। इसे संक्षिप्त रखें दीर्घ पाठ खिलाड़ी को समय और धन खर्च करता है।
- मॉड लॉग (`logs/mod_log.txt`) में API से संबंधित सब कुछ टैग किया गया है `[MOD_API]`.

---

## 🧪 गेम में त्वरित जाँच

1. एक विश्व शासन रजिस्टर करें और एक अभियान शुरू करें।
2. किसी भी NPC से पूछें कि नियम क्या कहता है — उन्हें इसे दुनिया का हिस्सा के रूप में पता होना चाहिए।
3. सदस्यता लें `Events.NpcSpoke` और दिखाएँ `line.Text` के साथ `InformationManager.DisplayMessage` — प्रत्येक पंक्ति के साथ एक संदेश दिखाई देगा.

---

## 📜 API में बदलाव का इतिहास

सबसे नया पहले। ब्रैकेट में संख्या `AIInfluenceApi.Version` है।

API 9 · क्वेस्ट जीवनचक्र और प्रगति की घटनाएं, प्रतिभागी नियंत्रण, आंदोलन, कार्गो और रनटाइम संस्करण जांच।

**AI Influence 8.0.1 (API 8)**
- "एआई एक्ट्स इन द वर्ल्ड" — अनुभाग `AIInfluenceApi.Embodiment` (प्रारंभिक संस्करण): चरणबद्ध परिदृश्यों, घटनाओं (`Accepted`, `NotStaged`, `FactRecorded`, `RunEnded`, `Closed`), एक स्ट्रीम के रूप में खेल की रिपोर्ट पढ़ना (`Noticed`), अस्वीकार करना (`Checking`) और रद्द करना (`Cancel`), एक तैयार ड्राफ्ट (`Stage`) से या एआई (`StageText`) के माध्यम से एक पाठ से एक चरणबद्ध परिघटना, अपने स्वयं के तथ्य।
- `Features.WorldActions`, `Features.AdvancedQuests`.

**AI Influence 7.1.4 (API 7)**
- API संस्करण अपरिवर्तित। API में सभी पाठ लंबाई सीमाएं गायब हो गई हैं। प्रति कमांड 300 वर्णों का कैप (`Actions.QueueForNextReply` और उत्तर की अंतिम कमांड सूची के बाद `ReplyReceived`): इससे पहले, एक लंबी कमांड (कहें, एक लंबे `reason` के साथ) को चुपचाप पूरा छोड़ दिया गया था। इतिहास के नोट, खेल के नायक के विवरण, पत्र, बैठक के कारण, मूड, स्थानीय समाचार और घटनाएं, रोग, खिलाड़ी की लाइनें और दृश्य में कार्य, कप्तान के लिए शब्द और लड़ाई के कारण, कार्रवाई और आदेश विवरण अब काटे नहीं जाते हैं। `Actions.Register` अब एक लंबे `Description`/`Usage` पर नहीं फेंकता है, और न ही `World.SetDefaultData` 200000 chars से अधिक डेटा पर। नाम और `modId` प्रारूप अपरिवर्तित हैं।

**AI Influence 7.1.3 (API 7)**
- `Npcs.Initialize(modId, heroId)` — जब भी ऐड-ऑन मॉड्यूल को इसकी आवश्यकता होती है, तो गेम हीरो के पास आने का इंतजार किए बिना गेम हीरो का AI Influence डेटा बनाएं।

**AI Influence 7.1.2 (API 6)**
- API संस्करण में कोई परिवर्तन नहीं हुआ (अभी भी `6`): कोई नया सदस्य नहीं है, केवल मौजूदा सदस्यों का व्यवहार बदल गया है।
- एड-ऑन मॉड्यूल के एआई प्रॉम्प्ट टेक्स्ट पर लंबाई सीमाएं चली गई हैंः `Prompt.SetWorldRules` (यह 3000 chars था), `Prompt.RegisterCharacterNotes` और `Prompt.RegisterTurnContext` (यह 1500 था), `Battle.SetRules` (यह 3000 था) और `Battle.SetCommanderNote` (यह 1500 थी) । पाठ अब कट नहीं है। प्रत्येक NPC को प्रत्येक अनुरोध में दुनिया के नियम प्राप्त होते हैं, इसलिए लंबे पाठ को खिलाड़ी का समय और पैसा खर्च होता हैः इसे छोटा रखें।
- लघु क्षेत्रों (वर्णन, कारण, स्थानीय समाचार, खेल नायक विवरण, अक्षर आदि) की सीमाएं अपरिवर्तित हैं।

**AI Influence 7.1.1 (API 6)**
- युद्धः सेनाओं की कमान, खंड `AIInfluenceApi.Battle`।
- जन्म और माता-पिता।
- `Npcs.RequestMeeting` अस्वीकृति के कारण के साथ (`MeetingRefusal`), `Npcs.HideDialogStats`.
- `IntimacyInfo`: `Id` और `Day`.

**AI Influence 7.1.0 (API 5)**
- `NpcBond.Escalation` हटा दिया गयाः मॉड में अब कोई वृद्धि नहीं है।
- मॉडल अतिरिक्त मॉड्यूल कार्यों का चयन करता है `mod` क्षेत्र `deeds` फॉर्म.

**AI Influence 7.0.5 (API 4)**
- अस्पतालों, जड़ी बूटियों और उपचारः `Hospitals`, पाठ्यक्रम और संरक्षण में `Diseases`.
- घटनाएँ `HerbsBought`, `TreatmentStarted`, `HospitalLevelChanged`, `HerbsRanOut`.

**AI Influence 7.0.3 (API 3)**
- पत्रः `Npcs.SetAllowsLetters`, `Npcs.BlockLetters`, `NpcKnowledge.AllowsLetters`.

**API 2**
- पाठ में सब कुछ चिह्नित (API 2): संबंध और मूड, विश्वास लिखना, रोमांस और गेम हीरो का विवरण, एक गेम हीरो की बैठकें और पत्र, विश्व घटनाएं और स्थानीय समाचार, रूपांतरणों के लिए विश्व डेटा, दृश्य, रोग, प्रतिक्रिया के कार्यों को संपादित करना, अधिकांश घटनाएं।
- वार्तालाप इतिहास के बाद वर्ण नोट्स स्थानांतरित हो गएः वे अब कैश को स्पर्श नहीं करते।

**API 1 (AI Influence 7.0)**
- पहला संस्करणः पढ़ना NPC और विश्व डेटा, विश्व नियम, चरित्र नोट्स, बारी संदर्भ, स्वयं के कार्य, लाइन घटनाएं।


## सिग्नेचर और डेटा प्रकार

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
