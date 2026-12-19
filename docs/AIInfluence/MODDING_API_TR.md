# 🧩 AI Influence · API 9

[Русский](MODDING_API.md) · [English](MODDING_API_EN.md) · [简体中文](MODDING_API_ZH.md) · [Deutsch](MODDING_API_DE.md) · [Français](MODDING_API_FR.md) · [Italiano](MODDING_API_IT.md) · [Español](MODDING_API_ES.md) · [Português do Brasil](MODDING_API_PT.md) · [日本語](MODDING_API_JA.md) · [한국어](MODDING_API_KO.md) · [Türkçe](MODDING_API_TR.md) · [Polski](MODDING_API_PL.md) · [Українська](MODDING_API_UK.md) · [Nederlands](MODDING_API_NL.md) · [العربية](MODDING_API_AR.md) · [हिन्दी](MODDING_API_HI.md) · [Bahasa Indonesia](MODDING_API_ID.md) · [Tiếng Việt](MODDING_API_VI.md) · [ไทย](MODDING_API_TH.md) · [繁體中文](MODDING_API_ZH_TW.md)


AI Influence API’si diğer modların NPC kişiliklerine, anılarına, ilişkilerine ve bilgilerine, dünya olaylarına ve diyaloglara erişmesini sağlar. Bir alt mod dünya kuralları, karakter bilgileri, bağlam ve eylemler ekleyebilir, yanıttaki eylemleri değiştirebilir ve NPC’lere oyuncuyla konuşmak veya ona mektup yazmak için bir gerekçe verebilir. Eklenen metin sağlayıcının istem önbelleğini korur.

Arkaplanlar (Player2, OpenRouter, vb.), anahtarlar ve ipuçları kendileri API.

---

## 📦 Kurulum

1. Projenizdeki referans `Modules/AIInfluence/bin/Win64_Shipping_Client/AIInfluence.Modding.dll`. DLL'i modunuza kopyalamanız gerekmez: AI Influence yükler.
2. Mod'unuzda `SubModule.xml`:

```xml
<DependedModules>
  <DependedModule Id="AIInfluence" />
</DependedModules>
```

3. Ad alanı `AIInfluence.Modding`, giriş noktası — statik sınıfı `AIInfluenceApi`.

`AIInfluence.Modding.dll` gizlenmemiş ve oyun referansları yoktur: herhangi bir dekompilerde açabilir ve buna karşı inşa edebilirsiniz Bannerlord. `AIInfluence.dll` kendiliğinden korunmaktadır — doğrudan referans etmeyin veya türlerini yansıma yoluyla çağırmayın: isimler inşaattan inşaata değişir.

Sözleşme sürümü: `AIInfluenceApi.Version` (şimdi `9`). Sadece yeni üyeler eklenir. İstisna 7.1.0 (API 5): `NpcBond.Escalation` Modul kaldırıldı (modelin artık bir eskalasi yoktur) ve model modüllerin ek işlemlerini seçer `mod` alanı `deeds` form (bkz. bölüm 4). Versiyon 2'de yeni olan her şey aşağıda belirtilmiştir (API 2) , versiyon 3 (AI Influence 7.0.3) (API 3), versiyon 4 (AI Influence 7.0.5) (API 4).

---

## API 9 · Görevler, sahnede hareket ve konvoylar

Kampanyayı yükledikten sonra oyun dalgasındaki API'yi arayın. Referans DLL ile gönderilir AI Influence. Bir yapı hedefi API 9 için kontrol `AIInfluenceApi.RuntimeVersion` ve `IsReady`. Eski kurulumları destekliyorsanız, kontrol edin `typeof(AIInfluenceApi).GetNestedType("Quests") != null` Referanslar yapan ayrı bir yöntem girmeden önce API 9 tip. Kompilatör sabitini içerebilir `Version`.

### AIInfluenceApi.Quests

API diğer modlar tarafından oluşturulanları da dahil olmak üzere aktif AI Influence görevlerle çalışır. `CreateQuest` tarafından döndürülen ID değerini saklayın. Geçerli bir `modId` arama yapanı tanımlar ve arama özel mülkiyetini vermez. 1–60 ASCII harfleri, rakamları, noktaları, alt noktaları veya ipekleri kullanın. Geçersiz tanımlayıcılar at `ArgumentException`.

| Çağır . | Davranış |
|---|---|
| `CreateQuest(modId, draft)` | `Features.AdvancedQuests` yaşayan NPC veren, başlık ve açıklama gerektirir. Seçimsel hedef ve tamamlayıcı kimlikler canlıların kimliğini tanımlamalıdır NPCs. Ödül 0–50000. Hedeflerin benzersiz etiketleri ve olumlu hedefleri vardır. ID veya null döndürür. |
| `GetActiveQuests()`, `GetQuest(id)` | Etkin görevlerin ya da tek bir fotoğrafın anlık görüntüsü. Boş listesi veya bulunmadığında sıfır. Fotoğrafta açıklama ve sayıcılar var, tüm günlüğü değil. |
| `UpdateQuest(modId, id, message)` | Günlüğüne bir giriş ekliyor. Oluşturma ve metin güncellemeleri mevcut arama borusunu kullanır ve AI aşamalı senaryoyu isteyebilir. |
| `SetQuestProgress(modId, id, label, current)` | Adlı bir hedefin mutlak değerini sıfırdan hedefine kadar belirler. Hedefe ulaşmak bu görevi tamamlamaz. |
| `CompleteQuest`, `FailQuest` | Her zamanki arama sonuçlarını uygulayın. Geçmiş mod kimliği, görev kimliği ve bir seçmeli neden. Başarı kalan sayıları dolduruyor. |
| `CancelQuest`, `RemoveQuest` | Bannerlord iptal yoluyla aktif bir arayışı sona erdirin ve bağlantılı aşamalı senaryoları kapatın. Vericinin geçmişindeki sonuç kayıtlarını iptal edin. Bu girişden kaçın. Ne oyunun günlüğünü, ne de eski kaydettiklerini silmez. |

Reddedilen değişikliği gönderir `false`. İzin ver `QuestChanged` için `created`, `updated`, `progress`, `completed`, `failed`, `timed_out`, `cancelled` ve `removed`. `QuestProgressChanged` Sadece bir sayfa değişikliği taşır. `change.Quest.Goals` ve `change.Label` okuyun. Bu çağrılar sırasında Quest'in yazdıkları reddedildi. Sonraki bir oyun için takip değişikliklerini planlayın. Aynı temsilciyle abonelikten çık. `Embodiment.GetBySource("quest:" + id)` ile bağlantılı aşamalı senaryoları izleyin.

### AIInfluenceApi.Embodiment

Mod tarafından oluşturulan aşamalı bir senaryo için `Id` ve yerel `BeingDraft.Ref` kullanın. Emir vermeden önce `Pending`, `Accepted` ve `Problems` kontrol edin. Bir taslak kısmen kabul edilebilir. Scenario kimliğini, quest kimliğinden ayrı olarak tutun. Örnek iki bağımsız kayıt oluşturur. Sadece teslim edilen miktarı doğrulduktan sonra çağrı yapın `RecordDelivery`.

| Çağır . | Davranış |
|---|---|
| `Redirect(modId, id, reference, settlementId)` | İlk açık yer siparişinin ve eşleşen gelme saatlerinin hedefini değiştirir. Gerçek bir yerleşim kimliği ver. |
| `SetOrder(modId, id, reference, order, settlementId)` | Sonraki tikte mevcut konum sırasını değiştirir. Desteklenen siparişler `go_to`, `stay`, `patrol`, `defend`, `deliver`. İlk ikisini yürüyen biri destekliyor. Teslimat yük gerektirir. |
| `SetCargo(modId, id, reference, itemId, amount)` | Bir ticaret malını veya gıdaları mutlak miktarda belirler. Oyun eşyası kimliği kullan. Tek bir konvoy oluşturulması yeterli stoklu bir yerleşim bölgesinde olmalıdır. ZERO malları geri gönderir. `Cargo` Kaydedilen belge ise, gerçek mallar tüketilebilir. |
| `RemoveBeing(modId, id, reference)` | Katılımcının adımlarını durdurur. Sahne nesneleri ve konut işaretçileri sahnelenmiş senaryoyu terk eder. Kalıcı kahramanlar hayatta kalır. Kurulan birlik grupları `Returning` ve `Gone`'den önce olabilir. Kampanyanın kahramanı yok. |
| `MoveNpc(modId, heroId, x, y, z)`, `StopNpc(modId, heroId)` | Şu anki yerleşim sahnesinde mevcut, mevcut bir AI oyun kahramanını ve ulaşılabilir bir noktayı kullanın. Koordinatlar sahne koordinatları. Yürüyüş geldiğinde, kesinti, sahne temizliği veya 120 saniye sonra sona erer. Sadece arayan yürüyüşünü durdurabilir. |

Gerçek bir sonuç, emir kabul edildiği anlamına gelir. Gerçek sonuçlar için `Events.RunEnded` `Run.State == "done"` ile ve gözlem adı `arrives`, `destroyed`, `captured` veya `dies` ile kontrol edin. Genel bildirimlerde `Events.Noticed` ile `captured` veya `died`. Sadece bir senaryoyu iptal etmek onun arayışını aktif bırakır. Dünya dergisi girişleri `World.PublishEvent` ve `World.RemoveEvent` üzerinden ayrı olarak yönetilir.

### C# örneği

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

## ⚡ Kısa örnek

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

## 📖 Yapay zekânın bilgilerini okuma

Bir kampanya yürütülmelidir: kontrol `AIInfluenceApi.IsReady` yoksa çağrılar atılır `InvalidOperationException`. Oyunun ana dalından bir çağrı. Her şey bir kopya olarak geri verilir. Değiştirmek mod için bir şey yapmaz.

| Çağır . | Geri dönüşler |
|---|---|
| `Npcs.Get(heroId)` | Oyun kahramanının `NpcKnowledge` veya `null` henüz AI Influence için verileri olmadığı zaman (kimse onlarla konuşmadı, hiçbir bilgi oluşturulmadı). |
| `Npcs.GetRelations(heroId)` **(API 2)** | `NpcRelations`: Oyunun kahramanının güvenini ve ilişkisini, karşılaştıkları herkese ve onların hissiyetini ve nedenlerini. `null` Eğer veriler yoksa. |
| `Npcs.GetKnownWorldEvents(heroId)` | Bu oyun kahramanının bildiği dünya olayları, en yakın ilk. **Aynı seçim onların AI sürümünde olduğu gibi**: önem 1–4, krallık, mesafe, hükümdarların ifadeleri. |
| `World.GetEvents(includeExpired)` | Tüm dünya olayları (World Events dergisi). |
| `World.GetRecentStatements(count)` | En son hükümdarların ifadeleri, en son önce. |
| `World.GetKingdomLaws(kingdomId)` **(API 2)** | Bir AI hükümdarının kraliyette yürürlükte olan yasaları (`KingdomLawInfo`: `Id`, `KingdomId`, `Name`, `Description`). |
| `World.GetSettlementDiseases(settlementId)` **(API 2)** | Bir yerleşim bölgesindeki hastalıklar (`SettlementDiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity`, `Quarantined`). |
| `AIInfluenceApi.Features` **(API 2)** | Oyuncunun hangi sistemleri var: `Enabled` (mod), `Diplomacy`, `Diseases`, `WorldEvents`, `Voice`. AI Influence — tümü olmadan `false`. |
| `AIInfluenceApi.ModVersion` | AI Influence Versiyon, örneğin `"7.0.0"`. |

`NpcKnowledge` alanlar:

