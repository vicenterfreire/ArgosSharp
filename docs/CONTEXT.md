# Contexto atual

> Atualizado em 2026-12-17. Registro factual para handoff entre sessões/dev/IA.

## Estado verificado

- **FATO:** `dotnet build ArgosSharp.slnx` compila (0 erros; 6 avisos `NU1510` preexistentes em Domain/Application).
- **FATO:** `dotnet test ArgosSharp.slnx` passou: 137 testes (Domain 30, Application 15, Infrastructure 51, API 27, Desktop 14).
- **FATO:** Smoke do host desktop: `Host.CreateApplicationBuilder` + `ConfigureDesktop()` iniciou/parou, `EnsureCreated()` criou o SQLite local, `LocalJobWorker` executou sem erro e a janela WPF/BlazorWebView renderizou (captura de tela).
- **FATO:** Smoke de `IDesktopFacade`: listou 3 sources e criou/listou 1 job no SQLite local. O DB usado no smoke foi removido ao final; a aplicação recria o schema na próxima execução.
- **FATO:** Stryker executado em 2026-12-15 (`dotnet-stryker -- --solution ArgosSharp.slnx --concurrency 4`). Score **29,11%** (killed 126, survived 32, timeout 5, compile error 28, no coverage 287, ignored 83; 163 testados de 561). Relatório: `StrykerOutput/2026-12-15.02-09-45/reports/mutation-report.html`.
- **FATO:** `JobPosting`/`IndeedScraper` existem no código, mas estão fora do MVP (apenas `JobType.NewsArticles`).
- **DESCONHECIDO:** Execução ponta a ponta contra PostgreSQL/MinIO real não validada neste ambiente (migrations não aplicadas/execução não exercitada contra banco real na sessão).

## Última alteração (sessão)

