# ArgosSharp Architecture

## Document status

- Snapshot: current working tree inspected on 2026-12-12.
- Validation: `dotnet build ArgosSharp.slnx` with 0 errors / 0 warnings and
  `dotnet test ArgosSharp.slnx` with 104 passing tests.
- Runtime: the HTTP and persistence paths are expressed in source, but the full
  flow was not validated against a real PostgreSQL/MinIO instance in this
  environment.

This document uses:

- **FACT** — confirmed by code, configuration, tests, diagram, or build output.
- **DECISION** — explicitly recorded by the developer or accepted documentation.
- **INFERENCE** — likely interpretation, not a confirmed decision.
- **UNKNOWN** — insufficient evidence.

## Current Architecture

### Overview

**FACT:** ArgosSharp is an ASP.NET Core solution targeting .NET 8. The SDK is
pinned in `global.json` (10.0.0, `rollForward: latestMajor`). The solution now
compiles and its unit tests pass.

**FACT:** The layout has layered/ports-and-adapters characteristics: Domain is
dependency-free, Application owns several interfaces, Infrastructure supplies
adapters, and API is the composition root. **DECISION:** the target style is
Clean Architecture, confirmed after the initial repository inspection. Full
boundary conformance has not been established.

### Projects and dependencies

```mermaid
flowchart TB
    subgraph Production["Production projects"]
        API["ArgosSharp.Api<br/>HTTP and composition root"]
        APP["ArgosSharp.Application<br/>use cases, services, ports"]
        DOMAIN["ArgosSharp.Domain<br/>domain types and factories"]
        INFRA["ArgosSharp.Infrastructure<br/>adapters, EF Core, storage"]
    end

    API --> APP
    API --> DOMAIN
    API --> INFRA
    INFRA --> APP
    INFRA --> DOMAIN
    APP --> DOMAIN

    subgraph Tests["Unit-test projects"]
        APITEST["ArgosSharp.Api.UnitTests"]
        APPTEST["ArgosSharp.Application.UnitTests"]
        DOMTEST["ArgosSharp.Domain.UnitTests"]
        INFRATEST["ArgosSharp.Infrastructure.UnitTests"]
    end

    APITEST -. tests .-> API
    APPTEST -. tests .-> APP
    DOMTEST -. tests .-> DOMAIN
    INFRATEST -. tests .-> INFRA
```

| Project | Observed responsibility | Boundary notes |
|---|---|---|
| `ArgosSharp.Api` | **FACT:** ASP.NET Core host, `JobsController`, `JobExecutionController`, request/response DTOs, FluentValidation validators, AutoMapper profile, and DI registration. | **FACT:** References all production projects and acts as the composition root. |
| `ArgosSharp.Application` | **FACT:** Job creation/query use cases, execution creation, in-process queue, background worker, job processor, scraper context, export/artifact services, and ports for fetcher, parser, repositories, storage, and scrapers. | **FACT:** Depends on Domain. |
| `ArgosSharp.Domain` | **FACT:** `Job`, `JobExecution`, `Artifact`, enums, domain exceptions, job/execution factories, and value objects under `ValueObjects`. | **FACT:** Has no project or package references. |
| `ArgosSharp.Infrastructure` | **FACT:** HTTP fetching, AngleSharp parsing, news/job-posting mapping, pagination extraction, municipal scraper strategies, EF Core repositories, S3/MinIO storage, and CSV/JSON exporters. | **FACT:** Depends on Application and Domain, implementing Application interfaces. |

### Main source-level flow

**FACT:** the following flow is expressed by the current source files. It was
not validated end to end at runtime.

