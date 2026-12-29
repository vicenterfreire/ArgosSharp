# Roadmap 005 — Checagem diária de saúde dos scrapers

## Status

- **Estado:** **implementada (primeira versão)** em 2026-12-28; falta apenas configurar a tarefa diária no Agendador de Tarefas do Windows no PC do dev.
- **Data:** 2026-12-28 (revisado após decisões do dev no mesmo dia).
- **Origem:** **DECISÃO (dev, 2026-12-28)** — rotina diária para detectar se algum site mudou de layout ou deixou de funcionar, exibida num **dashboard web** acessível do celular/PC do trabalho.

## Decisões do dev (2026-12-28)

1. **DESCARTADA a checagem diária com HTML salvo / fixtures.** **DECISÃO (dev):** HTML salvo não reflete o HTML atual do portal e pode gerar falso positivo. **FATO:** os testes unitários existentes que usam HTML de exemplo (ex.: `SaoJosedosCamposScraper.UnitTests`) permanecem como testes de regressão do nosso parser — eles não são a sonda diária do site.
2. **Verificação do código acontece por feature.** **DECISÃO (dev):** a cada implementação de feature roda `dotnet test` para confirmar que nada quebrou; isso não faz parte da rotina diária de saúde dos portais.
3. **Execução local no cron do Windows.** **DECISÃO (dev):** o notebook fica ligado ~99% do tempo, então a checagem diária pode ser agendada no próprio Windows (Agendador de Tarefas / cron local), sem depender de CI nem de servidor.
4. **Falta de notícias para o termo não é erro.** **DECISÃO (dev):** se o termo de busca não retornar notícias de fato, isso é "sem notícias", não falha do scraper.

## Objetivo e princípio de diagnóstico

Detectar **mudança de layout ou falha do portal**, não "ausência de resultado para uma palavra-chave". Por isso o critério de saúde **não pode depender apenas de um termo fixo retornar itens**.

A sondagem usa **dois sinais por source**:

| Sinal | O que consulta | O que prova |
|---|---|---|
| **Estrutura (listagem/base, sem filtro de termo)** | Página base de notícias do portal (ex.: `https://www.sjc.sp.gov.br/noticias`) | HTTP respondeu, o container esperado existe (`div#listaNoticias` no caso de SJC), há cards e o parser consegue mapear artigos válidos |
| **Busca com termo de teste** (informativo) | URL/POST de pesquisa com um termo pequeno e `depth = 1` | O fluxo de busca continua coerente quando há resultados; **0 resultados aqui nunca é erro** se a estrutura estiver intacta |

**INFERÊNCIA:** portais institucionais de prefeitura quase sempre têm notícias na listagem geral; se a listagem base passa a devolver 0 cards ou o seletor raiz desaparece, o sinal é de layout mudou, não de "sem notícias". Se a estrutura está intacta e só o termo de teste deu 0, é falta de notícias para aquele termo.

## Status por source

| Status | Condição | Gera alerta? |
|---|---|---|
| `OK` | Portal respondeu, seletor raiz presente, listagem/base com cards e artigos mapeados válidos (título, link, data, `source`) | Não |
| `Sem notícias` | Estrutura intacta, mas o termo de teste não retornou itens | **Não** — informativo, não é erro |
| `Atenção` | Estrutura presente, mas queda brusca de cards na listagem/base frente ao dia anterior (limiar a definir) | Sim (sinal fraco) |
| `Quebrado` | HTTP de erro/timeout, seletor raiz ausente, exceção no parse ou 0 cards na listagem/base | Sim |

Para detectar `Atenção` sem guardar HTML antigo, registrar **apenas métricas do dia** (HTTP status, seletor raiz presente sim/não, contagem de cards, contagem de artigos válidos, massa de dados) e comparar com a execução anterior. **INFERÊNCIA:** é opcional na primeira versão e não reintroduz HTML salvo nem fixture.

## Como vai rodar no Windows (INFERÊNCIA de implementação)

**FATO:** `App.xaml.cs` usa `Host.CreateApplicationBuilder(e.Args)` + `builder.ConfigureDesktop()`, que registra `LocalAppPaths`, SQLite local, `AddLocalInfrastructure()`, `AddApplicationCore()`, `LocalBootstrapper` e `LocalJobWorker`; hoje sempre abre `MainWindow`.

Caminho mais simples, reutilizando o que já existe:

1. Adicionar um **modo headless** no entrypoint do Desktop, por argumento (ex.: `ArgosSharp.Desktop.exe --health-check`): constrói o mesmo host via `ConfigureDesktop()`, **não abre janela**, executa a sondagem das sources registradas, grava o relatório em `%LocalAppData%\ArgosSharp\...` e encerra.
2. Criar uma **tarefa agendada no Windows** (uma vez ao dia, em horário definido pelo dev) apontando para esse comando.
3. O relatório fica disponível em arquivo local (texto/JSON) e, numa etapa posterior, pode ser exibido no Desktop.