- **FATO (código):** Epic 2 / E2-S5 — novo projeto `src/ArgosSharp.Desktop` (Blazor Hybrid/WPF) chamando Application diretamente via `IDesktopFacade`, sem HTTP, Postgres, MinIO ou `.env`.
- **FATO (correção):** `ConfigureDesktop()` chama `AddWpfBlazorWebView()` e `MainWindow` atribui `BlazorWebView.Services`; sem ambos o WebView2 abria em branco. Validado por inspeção do DOM renderizado (`document.documentElement.outerHTML`).
- **FATO (código):** Ícone `.ico` multi-tamanho (16–256 px) em `Assets/`, usado como `ApplicationIcon` e `Window.Icon`; logo PNG exibida no cabeçalho. Carregamento da logo validado por `naturalWidth = 256` no WebView2.
- **FATO (correção):** seletores `::text()`/`::attr()` removidos dos scrapers de notícias; `IHtmlParser.QueryAttribute()` lê `href` explicitamente e seletores vazios são ignorados. Isso eliminou `The string did not match the expected pattern.` no mapeamento com AngleSharp.
- **FATO (correção):** `CSVResultExporter` converte `NewsArticle`/`JobPosting` em dicionários antes de `WriteRecords`, pois CsvHelper 34 exige `[CsvRecord]` ou registro dinâmico. O Domain continua sem dependência do CsvHelper.
- **FATO (correção):** scrapers de notícias passam `OuterHtml` dos cards (`IHtmlParser.QueryHtmls`) para `NewsMapper`; antes passavam `TextContent`, que era reparseado sem marcação e gerava `No title`/`No link`. `NewsMapper` também extrai `dd/MM/yyyy` de textos como `Publicado em 14/12/2026`.
- **FATO (código):** `AddApplicationCore()` separa os serviços da Application do `JobWorker` padrão; a API continua usando `AddApplication()` inalterado.
- **FATO (código):** `AddLocalInfrastructure()` registra `ArgosDbContext` com SQLite e reusa repositórios/scrapers/exporters/`FileSystemStorage`; `AddInfrastructure()` (API) permanece com Npgsql + MinIO client.
- **FATO (código):** `LocalJobExecutionQueue` usa o DB como fila durável (claim de `Enqueued` com 2 consumidores) e recupera `Processing` órfão como `Failed`; `LocalBootstrapper` roda `EnsureCreated()` e cria diretórios locais.
- **FATO (código):** `LocalAppPaths` resolve `%LocalAppData%\ArgosSharp\data\argos.db`, `artifacts\` e `logs\`, com validação de traversal; logger em arquivo instalado no host local.
- **FATO (código):** UI `Main.razor`: criar job, executar, listar jobs/execuções/artefatos, exibir erro, abrir arquivo de artefato pelo nome, abrir pasta de artefatos e polling de status. `IDesktopFacade.OpenArtifactAsync` valida a chave relativa, confirma que o arquivo existe e usa `Process.Start` com `UseShellExecute` para o programa padrão do Windows.
- **FATO (código):** `CreateJobExecutionUseCase` captura falha de enfileiramento/persistência, marca execução como `Failed` e retorna a execução (não relança). *Impacto de contrato:* em falha de enfileiramento o controller passa a retornar `200 OK` com execução `Failed` (antes propagaria exceção/500) — confirmar semântica desejada.
- **FATO (código):** `JobProcessorService` captura exceção de processamento, marca `Failed` e persiste (não relança).
- **FATO (código):** Validação de `Sources` contra scrapers registrados por `JobType` via `IScraperContext.IsKnowSource(source, jobType)`; `CreateJobValidator` aplica quando `IScraperContext` é injetado (opcional).
- **FATO (código):** `JobExecution.CreatedAt` adicionado na entidade/configuração EF; `QueuedAt` não é mais exigido na configuração.
- **FATO (código):** `ValueComparer` de `Sources` (null-safe, sequência) aplicado em `JobConfiguration` e `JobExecutionConfiguration`.
- **FATO (testes):** testes adicionados/ajustados para `JobProcessorService` (status/timestamps), `JobsController` (404), `CreateJobValidator` (JobType/Priority inválidos, source vazia/não registrada/registrada).
- **FATO (docs):** documentação consolidada em `docs/`; `specs/` e `knowledge-base/` movidos para dentro de `docs/`; diagramas/rascunhos arquivados.
- **FATO (docs):** `docs/index.md` é o manual do usuário final do desktop (primeiro uso, criação/execução de jobs, artefatos, caminhos locais e solução de problemas); `docs/CODE_INDEX.md` continua como índice técnico.
- **FATO (código):** i18n do desktop: `IDesktopLocalizer`/`DesktopLocalizer` com `pt-BR` e `en-US`, preferência persistida em `data/ui-language.txt`, seletor no cabeçalho e tradução de rótulos/status/mensagens do facade sem alterar Domain/Application.
- **FATO (código, branch feature/004-complete-i18n):** API localiza ProblemDetails/validação por Accept-Language (pt-BR default, en-US) via ApiTextCatalog; Desktop mapeia mensagens conhecidas de erro de camadas inferiores na borda (ResolveErrorMessage). Push/PR e release pendentes de decisão do dev.

## Pendências conhecidas

- Gerar/aplicar migration EF para `JobExecution.CreatedAt` (coluna existe no modelo/config; migration não criada).
- Validar runtime real: Postgres/MinIO (Podman), aplicar migrations, `POST /Jobs` (201), `GET /Jobs/{id}` (200/404), `POST /JobExecution` e comportamento de falha.
- Revisar sobreviventes/no-coverage do Stryker e adicionar testes de valor (ex.: `CreateJobExecutionUseCase`, `ScraperContext.IsKnowSource`, casos de scrapers/mapper onde fizer sentido).
- Confirmar semântica de resposta quando enfileiramento falha (200 com `Failed` vs erro HTTP).
- Epic 2 (desktop local-first): spec/plan/tasks/acceptance em `docs/specs/features/002-desktop-local-first/`. Confirmados: AppData `ArgosSharp`, storage path relativo, worker no mesmo processo com 2 consumers fixos, instalador, migrations dual-provider opção A (separadas por provider).
- **DIVERGÊNCIA (fato):** desktop usa `EnsureCreated()`; migrations SQLite separadas (opção A do plano) ainda não existem. `ArtifactsService` grava `executions/{jobExecutionId}/{fileName}`, enquanto o plano prevê `jobs/{jobId}/executions/{executionId}/...`.
- Instalador do desktop (formato ainda não decidido) e empacotamento do runtime WebView2 pendentes (S3/S6).
- Cobertura automatizada do desktop ainda limitada a `LocalAppPaths` e `LocalJobExecutionQueue`; host/facade/UI validados apenas por smoke manual.
- PR #19 (E2-S2 storage local) aguardando revisão: pontos em aberto — DI global de `FileSystemStorage` e chave de artefato em `ArtifactsService`.
- Migração .NET 10 / pacotes (planejada pelo desenvolvedor, após estabilização).

## Decisões ativas (resumo)

- MVP: runtime local/containerização; sem AWS/SQS/RabbitMQ; só `JobType.NewsArticles`.
- API no host, Postgres/MinIO em container (Podman); `.env` na raiz; bucket S3/MinIO criado pela aplicação quando ausente.
- Desktop local-first (Epic 2): Windows, Blazor Hybrid (WPF), chama Application direto (API preservada para pitch); dual-provider EF Core (Postgres + SQLite) desde já; fila/estado durável no DB (sem LiteDB); execução `Processing` interrompida no fechamento => `Failed` com mensagem de interrompida; storage em `%LocalAppData%\ArgosSharp\artifacts\jobs\{jobId}\executions\{executionId}\...`; logs em `%LocalAppData%\ArgosSharp\logs\`; IDs `int/int`. (Confirmadas pelo desenvolvedor na conversa; registrar em `decisions/` ao formalizar.)