```mermaid
sequenceDiagram
    actor Client
    participant Jobs as JobsController
    participant JobExec as JobExecutionController
    participant CreateJob as CreateJobUseCase
    participant CreateExec as CreateJobExecutionUseCase
    participant Factory as JobFactory / JobExecutionFactory
    participant Repo as Repositories (EF Core)
    participant Queue as JobExecutionQueue
    participant Worker as JobWorker
    participant Processor as JobProcessorService
    participant Scraper as ScraperContext
    participant Storage as ArtifactStorage

    Client->>Jobs: POST /Jobs
    Jobs->>CreateJob: validate + CreateJob(request)
    CreateJob->>Factory: Create(...)
    CreateJob->>Repo: AddAsync(job)
    Jobs-->>Client: 201 Created + Location

    Client->>JobExec: POST /JobExecution
    JobExec->>CreateExec: CreateJobExecution(request)
    CreateExec->>Factory: Create(jobId, parameters)
    CreateExec->>Repo: AddAsync(execution)
    CreateExec->>Queue: EnqueueAsync(execution)
    CreateExec->>Repo: UpdateAsync(execution.Enqueued())
    JobExec-->>Client: 200 OK + execution

    Worker->>Queue: DequeueAsync(token)
    Worker->>Processor: ProcessJobAsync(execution)
    Processor->>Repo: UpdateAsync(StartProcessing)
    Processor->>Repo: GetAsync(jobId)
    Processor->>Scraper: GetNewsBySourceAsync(parameters)
    Processor->>Storage: CreateAsync(artifact)
    Processor->>Repo: UpdateAsync(CompleteProcessing)
```

**FACT:** creating a `Job` only persists the definition; it does not enqueue an
execution. Enqueueing happens only when a `JobExecution` is created.

**FACT:** `JobProcessorService` does not catch exceptions; `FailProcessing` exists
on `JobExecution` but is never called by production code. An exception thrown
while processing propagates out of `JobWorker.ExecuteAsync`.

### HTTP boundary

**FACT:** `JobsController` is routed as `[controller]` (`/Jobs`) and exposes:

- `POST /Jobs` — validates `JobRequest`, creates the job, returns `201 Created`
  with a `Location` header and `JobResponse`; invalid input returns
  `400 Bad Request` with `ValidationProblemDetails`.
- `GET /Jobs` — returns `200 OK` with `IEnumerable<JobResponse>`.
- `GET /Jobs/{id:int}` — returns `200 OK` with `JobResponse`, or `404 Not Found`
  with `ProblemDetails`.

**FACT:** `JobExecutionController` is routed as `[controller]` (`/JobExecution`)
and exposes `GET` and `POST`, both returning `200 OK`. Its contract is not yet
stabilized.

**FACT:** input uses `JobParametersDto`; the use case maps it to the
`JobParameters` value object. Output is produced by `JobMapper : Profile`,
registered through `MappingsDependencies.AddMappingsDependencies()`.

**FACT:** validation is performed explicitly in `JobsController` with
`IValidator<JobRequest>`; there is no active custom exception middleware.

### Background processing and concurrency

```mermaid
flowchart LR
    Request["POST /JobExecution"] --> Queue["Singleton Channel<JobExecution>"]
    Queue --> Worker["Hosted JobWorker"]
    Worker --> Scope["New DI scope per dequeued execution"]
    Scope --> Processor["Scoped JobProcessorService"]
    Processor --> Repo["Scoped repositories / DbContext"]
```

**FACT:** `JobExecutionQueue` is a singleton wrapping an unbounded in-memory
`Channel<JobExecution>`. It has no persistent backlog, capacity/backpressure,
completion operation, priority, or retry policy.

**FACT:** `AddApplication` registers `JobWorker` once as a hosted service. Each
worker creates a DI scope per dequeued execution and resolves
`IJobProcessorService`.

**FACT:** `JobWorker` passes only the dequeued execution to the processor and
does not propagate `CancellationToken` into processing.

### Persistence and state

```mermaid
flowchart LR
    UseCase["Use cases"] --> Repo["EF Core repositories"]
    Repo --> DbContext["ArgosDbContext"]
    DbContext --> Postgres[("PostgreSQL")]
    Processor["JobProcessorService"] --> Storage["ArtifactStorage"]
    Storage --> MinIO[("MinIO / S3-compatible")]
```

**FACT:** `ArgosDbContext` is configured with `UseNpgsql`. Repositories
(`JobRepository`, `JobExecutionRepository`, `ArtifactRepository`) are scoped and
call `SaveChangesAsync` per operation.

**FACT:** `JobConfiguration` and `JobExecutionConfiguration` store
`JobParameters.Sources` as a JSON string via a value converter. Neither declares
a `ValueComparer`, so collection mutation tracking depends on EF defaults.

**FACT:** migrations currently present: `CreateJobTable`, `UpdatingTables`, and
`AddJobTimestamps`.

**FACT:** `JobExecutionConfiguration` marks `QueuedAt` as required, while
`CreateJobExecutionUseCase` calls `AddAsync` before `Enqueued()` sets
`QueuedAt`. **INFERENCE:** insertion into a real database may violate the
non-null constraint; this requires runtime confirmation.

