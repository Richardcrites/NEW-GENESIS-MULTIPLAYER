# 🧩 AI Influence · API 9

[Русский](MODDING_API.md) · [English](MODDING_API_EN.md) · [简体中文](MODDING_API_ZH.md) · [Deutsch](MODDING_API_DE.md) · [Français](MODDING_API_FR.md) · [Italiano](MODDING_API_IT.md) · [Español](MODDING_API_ES.md) · [Português do Brasil](MODDING_API_PT.md) · [日本語](MODDING_API_JA.md) · [한국어](MODDING_API_KO.md) · [Türkçe](MODDING_API_TR.md) · [Polski](MODDING_API_PL.md) · [Українська](MODDING_API_UK.md) · [Nederlands](MODDING_API_NL.md) · [العربية](MODDING_API_AR.md) · [हिन्दी](MODDING_API_HI.md) · [Bahasa Indonesia](MODDING_API_ID.md) · [Tiếng Việt](MODDING_API_VI.md) · [ไทย](MODDING_API_TH.md) · [繁體中文](MODDING_API_ZH_TW.md)


API AI Influence memungkinkan mod lain membaca kepribadian, ingatan, hubungan dan pengetahuan NPC, peristiwa dunia dan dialog. Mod tambahan dapat memasukkan aturan dunia, informasi tokoh, situasi dan tindakan, mengubah tindakan dalam balasan, serta memberi NPC alasan untuk mendekati pemain atau menulis surat. Teks disisipkan tanpa mengganggu tembolok instruksi penyedia.

Backend (Player2, OpenRouter, dll), tombol dan prompt sendiri tidak merupakan bagian dari API.

---

## 📦 Pemasangan

1. Referensi `Modules/AIInfluence/bin/Win64_Shipping_Client/AIInfluence.Modding.dll` dalam proyek Anda. Anda tidak perlu menyalin DLL ke mod Anda: AI Influence memuatnya.
2. Di mod Anda `SubModule.xml`:

```xml
<DependedModules>
  <DependedModule Id="AIInfluence" />
</DependedModules>
```

3. Nama ruang `AIInfluence.Modding`, titik masuk — kelas statis `AIInfluenceApi`.

`AIInfluence.Modding.dll` tidak membingungkan dan tidak memiliki referensi game: Anda dapat membukanya di dekompiler mana pun dan membangunnya tanpa Bannerlord. `AIInfluence.dll` sendiri dilindungi — tidak merujuknya secara langsung atau menyebut jenisnya melalui refleksi: nama berubah dari bangunan ke bangunan.

Versi kontrak: `AIInfluenceApi.Version` (sekarang `9`). Anggota baru hanya ditambahkan. Pengecualian adalah 7.1.0 (API 5): `NpcBond.Escalation` telah dihapus (mod tidak memiliki eskalasi lagi), dan model memilih tindakan modul tambahan di bidang `mod` dari formulir `deeds` (lihat bagian 4). Semua yang baru dalam versi 2 ditandai (API 2) di bawah, dalam versi 3 (AI Influence 7.0.3) (API 3), dalam versi 4 (AI Influence 7.0.5) (API 4).

---

## API 9 · Misi, pergerakan dalam adegan dan konvoi

Hubungi API pada thread game setelah memuat kampanye. Referensi DLL yang dikirim dengan AI Influence. Untuk penargetan konstruksi API 9, periksa `AIInfluenceApi.RuntimeVersion` dan `IsReady`. Jika Anda mendukung instalasi yang lebih tua, periksa `typeof(AIInfluenceApi).GetNestedType("Quests") != null` sebelum memasukkan metode terpisah yang merujuk API 9 jenis. Kompiler menginstruksikan konstan `Version`.

### AIInfluenceApi.Quests

API bekerja dengan pencarian aktif AI Influence, termasuk yang dibuat oleh mod lain. Simpan ID yang dikembalikan oleh `CreateQuest`. Sebuah valid `modId` mengidentifikasi pemanggil dan tidak memberikan kepemilikan eksklusif dari pencarian. Gunakan 1–60 huruf, digit, titik, tanda di bawah atau garis kecil ASCII. Identifier yang tidak valid lempar `ArgumentException`.

| Hubungi | Perilaku |
|---|---|
| `CreateQuest(modId, draft)` | Memandangkan `Features.AdvancedQuests`, pemberi yang hidup NPC, judul dan deskripsi. Target opsional dan ID lengkap harus mengidentifikasi hidup NPCs. Penghargaan 0–50000. Tujuan memiliki label unik dan target positif. Mengembalikan ID atau null. |
| `GetActiveQuests()`, `GetQuest(id)` | Snapshot dari misi aktif atau snapshot tunggal. Daftar kosong atau nol jika tidak tersedia. Potret ini berisi deskripsi dan penghitung, bukan seluruh jurnal. |
| `UpdateQuest(modId, id, message)` | Tambahkan catatan jurnal. Pembaruan pembuatan dan teks menggunakan pipa pencarian yang ada dan dapat meminta skenario AI yang ditingkatkan. |
| `SetQuestProgress(modId, id, label, current)` | Menetapkan nilai mutlak dari tujuan yang diberi nama dari nol melalui targetnya. Mencapai target tidak menyelesaikan pencarian. |
| `CompleteQuest`, `FailQuest` | Gunakan hasil pencarian yang biasa. Pass ID mod, ID quest dan alasan opsional. Keberhasilan mengisi jumlah yang tersisa. |
| `CancelQuest`, `RemoveQuest` | Mengakhiri pencarian aktif melalui pembatalan Bannerlord dan menutup skenario yang tertanam. Batalkan catatan hasil dalam sejarah pemberi. Hapus skip entri itu. Tidak menghapus jurnal permainan atau menyimpan yang lebih tua. |

Perubahan yang ditolak dikembalikan `false`. Tuliskan `QuestChanged` untuk `created`, `updated`, `progress`, `completed`, `failed`, `timed_out`, `cancelled` dan `removed`. `QuestProgressChanged` hanya membawa perubahan pada konter. Baca `change.Quest.Goals` dan `change.Label`. Quest menulis selama panggilan balik ini ditolak. Jadwalkan perubahan tindak lanjut untuk pertandingan berikutnya. Unsubscribe dengan delegasi yang sama. Pelacakan skenario yang tertanam dengan `Embodiment.GetBySource("quest:" + id)`.

### AIInfluenceApi.Embodiment

Untuk skenario yang tertanam yang dibuat oleh mod Anda gunakan `Id` dan lokal `BeingDraft.Ref`. Periksa `Pending`, `Accepted` dan `Problems` sebelum mengeluarkan perintah. Draft dapat diterima sebagian. Tetapkan ID skenario yang ditata secara terpisah dari ID quest. Contoh menciptakan dua catatan independen. Hubungi `RecordDelivery` hanya setelah memverifikasi jumlah yang dikirimkan.

| Hubungi | Perilaku |
|---|---|
| `Redirect(modId, id, reference, settlementId)` | Mengubah tujuan urutan lokasi terbuka pertama dan jam kedatangan yang sesuai. Paskan ID asli pemukiman. |
| `SetOrder(modId, id, reference, order, settlementId)` | Mengganti urutan lokasi saat ini pada tik berikutnya. Perintah yang didukung adalah `go_to`, `stay`, `patrol`, `defend`, `deliver`. Seseorang berjalan mendukung dua yang pertama. Pengiriman membutuhkan kargo. |
| `SetCargo(modId, id, reference, itemId, amount)` | Menetapkan satu perdagangan barang atau makanan ke jumlah mutlak. Gunakan ID game item. Satu konvoi yang dibuat harus berada di dalam pemukiman dengan stok yang cukup. Zero mengembalikan barangnya. `Cargo` adalah manifest yang terdaftar, barang sebenarnya dapat dikonsumsi. |
| `RemoveBeing(modId, id, reference)` | Menghentikan langkah peserta. Objek adegan dan penanda penduduk meninggalkan skenario yang ditata. Pahlawan permanen bertahan hidup. Kelompok pasukan yang dibuat dapat `Returning` sebelum `Gone`. Tidak ada penghapusan hero permainan kampanye. |
| `MoveNpc(modId, heroId, x, y, z)`, `StopNpc(modId, heroId)` | Gunakan hero game AI yang tersedia saat ini dan titik yang dapat dicapai di adegan penyelesaian saat ini. Koordinat adalah koordinat adegan. Perjalanannya berakhir pada saat tiba, terganggu, pembersihan tempat kejadian atau setelah 120 detik. Hanya yang menelepon yang bisa menghentikan jalannya. |

Hasil yang benar berarti perintah diterima. Untuk hasil yang sebenarnya periksa `Events.RunEnded` dengan `Run.State == "done"` dan nama jam tangan `arrives`, `destroyed`, `captured` atau `dies`. Pemberitahuan umum menggunakan `Events.Noticed` dengan `captured` atau `died`. Menghapuskan skenario yang dijadwalkan saja meninggalkan pencarian aktif. Sebuah entri jurnal dunia dikelola secara terpisah melalui `World.PublishEvent` dan `World.RemoveEvent`.

### Contoh C#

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

## ⚡ Contoh singkat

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

## 📖 Membaca pengetahuan AI

Kampanye harus berjalan: cek `AIInfluenceApi.IsReady`, jika tidak panggilan membuang `InvalidOperationException`. Panggilan dari benang utama permainan. Semuanya dikembalikan sebagai salinan ∙ mengubahnya tidak akan ada gunanya pada mod.

| Hubungi | Kembali |
|---|---|
| `Npcs.Get(heroId)` | Pahlawan permainan `NpcKnowledge`, atau `null` ketika AI Influence belum memiliki data untuk mereka (tidak ada yang berbicara dengan mereka, tidak ada pengetahuan yang dibuat). |
| `Npcs.GetRelations(heroId)` **(API 2)** | `NpcRelations`: kepercayaan dan cinta pahlawan game terhadap semua orang yang mereka hadapi, dan suasana hati mereka dengan penyebabnya. `null` ketika tidak ada data. |
| `Npcs.GetKnownWorldEvents(heroId)` | Acara-acara dunia yang diketahui pahlawan permainan ini, paling dekat pertama. **Seleksi yang sama seperti di AI mereka**: pentingnya 1–4, kerajaan, jarak, pernyataan penguasa. |
| `World.GetEvents(includeExpired)` | Semua peristiwa dunia (jurnal World Events). |
| `World.GetRecentStatements(count)` | Pernyataan terbaru para penguasa, yang terbaru pertama. |
| `World.GetKingdomLaws(kingdomId)` **(API 2)** | Hukum yang telah diberlakukan oleh penguasa AI di kerajaan yang berlaku (`KingdomLawInfo`: `Id`, `KingdomId`, `Name`, `Description`). |
| `World.GetSettlementDiseases(settlementId)` **(API 2)** | Penyakit di sebuah pemukiman (`SettlementDiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity`, `Quarantined`). |
| `AIInfluenceApi.Features` **(API 2)** | Sistem mana yang dimiliki pemain: `Enabled` (mod), `Diplomacy`, `Diseases`, `WorldEvents`, `Voice`. Tanpa AI Influence — semua `false`. |
| `AIInfluenceApi.ModVersion` | AI Influence versi, misalnya `"7.0.0"`. |

`NpcKnowledge` bidang:

- Karakter (kosong sampai AI membuatnya biasanya setelah pembicaraan pertama): `Personality`, `Backstory`, `SpeechQuirks`, `CognitiveStyle`, `Drives`, `Values`, `SocialBehavior`, `Religion`, `Naivety`, `Reputation`, `PersonalSecret` (rahasia karakter sendiri), `SampleLines`, `CharacterDescription` (deskripsi dari Content Editor atau modul add-on).
- **Surat (API 3)**: `AllowsLetters` — apakah pahlawan permainan menulis kepada pemain dengan kehendak mereka sendiri (kotak Editor Konten "Mengirim surat pemain"; pahlawan game juga dapat mengubahnya dalam pembicaraan).
- **Arketip dan dial**: `Archetypes` (id arketip dari `archetypes.json`), `Morality`, `Profanity`, `Piety`, `Voice`.
- **Pengetahuan**: `KnownInformation` dan `KnownSecrets` daftar `KnownFact` (`Id`, `Text` — seperti yang dibaca AI, `Category` — kategori informasi atau tingkat akses rahasia).
- **Memori**: `ConversationHistory` — sejarah percakapan yang disimpan persis seperti yang masuk ke prompt AI (garis, ucapan yang didengar, `[System: …]` dan `[Event: …]` catatan); `Memories` — halaman Buku Memori; `RecentEvents` — acara kampanye yang diperhatikan pahlawan game; `HeardWorldEventIds` — id dari peristiwa dunia yang telah mereka dengar.
- **Lain**: `IsSick`, `Diseases`, `LastConversationDay` (hari kampanye dari pidato terakhir, `-1` — tidak pernah).