- Karakter (AI tarafından oluşturulana kadar boş) genellikle ilk konuşmadan sonra: `Personality`, `Backstory`, `SpeechQuirks`, `CognitiveStyle`, `Drives`, `Values`, `SocialBehavior`, `Religion`, `Naivety`, `Reputation`, `PersonalSecret` (karakterin kendi sırrı), `SampleLines`, `CharacterDescription` (Münderlik Düzenleyicisinden veya ek bir modülden bir açıklama).
- **Mektuplar (API 3)**: `AllowsLetters` — oyunun kahramanı oyunculara kendi isteğiyle yazıyor mu (Memleket Düzenleyicisi kutusunda "Oyuncuya mektuplar gönderir"; oyunun kaharmanı da konuşma sırasında değiştirebilir).
- **Arşetip ve dialleri**: `Archetypes` (arşetip kimlikleri `archetypes.json`), `Morality`, `Profanity`, `Piety`, `Voice`.
- **Bilgi**: `KnownInformation` ve `KnownSecrets` — listeleri `KnownFact` (`Id`, `Text` — AI'nin okuduğu gibi, `Category` — bilgi kategorisi veya gizli erişim seviyesi).
- **Hatıra**: `ConversationHistory` — AI uyarısına girdiği tam olarak kaydedilen konuşma tarihi (sırılar, işitilen konuşma, `[System: …]` ve `[Event: …]` notlar); `Memories` — Hatıra Kitabı sayfaları; `RecentEvents` — oyun kahramanının fark ettiği kampanya olayları; `HeardWorldEventIds` — duydukları dünya olaylarının kimlikleri.
- **Diğerleri**: `IsSick`, `Diseases`, `LastConversationDay` (son konuşmanın kampanya günü, `-1` — asla).

`NpcRelations` **(API 2)**: `HeroId`, `Bonds` (bir `NpcBond` listesi), `With(id)` — bir kişiyle ilişki, `Mood` ve `MoodReason` (kısa bir özet: `calm`, `grieving`, `mixed: proud and grieving`), `MoodCauses` (`Feeling`, `Reason`, `Lifts` — ruh halini yükseltir veya ağırlaştırır, `Strength` 1–3, `StartDay`, `Days`).

`NpcBond`: `WithId` (oyuncusu `main_hero`), `Trust` (0–1), `Interactions`, `LastTalkDay`, `ClaimedName` (bu kişi tarafından verilen isim), `Romance` (0–100), `LastRomanceDay`, `LastIntimateDay`.

`WorldEventInfo`: `Id`, `Type`, `Title`, `Description`, `Importance` (1–4), `CreatedDay`, `ExpiresDay`, `IsExpired`, `PlayerInvolved`, `KingdomIds`, `HeroIds`, `SettlementIds`, `Updates` (evetin nasıl geliştiği), `Statements` (bunu hakkındaki hükümdarların ifadeleri).

---

## ✍️ Veri yazma

Ana konu, kampanyayı yürütmek.

**NPCs**

| Çağır . | Ne yapıyor? |
|---|---|
| `Npcs.Initialize(modId, heroId)` **(API 7)** | Oyun kahramanının AI Influence verilerini (onların JSON dosyası) şimdi oluşturur — oyunun kahramanı oyuncunun yanına (klan üyeleri, yakın birlik grupları ve ordular) geldiğinde modun kendisiyle yaptığı gibi: oyun kahramanın kaydı, bildikleri bilgiler ve sırlar, kaydedilen dosya. Bundan sonra `Npcs.Get` oyun kahramanını geri gönderir ve "oyun kahramanı için verilere" ihtiyaç duyan yöntemler (`AddHistoryNote`, `AdjustTrust` ve diğerleri) çalışır. Bilgileri olan bir oyun kahramanı olduğu gibi kalır. AI, her zamanki gibi ilk konuşmada karakterlerin metinlerini yazıyor. `false` — Böyle canlı bir oyun kahramanı yok, yoksa o oyuncu. Ana iplik. |
| `Npcs.AddHistoryNote(modId, heroId, text)` | Oyun kahramanının tarihinin sonuna bağlıdır `[Event: text]`. Oyun kahramanı, sonraki konuşmalarda bunu hatırlayacaktır. `false` Oyun kahramanı için henüz veriler yokken. |
| `Npcs.AdjustTrust(modId, heroId, withId, delta)` **(API 2)** | Oyunun kahramanının bir kişiye olan güvenini değiştirir (sonucun 0–1 içinde tutulması; oyuncunun `main_hero` olması). Yeni değer veya `null` gönderir. |
| `Npcs.AdjustRomance(modId, heroId, withId, delta)` **(API 2)** | Oyunun kahramanının bir kişiye karşı romantik seviyesini değiştirir (0–100). Yeni değer veya `null` gönderir. |
| `Npcs.AddMood(modId, heroId, mood)` **(API 2)** | Oyun kahramanına ruh halinin bir nedeni verir (`MoodDraft`: `Feeling` — İngilizce bir veya iki kelime, `Reason`, `Lifts`, `Strength` 1–3, `Days` 0.25–30). `Days` gün sonra kendiliğinden kaybolur; bir oyun kahramanı en fazla beş neden tutar, en zayıf önce gider. |
| `Npcs.SetCharacterDescription(modId, heroId, text)` **(API 2)** | Oyun kahramanının açıklaması — İçerik Düzenleyicisi'nin yazdığı aynı alan; AI karakteri etrafında oluşturur ve korur. Seninkiler için. Henüz yokken oyun kahramanının verilerini oluşturuyor. |
| `Npcs.GrantInformation(modId, heroId, infoId)` **(API 2)** | Oyun kahramanı id ile `world_info.json` girişini öğrenir. `false` Böyle bir giriş olmadığı zaman. |
| `Npcs.GrantSecret(modId, heroId, secretId)` **(API 2)** | Oyun kahramanı bir sır öğrenir `world_secrets.json` id ile. |
| `Npcs.RegisterIdResolver(modId, oldId => newId)` **(API 2)** | Kahramanları değiştiren veya değiştiren modlar için: model artık oyun bilmediği bir kimliği isimlendirdiğinde, AI Influence mevcut kimliği sorar (bilmediğiniz zaman `null` geri gönderin). Herhangi bir düğümden arama: Sadece kendi verilerinizde araştırın, hızlı. |
| `Npcs.RequestMeeting(modId, heroId, reason)` **(API 2)** | Oyunun kahramanı oyuncunu nedeniniz için arıyor: yakında konuşmaya gelir, aksi takdirde AI Influence'in kendi NPC girişiminde bir elçi gönderir. Neden (İngilizce) sadece o konuşmada oyun kahramanına söylenir. `false` Oyun kahramanı (ölümlü, esir, başka bir taleb bekliyor) yapamadığında. (API 6) Aşırı yükleme `RequestMeeting(modId, heroId, reason, out MeetingRefusal refusal)` nedenini anlatır: `None` (alındı), `NoHero` (bu tür bir oyun kahramanı veya oyuncusu yok), `Dead` `Prisoner`, `PlayerUnreachable` (oyuncusu bir esir ve bu oyun kahramasının elçisi onları zaten bulamadı), `Busy` (bir başka oyun kahramı — herhangi — zaten oyuncunun yanına gidiyor veya konuşmanın açılmasını bekliyor; geçiyor, daha sonra sor), `NoReason` (boş neden). |
| `Npcs.HideDialogStats(modId, heroId, hidden = true)` **(API 6)** | Gizlenir (veya tekrar gösterir), `hidden = false`) Bu oyun kahramanının adı konuşma penceresindeki ilişki / güven / romantizm ölçütleri için kendi kahramanları için kendi panelini gösteren mod için. En az bir mod saklarken gizlenmiş. Kaydedilmemiş yüklendikten sonra yeniden ayarlayın. `Npcs.AreDialogStatsHidden(heroId)` Şimdi gizli olup olmadığını söyler. Herhangi bir iplik. |
| `Npcs.SendLetter(modId, heroId, text, delayHours)` **(API 2)** | Oyunun kahramanından metni olan bir mektup `delayHours` saatlerden sonra oyuncuya ulaşır (0–240). Oyunun kahramanı bunu yazdığını hatırlıyor. |
| `Npcs.SetAllowsLetters(modId, heroId, allow)` **(API 3)** | Bu oyun kahramanının kendi mektuplarını oyuncuya açar veya kapatır — İçerik Düzenleyicisi'nde olduğu gibi aynı "Oyuncu mektuplarını gönderir" kutusu (`NpcKnowledge.AllowsLetters`). Kurtarma alanında kalmış. Oyun kahramanı daha sonraki bir konuşmada bunu değiştirebilir ("Bana yaz" / "yazmayı bırak"). Oyunun kahramanı * olabilir * yazmak; ne sıklıkla NPC girişim ayarlarına kadar (ve oyun kahramanının oyuncusu ile birkaç konuşmaya ihtiyacı vardır). Yolda zaten bulunan harflere dokunmaz, oyuncunun harflerine cevap vermez, oyuncun birlik grubundaki veya ordusundaki kahramanlara (şahsen geliyorlar) veya `SendLetter`. Henüz yokken oyun kahramanının verilerini oluşturuyor. `false` Böyle bir oyun kahramanı yokken. Ana iplik. |
| `Npcs.BlockLetters(modId, block)` **(API 3)** | Hepsini durdur NPCs Oyuncu kendi isteğiyle oyuncuya yazıyor, oyuncunun bloğu tuttuğu sürece, her oyunun kahramanının kendi kutusu ne diyorsa, örneğin oyuncunun denizde ya da zindanda olduğu sürece. Bir mektupta bulunmak üzere olan bir girişim de reddedildi. `SetAllowsLetters` ve `RequestMeeting` ile aynı istisnalar hala geçerlidir. Kaydedilmemiş — Gerekirse yüklenmesinden sonra yeniden ayarlayın. Birkaç mod bir anda engelleyebilir: hiçbiri olmadığında mektuplar geri döner. `Npcs.LettersBlocked` Şimdi kimsenin engel olup olmadığını söyler. Herhangi bir iplik. |

Dünya

| Çağır . | Ne yapıyor? |
|---|---|
| `World.PublishEvent(modId, draft)` | Bir dünya etkinliği yayınlar (`WorldEventDraft`: `Title`, `Description`, `Type`, `Importance` 1–4, `KingdomIds`, `HeroIds`, `SettlementIds`, `PlayerInvolved`). Gazeteye girer ve modun kendisi yazdığı olaylar gibi önemle NPCs yayılır. Kimliği iade eder; olay arka planda eklenir, `Events.WorldEventAdded` içindeyken ateşlenir. |
| `World.ReportLocalNews(modId, news)` **(API 2)** | Yerel haberler: bir yerleşimde olan bir şey (`LocalNewsDraft`: `Description`, `SettlementId`, `HeroId` — kime oldu) yakınlardaki kahramanlara, turnuvalar ve düğünler gibi son etkinliklerinden biri olarak yayılır. Günlüğüne girmiyor. |
| `World.SetDefaultData(modId, file, text)` **(API 2)** | Kalradia yerine yeni kampanyalar için kendi dünya verileriniz aşağıda bakınız. |

Eylemler

| Çağır . | Ne yapıyor? |
|---|---|
| `Actions.QueueForNextReply(modId, speakerId, command)` **(API 2)** | Bu NPC'in bir sonraki cevabına bir komut ekler, sanki model onu yazmış gibi: `romance:flirt,target:main_hero` veya kendi `mod:bless,target:main_hero`. Modelin eylemleri ile aynı kontrollerden geçer. 10 dakikaya kadar bekler, 4 komut konuşmacı başına. Herhangi bir iplik. `Actions.ClearQueued(modId, speakerId)` iptal ediliyor. |

### Eklediğiniz şeyi geri alıyorum (API 2)

Bir ekleme modülünün ekleyebileceği her şey geri alınabilir. Kayıt edilmedikçe ana iplik.

