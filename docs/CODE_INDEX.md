# Índice de código

Índice factual da solução (baseado no código atual).

## Solução / projetos

- `ArgosSharp.slnx` (raiz)
- `src/ArgosSharp.Domain` — domínio (entidades, VOs, enums, fábricas, exceções)
- `src/ArgosSharp.Application` — casos de uso, contratos, portas (interfaces), serviços de orquestração
- `src/ArgosSharp.Infrastructure` — EF Core/Postgres, MinIO storage, scrapers, exporters, HTTP/parser
- `src/ArgosSharp.Api` — host HTTP ASP.NET Core, controllers, DI de API, validators, mappings
- `tests/*` — testes unitários por camada (Domain/Application/Api/Infrastructure)

## Entrypoints e composição

- `src/ArgosSharp.Api/Program.cs` — carrega `.env` (DotNetEnv), registra controllers/Swagger/validators/mappings, `AddInfrastructure()`, `AddApplication()`, `AddDomain()`, `MapControllers()`.
- `src/ArgosSharp.Application/DependencyInjection.cs` — registra use cases, `JobProcessorService`, `ScraperContext`, `ArtifactsService`, `ExportService`, `JobExecutionQueue` (singleton, Channel), `JobWorker` (hosted service).
- `src/ArgosSharp.Infrastructure/DependencyInjection.cs` — `DbContext` (Npgsql, `DatabaseConfiguration.GetConnectionString()`), repositórios, `IArtifactStorage` (MinIO), scrapers, `IHttpFetcher`/`IHtmlParser`, exporters.
- `src/ArgosSharp.Domain/DependencyInjection.cs` — fábricas de domínio.

## API (controllers)

- `src/ArgosSharp.Api/Controllers/JobsController.cs`
  - `POST /Jobs` (`CreateJob`) => 201 CreatedAtAction(GetJobById)
  - `GET /Jobs` (`GetAllJobs`)
  - `GET /Jobs/{id}` (`GetJobById`) => 200 ou 404 ProblemDetails
- `src/ArgosSharp.Api/Controllers/JobExecutionController.cs`
  - `POST /JobExecution` (`CreateJobExecution`) => 200 com `JobExecution` (inclui falha marcada como Failed no fluxo atual)

## Contratos / DTOs

- `src/ArgosSharp.Application/Contracts/Jobs/JobRequest.cs`
- `src/ArgosSharp.Application/Contracts/Jobs/JobResponse.cs`
- `src/ArgosSharp.Application/Contracts/Jobs/JobParametersDto.cs`
- `src/ArgosSharp.Application/Contracts/JobExecutions/CreateJobExecutionRequest.cs`

## Casos de uso / serviços (Application)

- Jobs: `CreateJobUseCase`, `GetJobUseCase` (+ interfaces)
- Execução: `CreateJobExecutionUseCase` (cria execução, enfileira; falha => `FailProcessing` + update + retorna)
- Processamento: `JobProcessorService` (carrega job, busca notícias via `IScraperContext`, exporta CSV, persiste artefato, marca Completed/Failed)
- Fila/worker: `IJobExecutionQueue`/`JobExecutionQueue` (Channel em memória), `JobWorker` (BackgroundService)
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
- Storage: `Storage/ArtifactStorage.cs` (MinIO; cria bucket quando ausente)
- Scrapers: `Scrapers/NewsArticles/{Caraguatatuba,SaoSebastiao,Ubatuba}Scraper.cs`; `Scrapers/JobPostings/IndeedScraper.cs` (fora do MVP)
- Exporters: `CSVResultExporter`, `JsonResultExporter`
- HTTP/parse: `Http/Fetcher/HttpClientFetcher.cs`, `Http/Parser/AngleSharpHtmlParser.cs`
- Mapeadores auxiliares: `Mapper/NewsMapper.cs`, `Mapper/JobPostingsMapper.cs`, `Extractor/PaginationExtractor.cs`

## Testes

- `tests/ArgosSharp.Domain.UnitTests` — entidades/VOs/fábricas
- `tests/ArgosSharp.Application.UnitTests` — use cases/serviços (ex.: `JobProcessorService`)
- `tests/ArgosSharp.Api.UnitTests` — controllers/validators
- `tests/ArgosSharp.Infrastructure.UnitTests` — scrapers/storage/exporters/repos (conforme projeto)

## Config / runtime local

- `compose.yaml` (raiz): Postgres + MinIO/S3 compatível para dev local.
- `.env` (local, não versionado) / `.env.sample`.
- `README.md` (raiz) — visão de portfólio/execução.

## Pontos de atenção (fato)

- Fila é `Channel` em memória (não durável entre processos).
- `JobExecution.CreatedAt` está no modelo/config, mas não há migration criada para ele.
- Sem `IJobPostingScraper` registrado no MVP; `JobType.JobPosting` existe no enum.