`NpcRelations` **(API 2)**: `HeroId`, `Bonds` (daftar `NpcBond`), `With(id)` — ikatan dengan satu orang, `Mood` dan `MoodReason` (kesimpulannya singkat: `calm`, `grieving`, `mixed: proud and grieving`), `MoodCauses` (`Feeling`, `Reason`, `Lifts` — mengangkat suasana hati atau menimbangnya, `Strength` 1–3, `StartDay`, `Days`).

`NpcBond`: `WithId` (pemain adalah `main_hero`), `Trust` (0–1), `Interactions`, `LastTalkDay`, `ClaimedName` (nama yang diberikan orang ini), `Romance` (0–100), `LastRomanceDay`, `LastIntimateDay`.

`WorldEventInfo`: `Id`, `Type`, `Title`, `Description`, `Importance` (1–4), `CreatedDay`, `ExpiresDay`, `IsExpired`, `PlayerInvolved`, `KingdomIds`, `HeroIds`, `SettlementIds`, `Updates` (bagaimana peristiwa itu berkembang), `Statements` (pernyataan penguasa tentang hal itu).

---

## ✍️ Menulis data

Topik utama, kampanye berjalan.

**NPCs**

| Hubungi | Apa yang dilakukan |
|---|---|
| `Npcs.Initialize(modId, heroId)` **(API 7)** | Membuat data pahlawan game AI Influence (file mereka JSON) sekarang — dengan cara yang sama seperti mod sendiri ketika pahlawan permainan mendekati pemain (anggota klan, kelompok pasukan dan tentara terdekat): catatan pahlawan, informasi dan rahasia yang mereka ketahui, file yang disimpan. Setelah ini `Npcs.Get` mengembalikan pahlawan permainan, dan metode yang membutuhkan "data untuk pahlawan game" (`AddHistoryNote`, `AdjustTrust` dan lainnya) bekerja. Pahlawan permainan yang sudah memiliki data tinggal seperti itu. AI menulis teks karakter dalam pidato pertama, seperti biasa. `false` — tidak ada pahlawan permainan hidup seperti itu, atau itu adalah pemain. Benang utama. |
| `Npcs.AddHistoryNote(modId, heroId, text)` | Tergantung `[Event: text]` pada akhir sejarah pahlawan permainan. Pahlawan permainan akan mengingatnya dalam setiap pembicaraan selanjutnya. `false` ketika tidak ada data untuk pahlawan game belum. |
| `Npcs.AdjustTrust(modId, heroId, withId, delta)` **(API 2)** | Mengubah kepercayaan pahlawan permainan pada seseorang (hasil disimpan dalam 0–1; pemain adalah `main_hero`). Kembalikan nilai baru atau `null`. |
| `Npcs.AdjustRomance(modId, heroId, withId, delta)` **(API 2)** | Mengubah tingkat cinta pahlawan game terhadap seseorang (0–100). Kembalikan nilai baru atau `null`. |
| `Npcs.AddMood(modId, heroId, mood)` **(API 2)** | Memberikan pahlawan permainan penyebab suasana hati (`MoodDraft`: `Feeling` — satu atau dua kata dalam bahasa Inggris, `Reason`, `Lifts`, `Strength` 1–3, `Days` 0.25–30). Ini memudar dengan sendirinya setelah `Days` hari; pahlawan permainan menyimpan setidaknya lima penyebab, yang paling lemah pergi terlebih dahulu. |
| `Npcs.SetCharacterDescription(modId, heroId, text)` **(API 2)** | Deskripsi pahlawan game — bidang yang sama yang ditulis Editor Konten; AI membangun dan menjaga karakter di sekitarnya. Untuk karakter kanon dari setting Anda. Membuat data pahlawan game ketika belum ada. |
| `Npcs.GrantInformation(modId, heroId, infoId)` **(API 2)** | Pahlawan permainan belajar entri `world_info.json` dengan id. `false` ketika tidak ada entri seperti itu. |
| `Npcs.GrantSecret(modId, heroId, secretId)` **(API 2)** | Pahlawan game belajar rahasia dari `world_secrets.json` dengan id. |
| `Npcs.RegisterIdResolver(modId, oldId => newId)` **(API 2)** | Untuk mods yang mengganti nama atau menggantikan pahlawan: ketika model menamakan id yang tidak diketahui lagi oleh permainan, AI Influence meminta Anda untuk mendapatkan id saat ini (kembali `null` ketika Anda tidak mengetahuinya). Panggilan dari thread apapun: hanya cari di data Anda sendiri, cepat. |
| `Npcs.RequestMeeting(modId, heroId, reason)` **(API 2)** | Pahlawan permainan mencari pemain untuk alasan Anda: datang untuk berbicara ketika di dekatnya, jika tidak mengirim utusan seperti AI Influence NPC inisiatif sendiri. Alasan (bahasa Inggris) diceritakan kepada pahlawan permainan hanya dalam pembicaraan itu. `false` ketika pahlawan permainan tidak bisa (mati, tahanan, permintaan lain menunggu). (API 6) Overload `RequestMeeting(modId, heroId, reason, out MeetingRefusal refusal)` mengatakan mengapa: `None` (diambil), `NoHero` (tidak ada pahlawan game seperti itu, atau pemain), `Dead` `Prisoner`, `PlayerUnreachable` (pelakon adalah tahanan dan utusan pahlawan permainan ini sudah gagal menemukannya), `Busy` (pahlawan game lain — setiap — sudah dalam perjalanan ke pemain atau menunggu pembicaraan dibuka; itu lewat, tanyakan nanti), `NoReason` (alasan kosong). |
| `Npcs.HideDialogStats(modId, heroId, hidden = true)` **(API 6)** | Menyimpan (atau menunjukkan lagi, `hidden = false`) hubungan / kepercayaan / gauges cinta di sebelah nama pahlawan game ini di jendela percakapan — untuk mod yang menunjukkan panel sendiri untuk pahlawannya. Tersembunyi sementara setidaknya satu mod menyembunyikannya. Tidak tersimpan — Set ulang setelah dimuat. `Npcs.AreDialogStatsHidden(heroId)` mengatakan apakah itu tersembunyi sekarang. Setiap benang. |
| `Npcs.SendLetter(modId, heroId, text, delayHours)` **(API 2)** | Surat dengan teks Anda dari pahlawan game mencapai pemain setelah `delayHours` jam (0–240). Pahlawan permainan ingat menulisnya. |
| `Npcs.SetAllowsLetters(modId, heroId, allow)` **(API 3)** | Menghidupkan surat-surat pahlawan permainan ini sendiri ke pemain pada atau mati — kotak "Mengirim surat pemain" yang sama seperti di Editor Konten (`NpcKnowledge.AllowsLetters`). Tetap di tempat selamat. Pahlawan permainan mungkin mengubahnya dalam pidato kemudian ("tulislah padaku" / "henti menulis"). Pada berarti pahlawan permainan *bisa* menulis; seberapa sering sampai pada pengaturan inisiatif NPC (dan pahlawan game membutuhkan beberapa pembicaraan dengan pemain). Ini tidak menyentuh huruf yang sudah dalam perjalanan, menjawab huruf pemain, pahlawan dalam kelompok pasukan pemain atau tentara (mereka datang secara pribadi) atau `SendLetter`. Membuat data pahlawan game ketika belum ada. `false` ketika tidak ada pahlawan permainan seperti itu. Benang utama. |
| `Npcs.BlockLetters(modId, block)` **(API 3)** | Menghentikan semua NPCs dari menulis kepada pemain dengan sendirinya sementara mod Anda menjaga blok, apa pun yang dikatakan kotak masing-masing pahlawan permainan sendiri: misalnya saat pemain berada di laut atau di penjara Anda. Sebuah inisiatif yang sudah dalam perjalanan ke surat juga diturunkan. Pengecualian yang sama seperti `SetAllowsLetters`, dan `RequestMeeting` masih berlaku. Tidak tersimpan — Set ulang setelah dimuat jika Anda membutuhkannya. Beberapa mod dapat memblokir sekaligus: surat kembali ketika tidak ada yang melakukannya. `Npcs.LettersBlocked` mengatakan apakah ada yang memblokir sekarang. Setiap benang. |

Dunia

| Hubungi | Apa yang dilakukan |
|---|---|
| `World.PublishEvent(modId, draft)` | Menerbitkan sebuah acara dunia (`WorldEventDraft`: `Title`, `Description`, `Type`, `Importance` 1–4, `KingdomIds`, `HeroIds`, `SettlementIds`, `PlayerInvolved`). Ini masuk ke jurnal dan menyebar ke NPCs oleh pentingnya, persis seperti peristiwa yang ditulis mod itu sendiri. Kembalikan id; peristiwa ditambahkan di latar belakang, `Events.WorldEventAdded` menyala ketika berada di dalamnya. |
| `World.ReportLocalNews(modId, news)` **(API 2)** | Berita lokal: sesuatu yang terjadi di sebuah pemukiman (`LocalNewsDraft`: `Description`, `SettlementId`, `HeroId` — siapa yang terjadi) menyebar ke para pahlawan di dekatnya sebagai salah satu acara baru mereka, seperti turnamen dan pernikahan. Itu tidak masuk ke jurnal. |
| `World.SetDefaultData(modId, file, text)` **(API 2)** | Data dunia Anda sendiri untuk kampanye baru alih-alih Calradia built-in lihat di bawah ini. |

Aksi

| Hubungi | Apa yang dilakukan |
|---|---|
| `Actions.QueueForNextReply(modId, speakerId, command)` **(API 2)** | Tambahkan perintah ke jawaban berikutnya NPC ini, seolah-olah model telah menulisnya: `romance:flirt,target:main_hero` atau Anda sendiri `mod:bless,target:main_hero`. Ini melewati pemeriksaan yang sama dengan tindakan model. Tunggu hingga 10 menit, hingga 4 perintah per speaker. Setiap benang. `Actions.ClearQueued(modId, speakerId)` dibatalkan. |

### Mengambil kembali apa yang Anda tambahkan (API 2)

Semua add-on modul dapat menambahkan dapat diambil kembali. Untaian utama kecuali disebutkan.

