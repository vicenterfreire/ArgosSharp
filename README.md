# ArgosSharp

**Public information should be usable — not just technically available.**

ArgosSharp is a .NET platform that turns scattered public news into structured,
searchable datasets. Define a search once, run it as a tracked job, and export
the results — with a record of what was collected, when, and by which execution.

`C#` · `.NET 8` · `ASP.NET Core` · `PostgreSQL` · `Docker` · `MinIO`

---

## The problem

Local governments publish a lot of information: news, notices, projects, public
works, tenders. But it is spread across separate websites, each with its own
layout, its own search box, and usually no API or feed.

If you want to follow a topic across cities — for example, flooding in
Caraguatatuba, São Sebastião, and Ubatuba — you repeat the same manual work on
every site: type the keyword, click through the pages, copy the title, date,
link, and summary into a spreadsheet. The result is slow, unrepeatable, and
impossible to audit.

That is the gap ArgosSharp is built to close.

## What ArgosSharp does

ArgosSharp is not a collection of one-off scraping scripts. It is a job platform
where every collection is a first-class, trackable run.

- **Define** a reusable search: keyword, sources, and page depth.
- **Run** it as a `JobExecution` with its own status, timestamps, and error record.
- **Collect** title, date, link, and summary from each source.
- **Export** the result as CSV to S3-compatible storage.
- **Inspect** previous executions and download the generated artifacts.
- **Extend** to new sources without changing the core domain.

The current MVP focuses on **news articles** from municipal websites. Other
source types are already represented in the model but are outside the MVP scope.

The hard part is not downloading a page. It is running collection reliably,
keeping every run observable, and making the result reproducible. That is the
part ArgosSharp treats as a product.

## Who it is for

- **Journalists and editors** tracking a topic across municipalities.
- **Researchers and students** building datasets from public sources.
- **Civic-tech and public-sector teams** monitoring what is published.
- **Data teams** that need a repeatable collection pipeline instead of a folder
  of scripts.

The same platform can support any source that has a searchable page and a
structured way to extract items from it — not only news.

## How it works

1. A client creates a **`Job`**: a reusable definition containing the search
   keyword, the sources, and how deep to paginate.
2. The client triggers a **`JobExecution`**. The API persists the execution,
   enqueues it, and returns immediately.
3. A **background worker** dequeues the execution, marks it as processing, loads
   the job definition, and dispatches the request to the scrapers registered for
   each source.
4. Each scraper fetches the source pages, follows pagination, and extracts the
   items into domain values.
5. The worker **exports the results to CSV**, uploads the file to object storage,
   and records the artifact.
6. The execution is marked **completed or failed**, with timestamps and an error
   message when applicable.
7. The client can **query the execution** and retrieve its artifact.

```mermaid
flowchart LR
    Client["API client"] --> API["ASP.NET Core API"]
    API -->|"jobs and executions"| DB[("PostgreSQL")]
    API -->|"enqueue execution"| Queue[("In-process queue")]
    Queue --> Worker["Background worker<br/>(hosted service)"]
    Worker -->|"read job, update status"| DB
    Worker --> Scrapers["Source scrapers<br/>Caraguatatuba · São Sebastião · Ubatuba"]
    Scrapers --> Web["Municipal websites"]
    Worker --> Export["CSV export"]
    Export --> Storage[("MinIO / S3-compatible storage")]
    API -->|"status and artifacts"| Client
```

## Job is not an execution

This distinction is the core of the domain model — and the reason the system can
grow beyond a single script. Think of a `Job` as a recipe and a `JobExecution`
as one meal cooked from it.

| | `Job` | `JobExecution` |
|---|---|---|
| **What it represents** | A reusable definition | One concrete run |
| **Lifetime** | Months, reused many times | Seconds to minutes |
| **Owns** | Name, type, query, sources, depth, priority | Status, timestamps, error, artifacts |
| **Cardinality** | Zero or many executions | Exactly one job |

A `Job` answers *what should be collected*. A `JobExecution` answers *what
happened when it ran*. Mixing the two makes history, retries, scheduling, and
comparison between runs impossible; separating them makes each one a natural
extension.

## Architecture

The solution follows a layered, ports-and-adapters style. Dependencies point
inward: the domain knows nothing about HTTP, databases, or scrapers.

