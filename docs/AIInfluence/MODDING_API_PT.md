# 🧩 AI Influence · API 9

[Русский](MODDING_API.md) · [English](MODDING_API_EN.md) · [简体中文](MODDING_API_ZH.md) · [Deutsch](MODDING_API_DE.md) · [Français](MODDING_API_FR.md) · [Italiano](MODDING_API_IT.md) · [Español](MODDING_API_ES.md) · [Português do Brasil](MODDING_API_PT.md) · [日本語](MODDING_API_JA.md) · [한국어](MODDING_API_KO.md) · [Türkçe](MODDING_API_TR.md) · [Polski](MODDING_API_PL.md) · [Українська](MODDING_API_UK.md) · [Nederlands](MODDING_API_NL.md) · [العربية](MODDING_API_AR.md) · [हिन्दी](MODDING_API_HI.md) · [Bahasa Indonesia](MODDING_API_ID.md) · [Tiếng Việt](MODDING_API_VI.md) · [ไทย](MODDING_API_TH.md) · [繁體中文](MODDING_API_ZH_TW.md)


A API do AI Influence permite que outros mods consultem a personalidade, as memórias, as relações e o conhecimento dos NPCs, além dos eventos do mundo e dos diálogos. Um mod complementar pode fornecer regras, dados dos personagens, contexto e ações, mudar as ações de uma resposta e dar aos NPCs motivos para abordar o jogador ou escrever para ele. O texto adicional preserva o cache de instruções do provedor.

Os backends (Player2, OpenRouter, etc.), as chaves e as próprias instruções não fazem parte do API.

---

## 📦 Instalação

1. Referência `Modules/AIInfluence/bin/Win64_Shipping_Client/AIInfluence.Modding.dll` no seu projeto. Você não precisa copiar o DLL em seu mod: AI Influence carrega-o.
2. No seu mod `SubModule.xml`:

```xml
<DependedModules>
  <DependedModule Id="AIInfluence" />
</DependedModules>
```

3. Espaço de nomes `AIInfluence.Modding`, ponto de entrada — classe estática `AIInfluenceApi`.

`AIInfluence.Modding.dll` não é obfuscada e não tem referências de jogo: pode-se abrir em qualquer decompilador e construir contra ele sem Bannerlord. `AIInfluence.dll` Não se faça referência direta a ela nem se chamem os seus tipos através da reflexão: os nomes mudam de construção para construção.

Versão do contrato: `AIInfluenceApi.Version` (agora `9`). Só são adicionados novos membros. A exceção é 7.1.0 (API 5): `NpcBond.Escalation` foi removido (o mod não tem mais escalada), e o modelo escolhe ações de módulos adicionais no campo `mod` do formulário `deeds` (ver secção 4). Tudo o novo na versão 2 é marcado (API 2) abaixo, na versão 3 (AI Influence 7.0.3) (API 3), na versão 4 (AI Influence 7.0.5) (API 4).

---

## API 9 · Missões, movimentação nas cenas e comboios

Ligue para API no fio do jogo após carregar uma campanha. Referência à DLL enviada com AI Influence. Para um alvo de construção API 9, verifique `AIInfluenceApi.RuntimeVersion` e `IsReady`. Se você suportar instalações mais antigas, verifique `typeof(AIInfluenceApi).GetNestedType("Quests") != null` antes de inserir um método separado que faça referência a API 9 tipos. O compilador inclui a constante `Version`.

### AIInfluenceApi.Quests

O API funciona com missões ativas AI Influence, incluindo as criadas por outros mods. Guarde o ID retornado por `CreateQuest`. Um número válido `modId` identifica o chamador e não confere a propriedade exclusiva de uma busca. Utilize 1–60 letras, dígitos, pontos, subtítulos ou hífens ASCII. Identificadores inválidos lançar `ArgumentException`.

| Liga-me | Comportamento |
|---|---|
| `CreateQuest(modId, draft)` | Requer `Features.AdvancedQuests`, um doador vivo NPC, título e descrição. As identidades de alvo opcionais e as identidades completas devem identificar os vivos NPCs. Prêmio 0–50000. Os objetivos têm rótulos únicos e metas positivas. Retorna um ID ou null. |
| `GetActiveQuests()`, `GetQuest(id)` | Impressão de missões ativas ou uma única imagem. Lista vazia ou nula quando não está disponível. A imagem contém a descrição e os contadores, não o diário inteiro. |
| `UpdateQuest(modId, id, message)` | Adiciona uma entrada no diário. A criação e as atualizações de texto usam o pipeline de busca existente e podem solicitar cenário em fase de IA. |
| `SetQuestProgress(modId, id, label, current)` | Estabelece o valor absoluto de um objetivo nomeado a partir de zero através de seu objetivo. Chegar ao alvo não completa a missão. |
| `CompleteQuest`, `FailQuest` | Aplique o resultado habitual da busca. Passar ID de mod, ID de missão e um motivo opcional. O sucesso preenche os restantes contadores. |
| `CancelQuest`, `RemoveQuest` | Termina uma missão ativa através da cancelamento Bannerlord e feche seus cenários em fase ligados. Cancelar registos do resultado no histórico do doador. Remova essa entrada. Nem apague o diário do jogo nem as economias mais antigas. |

Retorna uma alteração recusada `false`. Subscrever-se a `QuestChanged` para `created`, `updated`, `progress`, `completed`, `failed`, `timed_out`, `cancelled` e `removed`. `QuestProgressChanged` Não pode ser transportada apenas alterações no contador. Leia `change.Quest.Goals` e `change.Label`. Quest escreve durante estas chamadas de volta são rejeitadas. Agendar alterações de acompanhamento para uma partida posterior. Desinscreva-se com o mesmo delegado. Rastrear cenários em fase ligados com `Embodiment.GetBySource("quest:" + id)`.

### AIInfluenceApi.Embodiment

Para um cenário escalonado criado pelo seu mod use o seu `Id` e o local `BeingDraft.Ref`. Verificar `Pending`, `Accepted` e `Problems` antes de emitir ordens. Um projecto pode ser aceito em parte. Permanecer a identificação do cenário em fase separada da identificação da missão. O exemplo cria dois registros independentes. Liga `RecordDelivery` apenas após verificar a quantidade entregue.

| Liga-me | Comportamento |
|---|---|
| `Redirect(modId, id, reference, settlementId)` | Alterar o destino da primeira ordem de localização aberta e os relógios de chegada correspondentes. Passa-me uma identificação real. |
| `SetOrder(modId, id, reference, order, settlementId)` | Substitui a ordem de localização atual na próxima marca. As ordens apoiadas são `go_to`, `stay`, `patrol`, `defend`, `deliver`. Uma pessoa a pé apoia as duas primeiras. A entrega requer carga. |
| `SetCargo(modId, id, reference, itemId, amount)` | Coloca um comércio de bens ou alimentos numa quantidade absoluta. Usa um ID de jogo. Um único comboio criado deve estar dentro de um assentamento com estoque suficiente. O Zero devolve as mercadorias. `Cargo` se for o manifesto registado, os bens reais podem ser consumidos. |
| `RemoveBeing(modId, id, reference)` | Pára os passos do participante. Os objetos de cena e os marcadores residentes deixam o cenário escenificado. Os heróis permanentes sobrevivem. Os grupos de tropas criados podem ser `Returning` antes de `Gone`. Não há eliminação de um herói do jogo de campanha. |
| `MoveNpc(modId, heroId, x, y, z)`, `StopNpc(modId, heroId)` | Use um herói de jogo de IA presente e disponível e um ponto acessível na cena atual de assentamento. Coordenadas são coordenadas de cena. A caminhada termina na chegada, interrupção, limpeza do local ou depois de 120 segundos. Só o que chama pode parar a sua caminhada. |

Um resultado verdadeiro significa que o comando foi aceito. Para obter resultados reais, verifique `Events.RunEnded` com `Run.State == "done"` e o nome de observação `arrives`, `destroyed`, `captured` ou `dies`. As notificações gerais utilizam `Events.Noticed` com `captured` ou `died`. Cancelar um cenário em cena deixa a sua busca ativa. Uma entrada em revistas mundiais é gerida separadamente através de `World.PublishEvent` e `World.RemoveEvent`.

### C# exemplo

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

## ⚡ Exemplo rápido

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

## 📖 Consultar o conhecimento da IA

Uma campanha deve estar em andamento: verifique `AIInfluenceApi.IsReady`, caso contrário, as chamadas serão lançadas `InvalidOperationException`. Chama do fio principal do jogo. Tudo é devolvido como uma cópia. Alterar não faz nada com o mod.

| Liga-me | Retorno |
|---|---|
| `Npcs.Get(heroId)` | O herói do jogo `NpcKnowledge`, ou `null` quando AI Influence ainda não tem dados para eles (ninguém falou com eles, nenhum conhecimento foi criado). |
| `Npcs.GetRelations(heroId)` **(API 2)** | `NpcRelations`: A confiança e o romance do herói do jogo em relação a todos com quem lidou, e o seu humor com as suas causas. `null` Quando não há dados. |
| `Npcs.GetKnownWorldEvents(heroId)` | Eventos mundiais que este herói do jogo conhece, mais próximos primeiro. **A mesma seleção que em seu prompto de IA**: importância 1–4, reino, distância, declarações dos governantes. |
| `World.GetEvents(includeExpired)` | Todos os acontecimentos mundiais (a revista World Events). |
| `World.GetRecentStatements(count)` | As últimas declarações dos governantes, as últimas primeiro. |
| `World.GetKingdomLaws(kingdomId)` **(API 2)** | Leis que um governante de IA promulgou no reino que estão em vigor (`KingdomLawInfo`: `Id`, `KingdomId`, `Name`, `Description`). |
| `World.GetSettlementDiseases(settlementId)` **(API 2)** | Doenças em um assentamento (`SettlementDiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity`, `Quarantined`). |
| `AIInfluenceApi.Features` **(API 2)** | Quais sistemas o jogador tem: `Enabled` (a mod), `Diplomacy`, `Diseases`, `WorldEvents`, `Voice`. Sem AI Influence — todos `false`. |
| `AIInfluenceApi.ModVersion` | AI Influence versão, por exemplo `"7.0.0"`. |

`NpcKnowledge` campos:

- Caracter (vazio até que a IA o crie ]] geralmente após a primeira conversa): `Personality`, `Backstory`, `SpeechQuirks`, `CognitiveStyle`, `Drives`, `Values`, `SocialBehavior`, `Religion`, `Naivety`, `Reputation`, `PersonalSecret` (o próprio segredo do personagem), `SampleLines`, `CharacterDescription` (descrição do Editor de Conteúdo ou um módulo adicional).
- **Letras (API 3)**: `AllowsLetters` — se o herói do jogo escreve para o jogador de sua própria vontade (a caixa Editor de Conteúdo "Envia as cartas do jogador"; o herói também pode alterá-lo em conversa).
- **Arquetipo e quadros**: `Archetypes` (identificadores de arquetipo de `archetypes.json`), `Morality`, `Profanity`, `Piety`, `Voice`.
- **Conhecimento**: `KnownInformation` e `KnownSecrets` listas de `KnownFact` (`Id`, `Text` — como a IA lê, `Category` — categoria de informação ou nível de acesso secreto).
- **Memória**: `ConversationHistory` o histórico de conversa armazenado exatamente como ele entra no prompt da IA (linhas, fala ouvido, `[System: …]` e `[Event: …]` notas); `Memories` — páginas do Livro de Memória; `RecentEvents` — eventos de campanha que o herói do jogo notou; `HeardWorldEventIds` — ids de eventos mundiais que eles ouviram.
- **Outras**: `IsSick`, `Diseases`, `LastConversationDay` (dia da campanha da última palestra, `-1` — nunca).