| Tambahkan | Bawa kembali. |
|---|---|
| `Npcs.Initialize` **(API 7)** | Tidak diambil kembali: ini adalah data yang sama mod menciptakan untuk setiap pahlawan permainan di dekat pemain, dan mod tidak pernah menghapus itu juga. |
| `Npcs.AddHistoryNote` | `Npcs.RemoveHistoryNote(modId, heroId, text)` — menghapus `[Event: text]` baris dengan teks ini; pahlawan permainan lupa. Mengembalikan berapa banyak baris yang telah dihapus. Sejarah ditulis ulang. |
| `Npcs.AddMood` | `Npcs.RemoveMood(modId, heroId, feeling, reason = null)` — menghilangkan penyebab suasana hati dengan perasaan ini (dan alasan ini, ketika diberikan) sebelum mereka memudar sendiri. |
| `Npcs.SetCharacterDescription` | Panggilan yang sama dengan `null` atau senar kosong membersihkan deskripsi. |
| `Npcs.GrantInformation` / `Npcs.GrantSecret` | `Npcs.RevokeInformation(modId, heroId, infoId)` / `Npcs.RevokeSecret(modId, heroId, secretId)` — pahlawan permainan lupa entri atau rahasia. `false` padahal mereka tidak menyadarinya. |
| `Npcs.AdjustTrust` / `Npcs.AdjustRomance` | Panggilan yang sama dengan yang sebaliknya `delta`. |
| `Npcs.RequestMeeting` | `Npcs.CancelMeeting(modId, heroId)` — menarik kembali permintaan sementara menunggu. `false` setelah pembicaraan dimulai. |
| `Npcs.SendLetter` | `Npcs.CancelLetters(modId, heroId)` — menghentikan huruf modul add-on dari pahlawan game ini yang belum tiba; pahlawan permainan tidak lagi ingat menulis mereka. Mengembalikan berapa banyak yang dihentikan. |
| `Npcs.SetAllowsLetters` | Panggilan yang sama dengan nilai lama (baca dulu dengan `Npcs.Get(heroId).AllowsLetters`). |
| `Npcs.HideDialogStats` **(API 6)** | Telepon yang sama dengan `hidden = false`, atau `UnregisterAll`. |
| `Npcs.BlockLetters` | `Npcs.BlockLetters(modId, false)` atau `UnregisterAll(modId)`. |
| `Npcs.RegisterIdResolver` | Telepon yang sama dengan `null`. |
| `World.PublishEvent` | `World.RemoveEvent(modId, eventId)` — peristiwa itu meninggalkan jurnal, efek ekonominya berhenti, setiap NPC lupa. Berfungsi untuk setiap acara, bukan hanya Anda. Salah satu yang baru saja diterbitkan mungkin masih dalam perjalanan di — kemudian `false`. |
| `World.ReportLocalNews` | `World.RemoveLocalNews(modId, description)` — Berita dengan teks ini berhenti menyebar dan pahlawan yang mendengarnya lupa. Mengembalikan berapa banyak pahlawan yang lupa. |
| `World.SetDefaultData` | Panggilan yang sama dengan `null` atau senar kosong. File yang telah dibuat oleh kampanye tidak disentuh. |
| `Prompt.SetWorldRules` / `RegisterCharacterNotes` / `RegisterTurnContext` | Telepon yang sama dengan `null`. |
| `Actions.Register` | `Actions.Unregister(modId, name)`. |
| `Actions.QueueForNextReply` | `Actions.ClearQueued(modId, speakerId)` (segala benang). |
| `Diseases.StartOutbreak` / `Diseases.SpreadTo` | `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` — wabah ini berakhir sekarang, seolah-olah waktunya habis: ia berhenti menyebar dan karantina berakhir. Orang sakit tetap sakit sampai mereka sembuh; dengan `cureEveryone = true` pahlawan sembuh sekaligus dan pasukan pada pemeriksaan harian berikutnya. |
| `Diseases.InfectHero` | `Diseases.CureHero(modId, heroId, diseaseId = null)`. |
| `Diseases.InfectParty` | `Diseases.CureParty(modId, partyId, diseaseId = null)` — Pasukan sakit dan tahanan pulih pada pemeriksaan harian berikutnya, dengan cara biasa. |
| `Diseases.SetQuarantine(…, true)` | `Diseases.SetQuarantine(…, false)`. |
| `Hospitals.AddHerbs` **(API 4)** | `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` dengan jumlah yang sama. |
| `Hospitals.SetHospitalLevel` **(API 4)** | Panggilan yang sama dengan level lama (baca dulu: `Hospitals.GetMedicalLevel(…).HospitalLevel`). |
| `Diseases.StartTreatment` / `StartTroopTreatment` **(API 4)** | `Diseases.StopTreatment` / `StopTroopTreatment`. Herbal dan emas yang habis tidak dikembalikan: kembalikan mereka sendiri dengan `AddHerbs` dan emas pahlawan permainan jika Anda perlu. |
| `Diseases.GiveProtection` **(API 4)** | `Diseases.RemoveProtection(modId, heroId)`. |
| Langganan acara `+=` | `-=`. |
| Semuanya sekaligus. | `AIInfluenceApi.UnregisterAll(modId)` — menghapus aturan dunia, penyedia teks, tindakan, antrian, data dunia, ID resolver dan blok huruf (bukan langganan acara, dan bukan apa yang sudah ditulis ke dalam game). |

Baris dan tindakan dalam adegan (`Scene.*`) terjadi sekaligus — tidak ada apa-apa untuk membatalkan di sana.

### Data dunia untuk total konversi — `World.SetDefaultData` (API 2)

`WorldDataFile`: `World` (`world.txt`, deskripsi dunia, teks polos), `WorldInfo` (`world_info.json`), `WorldSecrets` (`world_secrets.json`), `Religions` (`religion.json`), `CulturalTraditions` (`cultural_traditions.json`), `Archetypes` (`archetypes.json`). Ini adalah file yang sama Editor Konten mengedit.

- Teks hanya digunakan ketika kampanye membuat file, jadi hubungi di `OnSubModuleLoad`. Sebuah kampanye yang sudah memiliki filenya menyimpannya; editan pemain sendiri tidak pernah tertulis.
- JSON harus memiliki bentuk yang sama dengan AI Influence sendiri (menggunakan file dari folder simpan kampanye apa pun sebagai sampel).
- Ketika beberapa mod memberikan file yang sama, teks dari mod yang ID datang pertama secara abjad menang. Log mengatakan teks siapa yang digunakan.

---

## 🧠 Instruksi AI dan tembolok

Penyedia (Player2, OpenRouter, DeepSeek...) melayani dari cache awal prompt AI yang sesuai dengan permintaan sebelumnya. Setiap perbedaan memecahkan cache dari titik itu sampai akhir. Itulah mengapa semua teks modul add-on berdiri di mana tidak menyentuh cache:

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

Prompts penduduk biasa dibangun dengan cara yang sama.

- Semuanya setelah batas (nota karakter, situasi giliran, tindakan) dapat berubah bagaimanapun dan seberapa sering Anda suka: bagian itu baru setiap giliran, tidak menyentuh cache.
- Aturan dunia adalah satu-satunya teks modul add-on di bagian cached. Ini adalah string, bukan fungsi: teks hanya berubah ketika Anda memanggil `SetWorldRules` dengan teks yang berbeda sendiri. Teks yang sama sekali tidak berubah. Tetapkan sekali (pada loading atau game start).
- Reply editing, kepercayaan, romansa, sejarah dan peristiwa terjadi setelah jawaban model atau di ekor; mereka tidak menyentuh cache.

Ketika tidak ada modul add-on yang mendaftarkan apa pun, prompt AI tidak berubah dengan satu karakter.

### 1. Peraturan dunia — `Prompt.SetWorldRules(modId, text)`

- Untuk setiap NPC: pahlawan dan penduduk, dalam dialog, dalam lingkaran, dalam surat dan dalam pembicaraan di luar layar. (API 2) AI yang menulis peristiwa dunia dan pernyataan penguasa juga mendapatkannya.
- Tidak ada batasan panjang, tetapi setiap NPC mendapatkan teks ini dalam setiap permintaan: tetaplah singkat. `null` atau kosong menghapusnya. Beberapa mod pergi dalam urutan alfabet untuk ID.

### 2. Fakta tentang karakter — `Prompt.RegisterCharacterNotes(modId, who => …)`

- Fungsi ini disebut setiap kali prompt AI dibangun untuk apa pun NPC. Kembali teks atau `null`.
- `PromptSubject` hanya identitas: `Id` (id hero game atau `scene_agent_N` untuk penduduk), `Name`, `IsHero`, `CharacterId`, `CultureId`, `IsFemale`, `IsChild`.
- (API 2) Ini berdiri setelah sejarah, sebelum situasi giliran: teks dapat menjadi apa pun dan berubah setiap giliran  (Di versi 1, catatan berada di bagian yang disimpan oleh pembicara.)
- Tidak ada batas panjang.

### 3. Situasi putaran ini — `Prompt.RegisterTurnContext(modId, turn => …)`

- Berdasarkan sejarah. Ubahlah seperti yang kau inginkan.
- `PromptTurn`: `Speaker` (seperti di atas), `Kind` (`Conversation` — dengan pemain, `Background` — NPCs dalam adegan tanpa pemain, `Remote` — off-screen di peta, `Letter` — huruf), `InScene`, `PlayerPresent`, `SettlementId`, `ParticipantHeroIds` (pemain adalah `main_hero`).
- Tidak ada batas panjang.

### 4. Tindakanmu — `Actions.Register(modId, new ModAction { … })`

- Karena tindakan modul add-on 7.1.0 adalah bidang `mod` dari bentuk putaran `deeds`, setelah sejarah: menunjukkan dan menyembunyikan tindakan (`IsAvailable`) tidak menyentuh cache. Bidang muncul hanya ketika setidaknya satu tindakan ditawarkan untuk ini NPC putaran ini; masing-masing dicetak pada garis sendiri dengan Anda `Description`.
- Dialokasikan di jendela dialog dan dalam lingkaran adegan (dengan dan tanpa pemain) — kepada pahlawan dan penduduk. Tidak dalam surat atau pembicaraan di luar layar: tidak ada yang akan membawa mereka keluar di sana.
- Model memilih tindakan dalam daftar `deeds.mod` sebagai `mod:<Name>` dengan parameter terpisah koma: `"deeds": {"mod": ["mod:cast_fire,target:lord_1_1"]}`. Nama cocok persis (tidak sensitif terhadap kasus); semuanya setelah koma pertama mencapai `Execute` seperti yang ditulis.
- `Name` — 2–40 karakter: huruf Latin kecil, digit, `_`. Nama dibagi oleh semua mod: nama yang diambil oleh mod lain tidak akan terdaftar.
- `Usage` — cara menulis parameter (`target:<hero_id>`). `Description` — dalam bahasa Inggris, apa yang dilakukan dan kapan cocok.
- `Execute(call)` berjalan di benang utama ketika garis dikirimkan. `ModActionCall`: `Action`, `Raw`, `Parameters` (tombol huruf rendah), `Get("target")`, `Line` (garis itu sendiri).
- Model dapat membuat kesalahan Periksa parameter di `Execute`. Aksi `mod:` yang tidak terdaftar dihapus dan dicatat.

### 5. Mengedit tindakan jawaban — `Events.ReplyReceived` (API 2)

Jawaban model telah tiba dan tindakan-tindakannya belum dibaca. Pengendali mendapatkan `NpcReply` dan dapat mengubah daftar `Commands`: tambahkan tindakan, hapus satu (veto), perbaiki id lama. Daftar kemudian melewati cek biasa AI Influence sehingga tindakan yang tidak diizinkan masih dihapus.

- Dihubungi sekali per jawaban, untuk setiap jenis pembicaraan: jendela dialog, lingkaran, surat, NPC-ke-NPC pembicaraan.
- Bukan thread utama (yang menerima jawaban). Hanya membaca data Anda sendiri dan mengedit daftar; jangan memanggil permainan. Cepatlah.
- `NpcReply`: `SpeakerId`, `SpeakerName`, `SpeakerIsHero`, `AddressedId`, `Text` (hanya untuk dibaca), `Commands`. Bantuan: `Has("accept_marriage")`, `Remove("accept_marriage")`, `ReplaceId("old_id", "new_id")`, `NpcReply.VerbOf(command)`.
- Hingga 16 perintah dari panjang apapun; yang kosong dibuang. Setiap suntingan dicatat dengan `[MOD_API]`.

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

### Mengapa tidak di tempat lain

- Dimulai dari prompt AI, Misi, JSON format, aturan bersama. Ini adalah karakter pertama untuk setiap NPC: setiap perubahan mengatur ulang cache dari seluruh prompt AI untuk semua orang. Itulah mengapa aturan dunia berdiri di akhir bagian bersama.
- Bagian pembicara sendiri (paspor, briefing, pengetahuan). Itulah mengapa catatan karakter berdiri setelah sejarah.
- Di dalam riwayat percakapan. Riwayat tumbuh di ujungnya dan dibaca dari cache dalam potongan-potongan; memasukkan di dalam akan mengubah jendela. Menulis ke sejarah hanya sebagai tambahan (`AddHistoryNote`).
- Bidang `response` dan deskripsi bidang jawaban. Itu adalah bagian yang dibagikan di cache, dan mengubah format jawaban akan memecahkan parsing sendiri AI Influence.
- Permintaan layanan (pilihan pembicara berikutnya, ringkasan memori). Cache kecil dan format jawaban yang ketat; modul add-on tidak memiliki alasan untuk ada.

---

## 🎬 Adegan, misi dan percakapan langsung (API 2)