```mermaid
flowchart TB
    API["ArgosSharp.Api<br/>HTTP endpoints and composition root"] --> APP["ArgosSharp.Application<br/>use cases, ports, worker"]
    API --> INFRA["ArgosSharp.Infrastructure<br/>scrapers, EF Core, MinIO"]
    API --> DOMAIN["ArgosSharp.Domain<br/>entities, value objects, rules"]
    INFRA --> APP
    INFRA --> DOMAIN
    APP --> DOMAIN
```

| Project | Responsibility |
|---|---|
| `ArgosSharp.Domain` | Entities, value objects, enums, and business invariants. No infrastructure dependencies. |
| `ArgosSharp.Application` | Use cases, orchestration, queue/worker, and the ports implemented by infrastructure. |
| `ArgosSharp.Infrastructure` | HTTP fetching, HTML parsing, source scrapers, EF Core persistence, and object storage. |
| `ArgosSharp.Api` | ASP.NET Core host, HTTP contracts, validation, and dependency composition. |

## Engineering highlights

- **Domain rules live in the domain.** Entities and value objects enforce their
  own invariants instead of relying on controllers or database constraints.
- **Asynchronous by design.** The HTTP request does not wait for scraping. A
  queue plus a hosted worker decouple request latency from collection time.
- **Explicit execution lifecycle.** Status changes go through domain behavior
  (`Enqueued`, `StartProcessing`, `CompleteProcessing`, `FailProcessing`) instead
  of arbitrary property updates.
- **Sources are plugins.** A scraper strategy interface and a name-based registry
  let new sources be added without modifying the core use cases.
- **Replaceable infrastructure.** PostgreSQL and object storage sit behind
  application ports, keeping the domain independent of providers.
- **Artifacts are first-class.** CSV exports are persisted as metadata plus an
  object in S3-compatible storage, so results outlive the process that produced
  them.
- **Tests by layer.** Separate unit-test projects cover Domain, Application, API,
  and Infrastructure, with NUnit, Moq, and FluentAssertions.
- **Local-first.** PostgreSQL and MinIO run in containers; no AWS account is
  required for the MVP.

## Project status