| Ekle | Geri alın. |
|---|---|
| `Npcs.Initialize` **(API 7)** | Geri alınmaz: mod, oyuncunun yakınındaki her oyun kahramanı için oluşturduğu aynı veri ve mod da onu asla silmez. |
| `Npcs.AddHistoryNote` | `Npcs.RemoveHistoryNote(modId, heroId, text)` — bu metin ile `[Event: text]` satırları kaldırır; oyun kahramanı bunu unutuyor. Kaç satır kaldırıldığını gösterir. Tarih yeniden yazıldı. Bunu nadiren yapın. |
| `Npcs.AddMood` | `Npcs.RemoveMood(modId, heroId, feeling, reason = null)` — Bu duygu (ve bu neden, verildiğinde) kendileri kaybolmadan önce ruh hali nedenlerini ortadan kaldırır. |
| `Npcs.SetCharacterDescription` | Aynı çağrı `null` veya boş bir dizinle tanımı temizler. |
| `Npcs.GrantInformation` / `Npcs.GrantSecret` | `Npcs.RevokeInformation(modId, heroId, infoId)` / `Npcs.RevokeSecret(modId, heroId, secretId)` — Oyun kahramanı girişini ya da sırrını unutuyor. `false` Bilmedikleri zaman. |
| `Npcs.AdjustTrust` / `Npcs.AdjustRomance` | Aynı çağrı, tersine `delta`. |
| `Npcs.RequestMeeting` | `Npcs.CancelMeeting(modId, heroId)` — beklenirken talebi geri alır. `false` Konuşmaya başladıktan sonra. |
| `Npcs.SendLetter` | `Npcs.CancelLetters(modId, heroId)` — Bu oyun kahramanından gelen ek modüllerin henüz gelmediği mektuplarını durdurur; oyun kahraması artık bunları yazmayı hatırlamıyor. Kaç kişi durdurulduğunu gösterir. |
| `Npcs.SetAllowsLetters` | Eski değerle aynı çağrı (başlangıçta `Npcs.Get(heroId).AllowsLetters` ile okuyun). |
| `Npcs.HideDialogStats` **(API 6)** | Aynı çağrı `hidden = false`, veya `UnregisterAll`. |
| `Npcs.BlockLetters` | `Npcs.BlockLetters(modId, false)` veya `UnregisterAll(modId)`. |
| `Npcs.RegisterIdResolver` | Aynı çağrı `null`. |
| `World.PublishEvent` | `World.RemoveEvent(modId, eventId)` — olay dergiyi terk eder, ekonomik etkileri sona erer, her NPC onu unutur. Sadece senin için değil, her olay için geçerli. Az önce yayınlanan biri hala yolda olabilir o zaman `false`. |
| `World.ReportLocalNews` | `World.RemoveLocalNews(modId, description)` — Bu mesajla ilgili haberler yayılmayı bırakır ve onu duyan kahramanlar unutur. Kaç kahraman unuttuğunu gösterir. |
| `World.SetDefaultData` | Aynı çağrı `null` veya boş bir iple. Kampanyada zaten oluşturulan dosyalara dokunulmaz. |
| `Prompt.SetWorldRules` / `RegisterCharacterNotes` / `RegisterTurnContext` | Aynı çağrı `null`. |
| `Actions.Register` | `Actions.Unregister(modId, name)`. |
| `Actions.QueueForNextReply` | `Actions.ClearQueued(modId, speakerId)` (herhangi bir iplik). |
| `Diseases.StartOutbreak` / `Diseases.SpreadTo` | `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` — salgın şimdi sona erer, sanki zamanının bittiği gibi: yayılmayı bırakır ve karantin sona erer. Hastalar iyileşene kadar hasta kalırlar; `cureEveryone = true` kahramanlar bir anda iyileşir ve askerler sonraki günlük kontrolde. |
| `Diseases.InfectHero` | `Diseases.CureHero(modId, heroId, diseaseId = null)`. |
| `Diseases.InfectParty` | `Diseases.CureParty(modId, partyId, diseaseId = null)` — Hasta askerler ve mahkûmlar, sıradan şekilde, sonraki günlük kontrolde iyileşirler. |
| `Diseases.SetQuarantine(…, true)` | `Diseases.SetQuarantine(…, false)`. |
| `Hospitals.AddHerbs` **(API 4)** | `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` Aynı miktarda. |
| `Hospitals.SetHospitalLevel` **(API 4)** | Eski seviye ile aynı çağrı (başlangıçta okuyun: `Hospitals.GetMedicalLevel(…).HospitalLevel`). |
| `Diseases.StartTreatment` / `StartTroopTreatment` **(API 4)** | `Diseases.StopTreatment` / `StopTroopTreatment`. Harcadığınız bitkiler ve altın geri verilmez: Gerekirse onları kendinizle `AddHerbs` ve oyun kahramanının altınıyla geri verin. |
| `Diseases.GiveProtection` **(API 4)** | `Diseases.RemoveProtection(modId, heroId)`. |
| etkinlik aboneliği `+=` | `-=`. |
| Her şey bir anda. | `AIInfluenceApi.UnregisterAll(modId)` — Dünya kurallarını, metin sağlayıcılarını, eylemleri, sırayı, dünya verilerini, id çözücüyi ve harfleri kapatır (event abonelikleri değil, ve oyuna zaten yazılanları değil). |

Bir sahnedeki çizgiler ve eylemler (`Scene.*`) bir anda gerçekleşir — orada iptal edilecek bir şey yoktur.

### Toplam dönüşümler için dünya verileri — `World.SetDefaultData` (API 2)

`WorldDataFile`: `World` (`world.txt`, dünya açıklaması, düz metin), `WorldInfo` (`world_info.json`), `WorldSecrets` (`world_secrets.json`), `Religions` (`religion.json`), `CulturalTraditions` (`cultural_traditions.json`), `Archetypes` (`archetypes.json`). Bu, İçerik Düzenleyicisi'nin düzenlediği aynı dosyalar.

- Metin sadece bir kampanya dosyayı oluşturduğunda kullanılır, bu yüzden onu çağırın `OnSubModuleLoad`. Dosyaları zaten olan bir kampanya onları saklar; oyuncunun kendi düzenlemeleri asla yazılmaz.
- JSON AI Influence'ninkiyle aynı şekil olmalıdır (herhangi bir kampanya kaydetme klasöründen dosyaları örnek olarak kullanın).
- Birden fazla mod aynı dosyayı verdiğinde, kiminin kimliği alfabetik olarak ilk geldiği modun metni kazanır. Kayıtta kimin metni kullanıldığını söylüyor.

---

## 🧠 İstem ve önbellek

Sağlayıcı (Player2, OpenRouter, DeepSeek...) öncekinden önceki talebe uyan bir AI uyarısının başlangıcını sunuyor. Her türlü fark, bu noktadan sonuna kadar kaydı kırır. Bu nedenle tüm ekleme modül metni önbelleğe dokunmadığı yerlerde duruyor:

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

Sıradan sakinlerin istekleri de aynı şekilde yapılır.

- Sınırdan sonraki her şey (karakter notları, dönüşün durumu, eylemler) yine de ve istediğiniz kadar sık değişebilir: bu parça her dönüşte yeni, zaten önbelleğe dokunmaz.
- Dünya kuralları, önbelleğe alınan bölümdeki tek ekleme modülü metindir. Bir işlev değil, bir dizilerdir: metin yalnızca kendi başınıza farklı bir metinle `SetWorldRules` çağırdığınızda değişir. Tekrar aynı metin değişmez. Bir kez ayarlayın (çaldırılırken veya oyun başlanırken).
- Cevap düzenleme, güven, romantik, tarih ve olaylar modelin cevabından sonra veya kuyruğunda gerçekleşir; önbelleğe dokunmazlar.

Hiçbir ekleme modülü hiçbir şey kaydetmediğinde, AI uyarısı tek bir karakterle değişmez.

### 1. Dünya kuralları `Prompt.SetWorldRules(modId, text)`

- Her NPC için: kahramanlar ve sakinler, diyaloglarda, çevrelerde, mektuplarda ve ekran dışı konuşmalarda. (API 2) Dünya olaylarını ve yöneticilerin ifadelerini yazan AI onları da alır.
- Uzunluk sınırı yoktur, ancak her NPC istek bu metni alır: kısa tutun. `null` Ya da boşluk onu çıkarır. Bazı modlar alfabetik olarak kimlik sırasıyla geçer.

### 2. Karakter gerçekleri — `Prompt.RegisterCharacterNotes(modId, who => …)`

- Fonksiyon, herhangi bir için bir AI uyarısı oluşturulduğunda her seferinde çağrılır NPC. Geri gönderme metni veya `null`.
- `PromptSubject` sadece kimlik: `Id` (oyun kahramanı kimliği veya `scene_agent_N` bir sakin için), `Name`, `IsHero`, `CharacterId`, `CultureId`, `IsFemale`, `IsChild`.
- (API 2) Tarihden sonra, dönüş durumundan önce duruyor: metin her şey olabilir ve her dönüşte değişir. (Versiyon 1'de notlar konuşmanın önbelleğe alınmış kısmında yer aldı.)
- Uzunluk sınırı yok.

### 3. Bu dönüşün durumu — `Prompt.RegisterTurnContext(modId, turn => …)`

- Tarihin arkasında duruyor. İstediğin gibi değiştir.
- `PromptTurn`: `Speaker` (yukarıda olduğu gibi), `Kind` (`Conversation` — oyuncusuyla, `Background` — NPCs oyuncusu olmayan bir sahnede, `Remote` — haritada ekran dışında, `Letter` — bir harf), `InScene`, `PlayerPresent`, `SettlementId`, `ParticipantHeroIds` (oyuncusu `main_hero`).
- Uzunluk sınırı yok.

### 4. Eylemleriniz — `Actions.Register(modId, new ModAction { … })`

- 7.1.0 ekleme modülü eylemleri `mod` Dönüş alanı `deeds` Tarihten sonra, bir eylemin gösterilmesi ve gizlenmesi (`IsAvailable`) önbelleğe dokunmaz. Alan yalnızca bu NPC bu dönüşte en az bir eylem sunulduğunda görünür; her biri sizinle kendi çizgisinde basılır `Description`.
- Diyalog penceresinde ve sahne döngüslerinde (oyuncusu ile ve olmadan) * kahramanlara ve sakinlere sunulur. Mektuplarda ya da ekran dışı konuşmalarda değil. Kimse onları orada taşımaz.
- Modeldeki `deeds.mod` listedeki eylem `mod:<Name>` olarak belirlenir ve virüs ayrımı parametreleri vardır: `"deeds": {"mod": ["mod:cast_fire,target:lord_1_1"]}`. İsim tam olarak eşleşir (kaza duyarsız); ilk komadan sonra her şey yazıldığı gibi `Execute` ulaşır.
- `Name` — 2–40 harf: küçük harflerle Latince harfler, rakamlar `_`. Tüm modlar isimleri paylaşır: başka bir mod tarafından alınan bir isim kaydedilmez.
- `Usage` — parametreleri nasıl yazılır (`target:<hero_id>`). `Description` — İngilizce, ne yapar ve ne zaman uygundur.
- `Execute(call)` Satır teslim edildiğinde ana ip üzerinde çalışır. `ModActionCall`: `Action`, `Raw`, `Parameters` `Get("target")` `Line` (sırın kendisi).
- Model hatalar yapabilir `Execute`. Kayıtlanmamış bir `mod:` eylem kaydedilmiş ve kaydedilmiştir.

### 5. Cevap eylemlerini düzenlemek — `Events.ReplyReceived` (API 2)

Modelin cevabı geldi ve eylemleri henüz okunmadı. Yöneticisi bir `NpcReply` alır ve `Commands` listesini değiştirebilir: bir eylem ekler, birini kaldırır (veto), eski bir kimliği düzeltir. Liste daha sonra AI Influence'nin alışılmış kontrollerini geçer, bu nedenle izin verilmeyen bir eylem hala düşürülür.

- Her cevap için bir kez çağrılır, her türlü konuşma için: diyalog penceresi, döngüler, mektuplar, NPC-to-NPC konuşmalar.
- Ana ip değil ( cevabı alan). Sadece kendi verilerinizi okuyun ve listesini düzenleyin; oyuna çağrı yapmayın. Hızlı ol.
- `NpcReply`: `SpeakerId`, `SpeakerName`, `SpeakerIsHero`, `AddressedId`, `Text` (yalnızca okunabilir) `Commands` Yardımcılar: `Has("accept_marriage")`, `Remove("accept_marriage")`, `ReplaceId("old_id", "new_id")`, `NpcReply.VerbOf(command)`.
- Herhangi bir uzunlukta 16 komut kadar; boş olanlar düşer. Her düzenleme `[MOD_API]` ile kaydedilmiştir.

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

### Neden başka bir yerde olmasın?

- AI prompt'ın başlangıcı, Görev, JSON biçimi, paylaşılan kurallar. Bunlar her bir NPC için ilk karakterler: herhangi bir değişiklik, tüm AI prompt'un önbelleğini herkes için yeniden ayarlar. Bu yüzden dünya yönetimleri paylaşılan bölümün sonunda duruyor.
- Konuşmacı'nın kendi parçası (pasaport, bilgi, bilgi) oraya yerleştirmek her değişimin sınırına kadar her şeyi yeniden yazacaktır. Bu yüzden karakter notları tarihten sonra duruyor.
- Tarih sonunda büyür ve kaseden parça parça olarak okunuyor; içine yerleştirmek pencereyi değiştirir. Tarihe yazmak sadece ekleme (`AddHistoryNote`).
- `response` alanı ve cevap alanı açıklamaları. Bu, önbelleğe alınan paylaşılan bölümdür ve cevap biçimini değiştirmek AI Influence'in kendi analizini bozacaktır.
- Hizmet istekleri (ölçeni seçmek, hafıza özetleri). Küçük önbelleği ve sıkı bir cevap biçimi; ek modüllerin orada olması için hiçbir neden yok.

---

## 🎬 Sahneler, görevler ve canlı konuşmalar (API 2)

`AIInfluenceApi.Scene` Canlı bir sahne (şehir, kale, köy, harita konuşması) içinde çalışmaktadır. Sadece ana iplik. Kişisel kimlikler: Oyun kahramanı kimliği veya `scene_agent_N`. Her çağrı yapamadığında `false` geri döner (scen yok, kişi burada değil, kavga başlıyor).

| Çağır . | Ne yapıyor? |
|---|---|
| `Scene.ApproachPlayer(modId, personId, situation)` | Adam oyuncunun yanına gider ve ilk konuşan `situation` — Ne için geldiklerini onlara kendi nedenleri olarak anlattılar). |
| `Scene.StartNpcTalk(modId, personId, otherId, purpose)` | Kişi başka birine gider ve onlar hakkında konuşurlar `purpose`; oyuncunun duyabileceği bir şey vardır. |
| `Scene.SubmitPlayerLine(modId, text)` | Oyuncunun çevresi içinde oyuncunun bir satırı (örneğin ses girişinden) söyler. |
| `Scene.SubmitPlayerAct(modId, act)` | Oyuncunun çevresinde kelimelersiz görünen bir eylem: `bows deeply`, `winks at her`. |