`AIInfluenceApi.Scene` bekerja dalam adegan langsung (kota, kastil, desa, pembicaraan peta). Hanya benang utama. Identitas orang: id hero game atau `scene_agent_N`. Setiap panggilan kembali `false` ketika tidak dapat dilakukan (tidak ada adegan, orang itu tidak ada di sini, pertarungan dimulai).

| Hubungi | Apa yang dilakukan |
|---|---|
| `Scene.ApproachPlayer(modId, personId, situation)` | Orang berjalan ke pemain dan berbicara terlebih dahulu tentang `situation` — apa yang mereka datang untuk, mengatakan kepada mereka sebagai alasan mereka sendiri (Inggris)). |
| `Scene.StartNpcTalk(modId, personId, otherId, purpose)` | Orang itu pergi ke yang lain dan mereka berbicara tentang `purpose`; pemain mungkin mendengar. |
| `Scene.SubmitPlayerLine(modId, text)` | Mengatakan baris untuk pemain dalam lingkaran pemain (misalnya dari input suara). |
| `Scene.SubmitPlayerAct(modId, act)` | Tindakan yang terlihat dari pemain tanpa kata-kata dalam lingkaran pemain: `bows deeply`, `winks at her`. |

---

## 🦠 Penyakit (API 2)

`AIInfluenceApi.Diseases` adalah sistem penyakit mod: wabah di pemukiman, pahlawan dan tentara yang sakit, karantina. Hanya benang utama. Ketika pemain memiliki sistem penyakit off (`Features.Diseases == false`), membaca kembali daftar kosong dan menulis kembali `false`/`null`. Semuanya mengikuti aturan mod sendiri: kekebalan, pengobatan, penyebaran, kematian karena keparahan 3+ (mungkin dari 80% kemajuan, pasti pada 100%), efek abadi setelah keparahan 4–5. Rumah sakit, herbal, kursus dan kekuatan efek: lihat "Rumah sakit, herba dan pengobatan (API 4)".

Membaca

| Hubungi | Apa yang dikembalikan |
|---|---|
| `Diseases.GetActive()` | Semua penyakit aktif: wabah dan wabah musiman (`DiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity` 1–5, `SettlementId` (`null` untuk musiman), `SpreadRate`, `DurationDays`, `DaysLeft`, `Quarantined`). |
| `Diseases.Get(diseaseId)` | Satu penyakit, atau `null` jika tidak diketahui atau sudah hilang. |
| `Diseases.GetHeroDiseases(heroId)` | Apa yang membuat pahlawan game sakit sekarang (`HeroDiseaseInfo`: `DiseaseId`, `Name`, `Severity`, `Progress` 0–100, `Treated`, `InfectedDay`). |
| `Diseases.GetPartyDiseases(partyId)` | Pasukan sakit dan tahanan dari kelompok pasukan (`PartyDiseaseInfo`: `InfectedTroops`, `Progress`, `Prisoners`). |
| `Diseases.IsQuarantined(settlementId)` | Apakah pemukiman tersebut dikarantina (karena penyakit atau atas perintah). |

Menulis

| Hubungi | Apa yang dilakukan |
|---|---|
| `Diseases.StartOutbreak(modId, new DiseaseDraft { … })` | Sebuah wabah baru di sebuah pemukiman; dari sana menyebar ke orang, kelompok pasukan dan tempat-tempat terdekat seperti yang lain. Kebutuhan `Name`, `Description`, `SettlementId`; sisanya adalah opsional: `Type`, `Severity`, `DurationDays`, `SpreadRate`, sanksi (`PhysicalSkillPenalty`, `CombatDamageModifier`, `CombatDefenseModifier`, `CombatSpeedModifier`, `MapSpeedModifier`, `MoraleModifier`), `DeathChance`. Nilai-nilai ditempelkan ke batas MCM pemain. Kembalikan identitas penyakit. Sebuah wabah bukanlah berita sendiri: jika orang harus tahu, hubungi `World.ReportLocalNews` atau `World.PublishEvent`. |
| `Diseases.SpreadTo(modId, diseaseId, settlementId)` | Membawa penyakit ke tempat tinggal lain (penyebaran baru, lebih pendek dari penyakit yang sama, seperti ketika sebuah karawan membawanya). `null` ketika tempat itu sudah memiliki penyakit. |
| `Diseases.InfectHero(modId, heroId, diseaseId)` | Menginfeksi pahlawan permainan. `false` untuk anak, pahlawan permainan yang sudah memilikinya, pulih dari itu sebelumnya atau kebal |
| `Diseases.InfectParty(modId, partyId, diseaseId, count)` | Infeksi hingga `count` pasukan sehat dari kelompok pasukan. |
| `Diseases.CureParty(modId, partyId, diseaseId = null)` | Pasukan sakit dan tahanan dari kelompok pasukan pulih pada pemeriksaan harian berikutnya. |
| `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` | Wabah ini berakhir sekarang, seolah-olah waktunya telah habis; dengan `cureEveryone` orang sakit juga sembuh. |
| `Diseases.ChangeProgress(modId, heroId, diseaseId, delta)` | Pindah penyakit pahlawan permainan kemajuan: membantu negatif, positif memburuk. Pada 0 pahlawan permainan pulih pada pemeriksaan harian berikutnya; dari 80 penyakit tingkat keparahan 3+ dapat membunuh, pada 100 itu melakukannya. `diseaseId = null` — semua penyakit mereka. Mengembalikan kemajuan baru. |
| `Diseases.CureHero(modId, heroId, diseaseId = null)` | Penyembuhan segera, sebagai pemulihan alami: kekebalan terhadap penyakit itu, efek jangka panjang dari keparahan 4–5 tinggal. |
| `Diseases.SetQuarantine(modId, settlementId, quarantined, days = 0)` | Mengkarantina suatu permukiman atau mengangkatnya, siapa pun yang memilikinya (seperti perintah seorang penguasa). `days = 0` — sampai diangkat. |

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

## 🏥 Rumah sakit, herbal dan pengobatan (API 4)

`AIInfluenceApi.Hospitals` dan panggilan baru `AIInfluenceApi.Diseases` mencakup obat mod sejak AI Influence 7.0.5. Hanya benang utama. Dengan sistem penyakit mati, membaca kosong dan menulis kembali `false`/`null`. Bendera fitur: `Features.Hospitals`.

Cara kerjanya:
- Setiap kota memiliki bangunan "Hospital" dan setiap kastil memiliki "Infirmary", tingkat 1–3. Pemain dan AI membangunnya. Dalam permainan baru setiap ibu kota kerajaan dimulai dengan rumah sakit tingkat 3.
- Perawatan di rumah sakit adalah pengobatan dengan ramuan umum, x1.0 di mana-mana (sejak 7.1 tidak lagi tergantung pada tingkat rumah sakit atau modal). Tidak ada herbal biasa, tidak ada perawatan rumah sakit. Hanya ramuan yang dibeli untuk kursus sembuh lebih baik: langka x1.3, berharga x1.6, luar biasa x2.0, legendaris x2.5.
- Tingkat rumah sakit menentukan dokter (Medicine 30/80/140, seorang penyembuh desa 30; Infrastruktur Bersih gubernur dan Tempat Tinggal Baik pasien mengangkatnya satu langkah, hingga 200) dan berapa banyak dan ramuan apa yang dibuatnya. Ibu kota menghasilkan 25% lebih banyak ramuan dan satu-satunya membuat yang legendaris (dengan rumah sakit tingkat 3).
- Apa yang disembuhkan. Perawatan di rumah sakit menyembuhkan tingkat keparahan 1–3. Keparahan 4 membutuhkan ramuan langka atau lebih kuat, Keparahan 5 hanya luar biasa atau legendaris. Jalur yang lebih lemah hanya menahan penyakit.
- Harga perawatan rumah sakit mengikuti kemakmuran tempat dibandingkan dengan yang lain dari jenisnya (x 0.7–1.6; desa membayar 80% dari kota) dan stok ramuan biasa.
- Herbal. Rumah sakit membuat herbal setiap hari menjadi stok. Desa-desa mendapatkan ramuan umum, langka dan berharga dari kota mereka: semua desa kota bersama-sama menyimpan 20% dari stok saat ini, dibagi sama. Saham rusak 5% sehari; penduduk kota dan desa menggunakannya.
- Sebuah kursus pahlawan permainan atau perlindungan membutuhkan 1 bundel; pasukan mengambil 0,2 bundel per tentara sakit. Stok adalah pecahan: herbal mengobati sementara menutupi kursus (0.9 bundel: empat tentara, bukan pahlawan permainan).
- Siapa yang membayar. AI mengobati setiap penyakit dan tidak ada yang diobati secara gratis: seorang pahlawan permainan membayar (kepada seorang tuan dibantu oleh pemimpin klan), sebuah karavan dari dompetnya sendiri, penduduk desa melalui kepala desa mereka, patroli melalui pemilik pemukiman mereka.
- **Identifikasi herbal**: `herb_common`, `herb_rare`, `herb_valuable`, `herb_exceptional`, `herb_legendary`.

Membaca

| Hubungi | Kembali |
|---|---|
| `Hospitals.GetMedicalLevel(settlementId)` | `MedicalLevelInfo`: `MedicalLevel` (selalu 1 sejak 7,1: sejauh mana perawatan rumah sakit mencapai), `HospitalLevel` 1–3 (0 untuk sebuah desa), `HospitalBuildingId`, `IsCapital`, `DoctorMedicine` (dokter, gubernur perk dihitung), `CareQuality` (selalu 1,0 sejak 7,1), `CareShortOfHerbs` (di bawah 0,2 ramuan umum: tidak ada perawatan rumah sakit di sini). |
| `Hospitals.GetHerbs()` | Lima ramuan (`HerbInfo`): `Id`, `Name`, `Strength` 1–5, `TreatmentQuality`, `CuresUpToLevel` 1–3 (kekuatan mana kursus dengan ramuan ini menyembuhkan: 2 — keparahan 4, 3 — wabah), `ImmunityBonus`, `ProtectionDays`, harga dasar, `MadeFromHospitalLevel`. |
| `Hospitals.GetHerbStock(settlementId)` | Saham sebuah kota, kastil atau desa (`HerbStockInfo`): `Stock` dalam bundel, `DailyIncome`, `Normal` (harga adalah x1 di sana: 10 hari produksi untuk sebuah kota atau kastil; untuk sebuah desa bagian dari 20% dari saham kotanya), `Limit`, `PriceFactor` (x0,8–x1,75), `ProtectionPrice`. |
| `Diseases.GetProtection(heroId)` | Ramuan yang melindungi pahlawan permainan sekarang (`ProtectionInfo`: `HerbId`, `ImmunityBonus`, `DaysLeft`) atau `null`. |
| `Diseases.GetHeroEffects(heroId)` | Apa yang semua penyakit pahlawan game mengambil sekarang, bersama-sama (`DiseaseEffectsInfo`: kerusakan, baju besi, kecepatan pertempuran, akurasi, multiplier kecepatan peta, moral, keterampilan fisik). Setiap penyakit sangat kuat seperti kemajuan yang membuatnya (setengah pada 0%, penuh pada 100%); efek jangka panjang dari penyakit berat termasuk. |

Data yang ada mendapatkan lapangan baru:
- `DiseaseInfo.RequiredMedicalLevel` dan `DiseaseInfo.Effects` (kekuatan penuh);
- pada `HeroDiseaseInfo` dan `PartyDiseaseInfo`:
  - `RequiredMedicalLevel`;
  - `EffectStrength` 0.5–1;
  - `Course`: `none`, `curing`, `holding` (hanya menahan penyakit) atau `aftercare`;
  - `CourseDaysLeft`, `CourseHerbId`;
- pada kelompok pasukan, juga `Treated`.

Menulis