Isso evita criar um projeto novo só para a checagem e mantém um único composition root. A decisão entre headless no `.exe` do Desktop vs. um `hostAgent` separado fica registrada como **DESCONHECIDO / a confirmar** (ver também `006-export-and-license.md` para o agendamento de jobs Pro).

## Implementação verificada (FATO, 2026-12-28)

- `dotnet build ArgosSharp.slnx`: 0 erros. `dotnet test ArgosSharp.slnx`: **150/150 verdes** (incluindo 7 novos testes em `tests/ArgosSharp.Desktop.UnitTests/Health/`).
- `ArgosSharp.Desktop.exe --health-check-once`: rodou contra os portais reais e gravou `%LocalAppData%\ArgosSharp\health\latest.json` + histórico. Resultado observado: `caraguatatuba` OK (4 itens), `sao_jose_dos_campos` OK (15 itens), `sao_sebastiao` Quebrado (seletor `page-content`/`article`/`notice-date` ausente no HTML atual), `ubatuba` Quebrado (seletor `blog-items`/`search-item-content` ausente no HTML atual). **Os scrapers dessas duas fontes não foram alterados** — o dashboard cumpriu o papel de detectar mudança de layout.
- `ArgosSharp.Desktop.exe --health-dashboard`: serviu HTML na porta 5088 com cards e borda lateral esquerda por status (verde `#22c55e`, azul `#3b82f6`, laranja `#f59e0b`, vermelho `#ef4444`), mais `/api/health` e `POST /api/health/run`. Binding padrão `http://0.0.0.0:5088` para acesso do celular/PC do trabalho; `ARGOS_HEALTH_TOKEN` opcional protege os endpoints.
- Para corrigir o build que impedia a feature, `IHttpFetcher` recebeu `PostStringAsync` (já exigido por `ParaibunaScraper.cs:55`) e `HttpClientFetcher` o implementou via JSON. Tests stub atualizado.

## Etapas verificáveis

1. ~~**M1 — Entrypoint headless**~~ **concluído:** `--health-check-once` e `--health-dashboard` via `App.xaml.cs` + `HealthDashboardHost`, sem WPF.
2. ~~**M2 — Sondagem e relatório**~~ **concluído:** `ScraperHealthProbe`, `ScraperHealthService`, `ScraperHealthRule` e persistência em `%LocalAppData%\ArgosSharp\health\`.
3. **M3 — Agendamento Windows:** **DECISÃO (dev):** o próprio dev agenda no PC; não criamos tarefa automaticamente. Comando: `ArgosSharp.Desktop.exe --health-check-once` uma vez por dia.
4. **M4 — Exibição/alerta no Desktop (opcional, ver 006):** mostrar último status por source na janela WPF e avisar apenas em `Atenção`/`Quebrado`; pode virar recurso da licença.

## Exemplos de critérios de aceite (a detalhar na spec)

- **Dado** um portal que responde 200 com o container e cards de notícias intactos, **quando** o termo de teste retornar 0 itens, **então** o status é `Sem notícias` e **não** há alerta.
- **Dado** um portal que passa a responder 403, **quando** rodar a checagem, **então** o status é `Quebrado` com o motivo HTTP e data/hora da checagem.
- **Dado** um portal que responde 200 mas trocou o container de notícias, **quando** rodar a checagem, **então** o status é `Quebrado` por "seletor raiz ausente / 0 cards na listagem", sem depender do termo de teste.
- **Dado** duas execuções consecutivas, **quando** uma source sai de `OK` para `Atenção`/`Quebrado`, **então** o relatório destaca a mudança e a última data `OK`.

## Riscos e pendências

- **FATO (bloqueio atual no HEAD):** `dotnet build ArgosSharp.slnx` falha em `src/ArgosSharp.Infrastructure/Scrapers/NewsArticles/ParaibunaScraper.cs:55` — `IHttpFetcher` não define `PostStringAsync`. Como o código é validado por feature/PR (decisão 2), esse tipo de quebra deve ser resolvido antes de evoluir a sondagem.
- **FATO:** `ParaibunaScraper` não está registrado em `AddLocalInfrastructure()`; `Caraguatatuba`, `SaoSebastiao`, `SaoJosedosCampos` e `Ubatuba` estão. **DESCONHECIDO:** quais sources entram na primeira sondagem.
- Alguns portais podem não ter listagem pública simples ou usam POST (ex.: Paraibuna); **DESCONHECIDO:** se todos os scrapers conseguem responder ao sinal de estrutura sem termo — pode ser necessário definir um "termo base" amplo por source.
- Portais podem aplicar rate limiting; a sondagem roda 1x/dia, com timeout e sem paralelismo agressivo.
- Termo de teste pode ficar obsoleto; como ele é informativo (não define erro), o risco de falso alerta é baixo.
- **DECISÃO pendente:** horário diário, sinais exatos por source, limiar de `Atenção`, formato do relatório e se a exibição no Desktop será gratuita ou Pro (006).
