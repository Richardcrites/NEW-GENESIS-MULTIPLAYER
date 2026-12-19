# 🧩 AI Influence · API 9

[Русский](MODDING_API.md) · [English](MODDING_API_EN.md) · [简体中文](MODDING_API_ZH.md) · [Deutsch](MODDING_API_DE.md) · [Français](MODDING_API_FR.md) · [Italiano](MODDING_API_IT.md) · [Español](MODDING_API_ES.md) · [Português do Brasil](MODDING_API_PT.md) · [日本語](MODDING_API_JA.md) · [한국어](MODDING_API_KO.md) · [Türkçe](MODDING_API_TR.md) · [Polski](MODDING_API_PL.md) · [Українська](MODDING_API_UK.md) · [Nederlands](MODDING_API_NL.md) · [العربية](MODDING_API_AR.md) · [हिन्दी](MODDING_API_HI.md) · [Bahasa Indonesia](MODDING_API_ID.md) · [Tiếng Việt](MODDING_API_VI.md) · [ไทย](MODDING_API_TH.md) · [繁體中文](MODDING_API_ZH_TW.md)


API AI Influence udostępnia innym modom osobowość, wspomnienia, relacje i wiedzę postaci, a także wydarzenia i dialogi. Dodatek może przekazać zasady świata, informacje o postaciach, kontekst i działania, zmienić działania w odpowiedzi oraz dać postaci powód do rozmowy z graczem lub napisania listu. Tekst trafia w miejsce, które pozwala zachować pamięć podręczną dostawcy.

Backendy (Player2, OpenRouter, itp.), klucze i samych instrukcji nie są częścią API.

---

## 📦 Instalacja

1. Referencja `Modules/AIInfluence/bin/Win64_Shipping_Client/AIInfluence.Modding.dll` w projekcie. Nie musisz kopiować DLL do mod: AI Influence ładuje go.
2. W swoim modzie `SubModule.xml`:

```xml
<DependedModules>
  <DependedModule Id="AIInfluence" />
</DependedModules>
```

3. Przestrzeni nazw `AIInfluence.Modding`, punkt wejścia klasy statycznej `AIInfluenceApi`.

`AIInfluence.Modding.dll` nie jest zamęczony i nie zawiera referencji do gry: można go otworzyć w dowolnym dekompilerze i zbudować przeciwko niemu bez Bannerlord. `AIInfluence.dll` samodzielnie chroniony — nie odnosi się do niego bezpośrednio ani nie nazywa jego typów poprzez odzwierciedlenie: nazwy zmieniają się z budowy do budowy.

Wersja umowy: `AIInfluenceApi.Version` (obecnie `9`). Nowi członkowie są tylko dodani. Wyjątkiem jest 7.1.0 (API 5): `NpcBond.Escalation` został usunięty (mod nie ma już eskalacji), a model wybiera działania modułu dodatkowego w polu `mod` formularza `deeds` (patrz punkt 4). Wszystko nowe w wersji 2 jest oznaczone poniżej (API 2), w wersji 3 (AI Influence 7.0.3) (API 3), w wersji 4 (AI Influence 7.0.5) (API 4).

---

## API 9 · Zadania, ruch na scenie i konwoje

Po załadowaniu kampanii zadzwoń na API w trybie gry. Odesłanie DLL wysyłane z AI Influence. W przypadku celów budowy API 9, sprawdź `AIInfluenceApi.RuntimeVersion` i `IsReady`. Jeśli obsługujesz starsze instalacje, sprawdź `typeof(AIInfluenceApi).GetNestedType("Quests") != null` przed wprowadzeniem odrębnej metody odnoszącej się API do 9 typów. Kompilator zawiera stałą `Version`.

### AIInfluenceApi.Quests

API działa z aktywnymi AI Influence misjami, w tym tworzonymi przez inne mody. Zapisz ID zwrócone przez `CreateQuest`. Właściwy `modId` identyfikuje dzwoniącego i nie przyznaje wyłącznej własności poszukiwania. Użyj 1–60 liter ASCII, cyfr, kropek, podkreśleń lub podszywek. Nieważne identyfikatory rzucają `ArgumentException`.

| Zadzwoń . | Zachowanie |
|---|---|
| `CreateQuest(modId, draft)` | Wymaga `Features.AdvancedQuests`, żywego NPC dawcy, tytułu i opisu. Wybór docelowy i identyfikator uzupełniający muszą określać żywe osoby NPCs. Nagroda 0–50000. Cele mają unikalne etykiety i pozytywne cele. Zwraca ID lub null. |
| `GetActiveQuests()`, `GetQuest(id)` | Zdjęcie aktywnych misji lub pojedynczy zdjęcie. Puste listy lub nulne, gdy nie są dostępne. Zdjęcie zawiera opis i liczniki, nie cały dziennik. |
| `UpdateQuest(modId, id, message)` | Dodał wpis do dziennika. Utworzenie i aktualizacje tekstowe wykorzystują istniejący rurociąg poszukiwań i mogą żądać scenariusza sztucznej inteligencji. |
| `SetQuestProgress(modId, id, label, current)` | Ustawia wartość absolutną określonego celu od zera przez jego cel. Dotarcie do celu nie zakończy misji. |
| `CompleteQuest`, `FailQuest` | Wykorzystaj zwykły wynik poszukiwania. Identyfikator mod, idyfikator quest i opcjonalny powód. Sukces wypełnia pozostałe liczniki. |
| `CancelQuest`, `RemoveQuest` | Zakończenie aktywnej misji za pośrednictwem anulowania Bannerlord i zamknięcie powiązanych scenariuszy. Odwołanie zapisów wyniku w historii danej osoby. Wyciągnij ten wpis. Ani nie usuwa pamiętnika gry ani starszych zapisów. |

Zwrot odmowy zmiany `false`. Subskrybuj `QuestChanged` dla `created`, `updated`, `progress`, `completed`, `failed`, `timed_out`, `cancelled` i `removed`. `QuestProgressChanged` przewozi tylko zmiany na liczniku. Przeczytaj `change.Quest.Goals` i `change.Label`. Quest pisze podczas tych oddziaływania są odrzucane. Zaplanuj zmiany w kolejnej rozgrywce. Odpis z tym samym delegatem. Śledzenie scenariuszy w fazie połączonych z `Embodiment.GetBySource("quest:" + id)`.

### AIInfluenceApi.Embodiment

W przypadku scenariusza zaplanowanego stworzonego przez mod użyj jego `Id` i lokalnego `BeingDraft.Ref`. Sprawdź `Pending`, `Accepted` i `Problems` przed wydawaniem poleceń. Projekt może być częściowo przyjmowany. Utrzymać identyfikację scenariusza w fazie oddzielnie od identyfikacji poszukiwania. Przykład tworzy dwa niezależne rekordy. Zadzwoń do `RecordDelivery` dopiero po weryfikacji dostarczonej ilości.

| Zadzwoń . | Zachowanie |
|---|---|
| `Redirect(modId, id, reference, settlementId)` | Zmiana miejsca przeznaczenia pierwszego zamówienia otwartego miejsca i odpowiednich zegarków przybycia. Przygotuj faktyczną identyfikację. |
| `SetOrder(modId, id, reference, order, settlementId)` | Zastępuje obecny porządek lokalizacji na następnym kręgu. Wypłacone zamówienia to `go_to`, `stay`, `patrol`, `defend`, `deliver`. Człowiek pieszy wspiera pierwsze dwa. Dostawa wymaga ładunku. |
| `SetCargo(modId, id, reference, itemId, amount)` | To oznacza, że handel towarami lub żywnością osiąga absolutną ilość. Użyj identyfikacji przedmiotu gry. Jeden powstały konwój musi być w osiedle z wystarczającym zapasem. Zero zwraca towary. `Cargo` jest zarejestrowany manifest, rzeczywiste towary mogą być spożywane. |
| `RemoveBeing(modId, id, reference)` | Zatrzymuje kroki uczestnika. Przedmioty sceny i markery rezydentów opuszczają scenariusze. Stałe bohaterowie przetrwają. Stworzone grupy żołnierzy mogą być `Returning` przed `Gone`. Żadnego usuwania bohatera kampanii. |
| `MoveNpc(modId, heroId, x, y, z)`, `StopNpc(modId, heroId)` | Wykorzystaj obecnego, dostępnego bohatera gry AI i dotykalnego punktu w obecnej scenie rozliczenia. Koordynaty to współrzędne sceny. Spacer kończy się przy przybyciu, przerwaniu, czystaniu sceny lub po 120 sekundach. Tylko dzwoniący może zatrzymać chodzenie. |

Prawdziwy wynik oznacza, że rozkaz został zaakceptowany. W celu uzyskania rzeczywistych wyników sprawdź `Events.RunEnded` `Run.State == "done"` oraz nazwę obserwacji `arrives`, `destroyed`, `captured` lub `dies`. Powiadomienia ogólne wykorzystują `Events.Noticed` wraz z `captured` lub `died`. Odwołanie scenariusza pozostawia jego poszukiwanie aktywne. Wpis do światowych czasopism jest zarządzany oddzielnie w `World.PublishEvent` i `World.RemoveEvent`.

### Przykład C#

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

## ⚡ Krótki przykład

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

## 📖 Odczyt wiedzy SI

Kampania musi być prowadzona: sprawdź `AIInfluenceApi.IsReady`, w przeciwnym razie rozmowy rzucają `InvalidOperationException`. Zadzwoń z głównej części gry. Wszystko jest zwrócone w kopii zmieniając to nic nie robi mod.

| Zadzwoń . | Zwroty |
|---|---|
| `Npcs.Get(heroId)` | Gra bohaterów `NpcKnowledge`, lub `null` kiedy AI Influence nie ma jeszcze danych dla nich (nikt nie rozmawiał z nimi, żadna wiedza nie została stworzona). |
| `Npcs.GetRelations(heroId)` **(API 2)** | `NpcRelations`: Wiara i romans bohatera gry wobec wszystkich, z którymi miał do czynienia, i ich nastroju z jego przyczynami. `null` kiedy nie ma danych. |
| `Npcs.GetKnownWorldEvents(heroId)` | Światowe wydarzenia, o których ten bohater wie, najbliższe najpierw. **Ten sam wybór jak w ich prompcie AI**: znaczenie 1–4, królestwo, odległość, oświadczenia rządzących. |
| `World.GetEvents(includeExpired)` | Wszystkie wydarzenia światowe (magazin World Events). |
| `World.GetRecentStatements(count)` | Najnowsze oświadczenia władców, najnowsze najpierw. |
| `World.GetKingdomLaws(kingdomId)` **(API 2)** | Prawa, które rządzący AI wprowadził w królestwie, są w mocy (`KingdomLawInfo`: `Id`, `KingdomId`, `Name`, `Description`). |
| `World.GetSettlementDiseases(settlementId)` **(API 2)** | Choroby w osiedle (`SettlementDiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity`, `Quarantined`). |
| `AIInfluenceApi.Features` **(API 2)** | Jakie systemy posiada gracz: `Enabled` (mod), `Diplomacy`, `Diseases`, `WorldEvents`, `Voice`. Bez AI Influence — wszystkich `false`. |
| `AIInfluenceApi.ModVersion` | AI Influence wersja, np. `"7.0.0"`. |

`NpcKnowledge` pola:

- Postać (puste, dopóki sztuczna inteligencja nie stworzy ją zwykle po pierwszej rozmowie): `Personality`, `Backstory`, `SpeechQuirks`, `CognitiveStyle`, `Drives`, `Values`, `SocialBehavior`, `Religion`, `Naivety`, `Reputation`, `PersonalSecret` (właściwy sekret postaci), `SampleLines`, `CharacterDescription` (opisy z edytorem treści lub modułem dodatku).
- **Listy (API 3)**: `AllowsLetters` — czy bohater gry pisze do gracza z własnego uznania (pokój Edytora Treści "Wysyła listy graczowi"; bohater gry może również zmienić go w rozmowie).
- **Archetypu i numerów**: `Archetypes` (idów archetypu z `archetypes.json`), `Morality`, `Profanity`, `Piety`, `Voice`.
- **Znajomość**: `KnownInformation` i `KnownSecrets` — listy `KnownFact` (`Id`, `Text` — jak to czyta AI, `Category` — kategoria informacji lub poziom tajnego dostępu).
- **Pamięć**: `ConversationHistory` historia rozmowy przechowywana dokładnie tak, jak wchodzi do promptu AI (powody, rozmowy przesłuchane, `[System: …]` i `[Event: …]` noty); `Memories` Pismo pamięci strony; `RecentEvents` — wydarzenia kampanii bohater gry zauważył; `HeardWorldEventIds` ̇ identyfikator wydarzeń światowych, które usłyszeli.
- **Inne**: `IsSick`, `Diseases`, `LastConversationDay` (dzień kampanii ostatniego przemówienia, `-1` — nigdy).

`NpcRelations` **(API 2)**: `HeroId`, `Bonds` (lista `NpcBond`), `With(id)` — związek z jedną osobą, `Mood` i `MoodReason` (krótki podsumowanie: `calm`, `grieving`, `mixed: proud and grieving`), `MoodCauses` (`Feeling`, `Reason`, `Lifts` — podnosi nastrój lub waży na nim, `Strength` 1–3, `StartDay`, `Days`).

`NpcBond`: `WithId` (gracz jest `main_hero`), `Trust` (0–1), `Interactions`, `LastTalkDay`, `ClaimedName` (nazwa dana przez tę osobę), `Romance` (0–100), `LastRomanceDay`, `LastIntimateDay`.

`WorldEventInfo`: `Id`, `Type`, `Title`, `Description`, `Importance` (1–4), `CreatedDay`, `ExpiresDay`, `IsExpired`, `PlayerInvolved`, `KingdomIds`, `HeroIds`, `SettlementIds`, `Updates` (jak wydarzenie rozwinęło się), `Statements` (oświadczenia władz o tym).

---

## ✍️ Zapis danych

Główny temat: kampanii.

**NPCs**