### External integrations

| Integration | Evidence | Current wiring |
|---|---|---|
| Caraguatatuba municipal site | **FACT:** `CaraguatatubaScraper` uses HTTP, selectors, pagination, and `NewsMapper`. | **FACT:** Registered as `INewsArticlesScrapers`. |
| São Sebastião municipal site | **FACT:** `SaoSebastiaoScraper` implementation and unit tests exist. | **FACT:** Registered as `INewsArticlesScrapers`. |
| Ubatuba municipal site | **FACT:** `UbatubaScraper` implementation and unit tests exist. | **FACT:** Registered as `INewsArticlesScrapers`. |
| Indeed | **FACT:** `IndeedScraper` is registered as `IJobPostingsScrapers`. | **FACT:** Outside the MVP scope. |

**FACT:** `ScraperContext` builds case-sensitive dictionaries keyed by
`Name` and resolves sources with the indexer. An unknown source therefore throws
`KeyNotFoundException`; request validation does not yet check sources against the
registry (`ADR-001` remains to be applied by the backend).

**FACT:** `IHttpFetcher` uses `HttpClient`; `IHtmlParser` uses AngleSharp.
External calls do not expose explicit timeout, retry, circuit breaker, rate limit,
or cancellation through the application contracts.

### Stack and tools

| Area | Observed technology |
|---|---|
| Runtime | **FACT:** projects target `net8.0`; `global.json` pins SDK 10.0.0 with `rollForward: latestMajor`. |
| Web | **FACT:** ASP.NET Core Web SDK, controllers, built-in DI and hosted services. |
| Validation/mapping | **FACT:** FluentValidation 12.1.1; AutoMapper 16.3.0 with `JobMapper`. |
| HTML/HTTP | **FACT:** `HttpClient`, AngleSharp 1.11.1, and AngleSharp.XPath 2.0.10. |
| Persistence | **FACT:** EF Core 8.0.30, Npgsql, PostgreSQL 17. |
| Storage/export | **FACT:** MinIO client 7.0.0, CsvHelper 33.1.0. |
| Tests | **FACT:** NUnit 4.6.1, Moq 4.20.72, FluentAssertions 8.10.0, Coverlet 10.0.1, `Microsoft.NET.Test.Sdk` 18.6.0. |
| Documentation/quality | **FACT:** DocFX and Stryker are local tools. No CI files are present in the current tree. |

**FACT:** the direct package references were upgraded/cleaned in E1-S10:
AutoMapper 16.1.1 → 16.3.0, AngleSharp 1.4.0 → 1.11.1, and unused
`ClosedXML`, `Microsoft.EntityFrameworkCore.Sqlite`, and
`Microsoft.AspNetCore.Hosting 2.3.x` were removed. The build no longer reports
advisories.

### Tests

**FACT:** 104 unit tests pass across four projects:

- Domain (30): entities, value objects, factories;
- Application (15): use cases, queueing, worker delegation, processing, strategy;
- API (22): validators, controllers, mapping, DI;
- Infrastructure (37): fetcher, parser, and scraper implementations with mocked
  dependencies.

**FACT:** the previous worker-test hang was resolved by having the dequeued
cancellation token stop the second `DequeueAsync` call. The full suite now runs
with `--blame-hang` without hanging.

### Patterns observed

These are implementation observations, not proof that each pattern is an
accepted architectural decision:

- **FACT — Dependency Injection:** API registers interfaces and implementations.
- **FACT — Ports/adapters:** Application interfaces abstract fetching, parsing,
  repositories, storage, export, and scraper strategies; Infrastructure
  implements them.
- **FACT — Strategy:** multiple scraper implementations are selected by a
  name-keyed dictionary in `ScraperContext`.
- **FACT — Factory:** `JobFactory` and `JobExecutionFactory` construct aggregates.
- **FACT — Repository:** EF Core repositories encapsulate persistence.
- **FACT — Producer/consumer:** `JobExecutionController` enqueues executions and
  a hosted worker dequeues them.
- **FACT — Mapper:** AutoMapper converts `Job` to `JobResponse`; `NewsMapper` and
  `JobPostingsMapper` convert parsed fields to domain values.

## Current inconsistencies and risks

The table records evidence; it does not prescribe fixes.

