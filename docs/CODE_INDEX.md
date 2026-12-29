# Índice de código

Índice factual da solução (baseado no código atual).

## Solução / projetos

- `ArgosSharp.slnx` (raiz)
- `src/ArgosSharp.Domain` — domínio (entidades, VOs, enums, fábricas, exceções)
- `src/ArgosSharp.Application` — casos de uso, contratos, portas (interfaces), serviços de orquestração
- `src/ArgosSharp.Infrastructure` — EF Core (Postgres/SQLite), filesystem storage, scrapers, exporters, HTTP/parser
- `src/ArgosSharp.Api` — host HTTP ASP.NET Core, controllers, DI de API, validators, mappings
- `src/ArgosSharp.Desktop` — host Windows Blazor Hybrid (WPF), DI local, UI, fila durável e bootstrap local; `<AssemblyName>Argos</AssemblyName>` gera `Argos.exe` (RootNamespace mantido `ArgosSharp.Desktop`)
- `tests/*` — testes unitários por camada (Domain/Application/Api/Infrastructure/Desktop)

## Entrypoints e composição

- `src/ArgosSharp.Api/Program.cs` — carrega `.env` (DotNetEnv), registra controllers/Swagger/validators/mappings, `AddInfrastructure()`, `AddApplication()`, `AddDomain()`, `MapControllers()`.
- `src/ArgosSharp.Application/DependencyInjection.cs` — `AddApplicationCore()` registra use cases, `JobProcessorService`, `ScraperContext`, `ArtifactsService`, `ExportService` e `JobExecutionQueue` (singleton, Channel); `AddApplication()` acrescenta `JobWorker` (hosted service).
- `src/ArgosSharp.Infrastructure/DependencyInjection.cs` — `AddInfrastructure()` usa Npgsql + cliente MinIO; `AddLocalInfrastructure()` usa SQLite sem MinIO/.env. Ambos compartilham repositórios, `IArtifactStorage` (`FileSystemStorage`), scrapers, `IHttpFetcher`/`IHtmlParser` e exporters.
- `src/ArgosSharp.Domain/DependencyInjection.cs` — fábricas de domínio.
- `src/ArgosSharp.Desktop/App.xaml.cs` — host Windows (`Host.CreateApplicationBuilder` + `ConfigureDesktop()`); chama `StartAsync()` antes de mostrar a janela.
- `src/ArgosSharp.Desktop/Configuration/HostBuilderExtensions.cs` — composição local: `AddLocalInfrastructure()`, `AddDomain()`, `AddApplicationCore()`, `AddWpfBlazorWebView()`, fila durável (substitui o `Channel`), `LocalBootstrapper`, `LocalJobWorker`, `IDesktopFacade` e logger em arquivo.

## API (controllers)

- `src/ArgosSharp.Api/Controllers/JobsController.cs`
  - `POST /Jobs` (`CreateJob`) => 201 CreatedAtAction(GetJobById)
  - `GET /Jobs` (`GetAllJobs`)
  - `GET /Jobs/{id}` (`GetJobById`) => 200 ou 404 ProblemDetails
- `src/ArgosSharp.Api/Controllers/JobExecutionController.cs`
  - `POST /JobExecution` (`CreateJobExecution`) => 200 com `JobExecution` (inclui falha marcada como Failed no fluxo atual)

## Desktop (Blazor Hybrid / WPF)