| Hubungi | Apa yang dilakukan |
|---|---|
| `Hospitals.AddHerbs(modId, settlementId, herbId, bundles)` | membawa ramuan ke suatu tempat (karavan, pencarian herbalist), hingga 10000 sekaligus, di atas batas produksi jika Anda mau. Mengembalikan saham baru. |
| `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` | Mengambil ramuan (pencurian, kebakaran, rekivisi), tidak pernah di bawah nol. |
| `Hospitals.SetHospitalLevel(modId, settlementId, level)` | Menetapkan Hospital atau Infirmary level 1–3, seolah-olah telah dibangun atau rusak. Tempat-tempat konstruksi tetap. `false` Untuk sebuah desa. |
| `Diseases.StartTreatment(modId, heroId, diseaseId, settlementId, herbId = null, payerId = null)` | Memulai kursus untuk satu penyakit dari pahlawan permainan di suatu tempat, seperti rumah sakit akan. `herbId = null` — pengobatan rumah sakit (herbal umum, x1.0), lain-lain herbal dari stoknya; kursus mengambil bundel herbalnya (`false` ketika tidak ada). `payerId` membayar harga biasa (`false` jika kurang emas), `null` gratis. Herbal terlalu lemah untuk penyakit hanya memegangnya. `false` saat kursus atau perawatan pasca-nya berjalan. |
| `Diseases.StartTroopTreatment(modId, partyId, diseaseId, settlementId, herbId = null, payerId = null, prisoners = false)` | Hal yang sama untuk pasukan yang sakit dari kelompok pasukan (atau tahanan): satu kursus untuk gelombang penyakit yang paling buruk yang tidak diobati (gelombang menjaga kemajuan mereka sendiri dan tidak bergabung), 0,2 bundel per tentara yang sakit; `false` ketika stok tidak mencakup seluruh gelombang. |
| `Diseases.StopTreatment(modId, heroId, diseaseId = null)` / `StopTroopTreatment(modId, partyId, diseaseId = null, prisoners = false)` | Mengakhiri kursus dan perawatan setelah sekarang (apa pun, tidak hanya Anda). Tidak ada yang dikembalikan. |
| `Diseases.GiveProtection(modId, heroId, herbId, days = 0)` | Melindungi pahlawan permainan dengan ramuan, bebas dan bukan dari stok (hadiah, minuman mod Anda): bonus kekebalan untuk `days` (0 = istilah ramuan sendiri, maksimum 365). Mengganti perlindungan lama. |
| `Diseases.RemoveProtection(modId, heroId)` | Menghilangkan perlindungan herbal. |

```csharp
// A herbalist's caravan brings rare herbs to Pravend
AIInfluenceApi.Hospitals.AddHerbs("my_mod", "town_V1", "herb_rare", 20);

// A lord with a plague is treated with the legendary herb at his own cost, if the place has it
var plague = AIInfluenceApi.Diseases.GetHeroDiseases("lord_1_1").FirstOrDefault(d => d.Severity >= 5);
if (plague != null)
    AIInfluenceApi.Diseases.StartTreatment("my_mod", "lord_1_1", plague.DiseaseId, "town_V1", "herb_legendary", payerId: "lord_1_1");
```

---

## ⚔️ Pertempuran dan komando pasukan (API 6)

Dalam pertempuran lapangan (dan dalam pertempuran bersenjata di dalam pemukiman) para penguasa memerintahkan pasukan mereka melalui AI — pengaturan "Battle Tactics AI". `AIInfluenceApi.Battle` memungkinkan modul add-on membaca lapangan, mendengarkan perintah, memberikan perintahnya sendiri dan mengajar komandan perintah baru.

Semua di sini hanya bekerja dalam pertempuran seperti itu dan hanya pada benang utama. Di luar itu membaca return `null` atau daftar kosong dan menulis return `false`. Apakah pemain memiliki sistem di: `AIInfluenceApi.Features.BattleTactics`.

Sebuah formasi memiliki satu nama di mana-mana: `T<team index>F<slot>`, misalnya `T1F2`. Itu tetap sama sepanjang pertempuran. Objek permainan: `Mission.Current.Teams.First(t => t.TeamIndex == info.TeamIndex).GetFormation((FormationClass)info.FormationIndex)`.

### Membaca

| Hubungi | Memberi |
|---|---|
| `Battle.Get()` | `BattleInfo`: waktu, tim, masing-masing dengan komandan dan formasi |
| `Battle.GetFormation("T1F2")` | Satu formasi |
| `Battle.GetCommanders()` | Siapa yang memerintah melalui AI sekarang, formasi apa, rencananya terakhir |
| `Battle.IsActive` | Apakah pertempuran dengan komando AI sedang berlangsung |

`BattleFormationInfo`: `Kind` (per infanteri, pemanah...), `Men`, `Lost`, `LostLastMinute`, `Morale`, `Tier`, `X`/`Y`, `Bowshot`, `Movement` (charge, advance, move, hold, fall_back, follow, retreat), `MoveX`/`MoveY`, `TargetId`, `Arrangement`, `CustomOrder`, `HoldingFire`, `Dismounted`, `Combat` (idle, melee, under_ranged, fighting, fleeing), `CaptainId`, `NearestEnemyId`, `NearestEnemyDistance`, `Word` (peraturan kapten tetap dalam kata-kata).

`Control` — yang memutuskan untuk formasi sekarang: `player`, `ai_commander` (Tuhan tuan rumah melalui AI), `ai_captain` (kaptennya sendiri melalui AI), `native` (AI pertempuran permainan), `mod` (dijaga oleh perintah modul add-on).

### Perintah

```csharp
// Cavalry T1F3 charges the enemy archers T0F2; for 60 seconds its own commander leaves the order alone.
bool ok = AIInfluenceApi.Battle.GiveOrder("my.mod",
    new BattleOrder { Formation = "T1F3", Movement = "charge", Target = "T0F2" },
    out string refusal, holdSeconds: 60);

// Give the formation back to its commander (or to the game's battle AI when it has none).
AIInfluenceApi.Battle.ReleaseFormation("my.mod", "T1F3");
```

Kata-kata yang digunakan oleh komandan AI adalah: `Movement` `charge` `advance`, `move` (perlu `X` dan `Y`), `hold`, `fall_back`, `follow`, `retreat`, `auto` (kembali ke AI pertempuran permainan); `Arrangement` — `line`, `shield_wall`, `loose`, `circle`, `square`, `skein`, `column`, `scatter`; `Form` — `deep`, `wide`, `wider`; `Firing` — `fire_at_will`, `hold_fire`; `Mount` — `mount`, `dismount`. Hanya apa yang ditetapkan berubah.

- Setiap formasi dari tim bisa diperintahkan.
- `holdSeconds` masalah untuk formasi yang memiliki komandan AI sendiri atau kapten: dia meninggalkan perintah sendirian untuk waktu yang lama. Sebuah formasi tanpa satu menjaga urutan sampai Anda melepaskan itu.
- Ketika perintah tidak dilakukan, `GiveOrder` mengembalikan `false` dan `refusal` mengatakan mengapa (titik di luar lapangan, tidak ada jalan melalui, formasi sudah melakukan itu, veto modul add-on lain).

| Hubungi | Apakah | Bawa kembali dengan |
|---|---|---|
| `GiveOrder(modId, order, out refusal, holdSeconds)` | Perintah untuk sebuah formasi | `ReleaseFormation` |
| `TellCaptain(modId, formationId, text, from)` | Perintah tetap dalam kata-kata: kapten melakukannya sendiri sampai yang berikutnya. Butuh formasi dengan kapten yang berpikir | `ClearWord` |
| `SubmitPlayerCommand(modId, text)` | Perintah berbicara atas nama pemain, seperti Alt+B | — |
| `RequestDecision(modId, heroId, reason)` | Komandan memutuskan sekarang bukan di gilirannya; `reason` itulah yang diberitahu ("pengukuhan telah tiba") | — |
| `Shout(modId, heroId, text)` | Pahlawan permainan di lapangan menjerit kata-kata ini: log pesan, teks di atas kepala dan suara mengikuti aturan pendengaran yang sama | — |

### Apa yang dikatakan para komandan

| Hubungi | Ke mana ia pergi | Hapus dengan |
|---|---|---|
| `SetRules(modId, text)` | Aturan pertempuran untuk semua komandan AI (dalam bahasa Inggris, tidak ada batas panjang), setelah file aturan pemain sendiri | `SetRules(modId, null)` |
| `SetCommanderNote(modId, heroId, text)` | Nota untuk satu komandan atau kapten, yang ditampilkan pada setiap putusan (tidak ada batasan panjang) | `SetCommanderNote(modId, heroId, null)` |

Aturan duduk di bagian tetap dari perintah AI komandan: ubah mereka jarang, setiap perubahan membuat komandan membacanya kembali. Catatan duduk di bagian yang berubah dan tidak memecahkan apa-apa.

### Siapa yang memerintah?

| Hubungi | Apakah | Undo dengan |
|---|---|---|
| `SetTeamAiCommand(modId, teamIndex, false)` | Mematikan perintah AI untuk tim: pertempuran game AI memimpin formasi, tidak ada permintaan | panggilan yang sama dengan `true` |
| `SetHeroAiCommand(modId, heroId, false)` | Sama untuk satu pahlawan permainan, komandan atau kapten | panggilan yang sama dengan `true` |
| `SetCommander(modId, teamIndex, heroId)` | Nama komandan tim (pahlawan permainan hidup di lapangan dalam tim itu) | `SetCommander(modId, teamIndex, null)` |

Semua ini berlangsung sampai pertempuran berakhir. Komando pemain sendiri tidak bisa diambil.

### Perintahmu sendiri

Modul add-on dapat mengajarkan komandan order baru, manoeuvre, bentuk formasi atau apa pun. Perintah terdaftar di sebelah yang dibangun-in, seorang komandan AI memilihnya sendiri ketika ia melihat cocok, dan kode Anda melakukan itu. Pemain juga bisa menggunakannya ketika dia memerintahkan dengan kata-kata.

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

| `Kind` | Bagaimana AI menulisnya | Untuk |
|---|---|---|
| `Movement` | `"movement": "feigned_retreat"` | Cara untuk bergerak atau bertarung; menggantikan urutan gerakan saat ini |
| `Arrangement` | `"arrangement": "tortoise"` | Bentuk formasi |
| `Extra` | `"special": "war_cry"` | Apa pun yang lain, di samping lapangan biasa |

- Nama: huruf kecil, digit dan `_`, 2 sampai 40 karakter, berbeda dari urutan built-in dan urutan modul tambahan lainnya.
- `Description` diperlukan: model belajar apa yang dilakukan pesanan dan kapan sesuai dari itu saja. Tuliskan dalam bahasa Inggris, satu atau dua kalimat.
- `Execute` menerima `FormationId`, `TeamIndex`, `FormationIndex`, `CommanderId`, `Argument`, dan `TargetId` dan `X`/`Y` ketika komandan memberikannya.
- Kembali `true` ketika pasukan mengambil perintah. Untuk menolak, kembali `false` dan mengisi `Refusal`: seorang komandan AI diberitahu alasan dan memutuskan lagi.
- Kau memindahkan pasukan sendiri. Jika manuver membutuhkan waktu, mengemudi dari Anda sendiri `MissionBehavior`; sementara perintah `Movement` sedang berjalan, laporan lapangan komandan menunjukkan formasi sebagai melakukan "penarikan palsu" dan `BattleFormationInfo.CustomOrder` memegang namanya. Perintah gerakan berikutnya membersihkannya.
- Hapus perintah: `UnregisterOrder(modId, name)`.

### Acara pertempuran

Tanda tangan dengan `AIInfluenceApi.Battle.<Event> += ...`. Semua tiba di benang utama.

| Acara | Ketika |
|---|---|
| `Started` / `Ended` | Pertempuran dengan komando AI dimulai / berakhir |
| `OrderChecking` | Perintah akan dilakukan (komandan AI, pemain yang berbicara atau modul tambahan). `Cancel = true` menghentikannya; komandan diberitahu `CancelReason` |
| `OrderGiven` | Perintah dilakukan; `Order` hanya berisi apa yang benar-benar berubah |
| `ShoutChecking` | Seorang komandan akan berteriak: `Text` mungkin diganti, `Cancel = true` membuatnya diam |
| `CommanderShouted` | Seorang komandan berteriak; `PlayerNear` — apakah pemain mendengar |
| `CommanderChanged` | Komandan sebuah tim berubah |
| `WordGiven` | Kapten diberi perintah tetap dalam kata-kata (oleh pemain, komandan AI atau modul tambahan) |
| `PlayerCommanded` | Pemain memberikan perintah dengan kata-kata (sebelum AI mengubahnya menjadi perintah) |

```csharp
// The king forbade retreat: nobody leaves the field.
AIInfluenceApi.Battle.OrderChecking += info =>
{
    if (info.Order.Movement == "retreat") { info.Cancel = true; info.CancelReason = "the king forbade retreat"; }
};
```