| Severity for current operability | Evidence-backed observation |
|---|---|
| Runtime data integrity | **FACT:** `JobExecutionConfiguration` requires `QueuedAt`, but the use case inserts before `Enqueued()` sets it. |
| Error behavior | **FACT:** `JobProcessorService` has no exception handling and never calls `FailProcessing`; an exception escapes the hosted worker. |
| Supported sources | **FACT:** `Sources` validation only checks non-empty; `ScraperContext` throws `KeyNotFoundException` for unknown sources. `ADR-001` is not enforced in the backend. |
| State consistency | **FACT:** `JobRequest` still exposes `Enabled`, while `JobResponse` does not return it; removal is pending. |
| Persistence mapping | **FACT:** collection value converters for `Sources` have no explicit `ValueComparer`. |
| Concurrency/cancellation | **FACT:** the worker does not pass a `CancellationToken` into processing; processors call `CancellationToken.None` for artifact creation. |
| Runtime validation | **FACT:** PostgreSQL/MinIO and the migration path have not been exercised in this environment. |
| Documentation | **FACT:** `docs/README.md` and this document were refreshed; DocFX landing content is still placeholder; `ArgosSharp.slnx` references a missing `TestReport.ps1`. |
| Diagrams | **FACT:** `ArgosSharp.drawio` and its PNG export may lag behind the current entity/flow names. |

## Planned Architecture

The following target was explicitly provided by the developer on 2026-08-14. It
is **DECISION**, but remains planned architecture until implemented and validated.

**DECISION:** ArgosSharp adopts Clean Architecture and keeps the domain independent
of RabbitMQ, SignalR, databases, and other infrastructure technologies.

**DECISION:** `Job` is a long-lived, editable scraper definition. Each run is a
separate `JobExecution`; one job can have many executions, and one execution can
produce many `News` records.

**DECISION:** Scheduling algorithms belong to a scheduler that decides what and
when to execute, priority, retries, and concurrency without knowing RabbitMQ.
Dispatch occurs through a port. RabbitMQ, an in-memory dispatcher, and possible
future transports are replaceable adapters.

```mermaid
flowchart LR
    subgraph Core["Application/domain boundary"]
        Jobs["Persistent Job definitions"]
        Scheduler["Scheduler and algorithms"]
        Execution["JobExecution"]
        Port["IJobDispatcher port"]
        Jobs --> Scheduler
        Scheduler --> Execution
        Execution --> Port
    end

    Port --> InMemory["In-memory adapter"]
    Port -. future .-> Rabbit["RabbitMQ adapter"]
    InMemory --> Worker["Worker"]
    Rabbit --> Worker
    Worker --> News["News linked to execution"]
    Database["Database: source of truth"]
    Execution --> Database
    News --> Database
    SignalR["SignalR adapter"] -. dashboard updates .-> Dashboard["Dashboard"]
    Database -. state events/read model .-> SignalR
```

**DECISION:** RabbitMQ messages carry only an execution identifier; workers load
the execution and corresponding job. SignalR updates the dashboard but is never
the source of truth. The database is the intended source of truth.

**DECISION:** The intended delivery order is domain separation first, then
scheduler, in-memory dispatch, priority queue, binary heap, aging, per-domain
concurrency, retry/backoff/jitter, RabbitMQ, and finally SignalR.

The first specification is
[`001-job-execution-separation`](../../specs/features/001-job-execution-separation/spec.md).
Exact identifiers, complete HTTP contract, and some lifecycle semantics remain
open and must not be inferred.

## ADR candidates awaiting developer confirmation

No retroactive ADR was created during this analysis. The following topics still
need enough detail and trade-off discussion before an ADR is written. The
prioritized questionnaire is maintained in
[`open-questions.md`](open-questions.md).

1. Record `Job` versus `JobExecution` after identity, aggregate boundary, and
   lifecycle details are resolved.
2. Choose the queue/worker model: number of consumers, backpressure, durability,
   shutdown/cancellation, priority, retries, and failure recovery.
3. Define persistence consistency and service lifetime: repository ownership,
   concurrent writers, and long-term store.
4. Define supported scraper identifiers and registration/discovery behavior,
   including case sensitivity and invalid sources.
5. Confirm the intended module boundaries and ownership of AngleSharp, hosting,
   logging, mapping, and external adapter dependencies.
6. Define the public API and error contract, including status codes, asynchronous
   job response semantics, authentication, and authorization.