`NpcRelations` **(API 2)**: `HeroId`, `Bonds` (uma lista de `NpcBond`), `With(id)` — o vínculo com uma pessoa, `Mood` e `MoodReason` (um breve resumo: `calm`, `grieving`, `mixed: proud and grieving`), `MoodCauses` (`Feeling`, `Reason`, `Lifts` — levanta o humor ou pesa sobre ele, `Strength` 1–3, `StartDay`, `Days` .

`NpcBond`: `WithId` (o jogador é `main_hero`), `Trust` (0–1), `Interactions`, `LastTalkDay`, `ClaimedName` (o nome dado por esta pessoa), `Romance` (0–100), `LastRomanceDay`, `LastIntimateDay`.

`WorldEventInfo`: `Id`, `Type`, `Title`, `Description`, `Importance` (1–4), `CreatedDay`, `ExpiresDay`, `IsExpired`, `PlayerInvolved`, `KingdomIds`, `HeroIds`, `SettlementIds`, `Updates` (como se desenvolveu o evento), `Statements` (declarações dos governantes sobre o assunto).

---

## ✍️ Alterar dados

Trilho principal, campanha em curso.

**NPCs**

| Liga-me | O que faz |
|---|---|
| `Npcs.Initialize(modId, heroId)` **(API 7)** | Cria os dados do herói do jogo AI Influence (seu arquivo JSON) agora mesmo — da mesma maneira que o mod faz por si mesmo quando o herói do game se aproxima do jogador (membros do clã, grupos de tropas e exércitos próximos): o registro do herói de jogo, as informações e segredos que eles conhecem, o arquivo guardado. Depois disso `Npcs.Get` retorna o herói do jogo, e os métodos que precisam de "dados para o herói de jogo" (`AddHistoryNote`, `AdjustTrust` e outros) funcionam. Um herói do jogo que já tem dados é deixado como está. A IA escreve os textos dos personagens na primeira palestra, como de costume. `false` — Não há tal herói vivo, ou é o jogador. Ficha principal. |
| `Npcs.AddHistoryNote(modId, heroId, text)` | Aplica-se `[Event: text]` ao final da história do herói do jogo. O herói do jogo vai lembrar-se disso em todas as conversas posteriores. `false` Quando ainda não há dados para o herói do jogo. |
| `Npcs.AdjustTrust(modId, heroId, withId, delta)` **(API 2)** | Mudança a confiança do herói do jogo em uma pessoa (resultado mantido dentro de 0–1; o jogador é `main_hero`). Retorna o novo valor ou `null`. |
| `Npcs.AdjustRomance(modId, heroId, withId, delta)` **(API 2)** | Altera o nível de romance do herói do jogo em relação a uma pessoa (0–100). Retorna o novo valor ou `null`. |
| `Npcs.AddMood(modId, heroId, mood)` **(API 2)** | Dá ao herói do jogo uma causa de humor (`MoodDraft`: `Feeling` — uma ou duas palavras em inglês, `Reason`, `Lifts`, `Strength` 1–3, `Days` 0.25–30). Ele desaparece por si mesmo após `Days` dias; um herói de jogo mantém no máximo cinco causas, o mais fraco vai primeiro. |
| `Npcs.SetCharacterDescription(modId, heroId, text)` **(API 2)** | A descrição do herói do jogo — o mesmo campo que o Editor de Conteúdo escreve; a IA constrói e mantém o personagem ao seu redor. Para personagens canônicos do seu cenário. Cria os dados do herói do jogo quando ainda não existem. |
| `Npcs.GrantInformation(modId, heroId, infoId)` **(API 2)** | O herói do jogo aprende uma entrada de `world_info.json` por id. `false` Quando não há tal entrada. |
| `Npcs.GrantSecret(modId, heroId, secretId)` **(API 2)** | O herói do jogo aprende um segredo de `world_secrets.json` por id. |
| `Npcs.RegisterIdResolver(modId, oldId => newId)` **(API 2)** | Para mods que renomeiam ou substituíram heróis: quando o modelo nomeia uma identificação que o jogo não conhece mais, AI Influence pede-lhe a identificação atual (retorna `null` quando você não a conhece). Chamado a partir de qualquer fio: só procure em seus próprios dados, rápido. |
| `Npcs.RequestMeeting(modId, heroId, reason)` **(API 2)** | O herói do jogo procura o jogador por sua razão: vem falar quando está perto, caso contrário envia um mensageiro como a própria iniciativa de AI Influence NPC. A razão (em inglês) é contada ao herói do jogo apenas naquela palestra. `false` quando o herói do jogo não pode (morto, prisioneiro, outra solicitação está esperando). (API 6) A sobrecarga `RequestMeeting(modId, heroId, reason, out MeetingRefusal refusal)` diz por que: `None` (tomada), `NoHero` (nenhum herói do jogo, ou o jogador), `Dead` `Prisoner`, `PlayerUnreachable` (o jogador é um prisioneiro e o mensageiro deste herói do game já não conseguiu encontrá-los), `Busy` (outro herói do games — qualquer — já está no caminho para o jogador ou aguarda a conversa para abrir; ele passa, pergunte mais tarde), `NoReason` (razão vazia). |
| `Npcs.HideDialogStats(modId, heroId, hidden = true)` **(API 6)** | Esconde (ou mostra novamente, `hidden = false`) a relação / confiança / romance gauges ao lado do nome do herói do jogo na janela de conversa — para um mod que mostra seu próprio painel para seus heróis. Escondido enquanto pelo menos um mód o esconde. Não guardado — restabelecer após o carregamento. `Npcs.AreDialogStatsHidden(heroId)` Diz se está escondido agora. Qualquer fio. |
| `Npcs.SendLetter(modId, heroId, text, delayHours)` **(API 2)** | Uma carta com o seu texto do herói do jogo chega ao jogador após `delayHours` horas (0–240). O herói do jogo lembra-se de tê-lo escrito. |
| `Npcs.SetAllowsLetters(modId, heroId, allow)` **(API 3)** | Transforma as próprias cartas do herói deste jogo para o jogador com ou sem a mesma caixa "Envia as cartas do jogador" como no Editor de Conteúdo (`NpcKnowledge.AllowsLetters`). Mantive-me no cofre. O herói do jogo pode alterá-lo em uma palestra posterior ("escrever para mim" / "pare de escrever"). Em média, o herói do jogo * pode * escrever; com que frequência é até as configurações de iniciativa NPC (e o herói de jogo precisa de várias conversas com o jogador). Não toca cartas já no caminho, responde às cartas do jogador, heróis no grupo de tropas ou exército do jogador (eles aparecem pessoalmente) ou `SendLetter`. Cria os dados do herói do jogo quando ainda não existem. `false` Quando não há tal herói de jogo. Ficha principal. |
| `Npcs.BlockLetters(modId, block)` **(API 3)** | Impede todos NPCs de escrever para o jogador por sua própria vontade enquanto o seu mod mantém o bloco, seja o que for que a caixa de cada herói do jogo diga: por exemplo, enquanto o jogador está no mar ou em sua masmorra. Uma iniciativa já em vias de ser escrita também é abandonada. As mesmas exceções que `SetAllowsLetters`, e `RequestMeeting` ainda são válidas. Não guardado — Configurar novamente após o carregamento, se for necessário. Vários mods podem bloquear ao mesmo tempo: as cartas retornam quando nenhuma. `Npcs.LettersBlocked` Diz se alguém bloqueia agora. Qualquer fio. |

Mundo

| Liga-me | O que faz |
|---|---|
| `World.PublishEvent(modId, draft)` | Publica um evento mundial (`WorldEventDraft`: `Title`, `Description`, `Type`, `Importance` 1–4, `KingdomIds`, `HeroIds`, `SettlementIds`, `PlayerInvolved`). Ele entra no diário e se espalha para NPCs por importância, exatamente como eventos que o mod escreve. Retorna a identificação; o evento é adicionado em segundo plano, `Events.WorldEventAdded` dispara quando está em. |
| `World.ReportLocalNews(modId, news)` **(API 2)** | Notícias locais: algo que aconteceu em um assentamento (`LocalNewsDraft`: `Description`, `SettlementId`, `HeroId` — a quem aconteceu) se espalha para os heróis próximos como um de seus eventos recentes, como torneios e casamentos. Não vai para o diário. |
| `World.SetDefaultData(modId, file, text)` **(API 2)** | Os seus próprios dados mundiais para novas campanhas em vez da Calradia incorporada veja abaixo. |

Ações

| Liga-me | O que faz |
|---|---|
| `Actions.QueueForNextReply(modId, speakerId, command)` **(API 2)** | Adiciona um comando à próxima resposta deste NPC, como se o modelo o tivesse escrito: `romance:flirt,target:main_hero` ou o seu próprio `mod:bless,target:main_hero`. Passa os mesmos controles que as ações do modelo. Espera até 10 minutos, até 4 comandos por alto-falante. Qualquer fio. `Actions.ClearQueued(modId, speakerId)` cancelas. |

### Retirando o que acrescentou (API 2)

Tudo o que um módulo adicional pode adicionar pode ser retirado. Ficha principal, a menos que seja indicado.

| Adicionar | Retira-te . |
|---|---|
| `Npcs.Initialize` **(API 7)** | Não retomado: são os mesmos dados que o mod cria para cada herói do jogo perto do jogador, e o mod nunca os elimina. |
| `Npcs.AddHistoryNote` | `Npcs.RemoveHistoryNote(modId, heroId, text)` — remove as `[Event: text]` linhas com exatamente esse texto; o herói do jogo esquece-o. Retorna quantas linhas foram removidas. A história é reescrita. |
| `Npcs.AddMood` | `Npcs.RemoveMood(modId, heroId, feeling, reason = null)` — remove as causas do humor com este sentimento (e esta razão, quando dada) antes que eles desapareçam por si mesmos. |
| `Npcs.SetCharacterDescription` | A mesma chamada com `null` ou uma cadeia vazia limpa a descrição. |
| `Npcs.GrantInformation` / `Npcs.GrantSecret` | `Npcs.RevokeInformation(modId, heroId, infoId)` / `Npcs.RevokeSecret(modId, heroId, secretId)` — O herói do jogo esquece a entrada ou o segredo. `false` quando não sabiam. |
| `Npcs.AdjustTrust` / `Npcs.AdjustRomance` | A mesma chamada com o oposto `delta`. |
| `Npcs.RequestMeeting` | `Npcs.CancelMeeting(modId, heroId)` — Retira o pedido enquanto espera. `false` Quando a conversa começar. |
| `Npcs.SendLetter` | `Npcs.CancelLetters(modId, heroId)` — para as cartas dos módulos adicionais deste herói do jogo que não chegaram; o herói do game não se lembra mais de as ter escrito. Retorna quantos foram detidos. |
| `Npcs.SetAllowsLetters` | A mesma chamada com o valor antigo (leia primeiro com `Npcs.Get(heroId).AllowsLetters`). |
| `Npcs.HideDialogStats` **(API 6)** | A mesma chamada com `hidden = false`, ou `UnregisterAll`. |
| `Npcs.BlockLetters` | `Npcs.BlockLetters(modId, false)` ou `UnregisterAll(modId)`. |
| `Npcs.RegisterIdResolver` | A mesma chamada com `null`. |
| `World.PublishEvent` | `World.RemoveEvent(modId, eventId)` — O evento deixa o diário, os seus efeitos económicos param, cada um NPC esquece-o. Funciona para qualquer evento, não só o seu. Um que acaba de ser publicado pode ainda estar a caminho em — então `false`. |
| `World.ReportLocalNews` | `World.RemoveLocalNews(modId, description)` — A notícia com este texto deixa de se espalhar e os heróis que o ouviram esquecem-no. Retorna a quantidade de heróis que o esqueceram. |
| `World.SetDefaultData` | A mesma chamada com `null` ou uma cadeia vazia. Os arquivos já criados pela campanha não são tocados. |
| `Prompt.SetWorldRules` / `RegisterCharacterNotes` / `RegisterTurnContext` | A mesma chamada com `null`. |
| `Actions.Register` | `Actions.Unregister(modId, name)`. |
| `Actions.QueueForNextReply` | `Actions.ClearQueued(modId, speakerId)` (qualquer fio). |
| `Diseases.StartOutbreak` / `Diseases.SpreadTo` | `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` — O surto termina agora, como se o seu tempo tivesse expirado: deixa de se espalhar e a quarentena termina. Os doentes permanecem doentes até que se recuperem; com `cureEveryone = true` heróis se recuperam imediatamente e tropas no próximo cheque diário. |
| `Diseases.InfectHero` | `Diseases.CureHero(modId, heroId, diseaseId = null)`. |
| `Diseases.InfectParty` | `Diseases.CureParty(modId, partyId, diseaseId = null)` — As tropas doentes e os prisioneiros recuperam-se na próxima verificação diária, da maneira habitual. |
| `Diseases.SetQuarantine(…, true)` | `Diseases.SetQuarantine(…, false)`. |
| `Hospitals.AddHerbs` **(API 4)** | `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` com a mesma quantidade. |
| `Hospitals.SetHospitalLevel` **(API 4)** | A mesma chamada com o nível antigo (leia primeiro: `Hospitals.GetMedicalLevel(…).HospitalLevel`). |
| `Diseases.StartTreatment` / `StartTroopTreatment` **(API 4)** | `Diseases.StopTreatment` / `StopTroopTreatment`. Ervas e ouro gastados não são devolvidos: devolve-os você mesmo com `AddHerbs` e o ouro do herói do jogo se for necessário. |
| `Diseases.GiveProtection` **(API 4)** | `Diseases.RemoveProtection(modId, heroId)`. |
| Subscrição ao evento `+=` | `-=`. |
| Tudo de uma vez. | `AIInfluenceApi.UnregisterAll(modId)` — remove regras do mundo, fornecedores de texto, ações, fila, dados do mundo, o resolvedor de id e o bloqueio de letras (não assinaturas de eventos, e não o que já está escrito no jogo). |

Linhas e atos em uma cena (`Scene.*`) acontecem ao mesmo tempo — não há nada para cancelar lá.

### Dados mundiais para conversões totais — `World.SetDefaultData` (API 2)

`WorldDataFile`: `World` (`world.txt`, a descrição do mundo, texto simples), `WorldInfo` (`world_info.json`), `WorldSecrets` (`world_secrets.json`), `Religions` (`religion.json`), `CulturalTraditions` (`cultural_traditions.json`), `Archetypes` (`archetypes.json`). Estes são os mesmos arquivos que o Editor de Conteúdo edita.

- O texto é usado apenas quando uma campanha cria o arquivo, por isso, ligue-o `OnSubModuleLoad`. Uma campanha que já tem seus arquivos os mantém; as próprias edições do jogador nunca são sobrecritas.
- JSON deve ter a mesma forma que a própria de AI Influence (utilizar os arquivos da pasta de salvação de qualquer campanha como uma amostra).
- Quando vários mods dão o mesmo arquivo, o texto do mod cujo ID vem primeiro alfabeticamente ganha. O registo diz de quem foi o texto usado.

---

## 🧠 Instruções da IA e cache

O provedor (Player2, OpenRouter, DeepSeek...) serve a partir de seu cache o início de um prompt de IA que corresponde ao pedido anterior. Qualquer diferença quebra o cache daquele ponto até ao fim. É por isso que todo o texto do módulo adicionado fica onde não toca o cache:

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

As indicações dos residentes comuns são construídas da mesma forma.

- Tudo depois do limite (nota de caracteres, situação da turnação, ações) pode mudar de qualquer forma e com a frequência que você quiser: essa parte é nova a cada turno, de qualquer forma, não toca no cache.
- As regras mundiais são o único texto do módulo adicionado na parte em cache. É uma cadeia, não uma função: o texto só muda quando você chama `SetWorldRules` com um texto diferente. O mesmo texto novamente não é uma mudança. Configure uma vez (em carga ou no início do jogo).
- A edição de respostas, a confiança, o romance, a história e os eventos acontecem após a resposta do modelo ou na cauda; eles não tocam no cache.

Quando nenhum módulo adicional registrou nada, o prompt da IA não muda por um único caracter.

### 1. Regras mundiais — `Prompt.SetWorldRules(modId, text)`

- Para cada um NPC: heróis e residentes, em diálogo, em círculos, em cartas e em palestras fora da tela. (API 2) A IA que escreve os eventos mundiais e as declarações dos governantes também os obtém.
- Não há limite de comprimento, mas cada NPC recebe este texto em cada pedido: mantenha-o curto. `null` ou o vazio remove-o. Vários mods vão em ordem alfabética de identificação.

### 2. Fatos de carácter — `Prompt.RegisterCharacterNotes(modId, who => …)`

- A função é chamada sempre que um prompt de IA é construído para qualquer NPC. Retorno de texto ou `null`.
- `PromptSubject` é apenas identidade: `Id` (identificação de herói do jogo ou `scene_agent_N` para um residente), `Name`, `IsHero`, `CharacterId`, `CultureId`, `IsFemale`, `IsChild`.
- (API 2) Ele fica depois da história, antes da situação da curva: o texto pode ser qualquer coisa e mudar a cada curva. O cache não é tocado. (Na versão 1, as notas estavam na parte caché do orador.)
- Não há limite de comprimento.

### 3. Situação desta curva — `Prompt.RegisterTurnContext(modId, turn => …)`

- Fica atrás da história. Mudança como quiseres.
- `PromptTurn`: `Speaker` (como acima), `Kind` (`Conversation` — com o jogador, `Background` — NPCs em uma cena sem o jogador , `Remote` — fora da tela no mapa , `Letter` — uma letra), `InScene`, `PlayerPresent`, `SettlementId`, `ParticipantHeroIds` (o jogador é `main_hero`).
- Não há limite de comprimento.

### 4. Suas ações — `Actions.Register(modId, new ModAction { … })`

- Uma vez que as ações do módulo adicionado 7.1.0 são o campo `mod` do formulário `deeds` da curva, após o histórico: mostrar e esconder uma ação (`IsAvailable`) não toca no cache. O campo aparece apenas quando pelo menos uma ação é oferecida a esta NPC esta vez; cada uma é impressa em sua própria linha com a sua `Description`.
- Oferecido na janela de diálogo e em círculos de cena (com e sem o jogador) ‡ aos heróis e residentes. Não nas cartas ou nas conversas fora da tela: ninguém as levaria lá fora.
- O modelo seleciona a ação na lista `deeds.mod` como `mod:<Name>` com parâmetros separados por vírgula: `"deeds": {"mod": ["mod:cast_fire,target:lord_1_1"]}`. O nome é correspondido exatamente (insensivel ao caso); tudo depois da primeira vírgula atinge `Execute` como escrito.
- `Name` — 2–40 caracteres: letras minúsculas latinas, dígitos, `_`. Os nomes são compartilhados por todos os mods: um nome tomado por outro mod não será registrado.
- `Usage` — Como escrever os parâmetros (`target:<hero_id>`). `Description` — em inglês, o que faz e quando se encaixa.
- `Execute(call)` corre no fio principal quando a linha é entregue. `ModActionCall`: `Action`, `Raw`, `Parameters` (chaves de menor grau), `Get("target")`, `Line` (a linha em si).
- O modelo pode cometer erros. Verifique os parâmetros em `Execute`. Uma ação `mod:` que ninguém registrou é retirada e registada.

### 5. Editar as ações de uma resposta — `Events.ReplyReceived` (API 2)

A resposta do modelo chegou e as suas acções ainda não foram lidas. O manipulador obtém um `NpcReply` e pode alterar a lista `Commands`: adicionar uma ação, remover uma (um veto), corrigir um id obsoleto. A lista então passa as verificações habituais de AI Influence, de modo que uma ação que não é permitida ainda é retirada.

- Chamado uma vez por resposta, para todos os tipos de conversa: janela de diálogo, círculos, cartas, NPC a NPC conversas.
- Não o fio principal (aquele que recebeu a resposta). Apenas leia os seus próprios dados e edite a lista; não chame o jogo. Seja rápido.
- `NpcReply`: `SpeakerId`, `SpeakerName`, `SpeakerIsHero`, `AddressedId`, `Text` (só para leitura), `Commands`. Auxiliares: `Has("accept_marriage")`, `Remove("accept_marriage")`, `ReplaceId("old_id", "new_id")`, `NpcReply.VerbOf(command)`.
- Até 16 comandos de qualquer comprimento; os vazios são deixados cair. Todas as edições são registradas com `[MOD_API]`.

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

### Por que não em outro lugar?

- O início do prompt de IA, Missão, JSON formato, regras compartilhadas. Estes são os primeiros caracteres para cada NPC: qualquer alteração restabelece o cache de todo o prompt de IA para todos. É por isso que as regras mundiais estão no fim da parte compartilhada.
- A inserção da própria parte do orador (passaporte, briefing, conhecimento) reescreveria tudo até o limite de cada alteração. É por isso que as notas de personagens ficam atrás da história.
- Dentro do histórico da conversa. O histórico cresce no final e é lido do cache em pedaços; inserindo dentro mudaria a janela. Escrever para a história é apenas apêndice (`AddHistoryNote`).
- O campo `response` e as descrições do campo de resposta. Essa é a parte compartilhada em cache, e alterar o formato da resposta quebraria a própria análise do AI Influence.
- Instruções de serviço (escolha do próximo orador, resumos de memória). Pequeno cache e um formato de resposta rigoroso; módulos adicionais não têm razão para estar lá.

---

## 🎬 Cenas, missões e conversas ao vivo (API 2)

`AIInfluenceApi.Scene` trabalha em uma cena ao vivo (cidade, castelo, aldeia, discussão de mapas). Apenas o fio principal. Identificação de pessoa: identificação de herói do jogo ou `scene_agent_N`. Cada chamada retorna `false` quando não pode ser feita (nenhuma cena, a pessoa não está aqui, uma luta está em andamento).

| Liga-me | O que faz |
|---|---|
| `Scene.ApproachPlayer(modId, personId, situation)` | A pessoa vai até o jogador e fala primeiro sobre `situation` — O que eles vieram para, disse-lhes como a sua própria razão (inglês). |
| `Scene.StartNpcTalk(modId, personId, otherId, purpose)` | A pessoa vai para outra e eles falam sobre `purpose`; o jogador pode ouvir. |
| `Scene.SubmitPlayerLine(modId, text)` | Diz uma linha para o jogador no círculo do jogador (por exemplo, a partir da entrada de voz). |
| `Scene.SubmitPlayerAct(modId, act)` | Um ato visível do jogador sem palavras no círculo do jogador: `bows deeply`, `winks at her`. |

---

## 🦠 Doenças (API 2)

`AIInfluenceApi.Diseases` É o sistema de doenças do Mod: surtos em assentamentos, heróis e soldados doentes, quarentena. Apenas o fio principal. Quando o jogador tem o sistema de doença desligado (`Features.Diseases == false`), lê retornar listas vazias e escreve retornar `false`/`null`. Tudo segue as próprias regras do mod: imunidade, tratamento, propagação, morte por gravidade 3+ (possível a partir de 80% progresso, certo em 100%), efeitos duradouros após a gravidade 4–5. Hospitais, ervas, cursos e força do efeito: ver "Hospitais, herbas e tratamento (API 4)".

Leitura

| Liga-me | O que retorna |
|---|---|
| `Diseases.GetActive()` | Todas as doenças ativas: surtos e surtos sazonais (`DiseaseInfo`: `Id`, `Name`, `Description`, `Type`, `Severity` 1–5, `SettlementId` (`null` para sazonais), `SpreadRate`, `DurationDays`, `DaysLeft`, `Quarantined`). |
| `Diseases.Get(diseaseId)` | Uma doença ou `null` quando desconhecida ou terminada. |
| `Diseases.GetHeroDiseases(heroId)` | O que o herói do jogo está doente agora (`HeroDiseaseInfo`: `DiseaseId`, `Name`, `Severity`, `Progress` 0–100, `Treated`, `InfectedDay`). |
| `Diseases.GetPartyDiseases(partyId)` | Soldados doentes e prisioneiros de um grupo de tropas (`PartyDiseaseInfo`: `InfectedTroops`, `Progress`, `Prisoners`). |
| `Diseases.IsQuarantined(settlementId)` | Se o assentamento está em quarentena (por causa de uma doença ou por ordem). |

Escrita

| Liga-me | O que faz |
|---|---|
| `Diseases.StartOutbreak(modId, new DiseaseDraft { … })` | Um novo surto em um povoado; de lá se espalha para pessoas, grupos de tropas e lugares próximos como qualquer outro. Necessidades `Name`, `Description`, `SettlementId`; o resto é opcional: `Type`, `Severity`, `DurationDays`, `SpreadRate`, penalidades (`PhysicalSkillPenalty`, `CombatDamageModifier`, `CombatDefenseModifier`, `CombatSpeedModifier`, `MapSpeedModifier`, `MoraleModifier`), `DeathChance`. Os valores estão presos aos limites do MCM do jogador. Retorna a identificação da doença. Um surto não é uma notícia por si só: se as pessoas devem saber, ligue `World.ReportLocalNews` ou `World.PublishEvent`. |
| `Diseases.SpreadTo(modId, diseaseId, settlementId)` | Transporta uma doença para outro povoamento (um novo surto mais curto da mesma doença, como quando uma caravana a traz). `null` Quando o lugar já tem uma doença. |
| `Diseases.InfectHero(modId, heroId, diseaseId)` | Infecta um herói do jogo. `false` Para uma criança, um herói de jogo que já a tem, recuperou-se antes ou é imune, os mesmos controles que uma infecção natural. |
| `Diseases.InfectParty(modId, partyId, diseaseId, count)` | Infecta até `count` tropas saudáveis de um grupo de tropas. |
| `Diseases.CureParty(modId, partyId, diseaseId = null)` | Soldados doentes e prisioneiros de um grupo de soldados se recuperam no próximo cheque diário. |
| `Diseases.EndOutbreak(modId, diseaseId, cureEveryone = false)` | O surto termina agora, como se o seu tempo tivesse expirado; com `cureEveryone` os doentes também se recuperam. |
| `Diseases.ChangeProgress(modId, heroId, diseaseId, delta)` | Move a doença de um herói do jogo progresso: ajuda negativa, o positivo piora. A 0 o herói do jogo se recupera no próximo cheque diário; a partir de 80 uma doença de gravidade 3+ pode matar, a 100. `diseaseId = null` — todas as suas doenças. Retorna o novo progresso. |
| `Diseases.CureHero(modId, heroId, diseaseId = null)` | Curar imediatamente, como uma recuperação natural: imunidade à doença, efeitos duradouros da gravidade 4–5 permanecer. |
| `Diseases.SetQuarantine(modId, settlementId, quarantined, days = 0)` | Quarantena um assentamento ou eleva-o, quem o possui (como uma ordem de um governante). `days = 0` — Até ser levantado. |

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

## 🏥 Hospitais, ervas e tratamentos (API 4)

`AIInfluenceApi.Hospitals` e as novas chamadas `AIInfluenceApi.Diseases` cobrem a medicina do mod desde AI Influence 7.0.5. Apenas o fio principal. Com o sistema de doença desligado, as leituras estão vazias e escreve retorno `false`/`null`. Bandeira de características: `Features.Hospitals`.

Como funciona:
- Cada cidade tem um edifício "Hospital" e cada castelo um "Infirmary", níveis 1–3. O jogador e a IA construíram-nas. Em um novo jogo, cada capital do reino começa com um hospital de nível 3.
- Os tratamentos hospitalares são tratamentos com ervas comuns, x1,0 em todos os lugares (desde 7,1 não depende mais do nível hospitalar ou do capital). Sem ervas comuns, sem tratamento hospitalar. Só as ervas compradas para o curso curam melhor: raras x1.3, valiosas x1.6, excepcionais x2.0, lendárias x2.5.
- O nível do hospital determina o médico (Medicina 30/80/140, um curador de aldeia 30; a Infraestrutura Limpa do governador e os bons alojamentos do paciente elevam-no um passo, até 200) e quantas e quais ervas ele faz. Uma capital faz 25% mais ervas e sozinha faz lendárias (com um hospital de nível 3).
- O que é curado. O tratamento hospitalar cura severidade 1–3. A gravidade 4 precisa de ervas raras ou mais fortes, a gravidade 5 apenas excepcional ou lendária. Um curso mais fraco só retém a doença.
- O preço do tratamento hospitalar segue a prosperidade do lugar em relação aos outros de seu tipo (x 0.7–1.6; uma aldeia paga 80% de sua cidade) e o estoque de ervas comuns.
- Os hospitais transformam as ervas em estoque todos os dias. As aldeias recebem ervas comuns, raras e valiosas de sua cidade: todas as aldeias da cidade juntas mantêm 20% de seu estoque atual, compartilhado igualmente. Os estoques deterioram-se em 5% por dia; os habitantes das cidades e aldeias utilizam-nos.
- Usagem. O curso de um herói de jogo ou uma proteção leva 1 bundle; tropas levam 0.2 bundle por soldado doente. O estoque é fracionário: uma erva serve enquanto cobre o percurso (0,9 bundle: quatro soldados, não um herói de jogo).
- A IA trata todas as doenças e ninguém é tratado de graça: um herói de jogo paga (um senhor é ajudado pelo líder do clã), uma caravana de sua própria bolsa, aldeões através do chefe de sua aldeia, uma patrulha através do proprietário de seu assentamento.
- **Identificação de ervas**: `herb_common`, `herb_rare`, `herb_valuable`, `herb_exceptional`, `herb_legendary`.

Leitura

| Liga-me | Retorno |
|---|---|
| `Hospitals.GetMedicalLevel(settlementId)` | `MedicalLevelInfo`: `MedicalLevel` (sempre 1 a partir de 7.1: até que ponto o tratamento hospitalar chega), `HospitalLevel` 1–3 (0 para uma aldeia), `HospitalBuildingId` `IsCapital`, `DoctorMedicine` (o médico, o governador perk contado), `CareQuality` (sempre 1,0 a partir de 7.1), `CareShortOfHerbs` (menos de 0,2 ervas comuns: nenhum tratamento hospitalar aqui). |
| `Hospitals.GetHerbs()` | As cinco ervas (`HerbInfo`): `Id`, `Name`, `Strength` 1–5, `TreatmentQuality`, `CuresUpToLevel` 1–3 (que gravidade um curso com esta erva cura: 2 — gravidade 4, 3 — uma praga), `ImmunityBonus`, `ProtectionDays`, preços de base, `MadeFromHospitalLevel`. |
| `Hospitals.GetHerbStock(settlementId)` | O estoque de uma cidade, castelo ou aldeia (`HerbStockInfo`): `Stock` em bundes, `DailyIncome`, `Normal` (o preço é x1 lá: 10 dias de produção para uma cidade ou castelo; para uma aldeia sua parte do 20% do estoque de sua cidade), `Limit`, `PriceFactor` (x0,8–x1,75), `ProtectionPrice`. |
| `Diseases.GetProtection(heroId)` | A erva que protege um herói de jogo agora (`ProtectionInfo`: `HerbId`, `ImmunityBonus`, `DaysLeft`) ou `null`. |
| `Diseases.GetHeroEffects(heroId)` | O que todas as doenças de um herói de jogo levam agora, juntas (`DiseaseEffectsInfo`: danos, armaduras, velocidade de batalha, precisão, multiplicadores de velocidade do mapa, moral, habilidades físicas). Cada doença é tão forte quanto o seu progresso (metade em 0%, completa em 100%); os efeitos duradouros das doenças graves são incluídos. |

Os dados existentes obtiveram novos campos:
- `DiseaseInfo.RequiredMedicalLevel` e `DiseaseInfo.Effects` (força total);
- em `HeroDiseaseInfo` e `PartyDiseaseInfo`:
  - `RequiredMedicalLevel`;
  - `EffectStrength` 0.5–1;
  - `Course`: `none`, `curing`, `holding` (só retém a doença) ou `aftercare`;
  - `CourseDaysLeft`, `CourseHerbId`;
- num grupo de tropas, também `Treated`.

Escrita

| Liga-me | O que faz |
|---|---|
| `Hospitals.AddHerbs(modId, settlementId, herbId, bundles)` | Traz ervas para um lugar (uma caravana, a busca de um herbalista), até 10000 de uma vez, acima do limite de produção, se quiser. Retorna o novo estoque. |
| `Hospitals.TakeHerbs(modId, settlementId, herbId, bundles)` | Leva as ervas (roubo, incêndio, requisição), nunca abaixo de zero. |
| `Hospitals.SetHospitalLevel(modId, settlementId, level)` | Estabelece o Hospital ou Enfermaria nível 1–3, como se tivesse sido construído ou danificado. Os pontos de construção são mantidos. `false` Para uma aldeia. |
| `Diseases.StartTreatment(modId, heroId, diseaseId, settlementId, herbId = null, payerId = null)` | Começa um curso para uma doença de um herói de jogo num lugar, como o hospital faria. `herbId = null` — tratamento hospitalar (herbas comuns, x1.0), ou uma erva de sua reserva; o curso leva bundles de sua erva (`false` quando não há nenhuma). `payerId` paga o preço habitual (`false` quando falta ouro), `null` — gratuito. Uma erva muito fraca para a doença só a mantém. `false` enquanto um curso ou o seu atendimento posterior é executado. |
| `Diseases.StartTroopTreatment(modId, partyId, diseaseId, settlementId, herbId = null, payerId = null, prisoners = false)` | O mesmo para as tropas doentes de um grupo de tropas (ou prisioneiros): um curso para a pior onda não tratada da doença (ondas mantêm seu próprio progresso e não são juntadas), 0,2 pacote por soldado doente; `false` quando o estoque não cobre toda a onda. |
| `Diseases.StopTreatment(modId, heroId, diseaseId = null)` / `StopTroopTreatment(modId, partyId, diseaseId = null, prisoners = false)` | Acaba o curso e os cuidados posteriores agora (qualquer, não só o seu). Nada é reembolsado. |
| `Diseases.GiveProtection(modId, heroId, herbId, days = 0)` | Protege um herói do jogo com uma erva, livre e não de uma ação (um presente, uma poção do seu mod): seu bônus de imunidade para `days` (0 = o próprio termo da erva, max 365). Substitui a velha proteção. |
| `Diseases.RemoveProtection(modId, heroId)` | Leva a proteção de ervas. |

```csharp
// A herbalist's caravan brings rare herbs to Pravend
AIInfluenceApi.Hospitals.AddHerbs("my_mod", "town_V1", "herb_rare", 20);

// A lord with a plague is treated with the legendary herb at his own cost, if the place has it
var plague = AIInfluenceApi.Diseases.GetHeroDiseases("lord_1_1").FirstOrDefault(d => d.Severity >= 5);
if (plague != null)
    AIInfluenceApi.Diseases.StartTreatment("my_mod", "lord_1_1", plague.DiseaseId, "town_V1", "herb_legendary", payerId: "lord_1_1");
```

---

## ⚔️ Batalhas e comando de tropas (API 6)

Em batalhas de campo (e em batalhas armadas dentro de assentamentos) os senhores comandam suas tropas através da AI — a configuração de "Táctica de Batalha AI". `AIInfluenceApi.Battle` permite que um módulo adicional leia o campo, ouça ordens, dê as suas e ensine comandantes novas ordens.

Tudo aqui só funciona dentro de tal batalha e apenas no fio principal. Fora, lê o retorno `null` ou uma lista vazia e escreve o retorno `false`. Se o jogador tem o sistema ligado: `AIInfluenceApi.Features.BattleTactics`.

Uma formação tem um nome em todos os lugares: `T<team index>F<slot>`, por exemplo `T1F2`. Mantém-se o mesmo durante toda a batalha. O objeto do jogo: `Mission.Current.Teams.First(t => t.TeamIndex == info.TeamIndex).GetFormation((FormationClass)info.FormationIndex)`.

### Leitura

| Liga-me | Dão |
|---|---|
| `Battle.Get()` | `BattleInfo`: tempo, equipes, cada uma com o seu comandante e formações |
| `Battle.GetFormation("T1F2")` | Uma formação |
| `Battle.GetCommanders()` | Quem comanda através da IA agora, que formações, seu último plano |
| `Battle.IsActive` | Se uma batalha com o comando da IA está acontecendo |

`BattleFormationInfo`: `Kind` (infanteria, arqueiros...), `Men`, `Lost`, `LostLastMinute`, `Morale`, `Tier`, `X`/`Y`, `Bowshot`, `Movement` (carga, avanço, movimento, retenção, recuo, seguimento, recuo), `MoveX`/`MoveY`, `TargetId`, `Arrangement`, `CustomOrder`, `HoldingFire`, `Dismounted`, `Combat` (idle, melee, under_ranged, fighting, fleeing), `CaptainId`, `NearestEnemyId`, `NearestEnemyDistance`, `Word` (ordem permanente do capitão em palavras).

`Control` — que decide a formação agora: `player`, `ai_commander` (o senhor do anfitrião através da IA), `ai_captain` (seu próprio capitão através da AI), `native` (a IA de batalha do jogo), `mod` (mantido por ordem de um módulo adicional).

### Ordens

```csharp
// Cavalry T1F3 charges the enemy archers T0F2; for 60 seconds its own commander leaves the order alone.
bool ok = AIInfluenceApi.Battle.GiveOrder("my.mod",
    new BattleOrder { Formation = "T1F3", Movement = "charge", Target = "T0F2" },
    out string refusal, holdSeconds: 60);

// Give the formation back to its commander (or to the game's battle AI when it has none).
AIInfluenceApi.Battle.ReleaseFormation("my.mod", "T1F3");
```

As palavras são as que os comandantes de IA usam: `Movement` — `charge`, `advance`, `move` (necessidades `X` e `Y`), `hold`, `fall_back`, `follow`, `retreat`, `auto` (de volta à AI de batalha do jogo); `Arrangement` — `line`, `shield_wall`, `loose`, `circle`, `square`, `skein`, `column`, `scatter`; `Form` — `deep`, `wide`, `wider`; `Firing` — `fire_at_will`, `hold_fire`; `Mount` — `mount`, `dismount`. Só o que é definido muda.

- Qualquer formação de qualquer equipa pode ser ordenada.
- `holdSeconds` É importante para uma formação que tem o seu próprio comandante ou capitão de IA: ele deixa a ordem sozinho por tanto tempo. Uma formação sem um mantém a ordem até que você a liberte.
- Quando a ordem não é executada, `GiveOrder` retorna `false` e `refusal` diz porquê (um ponto fora do campo, sem caminho, a formação já faz isso, veto de outro módulo adicional).

| Liga-me | O que é | Retorna com |
|---|---|---|
| `GiveOrder(modId, order, out refusal, holdSeconds)` | Uma ordem para uma formação | `ReleaseFormation` |
| `TellCaptain(modId, formationId, text, from)` | Uma ordem permanente em palavras: o capitão o executa sozinho até ao próximo. Precisa de uma formação com um capitão pensante | `ClearWord` |
| `SubmitPlayerCommand(modId, text)` | Uma ordem oral em nome do jogador, como Alt+B | — |
| `RequestDecision(modId, heroId, reason)` | O comandante decide agora em vez de sua vez; `reason` é o que lhe é dito ("reforços chegaram") | — |
| `Shout(modId, heroId, text)` | Um herói do jogo no campo grita estas palavras: registro de mensagens, texto sobre a cabeça e voz seguem as mesmas regras de audição | — |

### O que dizem os comandantes

| Liga-me | Para onde vai. | Remover com |
|---|---|---|
| `SetRules(modId, text)` | Regras de batalha para todos os comandantes de IA (em inglês, sem limite de comprimento), após o próprio arquivo de regras do jogador | `SetRules(modId, null)` |
| `SetCommanderNote(modId, heroId, text)` | Nota para um comandante ou capitão, indicada em cada uma das suas decisões (sem limite de comprimento) | `SetCommanderNote(modId, heroId, null)` |

As regras estão na parte fixa do comando de IA: mudá-las raramente, cada mudança faz com que os comandantes o leiaem inteiro. As notas ficam na parte de mudança e não quebram nada.

### Quem comanda?

| Liga-me | O que é | Anulação com |
|---|---|---|
| `SetTeamAiCommand(modId, teamIndex, false)` | Desliga o comando de IA para uma equipe: a batalha do jogo AI lidera suas formações, sem pedidos | a mesma chamada com `true` |
| `SetHeroAiCommand(modId, heroId, false)` | O mesmo para um herói de jogo, comandante ou capitão | a mesma chamada com `true` |
| `SetCommander(modId, teamIndex, heroId)` | Nomes do comandante de uma equipe (um herói do jogo vivo no campo naquela equipe) | `SetCommander(modId, teamIndex, null)` |

Tudo isto dura até o fim da batalha. O próprio comando do jogador não pode ser tomado.

### As tuas próprias ordens.

Um módulo adicionado pode ensinar os comandantes uma nova ordem, uma manobra, uma forma de formação ou qualquer outra coisa. A ordem está listada ao lado das integradas, um comandante de IA escolhe-a ele próprio quando achar conveniente, e o seu código executa-a. O jogador também pode usá-lo quando manda em palavras.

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

| `Kind` | Como a IA escreve | Para |
|---|---|---|
| `Movement` | `"movement": "feigned_retreat"` | Uma forma de se mover ou lutar; substitui a ordem de movimento atual |
| `Arrangement` | `"arrangement": "tortoise"` | Uma forma da formação |
| `Extra` | `"special": "war_cry"` | Qualquer outra coisa, ao lado dos campos habituais. |

- Nome: letras minúsculas, dígitos e `_`, de 2 a 40 caracteres, diferentes das ordens incorporadas e das ordens de outros módulos complementares.
- `Description` É necessário: o modelo aprende o que a ordem faz e quando se encaixa sozinho. Escreva em inglês, uma ou duas frases.
- `Execute` recebe `FormationId`, `TeamIndex`, `FormationIndex`, `CommanderId`, `Argument`, e `TargetId` e `X`/`Y` quando o comandante as tiver dado.
- Retorno `true` quando as tropas receberam a ordem. Para recusar, retornar `false` e preencher `Refusal`: um comandante de IA é informado da razão e decide novamente.
- Mover as tropas sozinho. Se a manobra levar tempo, conduza-a a partir da sua própria `MissionBehavior`; enquanto uma `Movement` ordem está em execução, o relatório de campo do comandante mostra a formação como realizando "falso_retiro" e `BattleFormationInfo.CustomOrder` mantém seu nome. A próxima ordem de movimento limpa-o.
- Retirar uma ordem: `UnregisterOrder(modId, name)`.

### Eventos de batalha

Subscreva com `AIInfluenceApi.Battle.<Event> += ...`. Todos chegam no fio principal.

| Evento | Quando |
|---|---|
| `Started` / `Ended` | Uma batalha com o comando da IA começou / terminou |
| `OrderChecking` | Uma ordem está prestes a ser executada (de um comandante de IA, de um jogador ou de um módulo adicional). `Cancel = true` interrompe-o; o comandante é informado `CancelReason` |
| `OrderGiven` | Foi executada uma ordem; `Order` só contém o que realmente mudou |
| `ShoutChecking` | Um comandante está prestes a gritar: `Text` pode ser substituído, `Cancel = true` mantém-no calado |
| `CommanderShouted` | Um comandante gritou; `PlayerNear` — se o jogador ouviu |
| `CommanderChanged` | O comandante de uma equipa mudou. |
| `WordGiven` | Um capitão recebia uma ordem permanente em palavras (por um jogador, um comandante de IA ou um módulo adicional) |
| `PlayerCommanded` | O jogador deu uma ordem em palavras (antes que a IA a transformasse em ordens) |

```csharp
// The king forbade retreat: nobody leaves the field.
AIInfluenceApi.Battle.OrderChecking += info =>
{
    if (info.Order.Movement == "retreat") { info.Cancel = true; info.CancelReason = "the king forbade retreat"; }
};
```

## 👶 Nascimentos e filiação (API 6)

A secção `AIInfluenceApi.Family`. Apenas fio principal; o jogador está `main_hero` em ids.

Como AI Influence trata. Os dados do jogo são o que as pessoas sabem. A verdade é separada e contada à mãe sozinha.

- O filho de uma mulher casada por outro homem é escrito como o pai, o filho vive em seu clã. Só a mãe conhece o verdadeiro pai.
- Uma mulher solteira (que tem um clã) — a criança não tem pai nos dados do jogo e vive no clã da mãe. Um pai aparece quando é nomeado: por palavra da mãe e consentimento do homem, dando-lhe o filho, ou casando-se com a mãe.
- O mod guarda um diário de intimidade. Um homem que se acostuma com a mulher dentro `ConceptionWindowDays` da concepção ouve o nascimento como alguém próximo dela e sabe que a criança pode ser dele. Somente esse homem (ou o verdadeiro pai) será nomeado por um NPC de sua própria vontade.
- Uma criança morre no jogo apenas como nascida morta: nenhum herói do jogo existe. O pai de tal nascimento também pode ser nomeado, enquanto seu registro dura (21 dias).

### Leitura

| Liga-me | Retorno |
|---|---|
| `Family.GetParentage(childId)` | `ParentageInfo`: `MotherId`, `FatherId` (o pai as pessoas conhecem; `null` — ninguém nomeado), `RealFatherId` (o pai só a mãe sabe, quando diferente), `MaybeFatherIds` (quem pode ser nomeado), `ClanId`, `IsAlive`, `IsMinor` |
| `Family.GetRecentBirths()` | Nascimentos dos últimos 21 dias e as notícias "um pai foi nomeado" (`IsNaming`), mais recente primeiro: `BirthInfo` com `MotherId`, `FatherId`, `RealFatherId`, `MaybeFatherIds`, `ChildIds`, `Stillborn`, `DaysAgo`, `SettlementId` |
| `Family.GetChildrenWithoutFather(motherId)` | Filhos vivos desta mãe sem pai nomeado antes de pessoas |
| `Family.GetIntimacies(womanId)` | O diário "quem dormiu com esta mulher e quando" (`IntimacyRecord`: `ManId`, `DaysAgo`); mantido durante aproximadamente a duração de uma gravidez |
| `Family.ConceptionWindowDays` | Quantos dias a partir da concepção um homem pode pensar que a criança é sua (3 com a gestação habitual de 36 dias) |

### Escrita

| Liga-me | O que faz | Retirando-o. |
|---|---|---|
| `Family.NoteIntimacy(modId, womanId, manId, daysAgo = 0)` | Escreve uma intimidade no periódico: para um módulo adicional com intimidade própria (entre dois NPCs, digamos). Não começa a gravidez | `Family.ForgetIntimacy(modId, womanId, manId)` — Retorna quantas entradas foram removidas |
| `Family.NameFather(modId, childId, manId)` | Nomeia um homem o pai diante das pessoas: ele é escrito como o pai no jogo, a criança fica onde vive. Um módulo adicional pode nomear qualquer homem adulto vivo; se ele não é o verdadeiro pai, o verdadeiro fica com a mãe. `false` Quando um pai já é nomeado | `Family.UnnameFather(modId, childId)` |
| `Family.UnnameFather(modId, childId)` | O pai não é mais conhecido pelas pessoas; o homem que está escrito permanece como o verdadeiro pai, conhecido pela mãe. `false` para um filho do marido da mãe | `Family.NameFather` |
| `Family.SetRealFather(modId, childId, manId)` | Coloca o pai que só a mãe conhece. Não muda nada no que as pessoas sabem. | A mesma chamada com `null` |
| `Family.AddMaybeFather(modId, childId, manId)` | Adiciona um homem a quem pode ser chamado de pai de uma criança sem um | `Family.RemoveMaybeFather(modId, childId, manId)` |
| `Family.HandOver(modId, childId, toParentId)` | Move uma criança menor para o clã de seu outro pai pelas mesmas regras que em uma conversa: são sua mãe e pai, não casados, a criança vive no clã do doador. Um pai que ainda não foi nomeado é nomeado por isto . | Passa-o para o outro lado . |

### Eventos

Subscreva com `AIInfluenceApi.Family.Events.<Event> += ...`.

| Evento | Quando |
|---|---|
| `PaternityDeciding` (`BirthDecision`) | O jogo acaba de dar à luz um filho (ou um nascimento morto) e o mod ainda não mudou nada. `Handling` contém o que o mod está prestes a fazer: `Vanilla`, `HusbandAsFather` ou `MotherAlone`. Set `Vanilla` para manter o pai e o clã como o jogo decidiu. A notícia do nascimento é gravada de qualquer maneira. |
| `ChildBorn` (`BirthInfo`) | Foi registado um nascimento: quem as pessoas tomam como pai, quem ele realmente é, quem pode pensar que a criança é sua |
| `FatherNamed` (`FatherNamedInfo`) | Um pai foi nomeado perante as pessoas. `By`: `Word` (palavra da mãe e consentimento do homem), `HandOver`, `Marriage`, `Mod`. Para uma criança morta nascida `ChildId` é `null` e `Stillborn` é `true` |
| `ChildHandedOver` (`ChildHandOverInfo`) | Criança mudada para o outro pai: `FromId`, `ToId`, `FatherNamed` |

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

## 🌍 Ações da IA no mundo (API 8)

Seção `AIInfluenceApi.Embodiment`. Apenas fio principal; o jogador está `main_hero` em ids.

> Versão inicial. O sistema é novo (AI Influence 8.0) e vai mudar. Não codifique os nomes das capacidades e os seus campos — leia-os em `Embodiment.GetCapabilities()`.

Como funciona em AI Influence. O texto de uma missão, um evento mundial ou a declaração de um governante é lido por um pedido separado de IA que decide o que aparece no jogo. O resultado é um cenário escalonado:

- Seres (`Beings`) — quem e do que o texto fala. Ou são reais do jogo (um herói do jogo, um clã, um reino, um assentamento, um esconderijo, um grupo de tropas) ou são feitos a partir de uma descrição: um grupo de soldados no mapa, uma coisa em uma cena, uma pessoa, marcados residentes de uma cena.
- Ações (`Runs`, camada `does`) — o que um ser faz: viaja, patrulha, transporta mercadorias, reúne um exército.
- Relógios (`Runs`, camada `watch`) — o que o jogo deve notar: um grupo de tropas destruído, uma coisa recolhida, bens vendidos, um prisioneiro livre. Um relógio que se tornou realidade é "o passo feito".
- Factos (`Facts`) — o que já aconteceu, linhas escritas pelo código. Eventos e declarações posteriores são escritos a partir deles, e os personagens falam a partir deles.

Um cenário encenado vive enquanto algo nele está em andamento, e depois acaba: os senhores reais voltam aos seus próprios negócios, fazem grupos de tropas juntar-se a uma guarnição, as coisas são tiradas das cenas. Os fatos permanecem registados.

O que o sistema nunca faz, nem o seu cenário em cena: não declara guerra ou paz, não altera a prosperidade, a alimentação ou a lealdade de um assentamento, e não decide o resultado de uma batalha, cativeiro ou morte. Os resultados só vêm do jogo.

Se o sistema está ativado: `Features.WorldActions` (eventos mundiais, declarações e cenários em fase dos módulos complementares) e `Features.AdvancedQuests` (quests).

### Leitura

| Liga-me | Retorno |
|---|---|
| `Embodiment.GetActive()` | cenários em fase que estão em andamento ou em declínio, primeiro os mais antigos (`StagingInfo`) |
| `Embodiment.GetAll()` | O registo inteiro, também os acabados: os seus fatos são mantidos |
| `Embodiment.Get(stagingId)` | Um cenário escalonado por id (`stage_12`), acabado ou não |
| `Embodiment.GetBySource(source)` | Scenários em fase ativa de uma fonte: `quest:<quest id>`, `event:<event id>`, seu `mod:<modId>:<key>`. Uma fonte pode ter várias: uma busca é lida novamente em cada uma das suas atualizações |
| `Embodiment.GetOwn(modId, key = null)` | Scenários em fase ativa do seu módulo complementar; com uma chave apenas os que estão sob ele |
| `Embodiment.GetFor(gameId)` | Scenários em fase ativa em que este herói do jogo, grupo de tropas, assentamento, clã ou reino participa |
| `Embodiment.IsCreatedParty(partyId)` | O grupo de tropas foi feito por um cenário em cena e ainda é sobre o seu negócio |
| `Embodiment.IsLedParty(partyId)` | O grupo de tropas (um senhor real ou um feito) é liderado por um cenário encenado agora: suas ordens não são suas próprias. Deixem a IA em paz, ou cancelem o cenário em cena primeiro. |
| `Embodiment.GetCapabilities()` | Tudo o que o motor pode executar (`does`) e notar (`watch`), com campos e significados — a própria lista que a IA é dada |
| `Embodiment.SourceOf(modId, key = null)` | A fonte dos seus cenários encenados: `mod:<modId>` ou `mod:<modId>:<key>` |

`StagingInfo`: `Id`, `Source`, `SourceKind` (`quest`, `event`, `statement`, `mod`), `SourceId` (id da busca ou do evento; a chave de um módulo adicional), `ModId`, `Key`, `AuthorId`, `What`, `Words` (o próprio texto), `Beings`, `Runs`, `Facts`, `CreatedDay`, `Closing`, `Done`, `Description` (o cenário escenificado em uma linha em inglês — a forma como eventos, declarações e personagens são contados sobre ele). É um instantâneo: não muda depois de o termos.

`StagedBeingInfo`: `Ref` (um nome curto dentro do cenário escenificado), `Kind` (`StagedBeingKinds`), `GameId` (a identificação no jogo; separada por vírgula para um clã com vários grupos de tropas; `null` para uma coisa e para os residentes), `Created` (feito pelo cenário escenado, ou real), `Name`, `Count`, `SettlementId` e `Inside` (onde uma coisa está ou os residentes estão), `GoodsItemId` (o item do jogo uma coisa se torna nas mãos do jogador), `Gone`.

`StagedRunInfo`: `Layer` (`does` / `watch`), `Name` (a capacidade), `Who` (de um ser `Ref`), `Label` (etiqueta de um relógio), `State` (`waiting`, `running`, `done`, `failed`), `FailReason`, `Fields` (campos da entrada como texto), `Target` e `Progress` (um relógio: quantas unidades espera e quantas são feitas — peças de uma coisa, moedas, homens; 1 para um relógios simples).

### Recusa e cancelamento

| Liga-me | O que faz |
|---|---|
| `Embodiment.Events.Checking` (`StagingCheck`) | Um cenário encenado está prestes a ser aceito - do mod ou de um módulo adicional; ainda não foi feito nada. `check.Refuse("reason")` O que é que se passa com a pesquisa? |
| `Embodiment.Cancel(modId, stagingId)` | Desacelera qualquer cenário em cena: os atos param, os senhores voltam aos seus próprios negócios, fazem grupos de tropas caminhar para casa, as coisas são removidas. Fiquem registados os factos. A missão ou evento cujo cenário em cena você cancelou continua como texto simples |
| `Embodiment.CancelOwn(modId, key = null)` | Reduz os cenários em fase do seu módulo adicional; retorna quantos |

### O seu próprio cenário em cena

Dois caminhos. Ambos funcionam enquanto a configuração de "AI Acts in the World" está ligada; se for desligada mais tarde, o cenário em fase acaba como qualquer outro.

Pronto-feito, sem IA — `Embodiment.Stage(modId, draft)`. Dizes quem existe, o que fazem e o que é preciso observar. O motor verifica o esboço da mesma forma que verifica os cenários em fase da IA: encontra o que é real, faz o resto e deixa cair o que não pode executar, com uma razão. Retorna `StagingResult`: `Id` e `Accepted`, `Problems` (o que foi retirado e por quê; um cenário em fase pode ser aceito em parte), `Pending` (o esboço tem uma nova pessoa, cujo personagem a IA escreve primeiro — o resultado vem como `Accepted` ou `NotStaged`).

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

Regras do projecto:

- `Real` é um ser real do jogo; nada mais é necessário então. Sem `Real` o motor faz: `party`, `thing`, `person`, `resident`. Um acordo, um clã e um reino não podem ser feitos.
- As palavras em `Looks`, `Goods`, `Carries` são simplesmente em inglês: o motor procura-as nos próprios catálogos do jogo (tropas, modelo de uma coisa, bens). A palavra mais reveladora primeiro.
- Um grupo de tropas de um lado que tem seus próprios senhores (`Of` é um id de clã) é realizado por um senhor livre real; um novo grupo de tropa é levantado apenas quando não há nenhum.
- Uma coisa chamada de medida de bens (`Goods`) se torna esse item do jogo nas mãos do jogador. Um objeto real é usado quando a cena já tem um.
- `Commands = true` (necessidades `AuthorId`): o autor dá ordens ao seu próprio povo, como um governante em uma declaração. Só o seu povo pode ser movido então.
- Os nomes das capacidades e campos vêm de `GetCapabilities()`. Um campo que nomeia um ser toma um `Ref` do mesmo rascunho ou uma identificação real. Qualquer escritura também pode conter `days` (acaba depois desse tempo) e `until` (o rótulo de um relógio: termina quando isso se torna verdade). `whom` toma `caravans`, `villagers`, `bandits`, `lords`, `main_hero`, um nome de clã ou de reino, ou um `Ref`.
- Os eventos mundiais, as declarações e os participantes conhecem o seu cenário encenado: eles lêem `What`, `Words` e os fatos.

A partir de um texto, através da IA — `Embodiment.StageText(modId, key, text, authorId = null, what = null, commands = false, knownIds = null)`. Um texto em qualquer idioma vai da mesma forma que um evento mundial: a IA decide o que aparece no jogo. Custa um pedido curto (dois quando o texto tem nomes que não estão em `knownIds`). `true` — O texto foi tomado; como terminou vem como `Accepted` ou `NotStaged` com a sua fonte.

```csharp
AIInfluenceApi.Embodiment.StageText("my_mod", "rumour_17",
    "They say a gang has turned up near Savent and robs the grain carts.",
    what: "A rumour spread by the mod My Mod", knownIds: new[] { "village_V3_2" });
```

Um facto próprio — `Embodiment.AddFact(modId, stagingId, text)`: Uma linha sobre o que realmente aconteceu. Os personagens mais tarde falam a partir de fatos e os eventos são escritos a partir deles, por isso não coloque planos ou suposições lá. Leve-o de volta com `Embodiment.RemoveFact(modId, stagingId, text)`.

| Adicionado | Como o retomar? |
|---|---|
| `Embodiment.Stage`, `Embodiment.StageText` | `Embodiment.Cancel(modId, stagingId)` ou `Embodiment.CancelOwn(modId, key)` |
| `Embodiment.AddFact` | `Embodiment.RemoveFact(modId, stagingId, text)` |

### Eventos

Subscreva: `AIInfluenceApi.Embodiment.Events.<Event> += ...`.

| Evento | Quando |
|---|---|
| `Checking` (`StagingCheck`) | Antes da aceitação de um cenário em fase; pode ser recusado (ver acima). `Staging.Id` ainda é `null`, as identidades dos seres a serem identificados ainda não são conhecidas |
| `Accepted` (`StagingInfo`) | Foi aceito um cenário escenificado: os seus seres existem, as suas ações estão na fila, os seus relógios estão definidos |
| `NotStaged` (`StagingRefusal`) | Um texto foi lido e nada surgiu: nada para fazer, o motor deixou cair tudo, um módulo adicionado recusou, ou a solicitação de IA falhou. `Reasons` São em inglês (podem estar vazios) |
| `FactRecorded` (`StagingFactInfo`) | Um fato foi gravado: algo realmente aconteceu no jogo . |
| `RunEnded` (`StagingRunEvent`) | Uma entrada terminou: um relógio se tornou realidade ou um ato foi realizado (`done`), ou falhou (`failed`, a razão está em `FailReason`). As entradas interrompidas no final do cenário escalonado não são comunicadas uma a uma — `Closed` vem em vez disso |
| `Closed` (`StagingInfo`) | Um cenário encenado começou a acabar: por si mesmo, com o fim de sua busca ou evento, pelas configurações, ou através de `Cancel` |
| `Noticed` (`WorldNotice`) | O jogo relatou alguma coisa, se algum cenário está em cena ou não, observa-o. |

`WorldNotice` é o próprio fluxo dos relatórios do jogo dos relógios de trabalho, reunidos em um só lugar: `Kind` (`WorldNoticeKinds`), `HeroId`, `PartyId`, `SettlementId`, `ItemId`, `Amount`, `What`, `Text`.

| `Kind` | O que aconteceu? |
|---|---|
| `sold`, `bought` | O jogador vendeu ou comprou bens no mercado de liquidação (`ItemId`, `Amount`, `SettlementId`) |
| `given`, `received` | O jogador deu ou recebeu ouro (`ItemId` = `null`) ou bens: um herói de jogo, um grupo de tropas, um acordo, um residente |
| `prisoners_handed`, `recruited` | O jogador entregou prisioneiros ou homens recrutados em um assentamento (`Amount`) |
| `tournament_won`, `entered` | O jogador ganhou um torneio; entrou num acordo |
| `captured`, `freed`, `died` | Um herói do jogo foi preso, é livre novamente (como — em `Text`), morreu |
| `built`, `cleared` | Um edifício foi concluído em uma cidade`What`; um esconderijo de bandidos foi limpo |
| `talked`, `settled` | O jogador falou com um residente marcado para um assunto; alguém fez o que um assunto lhes pediu |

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

Os manipuladores funcionam no fio principal (exceto `ReplyReceived` e `DiplomacyChecking`, ver abaixo). Uma exceção em um manipulador não afeta os outros ou o mod (é registado, primeiro 3 vezes).

| Evento | Quando |
|---|---|
| `Events.NpcSpoke` (`NpcLine`) | Uma linha NPC foi entregue: janela de diálogo ou um círculo de cena (incluindo NPCs conversas entre si). |
| `Events.PlayerSpoke` (`PlayerLine`) | O jogador disse algo a NPCs na janela ou em um círculo. |
| `Events.WorldEventAdded` (`WorldEventInfo`) | Um evento mundial foi adicionado (por mod ou um módulo adicional). |
| `Events.ReplyReceived` (`NpcReply`) **(API 2)** | A resposta do modelo chegou, as suas ações ainda não foram lidas; a lista de comandos pode ser editada. Não é o fio principal. |
| `Events.NpcLineApplied` (`NpcLine`) **(API 2)** | Os efeitos de uma linha são aplicados: relações, transferências, decisões, ações integradas e complementares do módulo. |
| `Events.IntimacyHappened` (`IntimacyInfo`) **(API 2)** | Uma interação íntima do jogador com um NPC ocorreu; a concepção já foi decidida (romance escrito). Dois NPCs juntos não levantam nenhum escrever o seu próprio no diário com `Family.NoteIntimacy`. Na janela de diálogo vem após as ações do módulo complementar da linha e antes `NpcLineApplied`. |
| `Events.MarriageHappened` (`MarriageInfo`) **(API 2)** | AI Influence Casou com dois heróis. |
| `Events.RequestStarted` / `Events.RequestFinished` (`AiRequestInfo`) **(API 2)** | Um pedido de texto para a IA foi enviado / terminado: linhas de conversa, eventos mundiais, declarações, cartas, veredictos e o resto. |
| `Events.HeroDied` (`DeathInfo`) **(API 2)** | Um herói do jogo morreu. |
| `Events.BecameHero` (`PromotionInfo`) **(API 2)** | Um residente ou um soldado tornou-se um herói do jogo: seu ID mudou de `scene_agent_N` para um herói de jogo. |
| `Events.StatementMade` (`KingdomStatementInfo`) **(API 2)** | Um governante fez uma declaração pública. |
| `Events.DiplomacyChecking` (`DiplomacyActionInfo`) **(API 2)** | A IA de um governante está prestes a tomar uma ação diplomática; definido `Cancel = true` para impedi-lo. **Pode estar fora do fio principal**: decidir a partir dos seus próprios dados. |
| `Events.DiplomacyTaken` (`DiplomacyActionInfo`) **(API 2)** | A IA de um governante tomou uma ação diplomática. |
| `Events.LawsChanged` (`LawChangeInfo`) **(API 2)** | A IA de um governante mudou as leis de um reino. |
| `Events.LetterDelivered` (`LetterInfo`) **(API 2)** | Uma carta de um NPC chegou ao jogador. |
| `Events.DiseaseAppeared` (`DiseaseInfo`) **(API 2)** | Uma doença apareceu; `Origin`: `event` (um surto de um evento mundial), `seasonal`, `spread` (transportado para um novo lugar), `mod`. |
| `Events.HeroFellIll` / `Events.HeroRecovered` (`HeroDiseaseChange`) **(API 2)** | Um herói do jogo ficou doente / recuperou-se. Uma morte por doença vem como `HeroDied` com `Kind = "Disease"`. |
| `Events.QuarantineChanged` (`QuarantineInfo`) **(API 2)** | Uma quarentena foi estabelecida, levantada ou esgotada (`Quarantined`, `EndDay`). |
| `Events.HerbsBought` (`HerbPurchaseInfo`) **(API 4)** | Alguém comprou ervas: o jogador ou um herói de jogo de IA, um senhor, um notável ou um chefe para seus aldeões (`ByAi`), para proteção ou um curso (`Purpose`: `protection`/`treatment`), onde, qual, quantos faixas (redondadas para tropas) e por quanto, quem é tratado (`PatientId`). Uma caravana que paga com a sua carteira não levanta nenhum: não tem herói de jogo. |
| `Events.TreatmentStarted` (`TreatmentStartInfo`) **(API 4)** | Um curso começou: um herói de jogo ou as tropas de um grupo de tropas / prisioneiros, onde, cuidados ou ervas, curando ou apenas segurando (`HoldsOnly`), dias, preço, quem começou (`Origin`: `player`, `ai`, `mod`). |
| `Events.HospitalLevelChanged` (`HospitalLevelInfo`) **(API 4)** | Um hospital ou enfermagem mudou seu nível: construído, danificado em um cerco, estabelecido por um mod. |
| `Events.HerbsRanOut` (`HerbShortageInfo`) **(API 4)** | Um local consumiu uma erva: menos de 0,2 feixe restante, nem mesmo o curso de um soldado. Para as ervas comuns (`Strength` 1) não há tratamento hospitalar até que surjam novas. |

`NpcLine`: `SpeakerId` (id do herói do jogo; para um residente — `scene_agent_N`), `SpeakerName`, `SpeakerIsHero`, `Text`, `AddressedId`, `ListenerHeroIds`, `Place` (`DialogueWindow` / `SceneCircle`), `PlayerPresent`, `SettlementId`, `Actions` (acções aceites da linha como comandos, por exemplo `attack:main_hero`, `mod:` incluídas).

`PlayerLine`: `Text`, `AddressedId`, `ListenerHeroIds`, `Place`, `SettlementId`.

`IntimacyInfo`: `NpcId`, `PartnerId` (o jogador é `main_hero`), `Conceived` (se uma gravidez começou), `MotherId`, `FatherId` (`null` para um par do mesmo sexo), `SettlementId` (onde o jogador está; `null` no mapa), (API 6) `Id` (cada interação própria, também duas de um par em um dia; o mesmo em cada manipulador), `Day` (tempo de campanha em dias, com a fração).

`MarriageInfo`: `FirstId`, `SecondId`, `PlayerInvolved`.

`AiRequestInfo`: `Id` (o mesmo no início e no final), `Kind` (`dialogue` — uma linha de conversa, de outra forma o nome da tarefa: `dynamic_event_generation`, `npc_letter_response`, `settlement_verdict`...; `raw` — sem nome), `Subject` (para `dialogue`: nome do orador), `Success`, `Seconds`, `ReplyText` (resposta crua do modelo; apenas em `RequestFinished` e apenas sobre sucesso). O próprio prompt da IA nunca é dado. Os pedidos de imagem, vídeo e voz não estão incluídos.

`DeathInfo`: `HeroId`, `Kind` (`OldAge`, `Childbirth`, `Disease`, `Battle`, `Execution`, `Murder`, `Roleplay`...), `KillerId` (o assassino como as pessoas o conhecem; um assassino oculto não é revelado), `SettlementId`, `WasRuler`, `CampaignDay`.

`PromotionInfo`: `OldId`, `HeroId`, `Name`, `SettlementId`.

`DiplomacyActionInfo`: `Action` (`DeclareWar`, `ProposePeace`, `AcceptPeace`, `ProposeAlliance`, `DemandTribute`, `ExpelClan`, `GrantFief`…), `KingdomId`, `TargetKingdomId`, `TargetClanId`, `SettlementId`, `Reason`, `Cancel`.

`LawChangeInfo`: `KingdomId`, `Changes` (`Kind`, `LawId`, `Name`). `LetterInfo`: `FromId`, `Text`.

Ordem de eventos para uma linha. `RequestStarted` → `RequestFinished` → `ReplyReceived` → `NpcSpoke` → `NpcLineApplied`. Na janela de diálogo `NpcSpoke` ocorre antes dos efeitos da linha e `NpcLineApplied` depois deles. Um casamento ou uma briga que começa quando a janela se fecha acontece ainda mais tarde: para um casamento há `MarriageHappened`. Em círculos `NpcSpoke` e `NpcLineApplied` vêm um após o outro, ambos após os efeitos.

O temporizador de "esperando resposta": inicie `RequestStarted`, pare `RequestFinished` com o mesmo `Id`.

---

## ⚠️ Regras

- **`modId` — 1–60 caracteres**: letras latinas, dígitos, `_ . -`. É o mesmo em todas as chamadas do teu mod. `AIInfluenceApi.UnregisterAll(modId)` Remove tudo o seu (regras, funções, ações, fila, dados do mundo, resolvedor de identidade, bloqueio de letras) exceto as assinaturas de eventos.
- Você pode se registrar a qualquer momento, incluindo em `OnSubModuleLoad` — antes de uma campanha. As chamadas de dados (`Npcs`, `World`, `Scene`) precisam de uma campanha em execução. As inscrições são válidas para toda a sessão de jogo; a inscrição do mesmo nome substitui novamente a antiga.
- Os eventos são simples C# `event`s. Subscreva uma vez (por exemplo, em `OnSubModuleLoad`). Com `+=` em `OnSessionLaunched` o processador é executado duas vezes após uma segunda carga de campanha; `UnregisterAll` não remove assinaturas.
- **Ações são oferecidas em dois tipos de conversa**: `Conversation` (o jogador participa) e `Background` (NPCs conversa entre si em uma cena, o jogador não está perto). Uma ação sobre o jogador verifica `turn.PlayerPresent` em `IsAvailable`. As cartas e palestras remotas não recebem nenhuma ação; notas e contextos giram para todos os tipos (veja `turn.Kind`).
- Não coloque `AIInfluence.Modding.dll` na pasta do seu mod — referência apenas (`Private = false`). Uma segunda cópia carregada tem o seu próprio armazenamento vazio: nada chega ao prompt da IA, sem erro.
- As funções de prompt de IA (`RegisterCharacterNotes`, `RegisterTurnContext`, `IsAvailable`) e os resolvedores de id podem ser desligados do fio principal. Apenas leitura, rápido, sem mudanças de jogo. Uma exceção nestes simplesmente deixa o texto fora e é registada.
- Escreva texto de prompto da IA em inglês, como o resto da prompto de IA de AI Influence: a IA responde na língua do jogo por conta própria.
- As interrupções de linha são unificadas para `\n`. Artificial inteligência texto rápido (regras do mundo, notas de caracteres, contexto de virada, regras de batalha e notas) nunca é cortado, nem são campos curtos (descrições, razões, notícias locais e similares): nenhum texto comprimento é limitado em qualquer lugar. Mantenha-o curto e texto longo custa ao jogador tempo e dinheiro.
- No log de mod (`logs/mod_log.txt`) tudo relacionado a API é marcado `[MOD_API]`.

---

## 🧪 Verificação no jogo

1. Registre uma regra mundial e comece uma campanha.
2. Pergunte a qualquer um NPC sobre o que diz a regra — eles devem saber como parte do mundo.
3. Assine a `Events.NpcSpoke` e mostre `line.Text` com `InformationManager.DisplayMessage` — uma mensagem aparecerá com cada linha.

---

## 📜 Histórico da API

O mais novo primeiro. O número em parênteses é `AIInfluenceApi.Version`.

API 9 · Eventos de ciclo de vida e progresso da Quest, controles de participantes, movimentos, cargas e verificações de versões em tempo de execução.

**AI Influence 8.0.1 (API 8)**
- "AI Acts in the World" seção `AIInfluenceApi.Embodiment` (versão inicial): leitura de cenários escenificados, eventos (`Accepted`, `NotStaged`, `FactRecorded`, `RunEnded`, `Closed`), relatórios do jogo como um fluxo (`Noticed`), recusa (`Checking`) e cancelamento (`Cancel`), um cenário escenificado do seu próprio de um esboço pronto (`Stage`) ou de um texto através da IA (`StageText`), fatos do seu próprio.
- `Features.WorldActions`, `Features.AdvancedQuests`.

**AI Influence 7.1.4 (API 7)**
- API A versão é inalterada. Todos os limites de comprimento do texto no API desapareceram. O limite de 300 caracteres por comando (`Actions.QueueForNextReply` e a lista final de comandos de uma resposta após `ReplyReceived`): antes, um comando longo (por exemplo, com um longo `reason`) foi silenciosamente abandonado inteiro. Notas de história, descrições de heróis do jogo, cartas, razões de reunião, humor, notícias e eventos locais, doenças, linhas e ações do jogador em uma cena, palavras para um capitão e razões de batalha, ação e descrições de ordem não são mais cortadas. `Actions.Register` não lança mais em um longo `Description`/`Usage`, nem `World.SetDefaultData` em dados superiores a 200000 chars. Nome e `modId` formatos são inalterados.

**AI Influence 7.1.3 (API 7)**
- `Npcs.Initialize(modId, heroId)` — criar os dados de um herói do jogo AI Influence sempre que o módulo adicional precisar dele, sem esperar que o herói do game se aproxime do jogador.

**AI Influence 7.1.2 (API 6)**
- A versão API não mudou (ainda `6`): não há novos membros, apenas o comportamento dos membros existentes mudou.
- Os limites de comprimento no texto de prompt de IA dos módulos adicionais desapareceram: `Prompt.SetWorldRules` (era 3000 caros), `Prompt.RegisterCharacterNotes` e `Prompt.RegisterTurnContext` (era 1500), `Battle.SetRules` (era 3000) e `Battle.SetCommanderNote` (era 1500). O texto já não está cortado. Cada NPC recebe as regras do mundo em cada solicitação, por isso o texto longo custa ao jogador tempo e dinheiro: mantenha-o curto.
- Os limites em campos curtos (descrições, razões, notícias locais, descrição do herói do jogo, letras e similares) permanecem inalterados.

**AI Influence 7.1.1 (API 6)**
- Batalha: tropas comandantes, a seção `AIInfluenceApi.Battle`.
- Nascimentos e parentesco.
- `Npcs.RequestMeeting` com motivo de recusa (`MeetingRefusal`), `Npcs.HideDialogStats`.
- `IntimacyInfo`: `Id` e `Day`.

**AI Influence 7.1.0 (API 5)**
- `NpcBond.Escalation` Removido: o mod não tem mais escalada.
- O modelo seleciona ações de módulos adicionais no campo `mod` do formulário `deeds`.

**AI Influence 7.0.5 (API 4)**
- Hospitais, ervas e tratamento: `Hospitals`, cursos e proteção em `Diseases`.
- Eventos `HerbsBought`, `TreatmentStarted`, `HospitalLevelChanged`, `HerbsRanOut`.

**AI Influence 7.0.3 (API 3)**
- Letras: `Npcs.SetAllowsLetters`, `Npcs.BlockLetters`, `NpcKnowledge.AllowsLetters`.

**API 2**
- Tudo marcado (API 2) no texto: relações e humor, escrita de confiança, romance e descrição de um herói de jogo, reuniões e cartas de um heróis de jogo, eventos mundiais e notícias locais, dados mundiais para conversões, cena, doenças, edição de ações de uma resposta, a maioria dos eventos.
- As notas de caracteres se mudaram após o histórico da conversa: elas não mais tocam o cache.

**API 1 (AI Influence 7.0)**
- Primeira versão: leitura NPC e dados do mundo, regras do mundo, notas de caracteres, contexto de virada, ações próprias, eventos de linha.


## Assinaturas e tipos de dados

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