---

## 🦠 Hastalıklar (API 2)

`AIInfluenceApi.Diseases` Mod'un hastalık sistemi: yerleşimlerde salgınlar, hasta kahramanlar ve askerler, karantin. Sadece ana iplik. Oyuncu hastalık sistemini kapattığında (`Features.Diseases == false`), boş listesini okuyor ve geri dönüş yazıyor `false`/`null`. Her şey mod'un kendi kurallarına uyar: bağışıklık, tedavi, yayılma, ciddiyet nedeniyle ölüm 3+ ( 80% ilerlemeden mümkün, kesin olarak 100%), ciddiyetten sonra kalıcı etkileri 4–5. Hastaneler, bitkiler, dersler ve etki gücü: "Hospital, herb ve tedavi (API 4)" başlıklı çerçeveye bakın.

Okuyucu

| Çağır . | Neyi getirir? |
|---|---|
| `Diseases.GetActive()` | Tüm aktif hastalıklar: salgınlar ve mevsimseller (`DiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity` 1–5, `SettlementId` (`null` mevsimsel için), `SpreadRate`, `DurationDays`, `DaysLeft`, `Quarantined`). |
| `Diseases.Get(diseaseId)` | Bir hastalık veya `null` bilinmeyen veya geçici durumlarda. |
| `Diseases.GetHeroDiseases(heroId)` | Oyun kahramanının şu anda hasta olduğu (`HeroDiseaseInfo`: `DiseaseId`, `Name`, `Severity`, `Progress` 0–100, `Treated`, `InfectedDay`). |
| `Diseases.GetPartyDiseases(partyId)` | Hasta askerler ve bir birlik grubunun esirleri (`PartyDiseaseInfo`: `InfectedTroops`, `Progress`, `Prisoners`). |
| `Diseases.IsQuarantined(settlementId)` | Yaşama yerinin karantinaya alındığı (hastalık nedeniyle veya emirle). |

Yazma

| Çağır . | Ne yapıyor? |
|---|---|
| `Diseases.StartOutbreak(modId, new DiseaseDraft { … })` | Bir yerleşim yerinde yeni bir salgın oluştu. Oradan başka yerlere, insanlara, asker gruplarına ve yakın yerlere yayıldı. İhtiyaç `Name`, `Description`, `SettlementId`; geri kalanı seçmeli: `Type`, `Severity`, `DurationDays`, `SpreadRate`, cezalar (`PhysicalSkillPenalty`, `CombatDamageModifier`, `CombatDefenseModifier`, `CombatSpeedModifier`, `MapSpeedModifier`, `MoraleModifier`), `DeathChance`. Değerler oyuncunun MCM sınırlarına bağlıdır. Hastalık kimliğini gönderir. Bir salgın kendiliğinden bir haber değildir: Eğer insanlar bilmeliyse, `World.ReportLocalNews` veya `World.PublishEvent` arayın. |
| `Diseases.SpreadTo(modId, diseaseId, settlementId)` | Bir hastalığı başka bir yerleşime taşır (bir karavanın getirdiği gibi aynı hastalığın yeni, daha kısa bir salgını). `null` Bu yer zaten hastalığa yakalanmış. |
| `Diseases.InfectHero(modId, heroId, diseaseId)` | Oyun kahramanını enfekte ediyor. `false` Bir çocuk için, bir oyun kahramanı zaten hastalığa yakalanmış, daha önce iyileşmiş ya da bağışıklık göstermiştir. |
| `Diseases.InfectParty(modId, partyId, diseaseId, count)` | Enfeksiyonlar `count` Bir birlik grubunun sağlıklı askerleri. |
| `Diseases.CureParty(modId, partyId, diseaseId = null)` | Hasta askerler ve bir birlik grubunun esirleri bir sonraki günlük kontrolde iyileşirler. |
| `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` | Hastalık şimdi sona erer, sanki zamanı sona ermiştir; `cureEveryone` ile hastalar da iyileşir. |
| `Diseases.ChangeProgress(modId, heroId, diseaseId, delta)` | Bir oyun kahramanı hastalığının ilerlemesi: olumsuz yardımlar, olumlu kötüleşir. 0'da oyun kahramanı bir sonraki günlük kontrolde iyileşir; 80'den itibaren 3+ ağırlıklı bir hastalık öldürebilir, 100'de öldürebilir. `diseaseId = null` — Tüm hastalıkları. Yeni ilerlemeyi döndürür. |
| `Diseases.CureHero(modId, heroId, diseaseId = null)` | Doğal bir iyileşme olarak hemen tedavi edilir: bu hastalığa karşı bağışıklık, şiddetin kalıcı etkileri 4–5 kalır. |
| `Diseases.SetQuarantine(modId, settlementId, quarantined, days = 0)` | Bir yerleşimi, kim ona sahip olursa, onu karantinaya koyar veya kaldırır. `days = 0` — kaldırılana kadar. |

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

## 🏥 Hastaneler, bitkiler ve tedavi (API 4)

`AIInfluenceApi.Hospitals` ve yeni `AIInfluenceApi.Diseases` çağrılar mod'un ilacını kapsar AI Influence 7.0.5. Sadece ana iplik. Hastalık sistemi kapatıldığında, okuyucular boştur ve geri dönüş yazılır `false`/`null`. Özellik bayrağı: `Features.Hospitals`.