## 👶 Kelahiran dan garis keturunan (API 6)

Bagian `AIInfluenceApi.Family` Hanya benang utama; pemain adalah `main_hero` di ids.

Bagaimana AI Influence memperlakukannya. Data game adalah apa yang orang tahu. Kebenaran dipisahkan dan diceritakan kepada ibu sendirian.

- Anak wanita yang sudah menikah oleh pria lain. Suaminya ditulis sebagai ayah, anak itu tinggal di klan mereka. Hanya ibu yang tahu ayah sejati.
- Seorang wanita lajang (yang memiliki klan) Anak tidak memiliki ayah dalam data permainan dan tinggal di klan ibu. Seorang ayah muncul ketika dia diberi nama: dengan kata ibu dan persetujuan pria, dengan memberinya anak, atau dengan menikahi ibu.
- Yang bisa jadi ayahnya. Mod menyimpan jurnal keintiman. Seorang pria yang berhubungan seks dengan wanita di dalam `ConceptionWindowDays` konsepsi mendengar kelahiran sebagai seseorang yang dekat dengannya dan tahu anak mungkin miliknya. Hanya pria seperti itu (atau ayah sebenarnya) yang akan dinamai dengan NPC secara mandiri.
- Seorang anak mati dalam permainan hanya sebagai lahir mati: tidak ada pahlawan permainan. Ayah kelahiran tersebut juga dapat disebutkan, sementara catatannya hidup (21 hari).

### Membaca

| Hubungi | Kembali |
|---|---|
| `Family.GetParentage(childId)` | `ParentageInfo`: `MotherId`, `FatherId` (bapak orang tahu; `null` — tidak ada yang dinamai), `RealFatherId` (bapak hanya diketahui ibu, ketika berbeda), `MaybeFatherIds` (siapa yang bisa dinamai), `ClanId`, `IsAlive`, `IsMinor` |
| `Family.GetRecentBirths()` | Kelahiran 21 hari terakhir dan berita "ada ayah yang dinamai" (`IsNaming`), terbaru pertama: `BirthInfo` dengan `MotherId`, `FatherId`, `RealFatherId`, `MaybeFatherIds`, `ChildIds`, `Stillborn`, `DaysAgo`, `SettlementId` |
| `Family.GetChildrenWithoutFather(motherId)` | Anak-anak hidup dari ibu ini tanpa ayah bernama di depan orang |
| `Family.GetIntimacies(womanId)` | Jurnal "siapa yang tidur dengan wanita ini dan kapan" (`IntimacyRecord`: `ManId`, `DaysAgo`); disimpan selama sekitar jangka waktu kehamilan |
| `Family.ConceptionWindowDays` | Berapa hari dari kehamilan seorang pria mungkin berpikir bahwa bayi adalah miliknya (3 dengan kehamilan 36 hari yang biasa) |

### Menulis

| Hubungi | Apa yang dilakukan | Mengambilnya kembali |
|---|---|---|
| `Family.NoteIntimacy(modId, womanId, manId, daysAgo = 0)` | Menulis keintiman ke dalam jurnal: untuk modul add-on dengan keintiman sendiri (antara dua NPCs, misalnya). Tidak memulai kehamilan | `Family.ForgetIntimacy(modId, womanId, manId)` — Mengembalikan berapa banyak entri yang telah dihapus |
| `Family.NameFather(modId, childId, manId)` | Menamakan seorang pria sebagai ayah di depan orang: dia ditulis sebagai ayah dalam permainan, anak tetap di tempat tinggalnya. Modul tambahan dapat menamakan setiap orang dewasa yang hidup; jika dia bukan ayah yang sebenarnya, yang sebenarnya tinggal dengan ibu. `false` Ketika seorang ayah sudah diberi nama | `Family.UnnameFather(modId, childId)` |
| `Family.UnnameFather(modId, childId)` | Ayahnya tidak diketahui lagi oleh orang-orang; orang yang ditulis tetap sebagai ayah sejati, dikenal oleh ibu. `false` untuk anak dari suami ibu | `Family.NameFather` |
| `Family.SetRealFather(modId, childId, manId)` | Set ayah hanya diketahui ibu. Tidak mengubah apa yang orang tahu | Telepon yang sama dengan `null` |
| `Family.AddMaybeFather(modId, childId, manId)` | Menambahkan seorang pria kepada mereka yang mungkin disebut ayah dari anak tanpa satu | `Family.RemoveMaybeFather(modId, childId, manId)` |
| `Family.HandOver(modId, childId, toParentId)` | Memindahkan anak di bawah umur ke klan orang tua lainnya dengan aturan yang sama seperti dalam pembicaraan: mereka adalah ibu dan ayahnya, tidak menikah satu sama lain, anak tinggal di klan pemberi. Seorang ayah yang belum diberi nama diberi nama oleh ini. | Berikan ke arah lain. |

### Acara-acara

Tanda tangan dengan `AIInfluenceApi.Family.Events.<Event> += ...`.

| Acara | Ketika |
|---|---|
| `PaternityDeciding` (`BirthDecision`) | Permainan baru saja melahirkan anak (atau kelahiran mati) dan mod belum mengubah apa-apa. `Handling` memegang apa yang akan dilakukan mod: `Vanilla`, `HusbandAsFather` atau `MotherAlone`. Set `Vanilla` untuk menjaga ayah dan klan seperti yang ditentukan permainan. Kabar kelahiran tercatat baik cara |
| `ChildBorn` (`BirthInfo`) | Sebuah kelahiran tercatat: siapa orang menganggap sebagai ayah, siapa dia sebenarnya, siapa yang mungkin berpikir anak |
| `FatherNamed` (`FatherNamedInfo`) | Seorang ayah diberi nama di depan orang. `By`: `Word` (kata ibu dan persetujuan pria), `HandOver`, `Marriage`, `Mod`. Untuk anak yang lahir mati `ChildId` adalah `null` dan `Stillborn` adalah `true` |
| `ChildHandedOver` (`ChildHandOverInfo`) | Anak pindah ke orang tuanya yang lain: `FromId`, `ToId`, `FatherNamed` |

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

## 🌍 Tindakan AI dalam dunia permainan (API 8)

Bagian `AIInfluenceApi.Embodiment`. Hanya benang utama; pemain adalah `main_hero` di ids.

> Versi awal. Sistem ini baru (AI Influence 8.0) dan akan berubah. Baca nama kemampuan dan bidangnya melalui `Embodiment.GetCapabilities()` agar tidak perlu menuliskannya secara tetap di dalam kode.

Cara kerjanya di AI Influence. Teks pencarian, peristiwa dunia atau pernyataan penguasa dibaca oleh permintaan AI yang terpisah yang memutuskan apa yang muncul dalam permainan. Hasilnya adalah skenario bertahap — satu catatan untuk satu teks:

- Manusia (`Beings`) — siapa dan apa yang dibahas dalam teks. Baik yang nyata dari permainan (pahlawan permainan, klan, kerajaan, pemukiman, tempat bersembunyi, kelompok pasukan) atau yang dibuat dari deskripsi: kelompok pasukan di peta, sesuatu dalam adegan, seseorang, penduduk yang ditandai dari adegan.
- Tindakan (`Runs`, lapisan `does`) — apa yang dilakukan makhluk: bepergian, patroli, membawa barang, mengumpulkan tentara.
- Jam tangan (`Runs`, lapisan `watch`) — apa yang harus diperhatikan permainan: sekelompok pasukan yang hancur, sesuatu yang diambil, barang dijual, seorang tahanan bebas. Sebuah jam yang menjadi kenyataan adalah "langkah telah dilakukan".
- Fakta (`Facts`) — apa yang sudah terjadi, baris yang ditulis oleh kode. Peristiwa dan pernyataan kemudian ditulis dari mereka, dan karakter berbicara dari mereka.

Sebuah skenario yang disusun hidup sementara sesuatu di dalamnya sedang berlangsung, kemudian berakhir: tuan-tuan sejati kembali ke bisnis mereka sendiri, membuat kelompok pasukan bergabung dengan garnisun, hal-hal diambil dari adegan. Fakta tetap tercatat.

Apa yang sistem tidak pernah lakukan dan juga skenario yang dijadwalkan Anda tidak lakukan: tidak menyatakan perang atau perdamaian, tidak mengubah kemakmuran, makanan atau loyalitas pemukiman, dan tidak memutuskan hasil pertempuran, tawanan atau kematian. Hasil hanya datang dari permainan.

Apakah sistem ini aktif: `Features.WorldActions` (peristiwa dunia, pernyataan dan skenario tahap modul tambahan) dan `Features.AdvancedQuests` (kues).

### Membaca

| Hubungi | Kembali |
|---|---|
| `Embodiment.GetActive()` | skenario yang sedang berlangsung atau berakhir, tertua pertama`StagingInfo` |
| `Embodiment.GetAll()` | Seluruh catatan, juga selesai: fakta mereka disimpan |
| `Embodiment.Get(stagingId)` | Satu skenario bertahap dengan id (`stage_12`), selesai atau tidak |
| `Embodiment.GetBySource(source)` | Skenario tahap aktif dari satu sumber: `quest:<quest id>`, `event:<event id>`, Anda `mod:<modId>:<key>`. Satu sumber mungkin memiliki beberapa: sebuah quest dibaca lagi pada setiap pembaruannya |
| `Embodiment.GetOwn(modId, key = null)` | Skenario tahap aktif dari modul add-on Anda; dengan kunci only those under it |
| `Embodiment.GetFor(gameId)` | Skenario yang dijadwalkan aktif di mana pahlawan permainan, kelompok pasukan, pemukiman, klan atau kerajaan ini mengambil bagian |
| `Embodiment.IsCreatedParty(partyId)` | Kelompok pasukan ini dibuat oleh skenario yang dijadwalkan dan masih tentang bisnisnya |
| `Embodiment.IsLedParty(partyId)` | Kelompok pasukan (kuasa tuan nyata atau yang dibuat) dipimpin oleh skenario yang dijadwalkan saat ini: perintahnya bukan miliknya sendiri. Tinggalkan AI sendiri, atau membatalkan skenario yang dijadwalkan terlebih dahulu |
| `Embodiment.GetCapabilities()` | Semua yang dapat dijalankan mesin (`does`) dan perhatikan (`watch`), dengan bidang dan makna |
| `Embodiment.SourceOf(modId, key = null)` | Sumber skenario yang disusun Anda: `mod:<modId>` atau `mod:<modId>:<key>` |

`StagingInfo`: `Id`, `Source`, `SourceKind` (`quest`, `event`, `statement`, `mod`), `SourceId` (id pencarian atau acara; kunci modul tambahan), `ModId`, `Key`, `AuthorId`, `What`, `Words` (teks itu sendiri), `Beings`, `Runs`, `Facts`, `CreatedDay`, `Closing`, `Done`, `Description` (scenario yang dipentaskan dalam satu baris bahasa Inggris — cara peristiwa, pernyataan dan karakter diceritakan tentang hal itu). Ini adalah snapshot: itu tidak berubah setelah Anda mendapatkannya.

`StagedBeingInfo`: `Ref` (nama pendek di dalam skenario yang dijadwalkan), `Kind` (`StagedBeingKinds`), `GameId` (id dalam permainan; koma-pisah untuk klan dengan beberapa kelompok pasukan; `null` untuk sesuatu dan untuk penduduk), `Created` (dibuat oleh skenario dijadwal, atau nyata), `Name`, `Count`, `SettlementId` dan `Inside` (di mana sesuatu terletak atau penduduk berdiri), `GoodsItemId` (item permainan sesuatu menjadi di tangan pemain), `Gone`.

`StagedRunInfo`: `Layer` (`does` / `watch`), `Name` (kemampuan), `Who` (suatu makhluk `Ref`), `Label` (label jam tangan), `State` (`waiting`, `running`, `done`, `failed`), `FailReason`, `Fields` (lapangan entri sebagai teks), `Target` dan `Progress` (jam tangan: berapa banyak unit yang menunggu dan berapa banyak yang dilakukan — potongan sesuatu, koin, pria; 1 untuk jam tangan biasa).

### Menolak dan membatalkan