| Zadzwoń . | Co to robi |
|---|---|
| `Npcs.Initialize(modId, heroId)` **(API 7)** | Tworzy bohatera gry AI Influence dane (ich dane JSON w ten sam moment — tak samo jak mod robi sam, gdy bohater gry zbliża się do gracza (członkowie klanów, bliskie grupy żołnierzy i armii): rekord bohatera gry, informacje i tajemnice, które znają, zapisywane plik. Po tym `Npcs.Get` zwróci bohatera gry, a metody, które potrzebują "dane dla bohatera gry" (`AddHistoryNote`, `AdjustTrust` i inne) działają. Bohater gry, który już ma dane zostaje tak, jak jest. AI pisze teksty postaci w pierwszej rozmowie, jak zwykle. `false` — Nie ma takiego żywego bohatera, albo to gracz. Główny wątek. |
| `Npcs.AddHistoryNote(modId, heroId, text)` | Odpowiada `[Event: text]` do końca historii bohatera gry. Bohater gry zapamięta to w każdej kolejnej rozmowie. `false` /gdy nie ma jeszcze danych /o bohaterze gry. |
| `Npcs.AdjustTrust(modId, heroId, withId, delta)` **(API 2)** | Zmienia zaufanie bohatera gry do osoby (wynik utrzymuje się w granicach 0–1; gracz jest `main_hero`). Powraca nową wartość lub `null`. |
| `Npcs.AdjustRomance(modId, heroId, withId, delta)` **(API 2)** | Zmienia poziom romantyzmu bohatera gry wobec osoby (0–100). Powraca nową wartość lub `null`. |
| `Npcs.AddMood(modId, heroId, mood)` **(API 2)** | Daje bohaterowi gry przyczynę nastroju (`MoodDraft`: `Feeling` — jedno lub dwa słowa w języku angielskim, `Reason`, `Lifts`, `Strength` 1–3, `Days` 0.25–30). Znika sama po `Days` dniach; bohater gry utrzymuje maksymalnie pięć przyczyn, najsłabszy pierwszy. |
| `Npcs.SetCharacterDescription(modId, heroId, text)` **(API 2)** | Opis bohatera gry — to samo pole, które pisze redaktor treści; sztuczna inteligencja buduje i utrzymuje postać wokół siebie. Dla kanonicznych postaci w twoim otoczeniu. Tworzy dane bohatera gry, gdy jeszcze nie ma. |
| `Npcs.GrantInformation(modId, heroId, infoId)` **(API 2)** | Gra bohater uczy się wejścia `world_info.json` przez id. `false` kiedy nie ma takiego wejścia. |
| `Npcs.GrantSecret(modId, heroId, secretId)` **(API 2)** | Gra bohater uczy się tajemnicy `world_secrets.json` przez id. |
| `Npcs.RegisterIdResolver(modId, oldId => newId)` **(API 2)** | W przypadku modów, które przemieniają nazwę lub zastępują bohaterów: gdy model nazywa id, którego gra nie zna już, AI Influence poprosi cię o bieżący id (zwracaj `null` gdy go nie znasz). Zadzwonię z dowolnego trudu: tylko sprawdź to w swoich danych, szybko. |
| `Npcs.RequestMeeting(modId, heroId, reason)` **(API 2)** | Heroz gry szuka gracza z twojego powodu: przychodzi rozmawiać, gdy jest w pobliżu, w przeciwnym razie wysyła posłańca, jak na własną inicjatywę AI Influence NPC. Powód (ang. reason) mówi się bohaterowi gry tylko w tej rozmowie. `false` gdy bohater gry nie może (martwy, więzień, kolejna prośba czeka). (API 6) Przeciążenie `RequestMeeting(modId, heroId, reason, out MeetingRefusal refusal)` wyjaśnia dlaczego: `None` (zajęte), `NoHero` (nie ma takiego bohatera gry, ani gracza), `Dead` `Prisoner`, `PlayerUnreachable` (gracz jest więźniem, a posłańca bohatera tej gry już nie udało się ich znaleźć), `Busy` (inny bohater gry — każdy — jest już w drodze do gracza lub czeka na rozmowę, aby otworzyć; przechodzi, zapytać później), `NoReason` (pusty powód). |
| `Npcs.HideDialogStats(modId, heroId, hidden = true)` **(API 6)** | Ukrywa (lub pokazuje ponownie, `hidden = false`) wskaźniki relacji / zaufania / romansy obok nazwy bohatera gry w oknie rozmowy — dla modu, który pokazuje swój panel dla swoich bohaterów. Ukryte, a przynajmniej jeden mod ukrywa to. Nie zapisywane — ustawić go ponownie po załadunku. `Npcs.AreDialogStatsHidden(heroId)` Czy jest teraz ukryty? Każda włókna. |
| `Npcs.SendLetter(modId, heroId, text, delayHours)` **(API 2)** | List z Twoim tekstem od bohatera gry dociera do gracza po `delayHours` godzinach (0–240). Bohater gry pamięta, że napisał ją. |
| `Npcs.SetAllowsLetters(modId, heroId, allow)` **(API 3)** | Zwraca własne litery bohatera tej gry do gracza włączonymi lub wyłączonymi — tą samą skrzynką "Wysyła listy graczowi" jak w edytorze treści (`NpcKnowledge.AllowsLetters`). Zatrzymałem się w magazynie. Heroz gry może zmienić to w późniejszym przemówieniu ("pisz do mnie" / "przerwij pisanie"). W mediach bohater gry *może* napisać; jak często jest do ustawień inicjatywy NPC (a bohater gry potrzebuje kilku rozmów z graczem). Nie dotyka listów już na drodze, odpowiedzi na listy gracza, bohaterów w grupie lub armii gracza (chodzą oni osobiście) lub `SendLetter`. Tworzy dane bohatera gry, gdy jeszcze nie ma. `false` Kiedy nie ma takiego bohatera. Główny wątek. |
| `Npcs.BlockLetters(modId, block)` **(API 3)** | Zatrzymuje wszystkie NPCs od pisania do gracza z własnej woli, podczas gdy twój mod zachowuje blok, bez względu na to, co mówi własna skrzynka każdego bohatera gry: np. podczas gdy gracz jest na morzu lub w twoim lochu. Zrezygnuje się również z inicjatywy, która jest już w drodze do listy. Te same wyjątki, jak `SetAllowsLetters`, i `RequestMeeting` nadal obowiązują. Nie zapisywany — Ustaw go ponownie po załadunku, jeśli jest potrzebny. Kilka modów może zablokować naraz: listy wracają, gdy żaden nie. `Npcs.LettersBlocked` Czy ktoś blokuje teraz? Każda włókna. |

Świat

| Zadzwoń . | Co to robi |
|---|---|
| `World.PublishEvent(modId, draft)` | Publikuje wydarzenie światowe (`WorldEventDraft`: `Title`, `Description`, `Type`, `Importance` 1–4, `KingdomIds`, `HeroIds`, `SettlementIds`, `PlayerInvolved`). Wchodzi do dziennika i rozprzestrzenia się do NPCs w zależności od znaczenia, dokładnie jak wydarzenia, które sam mod pisze. Wraca identyfikator; zdarzenie jest dodawane w tle, `Events.WorldEventAdded` wypali się, gdy jest w. |
| `World.ReportLocalNews(modId, news)` **(API 2)** | Lokalne wiadomości: coś, co stało się w osiedle (`LocalNewsDraft`: `Description`, `SettlementId`, `HeroId` — komu się stało) rozprzestrzenia się do bliskich bohaterów jako jedno z ich ostatnich wydarzeń, takich jak turnieje i wesela. Nie trafi do dziennika. |
| `World.SetDefaultData(modId, file, text)` **(API 2)** | Twoje własne dane światowe dotyczące nowych kampanii zamiast wbudowanej Calradia zobacz poniżej. |

Działania

| Zadzwoń . | Co to robi |
|---|---|
| `Actions.QueueForNextReply(modId, speakerId, command)` **(API 2)** | Dodaje polecenie do następnej odpowiedzi tego NPC, jakby model napisał ją: `romance:flirt,target:main_hero` lub własną `mod:bless,target:main_hero`. Przechodzi te same kontrole, co działania modelu. Czeka do 10 minut, do 4 poleceń na głośnik. Każda włókna. `Actions.ClearQueued(modId, speakerId)` odwołuje. |

### Odbieranie tego, co dodałeś (API 2)

Wszystko, co dodatek może dodać, może zostać odjęte. Główny wątek, chyba że jest wskazane.

| Dodać | Odbierz to . |
|---|---|
| `Npcs.Initialize` **(API 7)** | Nie odbiera się: to te same dane, które mod tworzy dla każdego bohatera gry w pobliżu gracza, a mod nigdy ich nie usuwa. |
| `Npcs.AddHistoryNote` | `Npcs.RemoveHistoryNote(modId, heroId, text)` — usuwa `[Event: text]` wiersze z dokładnie tym tekstem; bohater gry o tym zapomina. Zwraca, ile linii zostało usuniętych. Historia jest przepisana. Rzadko się to robi. |
| `Npcs.AddMood` | `Npcs.RemoveMood(modId, heroId, feeling, reason = null)` — Wykorzystuje przyczyny nastroju z tym uczuciem (i tym powodem, gdy jest podany) zanim same się zanikają. |
| `Npcs.SetCharacterDescription` | Tego samego połączenia z `null` lub pustym ciągiem usuwa opis. |
| `Npcs.GrantInformation` / `Npcs.GrantSecret` | `Npcs.RevokeInformation(modId, heroId, infoId)` / `Npcs.RevokeSecret(modId, heroId, secretId)` — bohater gry zapomina o wejściu lub tajemnicy. `false` kiedy oni tego nie wiedzieli. |
| `Npcs.AdjustTrust` / `Npcs.AdjustRomance` | Podobny połączenie z odwrotnym `delta`. |
| `Npcs.RequestMeeting` | `Npcs.CancelMeeting(modId, heroId)` — wycofuje wniosek w trakcie czekienia. `false` Gdy tylko rozmowa się zacznie. |
| `Npcs.SendLetter` | `Npcs.CancelLetters(modId, heroId)` — zatrzymuje listy modułów dodatkowych od tego bohatera gry, które nie przybyły; bohater gry nie pamięta już ich pisania. Zwraca, ile zostało zatrzymanych. |
| `Npcs.SetAllowsLetters` | Podobny połączenie ze starą wartością (czytaj najpierw z `Npcs.Get(heroId).AllowsLetters`). |
| `Npcs.HideDialogStats` **(API 6)** | Podobny połączenie z `hidden = false`, lub `UnregisterAll`. |
| `Npcs.BlockLetters` | `Npcs.BlockLetters(modId, false)` lub `UnregisterAll(modId)`. |
| `Npcs.RegisterIdResolver` | Podobny połączenie z `null`. |
| `World.PublishEvent` | `World.RemoveEvent(modId, eventId)` — wydarzenie opuszcza czasopismo, jego skutki ekonomiczne kończą się, każdy NPC o nim zapomina. Zgadza się na każde wydarzenie, nie tylko twoje. Jedna właśnie opublikowana może być nadal w drodze w — wtedy `false`. |
| `World.ReportLocalNews` | `World.RemoveLocalNews(modId, description)` — Wieści z tym tekstem przestają się rozprzestrzeniać, a bohaterowie, którzy go usłyszeli, zapominają o tym. Wraca, ile bohaterów zapomniało. |
| `World.SetDefaultData` | Tego samego połączenia z `null` lub pustym ciągiem. Plików, które kampania już stworzyła, nie dotyka. |
| `Prompt.SetWorldRules` / `RegisterCharacterNotes` / `RegisterTurnContext` | Podobny połączenie z `null`. |
| `Actions.Register` | `Actions.Unregister(modId, name)`. |
| `Actions.QueueForNextReply` | `Actions.ClearQueued(modId, speakerId)` (każdy wątek). |
| `Diseases.StartOutbreak` / `Diseases.SpreadTo` | `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` — Wydarzenie się epidemii kończy się teraz, jak gdyby jego czas się skończył: przestaje się rozprzestrzeniać i kończy się kwarantan. Chory pozostają chorzy, dopóki się nie odzyskają; z `cureEveryone = true` bohaterów odzyskać natychmiast i żołnierzy na następnej codziennej kontroli. |
| `Diseases.InfectHero` | `Diseases.CureHero(modId, heroId, diseaseId = null)`. |
| `Diseases.InfectParty` | `Diseases.CureParty(modId, partyId, diseaseId = null)` — Chorych żołnierzy i więźniów odzyskać na następnej codziennej kontroli, zwykły sposób. |
| `Diseases.SetQuarantine(…, true)` | `Diseases.SetQuarantine(…, false)`. |
| `Hospitals.AddHerbs` **(API 4)** | `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` z tą samą ilością. |
| `Hospitals.SetHospitalLevel` **(API 4)** | Podobny połączenie z starym poziomem (czytaj najpierw: `Hospitals.GetMedicalLevel(…).HospitalLevel`). |
| `Diseases.StartTreatment` / `StartTroopTreatment` **(API 4)** | `Diseases.StopTreatment` / `StopTroopTreatment`. Ziele i wydane złoto nie są zwrócone: oddaj je samemu z `AddHerbs` i złotem bohatera gry, jeśli to konieczne. |
| `Diseases.GiveProtection` **(API 4)** | `Diseases.RemoveProtection(modId, heroId)`. |
| Subskrypcja wydarzenia `+=` | `-=`. |
| Wszystko na raz. | `AIInfluenceApi.UnregisterAll(modId)` — usuwa zasady świata, dostawców tekstu, działania, kolejkę, dane świata, identyfikator i blok liter (nie subskrypcje wydarzeń, a nie to, co jest już zapisane w grze). |

Linie i akcje w scenie (`Scene.*`) zdarzają się naraz 

### Światowe dane dotyczące całkowitych konwersji — `World.SetDefaultData` (API 2)

`WorldDataFile`: `World` (`world.txt`, opis świata, prosty tekst), `WorldInfo` (`world_info.json`), `WorldSecrets` (`world_secrets.json`), `Religions` (`religion.json`), `CulturalTraditions` (`cultural_traditions.json`), `Archetypes` (`archetypes.json`). To te same pliki, które edytuje redaktor treści.

- Tekst jest używany tylko wtedy, gdy kampania tworzy plik, więc wzywaj go w `OnSubModuleLoad`. Kampania, która ma już swoje pliki, zachowuje je; własne edycje gracza nigdy nie są nadpisanie.
- JSON musi mieć taki sam kształt, co kształtowanie AI Influence (użyj plików z folderu zapisywania kampanii jako próbki).
- Kiedy kilka modów daje ten sam plik, tekst mod, którego id pojawia się pierwszy alfabetycznie wygrywa. W dzienniku jest napisane, czyj tekst został używany.

---

## 🧠 Polecenia dla SI i pamięć podręczna

Dostawca (Player2, OpenRouter, DeepSeek...) służy z pamięci podręcznej początku proszenia AI, który pasuje do poprzedniego żądania. Każda różnica złamie pamięć z tego punktu do końca. Dlatego cały tekst modułu dodatkowego staje tam, gdzie nie dotyka pamięci podręcznej:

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

Prompty zwykłych mieszkańców są zbudowane w ten sam sposób.

- Wszystko po granicach (noty znaków, sytuacja zwrotu, działania) może się zmienić jednak i jak często chcesz: ta część jest nowa każdej zwrotu w każdym razie, nie dotyka pamięci zapasowej.
- Reguły światowe są jedynym tekstem modułu dodatkowego w części pamięci podręcznej. Jest to ciąg, a nie funkcja: tekst zmienia się tylko wtedy, gdy sam wzywasz `SetWorldRules` z innym tekstem. Znowu ten sam tekst nie zmienia się. Ustaw go raz (na ładowaniu lub na początku gry).
- Odpowiedź edycja, zaufanie, romans, historia i wydarzenia zdarzają się po odpowiedzi modelu lub w ogonie; nie dotykają pamięci podręcznej.

Kiedy żaden moduł dodatek nie zarejestrował niczego, polecenie AI nie zmienia się o jeden znak.

### 1. Światowe zasady — `Prompt.SetWorldRules(modId, text)`

- Dla każdego NPC: bohaterów i mieszkańców, w dialogu, w kręgach, w pismach i w rozmowach poza ekranem. (API 2) Sztuczna inteligencja, która pisze wydarzenia światowe i oświadczenia rządzących, również je otrzymuje.
- Nie ma limitu długości, ale każda NPC otrzymuje ten tekst w każdej prośbie: trzymać go krótkim. `null` albo pusty go usuwa. Kilka modów jest w porządku alfabetycznym.

### 2. Fakty o charakterze — `Prompt.RegisterCharacterNotes(modId, who => …)`

- Funkcja jest wzywana za każdym razem, gdy zostaje zbudowany proszek AI dla jakiegokolwiek NPC. Tekst zwrotu lub `null`.
- `PromptSubject` jest tylko tożsamością: `Id` (identytet bohatera gry lub `scene_agent_N` dla rezydenta), `Name`, `IsHero`, `CharacterId`, `CultureId`, `IsFemale`, `IsChild`.
- (API 2) Jest po historii, przed sytuacją zwrotu: tekst może być czymkolwiek i zmienia się w każdym zwrotów. (W wersji 1 notatki znajdowały się w pamięci pamięci głosu.)
- Nie ma limitu długości.

### 3. Sytuacja tego zakrętu — `Prompt.RegisterTurnContext(modId, turn => …)`

- To historyczne. Zmień to, jak chcesz.
- `PromptTurn`: `Speaker` (jak powyżej), `Kind` (`Conversation` — z graczem, `Background` — NPCs w scenie bez gracza, `Remote` — poza ekranem na mapie, `Letter` — litera), `InScene`, `PlayerPresent`, `SettlementId`, `ParticipantHeroIds` (gracz jest `main_hero`).
- Nie ma limitu długości.

### 4. Twoje działania — `Actions.Register(modId, new ModAction { … })`

- Ponieważ działania modułu dodatkowego 7.1.0 są pole `mod` w formie obrotu `deeds`, po historii: wyświetlanie i ukrywanie działania (`IsAvailable`) nie dotyka pamięci podręcznej. Pole pojawia się tylko wtedy, gdy przynajmniej jedno działanie jest oferowane na tę NPC tę zmianę; każda jest wydrukowana na własnej linii z Twoim `Description`.
- Oferuje się w oknie dialogu i w kręgach scen (z graczem i bez niego) dla bohaterów i mieszkańców. Nie w liście ani w rozmowach poza ekranem: nikt ich tam nie przeprowadził.
- Model wybiera działanie w wykazie `deeds.mod` jako `mod:<Name>` z parametrami oddzielonymi przez komę: `"deeds": {"mod": ["mod:cast_fire,target:lord_1_1"]}`. Nazwa jest dokładnie dopasowana (niewrażliwy na przypadek); wszystko po pierwszej ząbce osiąga `Execute` zgodnie z napisem.
- `Name` — 2–40 znaków: małe litery łacińskie, cyfry, `_`. Nazwy są udostępniane przez wszystkie mody: nazwy wybrane przez inny mod nie zarejestrują się.
- `Usage` — jak napisać parametry (`target:<hero_id>`). `Description` — w języku angielskim, co robi i kiedy pasuje.
- `Execute(call)` biegnie na głównym nitku, gdy linia jest dostarczana. `ModActionCall`: `Action`, `Raw`, `Parameters` (z kluczami w niższym kształcie), `Get("target")`, `Line` (samą linię).
- Model może popełniać błędy sprawdź parametry w `Execute`. A `mod:` Akcja nikt nie zarejestrowany jest wycofany i zapisane.

### 5. Edycja działań odpowiedzi — `Events.ReplyReceived` (API 2)

Odpowiedź modelu dotarła, a jej działania nie zostały jeszcze przeczytane. Uczestnik otrzymuje `NpcReply` i może zmienić `Commands` listę: dodać działanie, usunąć jeden (wet), naprawić przestarzałe identyfikator. Lista następnie przechodzi zwykłe kontrole AI Influence, więc akcja, która nie jest dozwolona, nadal jest usunięta.

- Zadzwonię raz na odpowiedź, na każdy rodzaj rozmowy: okno dialogu, kręgi, listy, rozmowy NPC do NPC.
- Nie głównego wątku (tego, który otrzymał odpowiedź). Przeczytaj tylko swoje dane i edytuj listę; nie wzywaj gry. - Szybko.
- `NpcReply`: `SpeakerId`, `SpeakerName`, `SpeakerIsHero`, `AddressedId`, `Text` (tylko do odczytu), `Commands`. Wspierający: `Has("accept_marriage")`, `Remove("accept_marriage")`, `ReplaceId("old_id", "new_id")`, `NpcReply.VerbOf(command)`.
- Do 16 poleceń w dowolnej długości; pustych zostają uwolnione. Każde edycja jest zapisana z `[MOD_API]`.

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

### Dlaczego nie gdzie indziej?

- Rozpoczęcie programu AI, Misja, JSON Są to pierwsze znaki dla każdego z nich NPC: każda zmiana ustawia pamięć podręczną całego proszku AI dla wszystkich. Dlatego rządy światowe stoją na końcu wspólnej części.
- Wprowadzenie tam wszystko do granic każdej zmiany. Dlatego notatki postaci stoją za historią.
- Historia rozwija się na końcu i jest odczytywana z pamięci pamięci główną w kawałkach; wprowadzenie do środka zmieniłoby okno. Pisanie do historii jest tylko dodatkiem (`AddHistoryNote`).
- Opis pola `response` i pola odpowiedzi. To jest pamięci podręcznościowa udostępniana część, a zmiana formatu odpowiedzi zniszczyłaby własne analizowanie AI Influence.
- Propozycje obsługi (wybieranie następnego głośnika, podsumowanie pamięci). Mała pamięć pamięci zapasowej i ścisły format odpowiedzi; moduły dodatkowe nie mają powodu, aby tam być.

---

## 🎬 Sceny, zadania i rozmowy na żywo (API 2)

`AIInfluenceApi.Scene` działa w żywej scenie (miasto, zamek, wioska, rozmowa o mapie). Tylko głównego nici. Id osoby: id bohatera gry lub `scene_agent_N`. Każde połączenie zwróci się `false` Kiedy nie można tego zrobić (nie ma sceny, osoba nie jest tutaj, walka jest na).

| Zadzwoń . | Co to robi |
|---|---|
| `Scene.ApproachPlayer(modId, personId, situation)` | Osoba podchodzi do gracza i mówi najpierw o `situation` — Co oni przyszli, powiedział im jako ich własny powód (ang). |
| `Scene.StartNpcTalk(modId, personId, otherId, purpose)` | Osoba idzie do drugiej i rozmawia o `purpose`; gracz może usłyszeć. |
| `Scene.SubmitPlayerLine(modId, text)` | Podaje linię dla gracza w kręgu gracza (np. z wprowadzania głosu). |
| `Scene.SubmitPlayerAct(modId, act)` | Widoczny akt gracza bez słów w kręgu gracza: `bows deeply`, `winks at her`. |

---

## 🦠 Choroby (API 2)

`AIInfluenceApi.Diseases` jest systemem chorób modusza: wybuchy w osiedlach, chorych bohaterów i żołnierzy, kwarantyna. Tylko głównego nici. Kiedy gracz wyłącza system chorób (`Features.Diseases == false`), czyta zwrot pustych list i pisze zwrot `false`/`null`. Wszystko następuje według własnych zasad: odporność, leczenie, rozprzestrzenianie się, śmierć z powodu ciężkości 3+ (możliwe od 80% postępu, pewne w 100%), trwałe skutki po ciężkości 4–5. Szpitale, zioła, kursy i siła działania: patrz "Spitale, ziół i leczenie (API 4)".

Czytanie

| Zadzwoń . | Co to daje |
|---|---|
| `Diseases.GetActive()` | Wszystkie aktywne choroby: wybuchy i choroby sezonowe (`DiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity` 1–5, `SettlementId` (`null` dla sezonowych), `SpreadRate`, `DurationDays`, `DaysLeft`, `Quarantined`). |
| `Diseases.Get(diseaseId)` | Jedna choroba lub `null` w przypadkach nieznanych lub przerwanych. |
| `Diseases.GetHeroDiseases(heroId)` | Z czym bohater gry jest teraz chory (`HeroDiseaseInfo`: `DiseaseId`, `Name`, `Severity`, `Progress` 0–100, `Treated`, `InfectedDay`). |
| `Diseases.GetPartyDiseases(partyId)` | Chorzy żołnierze i więźniowie grupy żołnierzów (`PartyDiseaseInfo`: `InfectedTroops`, `Progress`, `Prisoners`). |
| `Diseases.IsQuarantined(settlementId)` | Czy osada jest w kwarantynie (z powodu choroby lub na podstawie rozkazu). |

Pisanie

| Zadzwoń . | Co to robi |
|---|---|
| `Diseases.StartOutbreak(modId, new DiseaseDraft { … })` | Nowa epidemia w osiedle; odtąd rozprzestrzenia się na ludzi, grupy żołnierzy i okoliczne miejsca, jak każde inne. Potrzeby `Name`, `Description`, `SettlementId`; reszta jest opcjonalna: `Type`, `Severity`, `DurationDays`, `SpreadRate`, kary (`PhysicalSkillPenalty`, `CombatDamageModifier`, `CombatDefenseModifier`, `CombatSpeedModifier`, `MapSpeedModifier`, `MoraleModifier`), `DeathChance`. Wartości są ograniczone do MCM gracza. Wraca identyfikator choroby. Wydarzenie epidemii nie jest samo w sobie wiadomością: jeśli ludzie powinni się dowiedzieć, zadzwoń do `World.ReportLocalNews` lub `World.PublishEvent`. |
| `Diseases.SpreadTo(modId, diseaseId, settlementId)` | Przenosi chorobę do innego osiedla (nowy, krótszy wybuch tej samej choroby, jak gdy przyprowadza ją karawana). `null` Kiedy miejsce ma już chorobę. |
| `Diseases.InfectHero(modId, heroId, diseaseId)` | Zaraża bohatera gry. `false` dla dziecka, bohater gry, który już go ma, odzyskał wcześniej lub jest odporny na takie same kontrole jak naturalna infekcja. |
| `Diseases.InfectParty(modId, partyId, diseaseId, count)` | Zakaża do `count` zdrowych żołnierzy grupy żołnierzów. |
| `Diseases.CureParty(modId, partyId, diseaseId = null)` | Chorych żołnierzy i więźniów z grupy żołnierzów odzyskuje się przy następnej codziennej kontroli. |
| `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` | Wydarzenie się epidemii kończy się teraz, jakby czas się skończył; z `cureEveryone` chorych również odzyskać. |
| `Diseases.ChangeProgress(modId, heroId, diseaseId, delta)` | Zmieniają się choroby bohatera gry postęp: negatywne pomaga, pozytywne pogarsza. W 0 bohater gry odzyskuje na następnej codziennej kontroli; z 80 choroby ciężkości 3+ może zabić, w 100 to robi. `diseaseId = null` — Wszystkie ich choroby. Wraca nowy postęp. |
| `Diseases.CureHero(modId, heroId, diseaseId = null)` | Leków natychmiast, jako naturalne odzyskanie: odporność na tę chorobę, trwałe skutki ciężkości 4–5 pozostanie. |
| `Diseases.SetQuarantine(modId, settlementId, quarantined, days = 0)` | Karantynuje osiedle lub podnosi je, ktokolwiek jest jego właścicielem (jak rozkaz władcy). `days = 0` — dopóki nie zostanie podniesiona. |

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

## 🏥 Szpitale, zioła i leczenie (API 4)

`AIInfluenceApi.Hospitals` i nowe `AIInfluenceApi.Diseases` wezwania obejmują medycynę mod od AI Influence 7.0.5. Tylko głównego nici. Z wyłączonym systemem chorobowym, czytanie jest puste i pisze powrót `false`/`null`. Flaga charakterystyczna: `Features.Hospitals`.

Jak to działa:
- Każde miasto ma budynek "Hospital" i każde zamek "Infirmary", poziom 1–3. Gracz i sztuczna inteligencja budują je. W nowej grze każda stolica królestwa zaczyna się od szpitala poziomu 3.
- Leczenie w szpitalu to leczenie z zwykłymi ziołami, x1.0 wszędzie (od 7.1 nie zależy już od poziomu szpitala ani kapitału). Bez zioł, bez leczenia w szpitalu. Tylko zioła kupione na kurs leczą lepiej: rzadkie x1.3, cenne x1.6, wyjątkowe x2.0, legendarne x2.5.
- Poziom szpitala określa lekarza (medycyna 30/80/140, lecznik wsi 30; czysta infrastruktura gubernatora i dobre mieszkania pacjenta podnoszą go o krok, do 200) i ile i jakie zioła wytwarza. Stolica wytwarza 25% więcej ziół, a sama wytwarza legendarne (z szpitalem poziomu 3).
- Leczenie w szpitalu leczy ciężkość 1–3. Poważność 4 potrzebuje rzadkich ziół lub silniejszych, poważność 5 wyjątkowa lub legendarna. Słabszy kurs tylko powstrzymuje chorobę.
- Cena leczenia w szpitalu następuje po dobrobytie miejsca w porównaniu z innymi jego rodzajami (x 0.7–1.6; wioska płaci 80% jego miasteczka) i zapasów zwykłych ziół.
- Szpitale codziennie przekształcają zioła w skład. Wsi otrzymują z miasta powszechne, rzadkie i cenne zioła: wszystkie wioski miasta razem zachowują 20% ich obecnych zasobów, podzielone równomiernie. Zapasy niszczą o 5% dziennie; mieszkańcy miasteczek i wioski je używają.
- Użycie. Kurs bohatera lub ochrona gry wymaga 1 pakietu; żołnierze biorą 0,2 pakietu na chorego żołniera. Zestaw jest cząstkowy: trawi się zioło, podczas gdy pokrywa kurs (0,9 pakietu: czterech żołnierzy, nie bohater gry).
- AI leczy każdą chorobę i nikt nie jest leczony za darmo: bohater gry płacą (lord jest wspomagany przez przywódcę klanu), karawana z własnej torebki, mieszkańcy przez szefa swojej wioski, patrola przez właściciela osiedli.
- **Kształt roślin**: `herb_common`, `herb_rare`, `herb_valuable`, `herb_exceptional`, `herb_legendary`.

Czytanie

| Zadzwoń . | Zwroty |
|---|---|
| `Hospitals.GetMedicalLevel(settlementId)` | `MedicalLevelInfo`: `MedicalLevel` (zawsze 1 od 7,1: jak daleko leczenie w szpitalu dotarło), `HospitalLevel` 1–3 (0 dla wioski), `HospitalBuildingId` `IsCapital`, `DoctorMedicine` (zliczył lekarza, gubernator perk), `CareQuality` (zawsze 1,0 od 7,1), `CareShortOfHerbs` (mniej niż 0,2 zioła: nie leczenie w tym miejscu w szpitalanie). |
| `Hospitals.GetHerbs()` | Pięć ziół (`HerbInfo`): `Id`, `Name`, `Strength` 1–5, `TreatmentQuality`, `CuresUpToLevel` 1–3 (które nasilenie kursu z tą ziółką leczy: 2 — nasilenie 4, 3 — zaraza), `ImmunityBonus`, `ProtectionDays`, ceny podstawowe, `MadeFromHospitalLevel`. |
| `Hospitals.GetHerbStock(settlementId)` | Zaopatrzenie w miasto, zamek lub wioskę (`HerbStockInfo`): `Stock` w pakietach `DailyIncome`, `Normal` (cena jest x1 tam: 10 dni produkcji dla miasta lub zamku; dla wioski jego część 20% zaopatrzenia w jego miasto), `Limit`, `PriceFactor` (x0,8–x1,75), `ProtectionPrice`. |
| `Diseases.GetProtection(heroId)` | Zioła chroniąca bohatera gry obecnie (`ProtectionInfo`: `HerbId`, `ImmunityBonus`, `DaysLeft`) lub `null`. |
| `Diseases.GetHeroEffects(heroId)` | Co wszystkie choroby bohatera gry zabierają teraz, razem (`DiseaseEffectsInfo`: uszkodzenia, zbroi, prędkość bitwy, dokładność, wielokrotniki prędkości map, moralność, umiejętności fizyczne). Każda choroba jest tak silna, jak jej postęp (pół na 0%, pełna na 100%); uwzględnione są trwałe skutki ciężkich chorób. |

Istniejące dane otrzymały nowe pola:
- `DiseaseInfo.RequiredMedicalLevel` i `DiseaseInfo.Effects` (pełna siła);
- w `HeroDiseaseInfo` i `PartyDiseaseInfo`:
  - `RequiredMedicalLevel`;
  - `EffectStrength` 0.5–1;
  - `Course`: `none`, `curing`, `holding` (trzymuje tylko chorobę) lub `aftercare`;
  - `CourseDaysLeft`, `CourseHerbId`;
- w grupie żołnierzy, również `Treated`.

Pisanie

| Zadzwoń . | Co to robi |
|---|---|
| `Hospitals.AddHerbs(modId, settlementId, herbId, bundles)` | Przyprowadza zioła do jednego miejsca (karawana, poszukiwanie roślinnika), do 10000 naraz, powyżej granicy produkcji, jeśli chcesz. Zwraca nowe zapasy. |
| `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` | Odbiera zioła (kradzież, pożar, rekwizycja), nigdy poniżej zera. |
| `Hospitals.SetHospitalLevel(modId, settlementId, level)` | Ustawia poziom szpitala lub szpitala 1–3, tak jakby został zbudowany lub uszkodzony. Budownicze punkty są utrzymywane. `false` Dla wioski. |
| `Diseases.StartTreatment(modId, heroId, diseaseId, settlementId, herbId = null, payerId = null)` | Rozpoczyna kurs na jedną chorobę bohatera gry w miejscu, jak to zrobiłoby szpital. `herbId = null` — leczenie w szpitalu (powszechne zioła, x1.0), w przeciwnym razie zioło z jego zapasów; kurs bierze pakiety jego zioła (`false` gdy nie ma żadnych). `payerId` płaci zwyczajną cenę (`false` jeśli nie ma złota), `null` ‡ bezpłatnie. Żółwa zbyt słaba na chorobę tylko ją trzyma. `false` W trakcie trwania kursu lub jego opieki. |
| `Diseases.StartTroopTreatment(modId, partyId, diseaseId, settlementId, herbId = null, payerId = null, prisoners = false)` | To samo dotyczy chorych żołnierzy (lub więźniów) grupy wojskowej: jeden kurs na najgorszą nieleczoną falę choroby (fale zachowują swój własny postęp i nie są dołączone), 0,2 pakiet na chory żołnierz; `false` gdy zapas nie obejmuje całej fali. |
| `Diseases.StopTreatment(modId, heroId, diseaseId = null)` / `StopTroopTreatment(modId, partyId, diseaseId = null, prisoners = false)` | Konczy się kurs i opieka po nowym (wszystkie, nie tylko twoje). Nic nie zostanie zwrócone. |
| `Diseases.GiveProtection(modId, heroId, herbId, days = 0)` | Chroni bohatera gry ziołem, bezpłatnym, a nie z zapasów (darek, napoju mod): jego bonus immunity dla `days` (0 = własny termin zioła, maks. 365). Zastępuje starą ochronę. |
| `Diseases.RemoveProtection(modId, heroId)` | Zabrała ochronę ziołową. |

```csharp
// A herbalist's caravan brings rare herbs to Pravend
AIInfluenceApi.Hospitals.AddHerbs("my_mod", "town_V1", "herb_rare", 20);

// A lord with a plague is treated with the legendary herb at his own cost, if the place has it
var plague = AIInfluenceApi.Diseases.GetHeroDiseases("lord_1_1").FirstOrDefault(d => d.Severity >= 5);
if (plague != null)
    AIInfluenceApi.Diseases.StartTreatment("my_mod", "lord_1_1", plague.DiseaseId, "town_V1", "herb_legendary", payerId: "lord_1_1");
```

---

## ⚔️ Bitwy i dowodzenie oddziałami (API 6)

W bitwach terenowych (i w walkach zbrojnych wewnątrz osad) panowie dowodzą swoimi żołnierzami za pośrednictwem AI — ustawienia "Battle Tactics AI". `AIInfluenceApi.Battle` pozwala dodatkowemu modułowi czytać pole, słuchać rozkazów, wydawać własne i uczyć dowódców nowych rozkazów.

Wszystko tutaj działa tylko w takiej bitwie i tylko na głównej linii. Na zewnątrz odczytuje zwrot `null` lub pustą listę i pisze zwrot `false`. Czy gracz ma włączony system: `AIInfluenceApi.Features.BattleTactics`.

Formacja ma jedną nazwę wszędzie: `T<team index>F<slot>`, np. `T1F2`. Pozostaje tak przez całą bitwę. Obiekt gry: `Mission.Current.Teams.First(t => t.TeamIndex == info.TeamIndex).GetFormation((FormationClass)info.FormationIndex)`.

### Czytanie

| Zadzwoń . | Daje |
|---|---|
| `Battle.Get()` | `BattleInfo`: Czas, zespoły, każdy z jego dowódcą i formacjami. |
| `Battle.GetFormation("T1F2")` | Jedna formacja |
| `Battle.GetCommanders()` | Kto teraz dowodzi przez sztuczną inteligencję, jakie formacje, jego ostatni plan |
| `Battle.IsActive` | Czy trwa bitwa z dowództwem AI |

`BattleFormationInfo`: `Kind` (piłka, łucznicy...), `Men`, `Lost`, `LostLastMinute`, `Morale`, `Tier`, `X`/`Y`, `Bowshot`, `Movement` (opłata, awans, ruch, utrzymanie, fall_back, follow, retreat), `MoveX`/`MoveY`, `TargetId`, `Arrangement`, `CustomOrder`, `HoldingFire`, `Dismounted`, `Combat` (stłumienie, melee, under_ranged, walka, ucieczka), `CaptainId`, `NearestEnemyId`, `NearestEnemyDistance`, `Word` (stały porządek kapitana w słowach).

`Control` — który decyduje o formacji teraz: `player`, `ai_commander` (pan gospodarza poprzez AI), `ai_captain` (swój własny kapitan poprzez AI) `native` (batalny AI gry), `mod` (trzymany przez rozkaz modułu dodatkowego).

### Zamówienia

```csharp
// Cavalry T1F3 charges the enemy archers T0F2; for 60 seconds its own commander leaves the order alone.
bool ok = AIInfluenceApi.Battle.GiveOrder("my.mod",
    new BattleOrder { Formation = "T1F3", Movement = "charge", Target = "T0F2" },
    out string refusal, holdSeconds: 60);

// Give the formation back to its commander (or to the game's battle AI when it has none).
AIInfluenceApi.Battle.ReleaseFormation("my.mod", "T1F3");
```

Słowa używane przez dowódców sztucznej inteligencji to: `Movement` `charge` `advance`, `move` (potrzeby `X` i `Y`), `hold`, `fall_back`, `follow`, `retreat`, `auto` (wracając do gry bitwy AI); `Arrangement` — `line`, `shield_wall`, `loose`, `circle`, `square`, `skein`, `column`, `scatter`; `Form` — `deep`, `wide`, `wider`; `Firing` — `fire_at_will`, `hold_fire`; `Mount` — `mount`, `dismount`. Tylko to, co jest ustawione, się zmienia.

- Każda formacja dowolnego zespołu może zostać zamówiona.
- `holdSeconds` jest istotne dla formacji, która ma własnego dowódcę lub kapitana sztucznej inteligencji: pozostawia porządek w spokoju przez tak długo. Formacja bez jednego zachowuje porządek, dopóki go nie uwolniesz.
- Kiedy polecenie nie jest wykonywane, `GiveOrder` zwraca `false` i `refusal` mówi dlaczego (punkt poza pole, bez drogi, formacja już to robi, veto innego modułu dodatkowego).

| Zadzwoń . | Czy | Odbierz to z |
|---|---|---|
| `GiveOrder(modId, order, out refusal, holdSeconds)` | Rozkaz do formacji | `ReleaseFormation` |
| `TellCaptain(modId, formationId, text, from)` | Stały porządek w słowach: kapitan sam go wykonuje do następnego. Potrzebujemy formacji z myślącym kapitanem. | `ClearWord` |
| `SubmitPlayerCommand(modId, text)` | Rozkaz w imieniu gracza, jak Alt+B | — |
| `RequestDecision(modId, heroId, reason)` | Dowódca decyduje teraz, a nie na jego kolejce; `reason` jest to, co mu powiedziano ("pojazdy przybyły") | — |
| `Shout(modId, heroId, text)` | Bohater gry na boisku krzyczy te słowa: dziennik wiadomości, tekst nad głową i głos, zgodnie z tymi samymi zasadami słuchu. | — |

### Co mówią dowódcom

| Zadzwoń . | Dokąd to idzie. | Zdejmij z |
|---|---|---|
| `SetRules(modId, text)` | Zasady bitwy dla wszystkich dowódców sztucznej inteligencji (w języku angielskim, bez limitu długości), po własnym pliku zasad gracza | `SetRules(modId, null)` |
| `SetCommanderNote(modId, heroId, text)` | Notatka skierowana do jednego dowódcy lub kapitana, pokazana w każdej z jego decyzji (bez ograniczenia długości) | `SetCommanderNote(modId, heroId, null)` |

Zasady znajdują się w stałej części polecenia dowódcy: Rzadko je zmieniaj, każda zmiana sprawia, że dowódcy przeczytają je całość. Notatki siedzą w części zmieniającej się i nic nie psują.

### Kto to dowodzi?

| Zadzwoń . | Czy | Odwołanie |
|---|---|---|
| `SetTeamAiCommand(modId, teamIndex, false)` | Wyłącza polecenie AI dla zespołu: bitwa gry AI prowadzi swoje formacje, bez żądań | ten sam połączenie z `true` |
| `SetHeroAiCommand(modId, heroId, false)` | To samo w przypadku jednego bohatera, dowódcy lub kapitana. | ten sam połączenie z `true` |
| `SetCommander(modId, teamIndex, heroId)` | Nazy dowódcy zespołu (heroina gry żywa na boisku w tym zespole) | `SetCommander(modId, teamIndex, null)` |

Wszystko to trwa do końca bitwy. Samemu graczowi nie da się przyjąć polecenia.

### Na własne rozkazy.

Dodatkowy moduł może nauczyć dowódców nowego porządku ˇ manoeuvre, kształt formacji lub cokolwiek innego. Zamówienie jest wymienione obok wbudowanych, dowódca sztucznej inteligencji sam je wybiera, kiedy uważa za odpowiednie, a twój kod wykonuje to. Gracz też może użyć go, gdy rozkazuje słowami.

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

| `Kind` | Jak to pisze AI | W przypadku |
|---|---|---|
| `Movement` | `"movement": "feigned_retreat"` | Sposób poruszania się lub walki; zastępuje obecny porządek ruchu |
| `Arrangement` | `"arrangement": "tortoise"` | kształt formacji |
| `Extra` | `"special": "war_cry"` | Wszystko inne, obok zwykłych pól |

- Nazwa: małe litery, cyfrki i `_`, od 2 do 40 znaków, różne od wbudowanych i innych kolejności modułów dodatkowych.
- `Description` jest wymagane: model uczą się, co robi zamówienie i kiedy jest odpowiednie tylko z niego. Napisz to po angielsku, jeden lub dwa zdania.
- `Execute` otrzymuje `FormationId`, `TeamIndex`, `FormationIndex`, `CommanderId`, `Argument`, oraz `TargetId` i `X`/`Y` w momencie przekazania przez dowódcę.
- Powrót `true` kiedy żołnierze wzięli rozkaz. Odmówić, zwrócić `false` i wypełnić `Refusal`: dowódcy AI zostają poinformowani o przyczynie i ponownie decydują.
- Sam przenosisz wojska. Jeśli manewr zajmie trochę czasu, przeprowadź go z własnego `MissionBehavior`; podczas gdy rozkaz `Movement` jest uruchomiony, raport pole dowódcy pokazuje, że formacja przeprowadza "faigned_retreat" i `BattleFormationInfo.CustomOrder` ma swoją nazwę. Następny rozkaz ruchu to oczyści.
- Odwołanie rozkazu: `UnregisterOrder(modId, name)`.

### Wydarzenia bitwy

Subskrybuj z `AIInfluenceApi.Battle.<Event> += ...`. Wszyscy przyjeżdżają po głównej linii.

| Wydarzenie | Kiedy |
|---|---|
| `Started` / `Ended` | Bitwa z dowództwem AI rozpoczęła się / zakończyła |
| `OrderChecking` | Rozkaz jest w trakcie realizacji (komandora AI, rozmowy gracza lub modułu dodatkowego). `Cancel = true` zatrzymuje; dowódcy zostaje poinformowany `CancelReason` |
| `OrderGiven` | Rozkaz został wykonany; `Order` zawiera tylko to, co naprawdę się zmieniło |
| `ShoutChecking` | Dowódca jest w stanie krzyczeć: `Text` może zostać zastąpiony, `Cancel = true` trzyma go w milczeniu |
| `CommanderShouted` | Dowódca krzyknął; `PlayerNear` — czy gracz usłyszał |
| `CommanderChanged` | Szef zespołu się zmienił. |
| `WordGiven` | Kapitan otrzymał stały rozkaz w słowach (od gracza, dowódcy AI lub moduł dodatkowy) |
| `PlayerCommanded` | Gracz dał rozkaz w słowach (przed AI przekształcił go w rozkazy) |

```csharp
// The king forbade retreat: nobody leaves the field.
AIInfluenceApi.Battle.OrderChecking += info =>
{
    if (info.Order.Movement == "retreat") { info.Cancel = true; info.CancelReason = "the king forbade retreat"; }
};
```

## 👶 Narodziny i pochodzenie (API 6)

Sekcja `AIInfluenceApi.Family`. Tylko główny wątek; gracz jest `main_hero` w ids.

Jak AI Influence traktuje to. Dane gry to to, co ludzie wiedzą. Prawda jest oddzielona i mówiona tylko matce.

- Dziecko małżeńskiej kobiety przez innego mężczyznę. Jej mąż jest napisany jako ojciec. Dziecko żyje w ich klanie. Tylko matka zna prawdziwego ojca.
- Niezamężna kobieta (która ma klan) — dziecko nie ma ojca w danych gry i mieszka w klanie matki. Ojciec pojawia się, gdy jest nazwany: na słowo matki i z zgodą mężczyzny, poprzez dawanie mu dziecka, lub poślubienie matki.
- Mod prowadzi dziennik intymności. Mężczyzna, który leży z kobietą wewnątrz `ConceptionWindowDays` poczęcia słyszy o urodzeniu jako ktoś blisko jej i wie, że dziecko może być jego. Tylko taki mężczyzna (lub prawdziwy ojciec) zostanie nazwany przez NPC z własnej woli.
- Dziecko umiera w grze tylko jako martwe dziecko: nie ma bohatera gry. Ojciec takiego urodzenia można również określić, podczas gdy jego zapis trwa 21 dni.

### Czytanie

| Zadzwoń . | Zwroty |
|---|---|
| `Family.GetParentage(childId)` | `ParentageInfo`: `MotherId`, `FatherId` (o ojcu ludzie wiedzą; `null` — nikt nie ma imienia), `RealFatherId` (o ojcze wie tylko matka, kiedy jest inna), `MaybeFatherIds` (kto może być nazwany), `ClanId`, `IsAlive`, `IsMinor` |
| `Family.GetRecentBirths()` | Urodziny ostatnich 21 dni i wiadomości "o ojciec został nazwany" (`IsNaming`), najnowszy pierwszy: `BirthInfo` z `MotherId`, `FatherId`, `RealFatherId`, `MaybeFatherIds`, `ChildIds`, `Stillborn`, `DaysAgo`, `SettlementId` |
| `Family.GetChildrenWithoutFather(motherId)` | Żyjące dzieci tej matki bez ojca, których nazwano przed ludźmi. |
| `Family.GetIntimacies(womanId)` | Dziennik "kto leżał z tą kobietą i kiedy" (`IntimacyRecord`: `ManId`, `DaysAgo`); przechowywany przez około długość ciąży |
| `Family.ConceptionWindowDays` | Ile dni od początku poczęcia mężczyzna może myśleć, że dziecko jest jego (3 z zwykłą 36-dniową ciążą) |

### Pisanie

| Zadzwoń . | Co to robi | Odbieram go z powrotem. |
|---|---|---|
| `Family.NoteIntimacy(modId, womanId, manId, daysAgo = 0)` | Pisuje w czasopiśmie intymność: dla modułu dodatkowego z własną intymnością (między dwoma NPCs, powiedzmy). Nie rozpoczyna ciąży | `Family.ForgetIntimacy(modId, womanId, manId)` — Wynika, ile wpisów zostało usuniętych |
| `Family.NameFather(modId, childId, manId)` | Nazywa mężczyznę ojcem przed ludźmi: jest zapisany jako ojciec w grze, dziecko pozostaje tam, gdzie mieszka. Moduł dodatkowy może podać nazwę każdego żyjącego dorosłego mężczyzny; jeśli nie jest prawdziwym ojcem, prawdziwy zostaje z matką. `false` Kiedy ojciec jest już nazwany | `Family.UnnameFather(modId, childId)` |
| `Family.UnnameFather(modId, childId)` | Ojciec znów nie jest znany ludziom; człowiek, który został napisany pozostaje jako prawdziwy ojciec, znany matce. `false` dla dziecka męża matki | `Family.NameFather` |
| `Family.SetRealFather(modId, childId, manId)` | Ustawia ojca, o którym wie tylko matka. Nic się nie zmienia w tym, co ludzie wiedzą. | Podobny połączenie z `null` |
| `Family.AddMaybeFather(modId, childId, manId)` | Dodaje mężczyznę do tych, którzy mogą być nazwani ojcem dziecka bez jednego | `Family.RemoveMaybeFather(modId, childId, manId)` |
| `Family.HandOver(modId, childId, toParentId)` | Przenosi nieletnie dziecko do klanu drugiego rodzica zgodnie z tymi samymi zasadami jak w rozmowie: to jego matka i ojciec, nie są małżeństwem, dziecko żyje w klanu dawcy. Ojciec, którego jeszcze nie nazwano, nazywa się tym. | Podaj to w drugą stronę. |

### Wydarzenia

Subskrybuj z `AIInfluenceApi.Family.Events.<Event> += ...`.

| Wydarzenie | Kiedy |
|---|---|
| `PaternityDeciding` (`BirthDecision`) | Gra właśnie urodziła dziecko (lub martwego urodzenia) i mod jeszcze nic nie zmienił. `Handling` zawiera to, co mod jest w stanie zrobić: `Vanilla`, `HusbandAsFather` lub `MotherAlone`. Ustaw `Vanilla` aby zachować ojca i klan, jak rozgrywa się w grze. Wieści o urodzeniu są zapisane w każdym razie. |
| `ChildBorn` (`BirthInfo`) | Zapisał się urodziny: kto jest ojcem, kto naprawdę jest, kto może myśleć, że dziecko jest jego ojcem. |
| `FatherNamed` (`FatherNamedInfo`) | Ojciec został nazwany przed ludźmi. `By`: `Word` (słowo matki i zgoda mężczyzny), `HandOver`, `Marriage`, `Mod`. W przypadku dziecka martwego `ChildId` jest `null` i `Stillborn` jest `true` |
| `ChildHandedOver` (`ChildHandOverInfo`) | Dziecko przeniesione do innego rodzica: `FromId`, `ToId`, `FatherNamed` |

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

## 🌍 Działania SI w świecie gry (API 8)

Sekcja `AIInfluenceApi.Embodiment`. Tylko główny wątek; gracz jest `main_hero` w ids.

> System jest nowy (AI Influence 8.0) i zmieni się. Nie kodować nazw funkcji i ich pól — przeczytaj je z `Embodiment.GetCapabilities()`.

Jak to działa w AI Influence. Tekst poszukiwania, wydarzenia światowego lub oświadczenia rządzącego jest odczytywany przez oddzielną prośbę sztucznej inteligencji, która decyduje, co z niego pojawia się w grze. Wynik jest scenariuszem zaplanowanym one record for one text:

- Istoty (`Beings`) — kto i o czym mówi tekst. Albo prawdziwe z gry (bohater gry, klan, królestwo, osada, schronienie, grupa żołnierzy) lub te wykonane z opisu: grupa żości na mapie, rzecz w scenie, osoba, oznaczone mieszkańcy sceny.
- Działania (`Runs`, warstwa `does`) — co robi istota: podróżuje, patroluje, przewozi towary, zbiera armię.
- Zegarki (`Runs`, warstwa `watch`) — co gra musi zauważyć: zniszczona grupa żołnierzy, rzecz pobrana, sprzedane towary, więzień wolny. Oczekiwanie, które się spełniło, to "krok został zrobiony".
- Fakty (`Facts`) — co już się wydarzyło, linie napisane przez kod. Późniejsze wydarzenia i oświadczenia są z nich napisane, a postacie mówią z nich.

Scenariusz wpisany w scenę żyje, gdy coś w nim jest w toku, a potem się kończy: prawdziwi panowie wracają do własnego biznesu, skłaniają grupy żołnierzy do garnizonu, sprawy są wyjęte z scen. Fakty pozostają na zapisie.

To, co system nigdy nie robi, a nie twój scenariusz: nie ogłasza wojny ani pokoju, nie zmienia dobrobytu, żywności ani lojalności osiedli, i nie decyduje o wyniku bitwy, niewolnictwa czy śmierci. Wyniki przychodzą tylko z gry.

Czy system jest włączony: `Features.WorldActions` (światowe wydarzenia, oświadczenia i zaplanowane scenariusze modułów dodatkowych) i `Features.AdvancedQuests` (zadania).

### Czytanie

| Zadzwoń . | Zwroty |
|---|---|
| `Embodiment.GetActive()` | scenariusze zapoczątkowane, które są w toku lub kończą się, najstarsze najpierw (`StagingInfo`) |
| `Embodiment.GetAll()` | Cały rekord, również gotowe: ich fakty są trzymane |
| `Embodiment.Get(stagingId)` | Jeden scenariusz w fazie według id (`stage_12`), ukończony lub nie |
| `Embodiment.GetBySource(source)` | Aktywne scenariusze z jednego źródła: `quest:<quest id>`, `event:<event id>`, twój `mod:<modId>:<key>`. Jeden źródło może mieć kilka: poszukiwanie jest przeczytany ponownie w każdej z jego aktualizacji |
| `Embodiment.GetOwn(modId, key = null)` | Aktywne scenariusze etapowane w modułie dodatkowym; z kluczem tylko te pod nim |
| `Embodiment.GetFor(gameId)` | Aktywne scenariusze, w których uczestniczy bohater gry, grupa żołnierzy, osada, klan lub królestwo |
| `Embodiment.IsCreatedParty(partyId)` | Grupa oddziałów została stworzona w scenariuszu i nadal jest o swojej działalności. |
| `Embodiment.IsLedParty(partyId)` | Grupa żołnierzy (prawdziwy lord lub stworzony) jest obecnie kierowana scenariuszem: jego rozkazy nie są jego własne. Zostaw sztuczną inteligencję w spokoju, albo anuluj scenariusz. |
| `Embodiment.GetCapabilities()` | Wszystko, co silnik może uruchomić (`does`) i zauważyć (`watch`), z polami i znaczeniami |
| `Embodiment.SourceOf(modId, key = null)` | Źródło scenariuszy: `mod:<modId>` lub `mod:<modId>:<key>` |

`StagingInfo`: `Id`, `Source`, `SourceKind` (`quest`, `event`, `statement`, `mod`), `SourceId` (id poszukiwania lub wydarzenia; klucz modułu dodatkowego), `ModId`, `Key`, `AuthorId`, `What`, `Words` (sam tekst), `Beings`, `Runs`, `Facts`, `CreatedDay`, `Closing`, `Done`, `Description` (scenariusz zaplanowany w jednej angielskiej linii — sposób, w jaki wydarzenia, oświadczenia i postacie są opowiane o nim). To tylko zdjęcie: nie zmienia się, gdy je dostajesz.

`StagedBeingInfo`: `Ref` (krótka nazwa w scenariuszu scenifikowanym), `Kind` (`StagedBeingKinds`), `GameId` (id w grze; oddzielony przez komę dla klanu z kilkoma grupami żołnierzy; `null` dla rzeczy i dla mieszkańców), `Created` (wykonany przez scenariusz scenifikowany lub realny), `Name`, `Count`, `SettlementId` i `Inside` (gdzie rzecz leży lub mieszkańcy stoją), `GoodsItemId` (gry przedmiot rzecz staje się w rękach gracza), `Gone`.

`StagedRunInfo`: `Layer` (`does` / `watch`), `Name` (zdolność), `Who` (istoty `Ref`), `Label` (etykieta zegara), `State` (`waiting`, `running`, `done`, `failed`), `FailReason`, `Fields` (płaty wpisów jako tekst), `Target` i `Progress` (godzina: ile jednostek czeka i ile jest wykonane — kawałki rzeczy, monet, mężczyzn; 1 dla zwykłego zegara).

### Odmowa i anulowanie

| Zadzwoń . | Co to robi |
|---|---|
| `Embodiment.Events.Checking` (`StagingCheck`) | Scenariusz w fazie jest w trakcie akceptacji mod lub modułu dodatkowego; nic jeszcze nie zostało zrobione. `check.Refuse("reason")` zatrzymuje wszystko: poszukiwanie, wydarzenie lub oświadczenie pozostają prostymi słowami |
| `Embodiment.Cancel(modId, stagingId)` | Zwalnia każdy scenariusz: akcje się zatrzymują, lordowie wracają do własnych interesów, grupy żołnierzy wracają, rzeczy są usuwane. Zapisane fakty pozostają. Wykonanie poszukiwania lub wydarzenia , których scenariusz został anulowany , jest zwykłym tekstem . |
| `Embodiment.CancelOwn(modId, key = null)` | Wynagluje scenariusze zestawione w module dodatkowym; zwraca, ile |

### Twój własny scenariusz.

Dwie drogi do środka. Obie działają, gdy ustawienie "AI Acts in the World" jest włączone; jeśli zostanie wyłączone później, scenario zaplanowane zakończy się jak każde inne.

Gotowy, bez sztucznej inteligencji — `Embodiment.Stage(modId, draft)`. Wypowiedz, kto istnieje, co robi i na co patrzyć. Silnik sprawdza projekt tak samo, jak sprawdza scenariusze sztucznej inteligencji: znajduje to, co jest prawdziwe, robi resztę, a z powodu nie może działać, zostawia. Zwraca `StagingResult`: `Id` i `Accepted`, `Problems` (co zostało zlikwidowane i dlaczego; scenariusz zaprezentowany może być częściowo akceptowany), `Pending` (projekt ma nową osobę, której postać pisze najpierw AI — wynik pojawia się jako `Accepted` lub `NotStaged`).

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

Zasady projektu:

- `Real` Jest prawdziwą istotą gry, nic więcej nie jest potrzebne. Bez `Real` silnik tworzy: `party`, `thing`, `person`, `resident`. Nie można zawrzeć porozumienia, klan i królestwo.
- Słowa w `Looks`, `Goods`, `Carries` są po prostu po angielsku: silnik szuka ich w własnych katalogich gry (podłoże, model rzeczy, towary). Najważniejsze słowo najpierw.
- Grupa żołnierzy strony, która ma własnych panów (`Of` to identyfikacja klana) jest prowadzona przez prawdziwego wolnego pana; nowa grupa żołnierzów powstaje tylko wtedy, gdy nie ma żadnych.
- Rzecz nazwana miarą towarów (`Goods`) staje się przedmiotem gry w rękach gracza. Prawdziwy obiekt jest używany, gdy scena już go posiada.
- `Commands = true` (potrzeby `AuthorId`): autor daje rozkazy własnemu ludowi, jak władca w oświadczeniu. Tylko jego ludzie mogą się wtedy poruszyć.
- Nazwa możliwości i pól pochodzi z `GetCapabilities()`. Pole, które nazywa istotę, bierze `Ref` z tego samego projektu lub prawdziwy id. Każdy akt może również zawierać `days` (zalega po tym czasie) i `until` (etykieta zegarka: kończy się, gdy się to spełni). `whom` przyjmuje `caravans`, `villagers`, `bandits`, `lords`, `main_hero`, klanu lub królestwa lub `Ref`.
- Światowe wydarzenia, oświadczenia i ci, którzy uczestniczą wiedzą o twoim scenariuszu: czytają `What`, `Words` i fakty.

Z tekstu, poprzez AI — `Embodiment.StageText(modId, key, text, authorId = null, what = null, commands = false, knownIds = null)`. Tekst w dowolnym języku jest taki sam jak wydarzenie światowe: sztuczna inteligencja decyduje, co z niego występuje w grze. Kosztuje jeden krótki wniosek (dwóch, jeśli tekst zawiera nazwy, które nie znajdują się w `knownIds`). `true` — tekst został pobrany; jak zakończył się przychodzi jako `Accepted` lub `NotStaged` z źródłem.

```csharp
AIInfluenceApi.Embodiment.StageText("my_mod", "rumour_17",
    "They say a gang has turned up near Savent and robs the grain carts.",
    what: "A rumour spread by the mod My Mod", knownIds: new[] { "village_V3_2" });
```

To twój fakt — `Embodiment.AddFact(modId, stagingId, text)`: Jedna linia o tym, co naprawdę się stało. Postaci później mówią z faktów, a wydarzenia są napisane z nich, więc nie umieszczaj tam planów ani przypuszczeń. Odbierz ją z `Embodiment.RemoveFact(modId, stagingId, text)`.

| Dodawane | Jak ją odzyskać? |
|---|---|
| `Embodiment.Stage`, `Embodiment.StageText` | `Embodiment.Cancel(modId, stagingId)` lub `Embodiment.CancelOwn(modId, key)` |
| `Embodiment.AddFact` | `Embodiment.RemoveFact(modId, stagingId, text)` |

### Wydarzenia

Subskrybuj: `AIInfluenceApi.Embodiment.Events.<Event> += ...`.

| Wydarzenie | Kiedy |
|---|---|
| `Checking` (`StagingCheck`) | Przed przyjęciem scenariusza w fazie; może zostać odrzucony (zob. powyżej). `Staging.Id` jest nadal `null`, identyfikatorów istot, które mają zostać wypełnione, nie wiadomo jeszcze |
| `Accepted` (`StagingInfo`) | Akceptowano scenariusz: istnieją jego istoty, jego czyny są w kolejce, jego zegarki są ustawione |
| `NotStaged` (`StagingRefusal`) | Przeczytaliśmy tekst i nic z niego nie wyszło: nic do zaprezentowania, silnik wszystko wypuścił, dodatek odmówił, albo wniosek o AI się nie udał. `Reasons` są w języku angielskim (może być puste) |
| `FactRecorded` (`StagingFactInfo`) | W grze naprawdę coś się wydarzyło. |
| `RunEnded` (`StagingRunEvent`) | Wpis zakończył się: zegarek się spełnił lub czyn został przeprowadzony (`done`), lub to nie powiodło się (`failed`, przyczyna jest w `FailReason`). Wpisy skrócone do końca scenariusza etapów nie są zgłaszane po jednym — `Closed` W zamian |
| `Closed` (`StagingInfo`) | Scenariusz zaplanowany zaczął się rozwijać: samodzielnie, z końcem swojej misji lub wydarzenia, przez ustawienia lub przez `Cancel` |
| `Noticed` (`WorldNotice`) | Gra zgłosiła coś, czy jakiś scenariowy scenariusz oczekiwał na to. |

`WorldNotice` jest to sam strumień raportów gry z których zegarki pracują, zebrany w jednym miejscu: `Kind` (`WorldNoticeKinds`), `HeroId`, `PartyId`, `SettlementId`, `ItemId`, `Amount`, `What`, `Text`.

| `Kind` | Co się stało? |
|---|---|
| `sold`, `bought` | Gracz sprzedał lub kupował towary na rynku rozrachunku (`ItemId`, `Amount`, `SettlementId`) |
| `given`, `received` | Gracz dał lub otrzymał złoto (`ItemId` = `null`) lub towary: bohater gry, grupa żołnierzy, osiedlenie, rezydent |
| `prisoners_handed`, `recruited` | Gracz przekazał więźniów lub rekrutowanych ludzi w osadnictwie`Amount` |
| `tournament_won`, `entered` | Gracz wygrał turniej; zawarł rozstrzygnięcie |
| `captured`, `freed`, `died` | Bohater gry został uwięziony, jest ponownie wolny (jak — w `Text`), zmarł |
| `built`, `cleared` | Budynek został ukończony w mieście`What`; schronienie przestępców zostało wyczyszczone |
| `talked`, `settled` | Gracz rozmawiał z rezydentem oznaczonym dla sprawy; ktoś zrobił to, co zadanie poprosiło ich |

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

## 🔔 Zdarzenia

Przetwarzacze działają na głównym nitku (z wyjątkiem `ReplyReceived` i `DiplomacyChecking`, patrz poniżej). Wyjątek w jednym obsłudze nie wpływa na pozostałe lub mod (jest zapisane, pierwsze 3 razy).

| Wydarzenie | Kiedy |
|---|---|
| `Events.NpcSpoke` (`NpcLine`) | Wydano linię NPC: okno dialogu lub kręg sceny (w tym NPCs rozmowy między sobą). |
| `Events.PlayerSpoke` (`PlayerLine`) | Gracz powiedział coś do NPCs w oknie lub w kółku. |
| `Events.WorldEventAdded` (`WorldEventInfo`) | Dodał się wydarzenie światowe (z modem lub modułem dodatkowym). |
| `Events.ReplyReceived` (`NpcReply`) **(API 2)** | Odpowiedź modelu dotarła, jej działania nie zostały jeszcze przeczytane; lista poleceń może być edytowana. Nie główny wątek. |
| `Events.NpcLineApplied` (`NpcLine`) **(API 2)** | Działania linii są stosowane: relacje, transfery, decyzje, wbudowane i dodatkowe działania modułu. |
| `Events.IntimacyHappened` (`IntimacyInfo`) **(API 2)** | Odbyła się intymna interakcja gracza z NPC; koncepcja została już podjęta (pisanie romansu). Spotkanie dwóch postaci niezależnych nie wywołuje zdarzenia. Wpisz je do dziennika za pomocą `Family.NoteIntimacy`. W oknie dialogowym pojawia się po działaniu modułu dodatkowego linii i przed `NpcLineApplied`. |
| `Events.MarriageHappened` (`MarriageInfo`) **(API 2)** | AI Influence Ożeniła się z dwoma bohaterami. |
| `Events.RequestStarted` / `Events.RequestFinished` (`AiRequestInfo`) **(API 2)** | Wysłano / zakończyło się wniosek tekstowy do AI: linie rozmowy, wydarzenia światowe, oświadczenia, listy, wyroki i reszta. |
| `Events.HeroDied` (`DeathInfo`) **(API 2)** | Zmarł bohater gry. |
| `Events.BecameHero` (`PromotionInfo`) **(API 2)** | Mieszkający lub żołnierz stał się bohaterem gry: ich id zmienił się z `scene_agent_N` na id bohatera gry. |
| `Events.StatementMade` (`KingdomStatementInfo`) **(API 2)** | Władca wydał publiczne oświadczenie. |
| `Events.DiplomacyChecking` (`DiplomacyActionInfo`) **(API 2)** | AI władcy jest w stanie podjąć działanie dyplomatyczne; ustawione `Cancel = true` aby go powstrzymać. **Może być poza głównym tematem**: decyduj na podstawie własnych danych. |
| `Events.DiplomacyTaken` (`DiplomacyActionInfo`) **(API 2)** | Władca AI podjął dyplomatyczne działania. |
| `Events.LawsChanged` (`LawChangeInfo`) **(API 2)** | Władca AI zmienił prawa królestwa. |
| `Events.LetterDelivered` (`LetterInfo`) **(API 2)** | Do gracza dotarło pismo z NPC . |
| `Events.DiseaseAppeared` (`DiseaseInfo`) **(API 2)** | Pojawiła się choroba `Origin`: `event` (wybuch wydarzenia światowego), `seasonal`, `spread` (przeniesiona do nowego miejsca), `mod`. |
| `Events.HeroFellIll` / `Events.HeroRecovered` (`HeroDiseaseChange`) **(API 2)** | Bohater gry zachorował / odzyskał. Śmierć z powodu choroby następuje wraz z `HeroDied` i `Kind = "Disease"`. |
| `Events.QuarantineChanged` (`QuarantineInfo`) **(API 2)** | Wprowadzono kwarantynę, podniosono ją lub wygasły (`Quarantined`, `EndDay`). |
| `Events.HerbsBought` (`HerbPurchaseInfo`) **(API 4)** | Ktoś kupował zioła: gracza lub bohatera gry AI, lordu, wybitnego lub szefa dla swoich mieszkańców wioski (`ByAi`), na ochronę lub kurs (`Purpose`: `protection`/`treatment`), gdzie, które, ile pakietów (zaokrąglonych dla żołnierzy) i za ile, kto jest leczony (`PatientId`). Karawana płacąca z torebki nie podnosi żadnego: nie ma bohatera gry. |
| `Events.TreatmentStarted` (`TreatmentStartInfo`) **(API 4)** | Kurs rozpoczął się: bohater gry lub żołnierze / więźniowie grupy żołnierzów, gdzie, pielęgnacja lub zioła, leczenie lub tylko utrzymywanie (`HoldsOnly`), dni, cena, kto zaczął (`Origin`: `player`, `ai`, `mod`). |
| `Events.HospitalLevelChanged` (`HospitalLevelInfo`) **(API 4)** | Szpital lub pielęgniarka zmieniła swój poziom: zbudowana, uszkodzona w oblężeniu, ustawiona przez mod. |
| `Events.HerbsRanOut` (`HerbShortageInfo`) **(API 4)** | Miejsce zużyło zioło: pozostało mniej niż 0,2, nawet kurs jednego żołnierza. Dla zwykłych ziół (`Strength` 1) nie ma tam leczenia szpitalnego, dopóki nie przyjdą nowe. |

`NpcLine`: `SpeakerId` (ID bohatera gry; dla rezydenta — `scene_agent_N`), `SpeakerName`, `SpeakerIsHero`, `Text`, `AddressedId`, `ListenerHeroIds`, `Place` (`DialogueWindow` / `SceneCircle`), `PlayerPresent`, `SettlementId`, `Actions` (włącza się akcje linii jako polecenia, np. `attack:main_hero`, `mod:`).

`PlayerLine`: `Text`, `AddressedId`, `ListenerHeroIds`, `Place`, `SettlementId`.

`IntimacyInfo`: `NpcId`, `PartnerId` (gracz jest `main_hero`), `Conceived` (niezależnie od tego, czy rozpoczęła się ciąża), `MotherId`, `FatherId` (`null` dla pary płci tej samej), `SettlementId` (gdzie gracz jest; `null` na mapie), (API 6) `Id` (każda interakcja jest własna, również dwie z jednej pary w jeden dzień; to samo w każdym obsługującym), `Day` (czas kampanii w dniach, z frakcją).

`MarriageInfo`: `FirstId`, `SecondId`, `PlayerInvolved`.

`AiRequestInfo`: `Id` (to samo na początku i na końcu), `Kind` (`dialogue` — linia rozmowy, w przeciwnym razie nazwa zadań: `dynamic_event_generation`, `npc_letter_response`, `settlement_verdict`...; `raw` — nieznana), `Subject` (dla `dialogue`: nazwa mówcy), `Success`, `Seconds`, `ReplyText` (surowa odpowiedź modelu; tylko w `RequestFinished` i tylko na sukces). Sam AI prompt nigdy nie jest wydany. Wnioski o obrazy, filmy i wypowiedzi nie są uwzględnione.

`DeathInfo`: `HeroId`, `Kind` (`OldAge`, `Childbirth`, `Disease`, `Battle`, `Execution`, `Murder`, `Roleplay`...), `KillerId` (zabojownik, jak go ludzie znają; ukryty zabójca nie jest ujawniony), `SettlementId`, `WasRuler`, `CampaignDay`.

`PromotionInfo`: `OldId`, `HeroId`, `Name`, `SettlementId`.

`DiplomacyActionInfo`: `Action` (`DeclareWar`, `ProposePeace`, `AcceptPeace`, `ProposeAlliance`, `DemandTribute`, `ExpelClan`, `GrantFief`…), `KingdomId`, `TargetKingdomId`, `TargetClanId`, `SettlementId`, `Reason`, `Cancel`.

`LawChangeInfo`: `KingdomId`, `Changes` (`Kind`, `LawId`, `Name`). `LetterInfo`: `FromId`, `Text`.

Porządek wydarzeń dla jednej linii. `RequestStarted` → `RequestFinished` → `ReplyReceived` → `NpcSpoke` → `NpcLineApplied`. W oknie dialogowym `NpcSpoke` pojawia się przed efektami linii i `NpcLineApplied` po nich. Ślub lub walka, która zaczyna się, gdy okno się zamyka, zdarza się później: dla ślubów istnieje `MarriageHappened`. W kręgach `NpcSpoke` i `NpcLineApplied` pojawiają się jedna po drugiej, obie po efektach.

"Czekając na odpowiedź": uruchomić `RequestStarted`, zatrzymać `RequestFinished` z tym samym `Id`.

---

## ⚠️ Zasady

- **`modId` — 1–60 znaki**: litery łacińskie, cyfry, `_ . -`. To samo w każdym dzisiejszym modzie. `AIInfluenceApi.UnregisterAll(modId)` usuwa wszystko, co jest twoje (prawidła, funkcje, działania, kolejka, dane świata, identyfikator, blok liter) z wyjątkiem subskrypcji zdarzenia.
- Można się zarejestrować w dowolnym momencie, w tym w `OnSubModuleLoad` — przed kampanią. Połączenia z danymi (`Npcs`, `World`, `Scene`) wymagają uruchomienia kampanii. Rejestracja trwa przez całą sesję gry; rejestracja z tą samą nazwą zastępuje starą.
- Wydarzenia są zwykłymi C# `event`s. Subskrybuj raz (np. w `OnSubModuleLoad`). W przypadku `+=` w `OnSessionLaunched` procesor uruchamia się dwa razy po drugim obciążeniu kampanii; `UnregisterAll` nie usuwa subskrypcji.
- Działania są oferowane w dwóch rodzajach rozmowy: `Conversation` (gracz bierze udział) i `Background` (NPCs rozmowa między sobą w scenie, gracz nie jest blisko). Działanie dotyczące sprawdzania gracza `turn.PlayerPresent` w `IsAvailable`. Listy i rozmowy na odległość nie mają żadnych działań; notatki i kontekstowe zmiany są w każdym rodzaju (patrz `turn.Kind`).
- Nie umieszczaj `AIInfluence.Modding.dll` w folderze mod reference it only (`Private = false`). Druga kopię załadowana ma własny pusty magazyn: nic nie osiąga promptu sztucznej inteligencji, bez błędów.
- Funkcje prasowe AI (`RegisterCharacterNotes`, `RegisterTurnContext`, `IsAvailable`) i rozwiązywanie identyfikacji mogą zostać wyłączone z głównego wątku. Tylko czytanie, szybko, bez zmian w grze. Wyjątek w nich po prostu zostawia tekst i jest zapisan.
- Napiszcie tekst na angielski, jak reszta AI InfluenceAI odpowiada w języku gry samodzielnie.
- Przerwy linii są zjednoczone do `\n`. Tekst promptowy AI (prawa świata, notatki znaków, kontekst zwrotu, zasady bitwy i notatki) nigdy nie jest cięty, ani krótkie pola (opisy, powody, lokalne wiadomości i podobne): długość tekstu nigdzie nie jest ograniczona. Trzymaj to krótko long text kosztuje graczowi czas i pieniądze.
- W mod log (`logs/mod_log.txt`) wszystko związane z API jest oznaczone `[MOD_API]`.

---

## 🧪 Szybki test w grze

1. Zarejestruj światowe rządy i rozpocznij kampanię.
2. Zapytaj każdego NPC o to, co mówi reguła — powinni to wiedzieć jako część świata.
3. Subskrybuj `Events.NpcSpoke` i pokaż `line.Text` z `InformationManager.DisplayMessage` — wiadomość pojawi się z każdym wierszem.

---

## 📜 Historia zmian API

Najnowszy pierwszy. Liczba w zawieszeniach jest `AIInfluenceApi.Version`.

API 9 · Wydarzenia cyklu życia i postępu Quest, kontrole uczestników, kontrole ruchu, ładunku i wersji w czasie eksploatacji.

**AI Influence 8.0.1 (API 8)**
- Sekcja "AI działa na świecie" `AIInfluenceApi.Embodiment` (Wcześniejsza wersja: odczytywanie scenariuszy, wydarzeń (`Accepted`, `NotStaged`, `FactRecorded`, `RunEnded`, `Closed`), Raporty gry jako jeden strumień (`Noticed`), odmowa (`Checking`) i anulowanie (`Cancel`), Twój scenariusz z gotowego projektu (`Stage`) lub z tekstu poprzez AI (`StageText`), fakty własne.
- `Features.WorldActions`, `Features.AdvancedQuests`.

**AI Influence 7.1.4 (API 7)**
- API wersja niezmieniona. Wszystkie limity długości tekstu w API zniknęły. 300 znaków na dowód (`Actions.QueueForNextReply` i ostatnia lista poleceń odpowiedzi po `ReplyReceived`): wcześniej długie polecenie (np. długie `reason`) było cicho rzucane w całości. Notatki historii, opisy bohaterów gry, listy, powody spotkań, nastroje, lokalne wiadomości i wydarzenia, choroby, linie gracza i działania w scenie, słowa do kapitana i powody bitwy, opisy akcji i porządku nie są już wycięte. `Actions.Register` nie rzuca już na długie `Description`/`Usage`, ani `World.SetDefaultData` na dane ponad 200000 chars. Nazwa i format `modId` pozostają niezmienione.

**AI Influence 7.1.3 (API 7)**
- `Npcs.Initialize(modId, heroId)` — tworzyć dane bohatera gry AI Influence w każdej chwili, gdy moduł dodatek tego potrzebuje, bez oczekiwania na to, aż bohater gry zbliży się do gracza.

**AI Influence 7.1.2 (API 6)**
- Wersja API nie zmieniła się (na razie `6`): nie ma nowych członków, tylko zachowanie istniejących zmieniło się.
- Limity długości tekstu promptowego AI w modułach dodatkowych zniknęły: `Prompt.SetWorldRules` (było 3000 chars), `Prompt.RegisterCharacterNotes` i `Prompt.RegisterTurnContext` (było 1500), `Battle.SetRules` (było 3000) i `Battle.SetCommanderNote` (było 1500). Tekst nie jest już wycięty. Każdy NPC otrzymuje zasady świata w każdej prośbie, więc długi tekst kosztuje graczowi czas i pieniądze: trzymać go krótkim.
- Ograniczenia dotyczące krótkich obszarów (opisy, powody, lokalne wiadomości, opis bohatera gry, litery i podobne) pozostają niezmienione.

**AI Influence 7.1.1 (API 6)**
- Bitwa: wojska dowodzące, sekcja `AIInfluenceApi.Battle`.
- Urodziny i rodzina.
- `Npcs.RequestMeeting` z powodem odmowy (`MeetingRefusal`), `Npcs.HideDialogStats`.
- `IntimacyInfo`: `Id` i `Day`.

**AI Influence 7.1.0 (API 5)**
- `NpcBond.Escalation` Zlikwidowano: mod nie ma już eskalacji.
- Model wybiera działania modułu dodatkowego w polu `mod` formularza `deeds`.

**AI Influence 7.0.5 (API 4)**
- Szpitale, zioła i leczenie: `Hospitals`, kursy i ochrona w `Diseases`.
- Wydarzenia `HerbsBought`, `TreatmentStarted`, `HospitalLevelChanged`, `HerbsRanOut`.

**AI Influence 7.0.3 (API 3)**
- Listy: `Npcs.SetAllowsLetters`, `Npcs.BlockLetters`, `NpcKnowledge.AllowsLetters`.

**API 2**
- Wszystko oznaczone (API 2) w tekście: relacje i nastroje, piszenie zaufania, romans i opis bohatera gry, spotkania i listy od bohatera gry , wydarzenia światowe i wiadomości lokalne, dane światowe dotyczące konwersji, scena, choroby, edycja działań odpowiedzi, większość wydarzeń.
- Notatki postaci przeniosły się po historii rozmowy: nie dotykają już pamięci pamięci podręcznej.

**API 1 (AI Influence 7.0)**
- Pierwsza wersja: czytanie NPC i dane o świecie, zasady świata, notatki znaków, kontekst zwrotny, własne działania, wydarzenia linii.


## Sygnatury i typy danych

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