- `src/ArgosSharp.Desktop/MainWindow.xaml.cs` — hospeda `Main.razor` em `BlazorWebView` (`#app`); atribui `BlazorWebView.Services` ao provider do host, define o ícone da janela e injeta `IDesktopFacade` como parâmetro do componente.
- `src/ArgosSharp.Desktop/Assets/argossharp.ico` — ícone multi-tamanho da janela/taskbar; `src/ArgosSharp.Desktop/wwwroot/logo.png` — mesma marca no cabeçalho da UI.
- `src/ArgosSharp.Desktop/Main.razor` — cria jobs, inicia execuções, lista jobs/execuções/artefatos, mostra erro, abre o arquivo pelo nome e abre a pasta de artefatos; seletor de idioma PT/EN; polling leve enquanto há execuções ativas.
- `src/ArgosSharp.Desktop/Shared/IDesktopFacade.cs` — fronteira da UI; a UI não acessa `DbContext`, repositórios ou infraestrutura diretamente.
- `src/ArgosSharp.Desktop/Shared/IDesktopLocalizer.cs` — fronteira de i18n da UI/facade com `pt-BR`/`en-US` e evento de troca.
- `src/ArgosSharp.Desktop/Services/DesktopFacade.cs` — chama os casos de uso da Application, monta os view models da UI, abre artefatos/pasta com o shell do Windows e traduz suas próprias mensagens.
- `src/ArgosSharp.Desktop/Services/DesktopLocalizer.cs` — tabela PT/EN em código, preferência em `data/ui-language.txt` e `LanguageChanged` para redesenhar a UI sem reinício.
- `src/ArgosSharp.Desktop/Workers/LocalJobExecutionQueue.cs` — fila durável no DB: `Enqueued` sobrevive ao processo, claim atômico (2 consumidores) e recuperação de `Processing` órfão.
- `src/ArgosSharp.Desktop/Workers/LocalJobWorker.cs` — dois `BackgroundService` consumers no mesmo processo.
- `src/ArgosSharp.Desktop/Configuration/LocalBootstrapper.cs` — cria diretórios, `EnsureCreated()` do SQLite e marca execuções interrompidas como `Failed`.
- `src/ArgosSharp.Desktop/Configuration/LocalAppPaths.cs` — resolve `%LocalAppData%\ArgosSharp\{data,artifacts,logs}` e valida chaves de storage relativas.
- `src/ArgosSharp.Desktop/Health/` — dashboard web de saúde dos scrapers: `ScraperHealthModels.cs` (relatório), `ScraperHealthProbe.cs` (sondas de estrutura e busca por source), `ScraperHealthService.cs` (execução e persistência em `%LocalAppData%\ArgosSharp\health\`), `ScraperHealthRule.cs` (classificação pura `OK`/`SemNoticias`/`Atencao`/`Quebrado`), `HealthDashboardHost.cs` (host Kestrel headless --health-dashboard / --health-check-once e HTML dos cards).
- `src/ArgosSharp.Desktop/App.xaml.cs` — despacha `--health-dashboard` e `--health-check-once` para `HealthDashboardHost` sem abrir WPF; `ConfigureDesktopCore()` registra o núcleo local sem `AddWpfBlazorWebView()`.

## Contratos / DTOs

- `src/ArgosSharp.Application/Contracts/Jobs/JobRequest.cs`
- `src/ArgosSharp.Application/Contracts/Jobs/JobResponse.cs`
- `src/ArgosSharp.Application/Contracts/Jobs/JobParametersDto.cs`
- `src/ArgosSharp.Application/Contracts/JobExecutions/CreateJobExecutionRequest.cs`

## Casos de uso / serviços (Application)

- Jobs: `CreateJobUseCase`, `GetJobUseCase` (+ interfaces)
- Execução: `CreateJobExecutionUseCase` (cria execução, enfileira; falha => `FailProcessing` + update + retorna)
- Processamento: `JobProcessorService` (carrega job, busca notícias via `IScraperContext`, exporta CSV, persiste artefato, marca Completed/Failed)
- Fila/worker: `IJobExecutionQueue`/`JobExecutionQueue` (Channel em memória, host API), `JobWorker` (BackgroundService); desktop substitui por `LocalJobExecutionQueue` + `LocalJobWorker` (DB como fonte de verdade)
- Scraping: `IScraperContext`/`ScraperContext` (catálogo por nome/JobType; `IsKnowSource`)
- Artefatos/export: `IArtifactsService`/`ArtifactsService`, `IExportService`/`ExportService`

## Portas (interfaces)

- Repositórios: `IJobRepository`, `IJobExecutionRepository`, `IArtifactRepository`
- Storage: `IArtifactStorage` (bytes/stream -> `ArtifactStorageResult`)
- Scraping: `IHttpFetcher`, `IHtmlParser`, `INewsArticlesScrapers`, `IJobPostingsScrapers`
- Export: `IResultExporter`

## Domínio

- Entidades: `Job`, `JobExecution`, `Artifact`
- VOs: `JobParameters`, `JobExecutionResult`, `NewsArticle`, `JobPosting` (fora do MVP), `ResultExport`, `ArtifactStorageResult`, `ScraperSelectors`
- Enums: `JobType` (NewsArticles/JobPosting), `JobStatusEnum` (Created/Enqueued/Processing/Completed/Failed), `JobPriority`, `ExportFormat`
- Fábricas: `IJobFactory`/`JobFactory`, `IJobExecutionFactory`/`JobExecutionFactory`

## Infraestrutura

- Persistência EF Core: `ArgosDbContext` + configurations (`JobConfiguration`, `JobExecutionConfiguration`, `ArtifactsConfiguration`, `DatabaseConfiguration`)
- Migrations: `20260817124112_CreateJobTable`, `20261210131322_UpdatingTables`, `20261212060346_AddJobTimestamps` (+ ModelSnapshot)
- Repositórios: `JobRepository`, `JobExecutionRepository`, `ArtifactRepository`
- Storage: `Storage/FileSystemStorage.cs` (registrado em ambos os hosts; raiz em `%LocalAppData%\ArgosSharp\artifacts`); `Storage/ArtifactStorage.cs` (MinIO; existe, não registrado no DI atual)
- Scrapers: `Scrapers/NewsArticles/{Caraguatatuba,SaoJosedosCampos,SaoSebastiao,Ubatuba}Scraper.cs`; `Scrapers/JobPostings/IndeedScraper.cs` (fora do MVP)
- Exporters: `CSVResultExporter` (linhas convertidas em dicionários para CsvHelper 34), `JsonResultExporter`
- HTTP/parse: `Http/Fetcher/HttpClientFetcher.cs`, `Http/Parser/AngleSharpHtmlParser.cs` (`QueryText`, `QueryHtmls`, `QueryTexts` e `QueryAttribute`; seletores vazios retornam sem consultar o AngleSharp)
- Mapeadores auxiliares: `Mapper/NewsMapper.cs`, `Mapper/JobPostingsMapper.cs`, `Extractor/PaginationExtractor.cs`

## Testes

- `tests/ArgosSharp.Domain.UnitTests` — entidades/VOs/fábricas
- `tests/ArgosSharp.Application.UnitTests` — use cases/serviços (ex.: `JobProcessorService`)
- `tests/ArgosSharp.Api.UnitTests` — controllers/validators
- `tests/ArgosSharp.Infrastructure.UnitTests` — scrapers/storage/exporters/repos (conforme projeto)
- `tests/ArgosSharp.Desktop.UnitTests` — `LocalAppPaths` (traversal/rooted), `LocalJobExecutionQueue` (claim e recuperação com SQLite in-memory), `DesktopLocalizer` e `ScraperHealthRule` (classificação e cores dos cards)

## Config / runtime local

- `compose.yaml` (raiz): Postgres + MinIO/S3 compatível para dev local (host API).
- `.env` (local, não versionado) / `.env.sample` (host API).
- Desktop: sem config externa; DB SQLite em `%LocalAppData%\ArgosSharp\data\argos.db`, artefatos em `%LocalAppData%\ArgosSharp\artifacts\`, logs em `%LocalAppData%\ArgosSharp\logs\`.
- `README.md` (raiz) — visão de portfólio/execução.

## Pontos de atenção (fato)

- API: fila `Channel` em memória (não durável entre processos). Desktop: fila durável no SQLite (2 consumidores).
- `JobExecution.CreatedAt` está no modelo/config, mas não há migration criada para ele.
- Desktop usa `EnsureCreated()` para o SQLite; migrations separadas por provider (opção A do plano) ainda não foram criadas.
- `ArtifactsService` grava `executions/{jobExecutionId}/{fileName}`; o plano prevê `jobs/{jobId}/executions/{executionId}/...` (divergência em revisão).
- Desktop compila para `net11.0-windows10.0.17763.0` (exigido pelo WebView2/WinRT); demais projetos permanecem em `net11.0-windows`.
- Sem `IJobPostingScraper` registrado no MVP; `JobType.JobPosting` existe no enum.