| Hubungi | Apa yang dilakukan |
|---|---|
| `Embodiment.Events.Checking` (`StagingCheck`) | Sebuah skenario yang ditingkat akan diterima mod atau modul add-on; belum ada yang dibuat. `check.Refuse("reason")` menghentikannya semua: pencarian, peristiwa atau pernyataan tetap kata-kata sederhana |
| `Embodiment.Cancel(modId, stagingId)` | Menghapuskan skenario yang dijadwalkan: tindakan berhenti, tuan-tuan kembali ke bisnis mereka sendiri, membuat kelompok pasukan berjalan pulang, hal-hal dihapus. Fakta tercatat tetap. Percubaan atau acara yang skenario yang Anda membatalkan berjalan sebagai teks biasa |
| `Embodiment.CancelOwn(modId, key = null)` | Mengeringkan skenario yang disusun dari modul add-on Anda; mengembalikan berapa banyak |

### Skenario Anda sendiri yang disusun

Dua cara masuk. Keduanya bekerja sementara pengaturan "AI Acts in the World" aktif; jika dimatikan nanti, skenario yang dijadwalkan berakhir seperti yang lain.

Siap dibuat, tidak ada AI — `Embodiment.Stage(modId, draft)`. Anda menyebut siapa yang ada, apa yang mereka lakukan dan apa yang harus diperhatikan. Mesin memeriksa draf dengan cara memeriksa skenario yang dijadwalkan oleh AI: menemukan apa yang nyata, membuat sisanya, dan menjatuhkan apa yang tidak dapat dijalankan, dengan alasan. Kembali `StagingResult`: `Id` dan `Accepted`, `Problems` (apa yang dihilangkan dan mengapa; skenario yang di atas panggung dapat diterima sebagian), `Pending` (draft memiliki orang baru, yang karakter AI menulis pertama — hasilnya datang sebagai `Accepted` atau `NotStaged`).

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

Peraturan draf:

- `Real` adalah makhluk nyata dari permainan; tidak perlu apa-apa lagi maka. Tanpa `Real` mesin membuatnya: `party`, `thing`, `person`, `resident`. Peradaban, klan dan kerajaan tidak bisa dibuat.
- Kata-kata dalam `Looks`, `Goods`, `Carries` adalah bahasa Inggris sederhana: mesin mencari mereka di katalog permainan sendiri (pasukan, model sesuatu, barang). Pertama kata yang paling jelas.
- Kelompok pasukan dari satu pihak yang memiliki tuan sendiri (`Of` adalah id klan) dilakukan oleh tuan bebas sejati; kelompok pasukan baru hanya diangkat ketika tidak ada.
- Hal yang disebut sebagai ukuran barang (`Goods`) menjadi item permainan di tangan pemain. Objek nyata digunakan ketika adegan sudah memiliki satu.
- `Commands = true` (needs `AuthorId`): penulis memberikan perintah kepada rakyatnya sendiri, seperti seorang penguasa dalam sebuah pernyataan. Hanya orang-orangnya yang bisa dipindahkan.
- Nama kemampuan dan bidang berasal dari `GetCapabilities()`. Bidang yang memberi nama makhluk mengambil `Ref` draf yang sama atau id asli. Setiap akta juga dapat membawa `days` (itu berakhir setelah waktu yang lama) dan `until` (etiket jam: itu berakhir ketika itu menjadi kenyataan). `whom` mengambil `caravans`, `villagers`, `bandits`, `lords`, `main_hero`, clan atau kingdom id, atau a `Ref`.
- Acara dunia, pernyataan dan mereka yang mengambil bagian tahu skenario yang dijadwalkan Anda: mereka membaca `What`, `Words` dan fakta.

Dari teks, melalui AI — `Embodiment.StageText(modId, key, text, authorId = null, what = null, commands = false, knownIds = null)`. Teks dalam bahasa apa pun berjalan dengan cara yang sama seperti acara dunia: AI memutuskan apa yang muncul dalam permainan. Biaya satu permintaan pendek (dua ketika teks memiliki nama yang tidak ada di `knownIds`). `true` — teks diambil; bagaimana berakhirnya datang sebagai `Accepted` atau `NotStaged` dengan sumber Anda.

```csharp
AIInfluenceApi.Embodiment.StageText("my_mod", "rumour_17",
    "They say a gang has turned up near Savent and robs the grain carts.",
    what: "A rumour spread by the mod My Mod", knownIds: new[] { "village_V3_2" });
```

Fakta Anda sendiri — `Embodiment.AddFact(modId, stagingId, text)`: satu baris tentang apa yang benar-benar terjadi. Karakter kemudian berbicara dari fakta dan peristiwa ditulis dari mereka, jadi jangan menempatkan rencana atau tebakan di sana. Bawa kembali dengan `Embodiment.RemoveFact(modId, stagingId, text)`.

| Ditambahkan | Bagaimana untuk mengambilnya kembali |
|---|---|
| `Embodiment.Stage`, `Embodiment.StageText` | `Embodiment.Cancel(modId, stagingId)` atau `Embodiment.CancelOwn(modId, key)` |
| `Embodiment.AddFact` | `Embodiment.RemoveFact(modId, stagingId, text)` |

### Acara-acara

Langganan: `AIInfluenceApi.Embodiment.Events.<Event> += ...`.

| Acara | Ketika |
|---|---|
| `Checking` (`StagingCheck`) | Sebelum skenario bertahap diterima; itu dapat ditolak (lihat di atas). `Staging.Id` masih `null`, identitas makhluk yang akan dibuat belum diketahui |
| `Accepted` (`StagingInfo`) | Sebuah skenario yang disusun diterima: makhluk-makhluknya ada, tindakan-tindakannya berbaris, jam-jamnya diatur |
| `NotStaged` (`StagingRefusal`) | Sebuah teks dibaca dan tidak ada yang keluar dari itu: tidak ada yang bisa disusun, mesin menjatuhkan semuanya, modul add-on menolaknya, atau permintaan AI gagal. `Reasons` berbahasa Inggris (mungkin kosong) |
| `FactRecorded` (`StagingFactInfo`) | Sebuah fakta tercatat: sesuatu yang benar-benar terjadi dalam permainan |
| `RunEnded` (`StagingRunEvent`) | Sebuah entri berakhir: sebuah jam telah menjadi kenyataan atau suatu tindakan telah dilakukan (`done`), atau gagal (`failed`, alasannya adalah dalam `FailReason`). Entri yang dipotong pendek pada akhir skenario yang ditata tidak dilaporkan satu per satu — `Closed` datang sebagai gantinya |
| `Closed` (`StagingInfo`) | Sebuah skenario yang dijadwalkan mulai berakhir: dengan sendirinya, dengan akhir pencarian atau peristiwa, oleh pengaturan, atau melalui `Cancel` |
| `Noticed` (`WorldNotice`) | Permainan melaporkan sesuatu — apakah atau tidak skenario ditata untuk itu |

`WorldNotice` adalah aliran sendiri laporan game jam bekerja dari, dikumpulkan di satu tempat: `Kind` (`WorldNoticeKinds`), `HeroId`, `PartyId`, `SettlementId`, `ItemId`, `Amount`, `What`, `Text`.

| `Kind` | Apa yang terjadi? |
|---|---|
| `sold`, `bought` | Pemain menjual atau membeli barang di pasar penyelesaian (`ItemId`, `Amount`, `SettlementId`) |
| `given`, `received` | Pemain memberikan atau menerima emas (`ItemId` = `null`) atau barang: pahlawan permainan, kelompok pasukan, penyelesaian, penduduk |
| `prisoners_handed`, `recruited` | Pemain menyerahkan tawanan atau pria direkrut di sebuah pemukiman (`Amount`) |
| `tournament_won`, `entered` | Pemain memenangkan turnamen; memasuki penyelesaian |
| `captured`, `freed`, `died` | Seorang pahlawan permainan ditangkap, bebas lagi (bagaimana — di `Text`), meninggal |
| `built`, `cleared` | Sebuah bangunan selesai di sebuah kota`What`; tempat bersembunyi para penjahat telah dibersihkan |
| `talked`, `settled` | Pemain berbicara dengan penduduk yang ditandai untuk suatu masalah; seseorang melakukan apa yang diminta oleh masalah dari mereka |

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

## 🔔 Peristiwa

Pengendali berjalan pada benang utama (kecuali `ReplyReceived` dan `DiplomacyChecking`, lihat di bawah ini). Kecualian dalam satu handler tidak mempengaruhi yang lain atau mod (itu tercatat, pertama 3 kali).

| Acara | Ketika |
|---|---|
| `Events.NpcSpoke` (`NpcLine`) | Sebuah NPC baris disampaikan: jendela dialog atau lingkaran adegan (termasuk NPCs berbicara di antara mereka). |
| `Events.PlayerSpoke` (`PlayerLine`) | Pemain mengatakan sesuatu kepada NPCs di jendela atau dalam lingkaran. |
| `Events.WorldEventAdded` (`WorldEventInfo`) | Sebuah acara dunia ditambahkan (oleh mod atau modul add-on). |
| `Events.ReplyReceived` (`NpcReply`) **(API 2)** | Jawaban model telah tiba, tindakan-tindakannya belum dibaca; daftar perintah dapat diedit. Bukan benang utama. |
| `Events.NpcLineApplied` (`NpcLine`) **(API 2)** | Efek dari garis diterapkan: hubungan, transfer, keputusan, terintegrasi dan tindakan modul tambahan. |
| `Events.IntimacyHappened` (`IntimacyInfo`) **(API 2)** | Interaksi intim pemain dengan NPC terjadi; konsepsi sudah ditentukan (romans tertulis). Dua NPCs bersama-sama mengangkat tidak ada menulis sendiri ke jurnal dengan `Family.NoteIntimacy`. Di jendela dialog muncul setelah tindakan modul add-on baris dan sebelum `NpcLineApplied`. |
| `Events.MarriageHappened` (`MarriageInfo`) **(API 2)** | AI Influence menikah dengan dua pahlawan. |
| `Events.RequestStarted` / `Events.RequestFinished` (`AiRequestInfo`) **(API 2)** | Sebuah permintaan teks ke AI dikirim / berakhir: garis-garis pembicaraan, peristiwa dunia, pernyataan, surat, putusan dan sisanya. |
| `Events.HeroDied` (`DeathInfo`) **(API 2)** | Seorang pahlawan permainan meninggal. |
| `Events.BecameHero` (`PromotionInfo`) **(API 2)** | Penduduk atau tentara menjadi pahlawan permainan: ID mereka berubah dari `scene_agent_N` menjadi ID pahlawan game. |
| `Events.StatementMade` (`KingdomStatementInfo`) **(API 2)** | Seorang penguasa membuat pernyataan publik. |
| `Events.DiplomacyChecking` (`DiplomacyActionInfo`) **(API 2)** | AI penguasa akan mengambil tindakan diplomatik; diatur `Cancel = true` untuk menghentikannya. **Mungkin bukan thread utama**: memutuskan dari data Anda sendiri. |
| `Events.DiplomacyTaken` (`DiplomacyActionInfo`) **(API 2)** | AI penguasa mengambil tindakan diplomatik. |
| `Events.LawsChanged` (`LawChangeInfo`) **(API 2)** | AI penguasa mengubah hukum kerajaan. |
| `Events.LetterDelivered` (`LetterInfo`) **(API 2)** | Sebuah surat dari NPC mencapai pemain. |
| `Events.DiseaseAppeared` (`DiseaseInfo`) **(API 2)** | Penyakit muncul; `Origin`: `event` (penembakan dari peristiwa dunia), `seasonal`, `spread` (dibawa ke tempat baru), `mod`. |
| `Events.HeroFellIll` / `Events.HeroRecovered` (`HeroDiseaseChange`) **(API 2)** | Seorang pahlawan permainan jatuh sakit / pulih. Kematian akibat penyakit datang sebagai `HeroDied` dengan `Kind = "Disease"`. |
| `Events.QuarantineChanged` (`QuarantineInfo`) **(API 2)** | Sebuah karantina ditetapkan, diangkat atau berakhir (`Quarantined`, `EndDay`). |
| `Events.HerbsBought` (`HerbPurchaseInfo`) **(API 4)** | Seseorang membeli ramuan: pemain atau pahlawan game AI, seorang tuan, seorang terkenal atau kepala desa (`ByAi`), untuk perlindungan atau kursus (`Purpose`: `protection`/`treatment`), di mana, mana, berapa banyak bundel (dibulatkan untuk pasukan) dan berapa banyak, siapa yang dirawat (`PatientId`). Sebuah karawan yang membayar dari dompetnya tidak mengangkatnya: tidak ada pahlawan permainan. |
| `Events.TreatmentStarted` (`TreatmentStartInfo`) **(API 4)** | Sebuah kursus dimulai: seorang pahlawan permainan atau pasukan / tahanan kelompok pasukan, di mana, perawatan atau ramuan, penyembuhan atau hanya memegang (`HoldsOnly`), hari, harga, siapa yang memulai (`Origin`: `player`, `ai`, `mod`). |
| `Events.HospitalLevelChanged` (`HospitalLevelInfo`) **(API 4)** | Sebuah Rumah Sakit atau Infirmary mengubah tingkatnya: dibangun, rusak dalam pengepungan, diatur oleh mod. |
| `Events.HerbsRanOut` (`HerbShortageInfo`) **(API 4)** | Sebuah tempat menghabiskan ramuan: kurang dari 0,2 bundel tersisa, bahkan tidak satu tentara kursus. Untuk herbal umum (`Strength` 1) tidak ada perawatan rumah sakit di sana sampai yang baru datang. |