ArgosSharp is in **active development**. The architectural pieces exist, but the
end-to-end runtime is still being stabilized. The current epic — **E1: local MVP
runtime** ([#8](https://github.com/vicenterfreire/ArgosSharp/issues/8)) — is about
making the full flow work reliably with a single command.

| Area | State |
|---|---|
| Domain model | `Job` (definition) and `JobExecution` (run) are separated. Timestamps, update rules, and invariant hardening are tracked in [#10](https://github.com/vicenterfreire/ArgosSharp/issues/10) and [#11](https://github.com/vicenterfreire/ArgosSharp/issues/11). |
| API | Job and execution endpoints exist. Stable DTOs, validation, and query-by-id are tracked in [#9](https://github.com/vicenterfreire/ArgosSharp/issues/9) and [#13](https://github.com/vicenterfreire/ArgosSharp/issues/13). |
| Processing | In-process queue and background worker are implemented. Failure isolation and shutdown behavior are tracked in [#14](https://github.com/vicenterfreire/ArgosSharp/issues/14). |
| Scrapers | Municipal news scrapers for Caraguatatuba, São Sebastião, and Ubatuba. Extraction correction and fixture-based tests are tracked in [#15](https://github.com/vicenterfreire/ArgosSharp/issues/15). |
| Persistence | PostgreSQL with EF Core migrations. Schema, foreign keys, and execution constraints are tracked in [#12](https://github.com/vicenterfreire/ArgosSharp/issues/12). |
| Artifacts | CSV export and an S3-compatible storage adapter exist. Bucket bootstrap and download endpoints are tracked in [#16](https://github.com/vicenterfreire/ArgosSharp/issues/16). |
| Local runtime | PostgreSQL and MinIO run in Docker Compose. One-command API startup, health checks, and migrations as a one-shot service are tracked in [#17](https://github.com/vicenterfreire/ArgosSharp/issues/17). |
| Test suite | Unit tests across four projects. A known worker-test hang is tracked in [#14](https://github.com/vicenterfreire/ArgosSharp/issues/14). |

## Roadmap

The backlog is public and organized as epics and stories with acceptance
criteria. The next milestones are:

| Milestone | Issues |
|---|---|
| Stable HTTP contract for jobs | [#9](https://github.com/vicenterfreire/ArgosSharp/issues/9) |
| Job invariants, timestamps, and update | [#10](https://github.com/vicenterfreire/ArgosSharp/issues/10), [#11](https://github.com/vicenterfreire/ArgosSharp/issues/11) |
| Schema, foreign keys, and execution lifecycle | [#12](https://github.com/vicenterfreire/ArgosSharp/issues/12), [#13](https://github.com/vicenterfreire/ArgosSharp/issues/13) |
| Resilient worker and cancellation | [#14](https://github.com/vicenterfreire/ArgosSharp/issues/14) |
| Real scraper pipeline for one source | [#15](https://github.com/vicenterfreire/ArgosSharp/issues/15) |
| Artifact listing and download | [#16](https://github.com/vicenterfreire/ArgosSharp/issues/16) |
| One-command Compose runtime | [#17](https://github.com/vicenterfreire/ArgosSharp/issues/17) |
| Hardening and cleanup | [#18](https://github.com/vicenterfreire/ArgosSharp/issues/18) |

After the MVP, the architecture is prepared for scheduling, retries, multiple
workers, new source types, and additional storage or messaging adapters.

## Tech stack

| Concern | Technology |
|---|---|
| Runtime | .NET 8, ASP.NET Core |
| Language | C# with nullable reference types |
| Persistence | PostgreSQL 17, EF Core 8, Npgsql |
| Scraping | AngleSharp, `HttpClient` |
| Export | CsvHelper |
| Object storage | MinIO (S3-compatible) |
| Local infrastructure | Docker Compose |
| API documentation | Swagger / OpenAPI |
| Testing | NUnit, Moq, FluentAssertions, Coverlet, Stryker configuration |

## Running locally

The target experience is a single command:

```bash
docker compose up --build
```

Once the local runtime epic ([#17](https://github.com/vicenterfreire/ArgosSharp/issues/17))
is complete, this will start PostgreSQL, MinIO, the one-shot migration service,
and the API with its worker.

**Current state:** the API and worker run as a .NET process against PostgreSQL
and MinIO started by Compose. Full containerization, health checks, and
one-command startup are still in progress.

Prerequisites:

- .NET SDK 10 (pinned in [`global.json`](global.json); the projects target
  .NET 8)
- Docker or Podman with Compose

Compose reads the root `.env` file for `${...}` interpolation, and the API reads
the same file through `DotNetEnv` (traversing parent directories). Start from the
sample:

```bash
cp .env.sample .env
```

`DB_HOST=localhost` is correct because the API runs on the host while the
database port is published on `127.0.0.1`. The `.env` file is ignored by git.

## How this project is built

ArgosSharp is a mentored engineering project. The goal is not only to ship a
scraper, but to practice the work around it:

- **Specification before code.** Features start as a problem statement with
  functional and non-functional requirements, then become a technical plan,
  tasks, and acceptance criteria.
- **Decisions are recorded.** Architectural choices live in ADRs; open questions
  stay explicit until the developer answers them.
- **AI reviews, the developer implements.** AI agents act as tech lead,
  architect, and reviewer. Production code and tests are written by the
  developer — a deliberate constraint that keeps learning and accountability in
  the same place.
- **The backlog is public.** Epics and stories live in GitHub Issues, with the
  same acceptance criteria used during review.

## Documentation

- [Architecture](docs/architecture/architecture.md)
- [Domain model](docs/domain/domain-model.md)
- [Open questions and pending decisions](docs/architecture/open-questions.md)
- [Feature 001 — Job/JobExecution separation](specs/features/001-job-execution-separation/spec.md)
- [ADR-001 — Sources mapped to job types](docs/ADR-001-Sources-To-Types.md)
- [Kanban — epics and stories](docs/kanban/README.md)
- [Project constitution](specs/constitution.md)
- [Working agreement for AI agents](AGENTS.md)

## Repository layout

```text
src/
  ArgosSharp.Api/             HTTP endpoints and composition root
  ArgosSharp.Application/     Use cases, ports, queue, worker
  ArgosSharp.Domain/          Entities, value objects, invariants
  ArgosSharp.Infrastructure/  Scrapers, EF Core, object storage
tests/                        Unit tests per layer
specs/                        Constitution and feature specifications
docs/                         Architecture, domain, ADRs, and Kanban
compose.yaml                  PostgreSQL and Silo (S3) for local development
```