Nasıl çalışır:
- Hastaneler. Her kasabada bir "Hospital" binası ve her kalede bir "Infirmary", seviyeleri vardır 1–3. Oyuncu ve Yapay zeka onları inşa ediyor. Yeni bir oyunda her krallığın başkenti 3. seviye hastanesiyle başlar.
- Hastane tedavisi sıradan bitkilerle tedavi edilir, x1.0 her yerde (7.1'den beri artık hastane seviyesine veya sermayesine bağlı değildir). Ortak bitkiler yok, hastaneye bakım yok. Sadece bu kurs için satın alınan bitkiler iyileşir: nadir x1.3, değerli x1.6, olağanüstü x2.0, efsanevi x2.5.
- Hastane düzeyi doktoru belirler (30/80/140, bir köy şifacısı 30; vali'nin Temiz Altyapısı ve hastanın İyi Konaklamaları onu bir adım yükseltir, 200'e kadar) ve ne kadar ve hangi bitkiler üretir. Bir başkent %25 daha fazla bitki üretiyor ve tek başına efsanevi bitkiler üretiyor (3 seviye hastanesi ile).
- Hastane tedavisi şiddetini iyileştirir 1–3. 4'ün ağırlığı nadir bitkilere veya daha güçlü bitkilere ihtiyaç duyar. 5'ün ağırlıklılığı sadece olağanüstü veya efsanevi. Daha zayıf bir yol sadece hastalığı durdurur.
- Hastane tedavisinin fiyatı, yerin diğer türlerine karşı refahını takip eder (x 0.7–1.6; bir köy kendi kasabasından ödeme yapar 80%) ve sıradan bitkiler stokunu.
- Hastaneler her gün bitkileri bir stok haline getirir. Köylüler kasabasından sıradan, nadir ve değerli bitkiler alır: kasabanın tüm köyleri mevcut stoklarının %20'ini eşit olarak paylaşır. Kaynaklar günde %5'e bozulur; kasabalar ve köylüler onları kullanırlar.
- Bir oyun kahramanı veya koruyucu kursu 1 paket alır; askerler hasta asker başına 0,2 paket alır. Servis kısımlıdır: bir bitki kursu kaplarken tatlar (0.9 paket: dört asker, oyun kahramanı değil).
- Kim ödüyor. Yapay zeka her hastalığı tedavi eder ve kimse ücretsiz tedavi edilmez: bir oyun kahramanı ödüyor (bir efendi klan lideri tarafından yardım edilir), kendi cüzdanından bir karavan, köylüler köylerinin başkanı üzerinden, bir devriye kendi yerleşiminin sahibi üzerinden.
- **Bitki kimlikleri**: `herb_common`, `herb_rare`, `herb_valuable`, `herb_exceptional`, `herb_legendary`.

Okuyucu

| Çağır . | Geri dönüşler |
|---|---|
| `Hospitals.GetMedicalLevel(settlementId)` | `MedicalLevelInfo`: `MedicalLevel` (her zaman 1.7.1: hastane tedavisinin ne kadar uzaklaştığını), `HospitalLevel` 1–3 (0 köy için), `HospitalBuildingId` `IsCapital`, `DoctorMedicine` (doktor, vali perk sayıldı), `CareQuality` (her zaman 1.0 7.1'den sonra), `CareShortOfHerbs` (0.2'nin altında yaygın bitkiler: burada hastane tedavisi yoktur). |
| `Hospitals.GetHerbs()` | Beş bitki (`HerbInfo`): `Id`, `Name`, `Strength` 1–5, `TreatmentQuality`, `CuresUpToLevel` 1–3 (bu bitki ile bir süreci hangi şiddet iyileştirir: 2 — şiddet 4, 3 — bir salgın), `ImmunityBonus`, `ProtectionDays`, temel fiyatlar, `MadeFromHospitalLevel`. |
| `Hospitals.GetHerbStock(settlementId)` | Bir kasaba, kale veya köyün stokları (`HerbStockInfo`): `Stock` paketlerde, `DailyIncome`, `Normal` ( fiyat orada x1: bir kasaba veya kale için 10 günlük üretim; bir köy için kasabanın stoklarının% 20'sinin parçası), `Limit`, `PriceFactor` (x0.8–x1.75), `ProtectionPrice`. |
| `Diseases.GetProtection(heroId)` | Bir oyun kahramanını şimdi koruyan bitki (`ProtectionInfo`: `HerbId`, `ImmunityBonus`, `DaysLeft`) veya `null`. |
| `Diseases.GetHeroEffects(heroId)` | Bir oyun kahramanının tüm hastalıkları şimdi neyi ortadan kaldıracak (`DiseaseEffectsInfo`: hasar, zırh, savaş hızı, doğruluk, harita hızı çarpıcıları, moral, fiziksel beceriler). Her hastalık ilerlemesi kadar güçlüdür (% 0'da yarı,% 100'de tam); ağır hastalıkların kalıcı etkileri de dahil edilmektedir. |

Mevcut veriler yeni alanlar aldı:
- `DiseaseInfo.RequiredMedicalLevel` ve `DiseaseInfo.Effects` (tam güç);
- `HeroDiseaseInfo` ve `PartyDiseaseInfo`:
  - `RequiredMedicalLevel`;
  - `EffectStrength` 0.5–1;
  - `Course`: `none`, `curing`, `holding` (sadece hastalığı durdurur) veya `aftercare`;
  - `CourseDaysLeft`, `CourseHerbId`;
- Bir birlik grubunda, aynı zamanda `Treated`.

Yazma

| Çağır . | Ne yapıyor? |
|---|---|
| `Hospitals.AddHerbs(modId, settlementId, herbId, bundles)` | Bir yere ot getirir (karavan, bir bitkiselci arayışı), isteseniz üretim sınırı üzerinde 10000'e kadar. Yeni stokları geri getirir. |
| `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` | Bitkileri alır (hırsızlık, yangın, talep), asla sıfırın altında. |
| `Hospitals.SetHospitalLevel(modId, settlementId, level)` | Hastane veya Hastane seviyesini 1–3 inşa edilmiş veya hasar görmüş gibi belirler. İnşaat noktaları tutuluyor. `false` Bir köy için. |
| `Diseases.StartTreatment(modId, heroId, diseaseId, settlementId, herbId = null, payerId = null)` | Hastanede olduğu gibi bir yerde bir oyun kahramanının hastalığı için bir kurs başlatıyor. `herbId = null` — hastane tedavisi (toplak bitkiler, x1.0), yoksa bir bitkiden bir bitki; kurs bitkisinin toplu paketlerini alır (`false` hiç olmadığı zaman). `payerId` Normal fiyatı öder (`false` altın eksik olduğunda), `null` — ücretsizdir. Hastalık için çok zayıf olan bir bitki sadece onu tutar. `false` Bir kurs ya da sonrası bakım devam ederken. |
| `Diseases.StartTroopTreatment(modId, partyId, diseaseId, settlementId, herbId = null, payerId = null, prisoners = false)` | Bir birlik grubunun hasta askerleri (veya esirleri) için aynı şey: hastalığın en kötü tedavi edilmemiş dalgası için bir kurs (dalgalar kendi ilerlemelerini korur ve birleştirilmez), hasta asker başına 0,2 paket; `false` stok tüm dalgayi kapsamadığında. |
| `Diseases.StopTreatment(modId, heroId, diseaseId = null)` / `StopTroopTreatment(modId, partyId, diseaseId = null, prisoners = false)` | Kurs ve sonrası bakım şimdi sona erdi. Hiçbir şey geri alınmıyor. |
| `Diseases.GiveProtection(modId, heroId, herbId, days = 0)` | Bir oyun kahramanını bir bitki ile korur, bir stoktan değil, ücretsiz olarak (bir hediye, mod'un bir iksir): `days` (0 = bitkinin kendi terimi, maksimum 365). Eski koruyucuyu değiştirir. |
| `Diseases.RemoveProtection(modId, heroId)` | Bitki korumasını ortadan kaldırır. |

```csharp
// A herbalist's caravan brings rare herbs to Pravend
AIInfluenceApi.Hospitals.AddHerbs("my_mod", "town_V1", "herb_rare", 20);

// A lord with a plague is treated with the legendary herb at his own cost, if the place has it
var plague = AIInfluenceApi.Diseases.GetHeroDiseases("lord_1_1").FirstOrDefault(d => d.Severity >= 5);
if (plague != null)
    AIInfluenceApi.Diseases.StartTreatment("my_mod", "lord_1_1", plague.DiseaseId, "town_V1", "herb_legendary", payerId: "lord_1_1");
```

---

## ⚔️ Savaşlar ve birlik komutası (API 6)

Sahadaki savaşlarda (ve yerleşim yerleri içinde silahlı savaşlarda) efendiler, "Battle Tactics AI" ayarı aracılığıyla askerlerine komuta ederler. `AIInfluenceApi.Battle` Ek bir modül alanı okuyabilir, emirleri dinleyebilir, kendi emirlerini verebilir ve komutanlara yeni emirler öğretebilir.

Burada her şey sadece böyle bir savaşın içinde ve sadece ana ip üzerinde çalışır. Dışarıda geri dönüş `null` veya boş bir liste okur ve geri dönüş `false` yazar. Oyuncu'nun sistemini kullanıp kullanmadığı: `AIInfluenceApi.Features.BattleTactics`.

Bir oluşumun her yerde bir adı vardır: `T<team index>F<slot>`, örneğin `T1F2`. Bütün savaş boyunca aynı kalır. Oyun nesnesi: `Mission.Current.Teams.First(t => t.TeamIndex == info.TeamIndex).GetFormation((FormationClass)info.FormationIndex)`.

### Okuyucu

| Çağır . | Verir |
|---|---|
| `Battle.Get()` | `BattleInfo`: Zaman, ekipler, her biri komutanı ve formasyonları ile. |
| `Battle.GetFormation("T1F2")` | Tek bir oluşum |
| `Battle.GetCommanders()` | Kim şimdi Yapay zeka aracılığıyla komuta ediyor, hangi formasyonlar, son planı |
| `Battle.IsActive` | AI komutanlığı ile bir savaş olup olmadığını |

`BattleFormationInfo`: `Kind` `Men` `Lost`, `LostLastMinute`, `Morale`, `Tier`, `X`/`Y`, `Bowshot`, `Movement` (şarj, ilerleme, hareket, tutma, geri dönme, takip, geri çekilme), `MoveX`/`MoveY`, `TargetId`, `Arrangement`, `CustomOrder`, `HoldingFire`, `Dismounted`, `Combat` (hiçbir şey yapmadan, birlikte, alt sırada, dövüşen, kaçan), `CaptainId`, `NearestEnemyId`, `NearestEnemyDistance`, `Word` (kapitanın sözcüklerdeki sabit sırası).

`Control` — Şimdi formasyon için karar veren: `player`, `ai_commander` (AI aracılığıyla gazeteci efendisi), `ai_captain` (AI aracılığında kendi kaptanı), `native` (oyunun savaş AI), `mod` (bir ek modülün emriyle tutulur).

### Emirler

```csharp
// Cavalry T1F3 charges the enemy archers T0F2; for 60 seconds its own commander leaves the order alone.
bool ok = AIInfluenceApi.Battle.GiveOrder("my.mod",
    new BattleOrder { Formation = "T1F3", Movement = "charge", Target = "T0F2" },
    out string refusal, holdSeconds: 60);

// Give the formation back to its commander (or to the game's battle AI when it has none).
AIInfluenceApi.Battle.ReleaseFormation("my.mod", "T1F3");
```

Sözcükler, AI komutanlarının kullandıkları kelimeler: `Movement` `charge` `advance`, `move` (gerekli `X` ve `Y`), `hold`, `fall_back`, `follow`, `retreat`, `auto` (oyunun savaş AI'ye geri dönmek); `Arrangement` — `line`, `shield_wall`, `loose`, `circle`, `square`, `skein`, `column`, `scatter`; `Form` — `deep`, `wide`, `wider`; `Firing` — `fire_at_will`, `hold_fire`; `Mount` — `mount`, `dismount`. Sadece belirlenmiş olan değişir.

- Herhangi bir ekibin formasyonu sipariş edilebilir.
- `holdSeconds` Kendi AI komutanı veya kaptanı olan bir formasyon için önemli: bu kadar uzun süre emirleri yalnız bırakır. Biri olmayan bir oluşum, sen onu serbest bırakana kadar emirleri korur.
- Sipariş yürütülmediğinde `GiveOrder` nedenini gönderir `false` ve `refusal` nedenini söyler (sabadaki bir nokta, hiçbir yol yok, oluşum zaten bunu yapar, başka bir ekleme modülünün veto).

| Çağır . | Yapmıyor mu? | Geri götür . |
|---|---|---|
| `GiveOrder(modId, order, out refusal, holdSeconds)` | Bir formasyona bir emir | `ReleaseFormation` |
| `TellCaptain(modId, formationId, text, from)` | Sözcük bir düzen: Kaptan onu bir sonrakiye kadar kendi başına yürütür. Düşünceli bir kaptanla bir eğitim gerektirir . | `ClearWord` |
| `SubmitPlayerCommand(modId, text)` | Alt+B gibi oyuncunun adına konuşulan bir emir | — |
| `RequestDecision(modId, heroId, reason)` | Komutan kendi sırası yerine şimdi karar verir; `reason` ona söylenen budur ("güçlendirme geldi") | — |
| `Shout(modId, heroId, text)` | Sahada bir oyun kahramanı şu kelimeleri bağırır: mesaj günlüğü, başının üzerinde metin ve ses aynı işitme kurallarını izler. | — |

### Komutanlara ne söylendi ?

| Çağır . | Nereye gidiyor? | Kaldır |
|---|---|---|
| `SetRules(modId, text)` | Tüm AI komutanları için savaş kuralları (İngilizce, uzunluk sınırı yoktur), oyuncunun kendi kural dosyasından sonra | `SetRules(modId, null)` |
| `SetCommanderNote(modId, heroId, text)` | Bir komutan veya kaptan için, kararlarının her birinde gösterilen bir not (uzunluk sınırı yoktur) | `SetCommanderNote(modId, heroId, null)` |

Kurallar bir komutanın AI uyarısının sabit kısmında yer alır: nadiren değiştirir, her değişiklik komutanları tamamını tekrar okuyabilir. Notlar değişen bölümde oturur ve hiçbir şeyi kırmaz.

### Komutan kim?

| Çağır . | Yapmıyor mu? | İptal edilmesi |
|---|---|---|
| `SetTeamAiCommand(modId, teamIndex, false)` | Bir takım için AI komutunu kapatır: Oyunun savaş AI'si formasyonlarını önderlik eder, hiçbir talep yoktur | `true` ile aynı çağrı |
| `SetHeroAiCommand(modId, heroId, false)` | Bir oyun kahramanı, komutanı veya kaptanı için aynı şey. | `true` ile aynı çağrı |
| `SetCommander(modId, teamIndex, heroId)` | Bir takımın komutanının isimleri (o takımın sahada yaşayan bir oyun kahramanı) | `SetCommander(modId, teamIndex, null)` |

Bütün bunlar savaş bitene kadar sürer. Oyuncunun kendi komutunu alamazsınız.

### Kendi emirlerinle.

Ek bir modül komutanlara yeni bir emir öğretir. Bir manevra, bir formasyon şekli veya başka bir şey. Sipariş yerleşik olanların yanında listelenir, bir AI komutanı uygun gördüğü zaman kendi seçer ve kodunuz onu gerçekleştirir. Oyuncu da sözcükle emir verdiğinde kullanabilir.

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

| `Kind` | Yapay zeka nasıl yazıyor? | Bu |
|---|---|---|
| `Movement` | `"movement": "feigned_retreat"` | Hareket etme veya savaşma şekli; mevcut hareket düzenini değiştirir |
| `Arrangement` | `"arrangement": "tortoise"` | Formasyonun bir şekli |
| `Extra` | `"special": "war_cry"` | Herhangi bir şey, sıradan alanların yanında |

- Adı: küçük harfler, rakamlar ve `_`, 2 ila 40 karakter, yerleşik sıralamalardan ve diğer ek modüllerin sıralamalarından farklıdır.
- `Description` Gerekli: model, siparişin ne yaptığını ve ne zaman uyumlu olduğunu tek başına öğrenir. İngilizce yaz, bir iki cümle.
- `Execute` komutan tarafından verilen `FormationId`, `TeamIndex`, `FormationIndex`, `CommanderId`, `Argument`, ve `TargetId` ve `X`/ `Y`'yi alır.
- Ordular emir aldığında geri dön `true` . Reddetmek, geri dönmek `false` ve doldurmak `Refusal`: bir AI komutanına nedenini söyler ve tekrar karar verir.
- Orduları kendin taşıyorsun. Eğer manevra zaman alırsa, kendi başına `MissionBehavior` kullanın; bir `Movement` emir yürütülürken, komutanın saha raporu formasyonun "sahte_ geri çekilme" gerçekleştirdiğini gösterir ve `BattleFormationInfo.CustomOrder` adını tutar. Bir sonraki hareket emri onu temizler.
- Bir emir kaldır: `UnregisterOrder(modId, name)`.

### Savaş olayları

`AIInfluenceApi.Battle.<Event> += ...` ile imzalayın. Hepsi ana iplikten geliyor.

| Olay | Ne zaman ? |
|---|---|
| `Started` / `Ended` | AI komutanlığı ile bir savaş başladı / bitti |
| `OrderChecking` | Bir emir yürütülmek üzere (bir AI komutanının, oyuncunun konuştuğu veya ek bir modülün). `Cancel = true` durdurur; komutanı uyarır `CancelReason` |
| `OrderGiven` | Bir emir uygulandı; `Order` sadece gerçekten değişenleri içerir |
| `ShoutChecking` | Bir komutan bağırmak üzere: `Text` değiştirilebilir, `Cancel = true` onu sessiz tutar |
| `CommanderShouted` | Bir komutan çığlık attı; `PlayerNear` — oyuncunun duyduğunu |
| `CommanderChanged` | Bir takım komutanı değişti . |
| `WordGiven` | Bir kaptana sözcük bir düzen verildi (oyuncusu, bir AI komutanı veya bir ek modül tarafından) |
| `PlayerCommanded` | Oyuncu kelimelerle bir emir verdi (AI onu emirlere dönüştürmeden önce) |

```csharp
// The king forbade retreat: nobody leaves the field.
AIInfluenceApi.Battle.OrderChecking += info =>
{
    if (info.Order.Movement == "retreat") { info.Cancel = true; info.CancelReason = "the king forbade retreat"; }
};
```

## 👶 Doğumlar ve soy bağı (API 6)

Bölüm `AIInfluenceApi.Family` Sadece ana ip; oyuncusu `main_hero` id'lerde.

Nasıl ? AI Influence Oyun verileri insanların bildiği şeydir. Gerçek ayrı tutulur ve annesine söylenir.

- Evli bir kadının çocuğu başka bir erkek tarafından — kocası babası olarak yazılır, çocuk onların klanında yaşar. Sadece annesi gerçek babasını tanır.
- Evli olmayan bir kadın (kişinin bir klanı vardır) — oyun verilerinde çocuğun babası yoktur ve annesinin klanında yaşıyor. Bir baba adı verildiğinde ortaya çıkar: annesinin sözüyle ve adamın rızasıyla, çocuğu ona vererek veya annesinin evliliğiyle.
- Mod yakınlık günlüğünü tutuyor. Hamilelik sırasında `ConceptionWindowDays` kadınla birlikte olan bir erkek, doğumu ona yakın olan biri olarak duyar ve çocuğun onun çocuğu olabileceğini bilir. Sadece böyle bir adam (veya gerçek baba) kendiliğinden bir NPC ile isimlendirilecek.
- **Bir çocuk oyunda sadece ölü doğmuş olarak ölür**: oyun kahramanı yoktur. Bu tür bir doğumun babası da isimlendirilebilir, ancak kayıt ömrü (21 gün).

### Okuyucu

| Çağır . | Geri dönüşler |
|---|---|
| `Family.GetParentage(childId)` | `ParentageInfo`: `MotherId`, `FatherId` (babayı insanlar bilir; `null` — hiç kimse adı verilmez), `RealFatherId` (baba sadece annesi bilir, farklı olduğunda), `MaybeFatherIds` (kim adlanabilir), `ClanId`, `IsAlive`, `IsMinor` |
| `Family.GetRecentBirths()` | Son 21 günün doğumları ve haber "bir baba adı verildi" (`IsNaming`), en yeni ilk: `BirthInfo` `MotherId`, `FatherId`, `RealFatherId`, `MaybeFatherIds`, `ChildIds`, `Stillborn`, `DaysAgo`, `SettlementId` |
| `Family.GetChildrenWithoutFather(motherId)` | İnsanların önünde babası olmayan bir annenin yaşayan çocukları . |
| `Family.GetIntimacies(womanId)` | Günlüğü "Bu kadınla kim yatmış ve ne zaman" (`IntimacyRecord`: `ManId`, `DaysAgo`); hamilelik süresi boyunca tutulmuştur |
| `Family.ConceptionWindowDays` | Hamilelikten itibaren bir erkeğin çocuğu kendisinin olduğunu düşünmesi gereken kaç gün (3 adet 36 günlük hamilelik) |

### Yazma

| Çağır . | Ne yapıyor? | Geri alıyorum. |
|---|---|---|
| `Family.NoteIntimacy(modId, womanId, manId, daysAgo = 0)` | Dergiye bir yakınlık yazıyor: kendi yakınlığı olan bir ekleme modülü için (iki arasında NPCs diyoruz). Hamilelik başlamaz. | `Family.ForgetIntimacy(modId, womanId, manId)` — Ne kadar giriş kaldırıldığını gösterir |
| `Family.NameFather(modId, childId, manId)` | İnsanların önünde bir adamın babası adını verir: oyunda babası olarak yazılır, çocuk yaşadığı yerde kalır. Bir ek modül, yaşayan yetişkin erkeklerin adını verebilir; eğer gerçek baba değilse, gerçek kişi annesinin yanında kalır. `false` Eğer bir baba zaten isimlendirilmişse | `Family.UnnameFather(modId, childId)` |
| `Family.UnnameFather(modId, childId)` | Babası artık insanlara bilinmiyor; yazılı olan adam gerçek baba olarak kalıyor, annesine tanınır. `false` annesinin kocasının çocuğu için | `Family.NameFather` |
| `Family.SetRealFather(modId, childId, manId)` | Sadece annesinin bildiği babasını ayarlıyor. İnsanların bildikleri hiçbir şeyi değiştirmez. | `null` ile aynı çağrı |
| `Family.AddMaybeFather(modId, childId, manId)` | Bir çocuğun babası olarak adlandırılabilecek kişilere bir erkek ekliyor. | `Family.RemoveMaybeFather(modId, childId, manId)` |
| `Family.HandOver(modId, childId, toParentId)` | Küçük bir çocuğu bir konuşmada olduğu gibi diğer ebeveyninin klanına taşıyor: annesi ve babası, birbirleriyle evli değiller, çocuk verenin klanında yaşıyor. Henüz isimlendirilmemiş bir baba bu isimle adlandırılır . | Diğer tarafa ver . |

### Olaylar

`AIInfluenceApi.Family.Events.<Event> += ...` ile imzalayın.

| Olay | Ne zaman ? |
|---|---|
| `PaternityDeciding` (`BirthDecision`) | Oyun yeni bir çocuk doğurdu (veya ölü bir doğum) ve mod henüz bir şey değiştirmedi. `Handling` mod'un yapacağı şeyleri içerir: `Vanilla`, `HusbandAsFather` veya `MotherAlone`. Seti `Vanilla` Oyun karar verdiği gibi baba ve klanı tutmak için . Doğum haberleri her iki şekilde kaydedilmiştir. |
| `ChildBorn` (`BirthInfo`) | Bir doğum kaydedildi: insanlar baba olarak neyi kabul ediyor, gerçekten kim, çocuğu onun sanıyor olabilir |
| `FatherNamed` (`FatherNamedInfo`) | Bir baba insanların önünde isimlendirilmişti. `By`: `Word` (annenin sözü ve erkeğin rızası), `HandOver`, `Marriage`, `Mod`. Ölü doğmuş bir çocuk `ChildId` için `null` ve `Stillborn` için `true` |
| `ChildHandedOver` (`ChildHandOverInfo`) | Bir çocuk diğer ebeveynine taşındı: `FromId`, `ToId`, `FatherNamed` |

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

## 🌍 Oyun dünyasında yapay zekâ eylemleri (API 8)

Bölüm `AIInfluenceApi.Embodiment`. Sadece ana ip; oyuncusu `main_hero` id'lerde.

> Sistem yeni (AI Influence 8.0) ve değişecek. Yeteneklerin isimlerini ve alanlarını sıkı kodlamayın `Embodiment.GetCapabilities()`.

AI Influence Bir arayışın, bir dünya olayının veya bir hükümdarın açıklamasının metni oyunda neyin göründüğünü belirleyen ayrı bir AI talebi tarafından okunuyor. Sonuçta, aşamalı bir senaryo oluşur.

- Varlıklar (`Beings`) — metin kimden ve neyden bahsediyor. Ya oyundan gerçekler (oyunun kahramanı, bir klan, bir krallık, bir yerleşim, bir saklanma yeri, bir birlik grubu) ya da bir tanımdan yapılmış olanlar: haritadaki birlik grubu, bir sahnedeki bir şey, bir kişi, bir sahnenin işaretli sakinleri.
- Eylemler (`Runs`, katman `does`) — bir varlığın yaptıkları: seyahat eder, devriye yapar, mal taşır, bir ordu toplar.
- Saatler (`Runs`, katman `watch`) — oyunun fark etmesi gerekenler: bir birlik grubu yok edildi, bir şey toplandı, mal satıldı, bir mahkûm serbest bırakıldı. Gerçekleştiği bir saat, "Adım tamamlandı".
- Gerçekler (`Facts`) — zaten olanları, kod tarafından yazılan satırlar. Sonraki olaylar ve ifadeler onlardan yazılır ve karakterler onlardan konuşurlar.

Bir senaryo, içinde bir şey yürürken yaşanır, sonra sona erer: Gerçek efendiler kendi işlerine döner, birlik gruplarını bir garnizonun içine sokar, işler sahne dışına çıkarılır. Gerçekler kayıtta kalır.

Sistemin hiç yapmadığı ∈ ve senaryolarınız da yapmıyor: savaş veya barış ilan etmiyor, bir yerleşimin refahını, beslenmesini veya sadakatini değiştirmiyor ve bir savaşın sonucu, esirlik veya ölümü karar vermiyor. Sonuçlar sadece oyundan gelir.

Sistemin etkin olup olmadığı: `Features.WorldActions` (dünya olayları, açıklamalar ve ek modüllerin aşamalı senaryoları) ve `Features.AdvancedQuests` (sorular).

### Okuyucu

| Çağır . | Geri dönüşler |
|---|---|
| `Embodiment.GetActive()` | Yürüyüşte veya sonlandırılmakta olan, en eski ilk (`StagingInfo`) |
| `Embodiment.GetAll()` | Tüm kayıtlar, tamamlanmış olanlar da: gerçekleri saklı tutulur |
| `Embodiment.Get(stagingId)` | Bir aşamalı senaryo id (`stage_12`), bitmiş veya bitmemiş |
| `Embodiment.GetBySource(source)` | Bir kaynağın aktif aşamalı senaryoları: `quest:<quest id>`, `event:<event id>`, sizin `mod:<modId>:<key>`. Bir kaynağın birden fazla kaynağı olabilir: bir quest her güncelleme sırasında tekrar okunuyor |
| `Embodiment.GetOwn(modId, key = null)` | Ek modülünüzün aktif aşamalı senaryoları; bir anahtarla sadece altındakiler |
| `Embodiment.GetFor(gameId)` | Bu oyun kahramanının, birlik grubunun, yerleşim, klan veya krallığın katıldığı aktif sahneler |
| `Embodiment.IsCreatedParty(partyId)` | Asker grubu bir senaryoyla oluştu ve hala işlerine odaklanıyor . |
| `Embodiment.IsLedParty(partyId)` | Ordu grubu (gerçek bir efendi veya yapılmış bir) şu anda bir senaryo tarafından yönetilir: emirleri kendi değil. AI'yi rahat bırak, ya da önce aşamalı senaryoyu iptal et. |
| `Embodiment.GetCapabilities()` | Motorun çalıştırabileceği her şey (`does`) ve uyarı (`watch`), Alanlar ve anlamlar ile — AI'nin verilen listesi |
| `Embodiment.SourceOf(modId, key = null)` | Senaryolarınızın kaynağı: `mod:<modId>` veya `mod:<modId>:<key>` |

`StagingInfo`: `Id`, `Source`, `SourceKind` (`quest`, `event`, `statement`, `mod`), `SourceId` (kurgu veya etkinliğin kimliği; ek bir modülün anahtarı), `ModId`, `Key`, `AuthorId`, `What`, `Words` (metin kendisi), `Beings`, `Runs`, `Facts`, `CreatedDay`, `Closing`, `Done`, `Description` (bir İngilizce satırdaki aşamalı senaryo — olayların, ifadelerin ve karakterlerin anlatıldığı yol). Bu bir anlık fotoğraf: aldığınızda değişmez.

`StagedBeingInfo`: `Ref` `Kind` (`StagedBeingKinds`), `GameId` (oyundaki kimlik; birkaç birlik grubu olan bir klan için virgül ayrılmış; `null` bir şey için ve sakinler için), `Created` (yönlendirilmiş senaryo tarafından veya gerçek), `Name`, `Count`, `SettlementId` ve `Inside` (bir şey yatar veya sakinler durur), `GoodsItemId` (oyun öğesi bir şey oyuncunun ellerinde olur), `Gone`.

`StagedRunInfo`: `Layer` (`does` / `watch`), `Name` (mümkünlüğü), `Who` (bir varlığın `Ref`), `Label` (bir saatin etiketi), `State` (`waiting`, `running`, `done`, `failed`), `FailReason`, `Fields` ( Giriş alanları metin olarak), `Target` ve `Progress` (bir saat: kaç birimi bekliyor ve kaç tane yapıldı ∙ bir şeyin parçaları, para, erkekler; 1 sıradan bir saat için).

### Reddetme ve iptal

| Çağır . | Ne yapıyor? |
|---|---|
| `Embodiment.Events.Checking` (`StagingCheck`) | Bir aşamalı senaryo kabul edilmek üzere. Mod ya da ek bir modül; henüz hiçbir şey yapılmamıştır. `check.Refuse("reason")` tümünü durdurur: arayış, olay veya açıklama basit kelimeler olarak kalır |
| `Embodiment.Cancel(modId, stagingId)` | Herhangi bir senaryoyu ortadan kaldırır: eylemler durur, lordlar kendi işlerine döner, birlik gruplarını eve yürütür, şeyler kaldırılır. Kayıtlı gerçekler kalır. Senaryoyu iptal ettiğin bir arayış ya da etkinlik basit bir metin olarak devam eder . |
| `Embodiment.CancelOwn(modId, key = null)` | Ek modülünüzün aşamalı senaryolarını azaltır; kaç tane döndürür |

### Kendi senaryoyu senaryoya koy .

İki yol var. Her ikisi de "Dünyada AI Eylemleri" ayarları açıkken çalışır; daha sonra kapatılırsa, aşamalı senaryo diğerleri gibi sonuçlanır.

Hazır yapılmış, yapay zeka yok — `Embodiment.Stage(modId, draft)`. Kimlerin var olduğunu, ne yaptığını ve neyi izleyeceğini belirlersin. Motor, Yapay zeka'nın aşamalı senaryolarını kontrol ettiği gibi taslakı kontrol eder: gerçek olanı bulur, geri kalanını yapar ve bir nedenden dolayı çalıştıramadığı şeyi bırakır. Returns `StagingResult`: `Id` ve `Accepted`, `Problems` (ne düştü ve neden; bir aşamalı senaryo kısmen kabul edilebilir), `Pending` (yazma yeni bir kişiye sahiptir, AI'nin karakterini ilk olarak yazarsa sonuç `Accepted` veya `NotStaged` olarak gelir).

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

Bir taslağın kuralları:

- `Real` Bu oyunun gerçek bir varlığıdır. O zaman başka bir şeye gerek yok. `Real` olmadan motor: `party`, `thing`, `person`, `resident`. Bir yerleşim, bir klan ve bir krallık yapılmaz.
- `Looks` `Goods`, `Carries`'deki kelimeler basit İngilizcedir: motor onları oyunun kendi kataloglarında (güçler, bir şeyin modeli, mallar) arar. Önce en açıklayıcı kelime.
- Kendi lordları olan bir tarafın bir birlik grubu (`Of` bir klan kimliği) gerçek bir özgür lord tarafından yürütülür; yeni bir birlik gruba ancak hiç olmadığı zaman oluşturulur.
- Mal ölçüsü olarak adlandırılan bir şey (`Goods`) oyuncunun ellerindeki oyun öğesine dönüşür. Gerçek bir nesne, sahne zaten bir nesne olduğunda kullanılır.
- `Commands = true` (gerekli `AuthorId`): yazar, bir açıklamada bir hükümdar gibi kendi halkına emir verir. O zaman sadece halkı hareket edebilir.
- Yetenek ve alanların isimleri `GetCapabilities()`. Bir varlığın adını veren bir alan, aynı taslak veya gerçek bir kimlikten bir `Ref` alır. Herhangi bir belge aynı zamanda `days` (o uzun süre sonra sona erer) ve `until` (bir saatin etiketi: gerçekleştiğinde sona erer). `whom` `caravans`, `villagers`, `bandits`, `lords`, `main_hero`, bir klan veya krallık kimliği veya bir `Ref`.
- Dünya olayları, ifadeler ve katılanlar, senaryolarınızı bilirler: `What` `Words` ve gerçekleri okuyorlar.

Bir metinden, AI — `Embodiment.StageText(modId, key, text, authorId = null, what = null, commands = false, knownIds = null)` üzerinden. Herhangi bir dilde bir metin dünya olayı gibi aynı şekilde gidiyor: AI oyunda neyin göründüğünü belirler. Bir kısa talebe (metin `knownIds`'de olmayan isimlere sahip olduğunda iki tane) mal olur. `true` — metin alınmıştır; nasıl sona erdiğini `Accepted` veya `NotStaged` kaynağınızla birlikte gösterir.

```csharp
AIInfluenceApi.Embodiment.StageText("my_mod", "rumour_17",
    "They say a gang has turned up near Savent and robs the grain carts.",
    what: "A rumour spread by the mod My Mod", knownIds: new[] { "village_V3_2" });
```

Kendi bir gerçek — `Embodiment.AddFact(modId, stagingId, text)`: Gerçekte olanlardan bir satır. Karakterler daha sonra gerçeklerden konuşur ve olaylar onlardan yazılır, bu yüzden planları veya tahminleri oraya koymayın. `Embodiment.RemoveFact(modId, stagingId, text)` ile geri alın.

| Eklenmiş | Onu nasıl geri alabilirim? |
|---|---|
| `Embodiment.Stage`, `Embodiment.StageText` | `Embodiment.Cancel(modId, stagingId)` veya `Embodiment.CancelOwn(modId, key)` |
| `Embodiment.AddFact` | `Embodiment.RemoveFact(modId, stagingId, text)` |

### Olaylar

Üyelik: `AIInfluenceApi.Embodiment.Events.<Event> += ...`.

| Olay | Ne zaman ? |
|---|---|
| `Checking` (`StagingCheck`) | Bir aşamalı senaryo kabul edilmeden önce; reddedilebilir (yukarıda bakınız). `Staging.Id` hala `null`, yapılması gereken varlıkların kimlikleri henüz bilinmemektedir |
| `Accepted` (`StagingInfo`) | Bir senaryo kabul edildi: varlıkları var, eylemleri sırada, saatleri ayarlandı. |
| `NotStaged` (`StagingRefusal`) | Bir metin okundu ve hiçbir şey çıkmadı: sahneye bir şey yok, motor hepsini düşürdü, bir ekleme modülü reddetti veya AI talebi başarısız oldu. `Reasons` İngilizce (boş olabilir) |
| `FactRecorded` (`StagingFactInfo`) | Bir gerçek kaydedildi: Oyunda gerçekten bir şey oldu . |
| `RunEnded` (`StagingRunEvent`) | Bir giriş sona erdi: bir saat gerçekleşti veya bir eylem gerçekleştirildi (`done`), veya başarısız oldu (`failed`, nedeni `FailReason`). Skenaryonun sonuna kadar kısaltılan girişler bir bir raporlanmıyor — `Closed` yerine gelir |
| `Closed` (`StagingInfo`) | Bir aşamalı senaryo, kendi başına, arayışının veya olayının sonuyla, ayarlarla veya `Cancel` |
| `Noticed` (`WorldNotice`) | Oyun bir şey rapor etti — herhangi bir sahneli senaryo izler ya da değil |

`WorldNotice` saatlerin çalışmasından kaynaklanan oyun raporlarının akışı, tek bir yerde toplanmıştır: `Kind` (`WorldNoticeKinds`), `HeroId`, `PartyId`, `SettlementId`, `ItemId`, `Amount`, `What`, `Text`.

| `Kind` | Ne oldu? |
|---|---|
| `sold`, `bought` | Oyuncu, bir anlaşma pazarında mal sattı veya satın aldı (`ItemId`, `Amount`, `SettlementId`) |
| `given`, `received` | Oyuncu altın (`ItemId` = `null`) veya mallar verdi veya aldı: bir oyun kahramanı, bir birlik grubu, bir yerleşim, bir sakin |
| `prisoners_handed`, `recruited` | Oyuncu bir yerleşimde esirleri veya işe alınan erkekleri teslim etti`Amount` |
| `tournament_won`, `entered` | Oyuncu bir turnuva kazandı; bir anlaşmaya girdi |
| `captured`, `freed`, `died` | Bir oyun kahramanı esir alındı, tekrar özgür oldu (neden — in `Text`), öldü |
| `built`, `cleared` | Bir kasabada bir bina tamamlandı`What`; yasadışıların bir saklanma yeri temizlendi |
| `talked`, `settled` | Oyuncu bir konuya işaret edilen bir sakinle konuştu; biri bir konunun istediklerini yaptı |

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

## 🔔 Olaylar

İşlemciler ana ip üzerinde çalışırlar (açıkta `ReplyReceived` ve `DiplomacyChecking`, aşağıda bakın). Bir işletim sistemindeki bir istisna diğerleri veya mod'u etkilemez (ilk 3 kez kaydedilmiştir).

| Olay | Ne zaman ? |
|---|---|
| `Events.NpcSpoke` (`NpcLine`) | Bir NPC Satır gönderildi: diyalog penceresi veya bir sahne döngüsü (öylesine dahil olmak üzere) NPCs Birbirleriyle konuşurlar). |
| `Events.PlayerSpoke` (`PlayerLine`) | Oyuncu bir şey söyledi NPCs Pencerede veya bir döngüde. |
| `Events.WorldEventAdded` (`WorldEventInfo`) | Bir dünya olayı eklendi (mod veya ek bir modül tarafından). |
| `Events.ReplyReceived` (`NpcReply`) **(API 2)** | Modelin cevabı geldi, eylemleri henüz okunmadı; komut listesi düzenlenebilir. Ana ip değil. |
| `Events.NpcLineApplied` (`NpcLine`) **(API 2)** | Bir hattın etkileri uygulanır: ilişkiler, transferler, kararlar, yerleşik ve ek modül eylemleri. |
| `Events.IntimacyHappened` (`IntimacyInfo`) **(API 2)** | Oyuncunun bir NPC ile yakın bir etkileşimi gerçekleşmiştir; kavram zaten kararlaştırılmıştır (romans yazılmıştır). İki NPC arasındaki yakınlaşma olay oluşturmaz. Günlüğe kendiniz kaydetmek için `Family.NoteIntimacy` kullanın. Diyalog penceresinde, satırın ekleme modülü eylemlerinin ardından ve önce gelir `NpcLineApplied`. |
| `Events.MarriageHappened` (`MarriageInfo`) **(API 2)** | AI Influence İki kahramanla evlendi. |
| `Events.RequestStarted` / `Events.RequestFinished` (`AiRequestInfo`) **(API 2)** | AI'ye bir metin talebi gönderildi / sona erdi: konuşma satırı, dünya olayları, açıklamalar, mektuplar, hükümler ve diğerleri. |
| `Events.HeroDied` (`DeathInfo`) **(API 2)** | Oyun kahramanı öldü. |
| `Events.BecameHero` (`PromotionInfo`) **(API 2)** | Bir sakin veya asker bir oyun kahramanı oldu: kimliği `scene_agent_N`'den oyun kahraması kimliğine değişti. |
| `Events.StatementMade` (`KingdomStatementInfo`) **(API 2)** | Bir hükümdar açık bir açıklama yaptı. |
| `Events.DiplomacyChecking` (`DiplomacyActionInfo`) **(API 2)** | Bir yöneticinin AI'si diplomatik bir eylem yapmak üzere `Cancel = true` Durdurmak için. **Belki de başlıca konu değil**: kendi verilerinizle karar verin. |
| `Events.DiplomacyTaken` (`DiplomacyActionInfo`) **(API 2)** | Bir yöneticinin AI'si diplomatik bir eylem yaptı. |
| `Events.LawsChanged` (`LawChangeInfo`) **(API 2)** | Bir hükümdarın AI'si bir krallığın yasalarını değiştirdi. |
| `Events.LetterDelivered` (`LetterInfo`) **(API 2)** | Bir NPC tarafından bir mektup oyuncuya ulaştı. |
| `Events.DiseaseAppeared` (`DiseaseInfo`) **(API 2)** | Bir hastalık ortaya çıktı; `Origin`: `event` (bir dünya olayından kaynaklanan bir salgın), `seasonal`, `spread` (yeni bir yere taşındı), `mod`. |
| `Events.HeroFellIll` / `Events.HeroRecovered` (`HeroDiseaseChange`) **(API 2)** | Bir oyun kahramanı hastalandı / iyileşti. Hastalıktan ölüm `HeroDied` ile `Kind = "Disease"`. |
| `Events.QuarantineChanged` (`QuarantineInfo`) **(API 2)** | Karantin kuruldu, kaldırıldı veya bitti (`Quarantined`, `EndDay`). |
| `Events.HerbsBought` (`HerbPurchaseInfo`) **(API 4)** | Birisi bitkiler satın aldı: oyuncusu veya bir AI oyun kahramanı, bir lord, bir tanınmış veya köylüler için bir başkan (`ByAi`), koruma veya bir kurs için (`Purpose`: `protection`/`treatment`), nerede, hangi, kaç paket (güçler için yuvarlanmış) ve ne kadar, kimin tedavi edildiği (`PatientId`). Cüzdanından para ödeyen bir karavan hiç bir şey kaldırmaz. |
| `Events.TreatmentStarted` (`TreatmentStartInfo`) **(API 4)** | Bir kurs başladı: bir oyun kahramanı veya bir birlik grubunun askerleri / esirleri, nerede, bakım veya bitki, tedavi veya sadece tutmak (`HoldsOnly`), günler, fiyat, kim başlattı (`Origin`: `player`, `ai`, `mod`). |
| `Events.HospitalLevelChanged` (`HospitalLevelInfo`) **(API 4)** | Bir hastane ya da hastane seviyesini değiştirdi: bir kuşatmada inşa edildi, hasar gördü, bir mod tarafından kuruldu. |
| `Events.HerbsRanOut` (`HerbShortageInfo`) **(API 4)** | Bir yer bir bitkiyi tüketti: 0,2'den az bir paket kaldı, bir askerin bile koçu yok. Ortak bitkiler için (`Strength` 1) yeni bitkiler gelene kadar orada hastane tedavisi yoktur. |

`NpcLine`: `SpeakerId` (oyun kahramanı kimliği; bir sakin için — `scene_agent_N`), `SpeakerName`, `SpeakerIsHero`, `Text`, `AddressedId`, `ListenerHeroIds`, `Place` (`DialogueWindow` / `SceneCircle`), `PlayerPresent`, `SettlementId`, `Actions` (sırın kabul edilen eylemleri komut olarak, örneğin `attack:main_hero`, `mod:` dahil).

`PlayerLine`: `Text`, `AddressedId`, `ListenerHeroIds`, `Place`, `SettlementId`.

`IntimacyInfo`: `NpcId`, `PartnerId` (oyuncusu `main_hero`), `Conceived` (hamilelik başlıyor mu), `MotherId`, `FatherId` (`null` aynı cinsiyetli bir çift için), `SettlementId` (oyuncunun bulunduğu yer; `null` haritada), (API 6) `Id` (her etkileşim kendi, aynı zamanda bir günde bir çiftin ikisi; her yöneticide aynı), `Day` (kampanya süresi günlerde, kısım ile).

`MarriageInfo`: `FirstId`, `SecondId`, `PlayerInvolved`.

`AiRequestInfo`: `Id` (başlangıçta ve sonunda aynı), `Kind` (`dialogue` — bir konuşma hattı, aksi takdirde görev adı: `dynamic_event_generation`, `npc_letter_response`, `settlement_verdict`...; `raw` — isimsiz), `Subject` ( `dialogue` için: konuşmacının adı), `Success`, `Seconds`, `ReplyText` (modelin çiğ cevabı; sadece `RequestFinished` ve sadece başarı üzerine). Yapay zeka uyarısı asla verilmez. Resim, video ve konuşma istekleri dahil değildir.

`DeathInfo`: `HeroId`, `Kind` (`OldAge`, `Childbirth`, `Disease`, `Battle`, `Execution`, `Murder`, `Roleplay`...), `KillerId` (ölümcü olarak insanlar onu bilir; gizli bir katil ortaya çıkmaz), `SettlementId`, `WasRuler`, `CampaignDay`.

`PromotionInfo`: `OldId`, `HeroId`, `Name`, `SettlementId`.

`DiplomacyActionInfo`: `Action` (`DeclareWar`, `ProposePeace`, `AcceptPeace`, `ProposeAlliance`, `DemandTribute`, `ExpelClan`, `GrantFief`…), `KingdomId`, `TargetKingdomId`, `TargetClanId`, `SettlementId`, `Reason`, `Cancel`.

`LawChangeInfo`: `KingdomId`, `Changes` (`Kind`, `LawId`, `Name`). `LetterInfo`: `FromId`, `Text`.

Bir satır için olay sırası. `RequestStarted` → `RequestFinished` → `ReplyReceived` → `NpcSpoke` → `NpcLineApplied`. Diyalog penceresinde `NpcSpoke` çizginin etkilerinden önce ve `NpcLineApplied` sonra gelir. Pencerenin kapanmasıyla başlayan bir düğün veya kavga daha sonra gerçekleşir: bir düğün için vardır `MarriageHappened`. Çemberlerde `NpcSpoke` ve `NpcLineApplied` her ikisi de etkilerden sonra birbiri ardınca gelir.

Cevabı bekleyen zamanlama: çalıştır `RequestStarted`, Çıkar onu `RequestFinished` Aynı şekilde `Id`.

---

## ⚠️ Kurallar

- **`modId` — 1–60 karakterler**: Latin harfleri, rakamlar, `_ . -`. Her çağrısında aynı. `AIInfluenceApi.UnregisterAll(modId)` etkinlik aboneliklerini hariç, her şeyinizi (kurallar, fonksiyonlar, eylemler, kuyruk, dünya verileri, kimlik çözücü, harf blokları) kaldırır.
- Bir kampanyadan önce `OnSubModuleLoad` — de dahil olmak üzere herhangi bir zamanda kayıt olabilir. Veri çağrıları (`Npcs`, `World`, `Scene`) yürütülen bir kampanya gerektirir. Tüm oyun seansı için kayıtlar canlıdır; aynı ismi yeniden kayıt etmek eski olanı değiştirir.
- Olaylar basit C# `event`'ler. Bir kez abone olun (örneğin `OnSubModuleLoad`). `+=` ile `OnSessionLaunched` yöneticisi ikinci bir kampanya yükünden sonra iki kez çalışır; `UnregisterAll` abonelikleri kaldırmaz.
- **Eylemler iki tür konuşmada sunulmaktadır**: `Conversation` (oyuncunun katıldığı) ve `Background` (NPCs bir sahnede birbirleriyle konuşurlar, oyuncunun yakın olmadığı için). Oyuncu kontroller hakkında bir eylem `turn.PlayerPresent` in `IsAvailable`. Mektuplar ve uzaktan konuşmalar hiçbir eylem elde etmez; notlar ve çevre bağlamı her türde geçer (bak `turn.Kind`).
- Mod'unuzun klasörüne `AIInfluence.Modding.dll` koymayın. Sadece referans edin (`Private = false`). İkinci yüklenmiş bir kopyanın kendi boş depolaması vardır: Hiçbir şey AI prompt'a ulaşmaz, hata olmadan.
- AI uyarı fonksiyonları (`RegisterCharacterNotes`, `RegisterTurnContext`, `IsAvailable`) ve id çözücüleri ana ipten atılabilir. Sadece okuma, hızlı, oyun değişmez. Bunlarda bir istisna sadece metni dışarıda bırakır ve kaydedilir.
- AI Influence'in AI prompt'ının geri kalanı gibi İngilizce'de yaz: AI kendiliğinden oyunun dilinde cevap verir.
- Hattı kesintiler `\n`. AI istekli metin (dünya kuralları, karakter notları, dönüm bağlamı, savaş kuralları ve notları) asla kesilmez, ne de kısa alanlar ( açıklamalar, nedenler, yerel haberler ve benzeri şeyler): hiçbir yerde metin uzunluğu sınırlı değildir. Kısa kalsın uzun metin oyuncuya zaman ve para harcar.
- Mod günlüğünde `logs/mod_log.txt` API ile ilgili her şey etiketlenmiştir `[MOD_API]`.

---

## 🧪 Oyun içinde hızlı kontrol

1. Bir dünya hükümdarlığı kaydet ve bir kampanya başlat.
2. Kuralın ne dediği hakkında herhangi birine NPC sorun — dünyanın bir parçası olarak bilmeleri gerekir.
3. İzin ver `Events.NpcSpoke` Ve gösterim `line.Text` ile `InformationManager.DisplayMessage` — Her satırla bir mesaj çıkacak.

---

## 📜 API değişiklik geçmişi

Önce en yeni. Bağlantılardaki sayı `AIInfluenceApi.Version`.

API 9 · Quest yaşam döngüsü ve ilerleme olayları, katılımcı kontrolleri, hareket, kargo ve çalıştırma süresi kontrolleri.

**AI Influence 8.0.1 (API 8)**
- "Dünyada AI Eylemleri" — bölümü `AIInfluenceApi.Embodiment` (erken versiyon): aşamalı senaryoları, olayları (`Accepted`, `NotStaged`, `FactRecorded`, `RunEnded`, `Closed`), oyunun raporlarını bir akış olarak (`Noticed`), reddetmeyi (`Checking`) ve iptal etmeyi (`Cancel`), hazır bir taslağından (`Stage`) veya bir metinden AI (`StageText`) aracılığıyla kendi senaryolarını okuyun, kendi gerçekleriniz.
- `Features.WorldActions`, `Features.AdvancedQuests`.

**AI Influence 7.1.4 (API 7)**
- API Versiyon değişmedi. API'deki tüm metin uzunluk sınırları ortadan kalktı. Her komuta için 300 karakterlik sınırlama (`Actions.QueueForNextReply` ve bir yanıtın son komut listesi `ReplyReceived`): daha önce, uzun bir komut (değil ki, uzun bir `reason`) sessizce bütün bırakıldı. Tarih notları, oyun kahramanlarının açıklamaları, mektuplar, buluşma nedenleri, ruh haliler, yerel haberler ve olaylar, hastalıklar, oyuncuların çizgileri ve bir sahnedeki eylemleri, bir kaptana sözcükler ve savaş nedenleri, eylem ve sıralama açıklamaları artık kesilmez. `Actions.Register` Artık uzun bir `Description`/`Usage` veya `World.SetDefaultData` üzerinde 200000 chars verileri atmaz. İsim ve `modId` biçimleri değişmez.

**AI Influence 7.1.3 (API 7)**
- `Npcs.Initialize(modId, heroId)` — Oyun kahramanının oyuncuya yaklaşmasını beklemeden, ekleme modülüne ihtiyacı olduğunda bir oyun kahramanı AI Influence verilerini oluşturun.

**AI Influence 7.1.2 (API 6)**
- API sürüm değişmedi (hâlâ `6`): yeni üyeler yok, sadece mevcut üyelerin davranışları değişti.
- Ek modüllerin AI uyarı metni üzerindeki uzunluk sınırları ortadan kalktı: `Prompt.SetWorldRules` ( 3000 kar) `Prompt.RegisterCharacterNotes` ve `Prompt.RegisterTurnContext` ( 1500), `Battle.SetRules` ( 3000) ve `Battle.SetCommanderNote` ( 1500). Metin artık kesilmedi. Her NPC istekte dünya kurallarını alır, bu yüzden uzun metin oyuncuya zaman ve para harcar: kısa tutun.
- Kısa alanlardaki sınırlar (tökneler, nedenler, yerel haberler, oyun kahramanı açıklaması, harfler ve benzeri şeyler) değişmez.

**AI Influence 7.1.1 (API 6)**
- Savaş: komutan birlikleri, bölüm `AIInfluenceApi.Battle` .
- Doğum ve aile.
- `Npcs.RequestMeeting` reddedilme sebebiyle (`MeetingRefusal`), `Npcs.HideDialogStats`.
- `IntimacyInfo`: `Id` ve `Day`.

**AI Influence 7.1.0 (API 5)**
- `NpcBond.Escalation` Çıkarılmış: Mod artık tırmanmıyor.
- Modeldeki ek modül eylemleri `mod` alanı `deeds` form.

**AI Influence 7.0.5 (API 4)**
- Hastaneler, bitkiler ve tedavi: `Hospitals` `Diseases` dersler ve koruma.
- Olaylar `HerbsBought`, `TreatmentStarted`, `HospitalLevelChanged`, `HerbsRanOut`.

**AI Influence 7.0.3 (API 3)**
- Mektuplar: `Npcs.SetAllowsLetters`, `Npcs.BlockLetters`, `NpcKnowledge.AllowsLetters`.

**API 2**
- Metinde belirtilen her şey (API 2): ilişkiler ve ruh hali, güven yazma, romantizm ve bir oyun kahramanının açıklaması, bir oyun kahlandığı toplantılar ve mektuplar, dünya olayları ve yerel haberler, dönüşümler için dünya verileri, sahne, hastalıklar, bir yanıtın eylemlerini düzenleme, çoğu olay.
- Karakter notları sohbet geçmişinden sonra hareket etti: artık önbelleğe dokunmazlar.

**API 1 (AI Influence 7.0)**
- İlk sürüm: okuma NPC ve dünya verileri, dünya kuralları, karakter notları, dönüm bağlamı, kendi eylemleri, çizgi olayları.


## İmzalar ve veri türleri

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