`NpcLine`: `SpeakerId` (id game hero; untuk penduduk — `scene_agent_N`), `SpeakerName`, `SpeakerIsHero`, `Text`, `AddressedId`, `ListenerHeroIds`, `Place` (`DialogueWindow` / `SceneCircle`), `PlayerPresent`, `SettlementId`, `Actions` (tindakan baris yang diterima sebagai perintah, misalnya `attack:main_hero`, `mod:` termasuk).

`PlayerLine`: `Text`, `AddressedId`, `ListenerHeroIds`, `Place`, `SettlementId`.

`IntimacyInfo`: `NpcId`, `PartnerId` (penjudi adalah `main_hero`), `Conceived` (apakah kehamilan dimulai), `MotherId`, `FatherId` (`null` untuk pasangan sesama jenis), `SettlementId` (di mana pemain berada; `null` di peta), (API 6) `Id` (setiap interaksi tersendiri, juga dua dari satu pasangan pada satu hari; sama dalam setiap handler), `Day` (waktu kampanye dalam hari, dengan pecahan).

`MarriageInfo`: `FirstId`, `SecondId`, `PlayerInvolved`.

`AiRequestInfo`: `Id` (sama di awal dan di akhir), `Kind` (`dialogue` — garis pembicaraan, jika tidak nama tugas: `dynamic_event_generation`, `npc_letter_response`, `settlement_verdict`...; `raw` — tanpa nama), `Subject` (untuk `dialogue`: nama pembicara), `Success`, `Seconds`, `ReplyText` (jawaban mentah model; hanya dalam `RequestFinished` dan hanya pada keberhasilan). Permintaan AI itu sendiri tidak pernah diberikan. Gambar, video dan permintaan suara tidak termasuk.

`DeathInfo`: `HeroId`, `Kind` (`OldAge`, `Childbirth`, `Disease`, `Battle`, `Execution`, `Murder`, `Roleplay`...), `KillerId` (penyembeli seperti yang diketahui orang; pembunuh tersembunyi tidak terungkap), `SettlementId`, `WasRuler`, `CampaignDay`.

`PromotionInfo`: `OldId`, `HeroId`, `Name`, `SettlementId`.

`DiplomacyActionInfo`: `Action` (`DeclareWar`, `ProposePeace`, `AcceptPeace`, `ProposeAlliance`, `DemandTribute`, `ExpelClan`, `GrantFief`…), `KingdomId`, `TargetKingdomId`, `TargetClanId`, `SettlementId`, `Reason`, `Cancel`.

`LawChangeInfo`: `KingdomId`, `Changes` (`Kind`, `LawId`, `Name`). `LetterInfo`: `FromId`, `Text`.

Urutan peristiwa untuk satu baris. `RequestStarted` → `RequestFinished` → `ReplyReceived` → `NpcSpoke` → `NpcLineApplied`. Di jendela dialog `NpcSpoke` muncul sebelum efek baris dan `NpcLineApplied` setelah mereka. Pernikahan atau perkelahian yang dimulai ketika jendela ditutup terjadi kemudian juga: untuk pernikahan ada `MarriageHappened`. Dalam lingkaran `NpcSpoke` dan `NpcLineApplied` datang satu demi satu, kedua setelah efek.

"Menunggu jawaban" timer: mulai `RequestStarted`, berhenti `RequestFinished` dengan yang sama `Id`.

---

## ⚠️ Aturan

- **`modId` — 1–60 Chars**: huruf Latin, digit, `_ . -`. Sama dalam setiap panggilan dari mod Anda. `AIInfluenceApi.UnregisterAll(modId)` menghapus semua yang Anda miliki (aturan, fungsi, tindakan, antrian, data dunia, ID resolver, blok huruf) kecuali langganan acara.
- Anda dapat mendaftar kapan saja, termasuk di `OnSubModuleLoad` — sebelum kampanye. Telepon data (`Npcs`, `World`, `Scene`) membutuhkan kampanye berjalan. Pendaftaran tetap berlaku untuk seluruh sesi permainan; mendaftarkan nama yang sama kembali menggantikan yang lama.
- Acara adalah C# `event`s biasa. Langganan sekali (misalnya di `OnSubModuleLoad`). Dengan `+=` di `OnSessionLaunched` pengendali berjalan dua kali setelah beban kampanye kedua; `UnregisterAll` tidak menghapus langganan.
- **Aksi ditawarkan dalam dua jenis pembicaraan**: `Conversation` (pemain mengambil bagian) dan `Background` (NPCs berbicara di antara mereka sendiri dalam adegan, pemain tidak dekat). Aksi tentang pemain memeriksa `turn.PlayerPresent` di `IsAvailable`. Surat dan pembicaraan jarak jauh tidak mendapatkan tindakan; catatan dan mengubah konteks pergi ke semua jenis (lihat `turn.Kind`).
- Jangan masukkan `AIInfluence.Modding.dll` ke folder mod Anda — referensi saja (`Private = false`). Sebuah salinan yang dimuat kedua memiliki penyimpanan kosongnya sendiri: tidak ada yang mencapai prompt AI, tanpa kesalahan.
- Fungsi AI prompt (`RegisterCharacterNotes`, `RegisterTurnContext`, `IsAvailable`) dan id resolver dapat dihentikan dari thread utama. Baca saja, cepat, tidak ada perubahan permainan. Pengecualian di dalamnya hanya meninggalkan teks dan dicatat.
- Tuliskan teks prompt AI dalam bahasa Inggris, seperti sisa prompt AI AI Influence: AI menjawab dalam bahasa game itu sendiri.
- Putus garis dihiasi ke `\n`. Teks cepat AI (aturan dunia, catatan karakter, konteks giliran, aturan pertempuran dan catatan) tidak pernah dipotong, dan juga tidak ada bidang pendek (deskripsi, alasan, berita lokal dan sejenisnya): tidak ada panjang teks yang dibatasi di mana pun. Tetap singkat — teks panjang menghabiskan waktu dan uang pemain.
- Dalam log mod (`logs/mod_log.txt`) semua yang berkaitan API ditandai `[MOD_API]`.

---

## 🧪 Pemeriksaan dalam permainan

1. Mendaftarkan pemerintahan dunia dan memulai kampanye.
2. Tanyakan kepada siapa pun NPC tentang apa yang dikatakan aturan — mereka harus tahu itu sebagai bagian dari dunia.
3. Langganan `Events.NpcSpoke` dan menunjukkan `line.Text` dengan `InformationManager.DisplayMessage` — pesan akan muncul dengan setiap baris.

---

## 📜 Riwayat perubahan API

Yang terbaru dulu. Angka dalam kurung adalah `AIInfluenceApi.Version`.

API 9 · Acara siklus hidup dan kemajuan Quest, kontrol peserta, pemeriksaan gerakan, kargo dan versi runtime.

**AI Influence 8.0.1 (API 8)**
- "AI Acts in the World" bagian `AIInfluenceApi.Embodiment` (versi awal): membaca skenario, peristiwa (`Accepted`, `NotStaged`, `FactRecorded`, `RunEnded`, `Closed`), laporan game sebagai satu aliran (`Noticed`), menolak (`Checking`) dan membatalkan (`Cancel`), skenario yang dijadwalkan sendiri dari draf siap (`Stage`) atau dari teks melalui AI (`StageText`), fakta Anda sendiri.
- `Features.WorldActions`, `Features.AdvancedQuests`.

**AI Influence 7.1.4 (API 7)**
- API versi tidak berubah. Semua batas panjang teks dalam API hilang. Cap 300 karakter per perintah (`Actions.QueueForNextReply` dan daftar perintah akhir jawaban setelah `ReplyReceived`): sebelumnya, perintah panjang (misalnya, dengan panjang `reason`) diam-diam dibuang utuh. Catatan sejarah, deskripsi pahlawan permainan, surat, alasan pertemuan, suasana hati, berita dan peristiwa lokal, penyakit, garis pemain dan tindakan dalam adegan, kata-kata kepada kapten dan alasan pertempuran, deskripsi tindakan dan urutan tidak lagi dipotong. `Actions.Register` tidak lagi melemparkan pada panjang `Description`/`Usage`, atau `World.SetDefaultData` pada data lebih dari 200000 chars. Nama dan format `modId` tidak berubah.

**AI Influence 7.1.3 (API 7)**
- `Npcs.Initialize(modId, heroId)` — membuat data pahlawan permainan AI Influence setiap kali modul add-on membutuhkannya, tanpa menunggu pahlawan game mendekati pemain.

**AI Influence 7.1.2 (API 6)**
- Versi API tidak berubah (masih `6`): tidak ada anggota baru, hanya perilaku yang ada berubah.
- Batas panjang pada teks prompt AI modul add-on hilang: `Prompt.SetWorldRules` (ada 3000 chars), `Prompt.RegisterCharacterNotes` dan `Prompt.RegisterTurnContext` (ada 1500), `Battle.SetRules` (ada 3000) dan `Battle.SetCommanderNote` (ada 1500). Teksnya tidak lagi dipotong. Setiap NPC mendapatkan aturan dunia dalam setiap permintaan, jadi teks panjang menghabiskan waktu dan uang bagi pemain: tetaplah singkat.
- Batas pada bidang pendek (deskripsi, alasan, berita lokal, deskripsi pahlawan game, huruf dan sejenisnya) tidak berubah.

**AI Influence 7.1.1 (API 6)**
- Pertempuran: komando pasukan, bagian `AIInfluenceApi.Battle`.
- Kelahiran dan keturunan.
- `Npcs.RequestMeeting` dengan alasan penolakan (`MeetingRefusal`), `Npcs.HideDialogStats`.
- `IntimacyInfo`: `Id` dan `Day`.

**AI Influence 7.1.0 (API 5)**
- `NpcBond.Escalation` dimusnahkan: mod tidak memiliki eskalasi lagi.
- Model memilih tindakan modul tambahan di bidang `mod` dari formulir `deeds`.

**AI Influence 7.0.5 (API 4)**
- Rumah sakit, herbal dan perawatan: `Hospitals`, kursus dan perlindungan di `Diseases`.
- Acara `HerbsBought`, `TreatmentStarted`, `HospitalLevelChanged`, `HerbsRanOut`.

**AI Influence 7.0.3 (API 3)**
- Surat: `Npcs.SetAllowsLetters`, `Npcs.BlockLetters`, `NpcKnowledge.AllowsLetters`.

**API 2**
- Semuanya ditandai (API 2) dalam teks: hubungan dan suasana hati, menulis kepercayaan, romansa dan deskripsi pahlawan permainan, pertemuan dan surat dari pahlawan game, acara dunia dan berita lokal, data dunia untuk konversi, adegan, penyakit, mengedit tindakan jawaban, sebagian besar acara.
- Catatan karakter dipindahkan setelah sejarah percakapan: mereka tidak lagi menyentuh cache.

**API 1 (AI Influence 7.0)**
- Versi pertama: membaca NPC dan data dunia, aturan dunia, catatan karakter, konteks belok, tindakan sendiri, peristiwa garis.


## Tanda tangan dan tipe data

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
