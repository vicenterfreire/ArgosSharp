# ArgosSharp

ArgosSharp é uma solução .NET para receber solicitações de busca, criar `Job`s e
executá-los de forma assíncrona, coletando notícias de sites municipais por meio
de scrapers específicos.

> **Estado atual (2026-12-12):** a solução compila sem warnings e a suíte de
> testes unitários passa integralmente. O fluxo HTTP de `Job` está implementado.
> A execução real ponta a ponta (PostgreSQL + worker + scrapers) ainda não foi
> validada em runtime neste ambiente, e `JobPosting` permanece fora do MVP.

## Estado do projeto

| Área | Estado observado |
|---|---|
| Compilação | 🟢 `dotnet build` com 0 erros e 0 warnings (2026-12-12). |
| Testes | 🟢 104 testes unitários verdes em 4 projetos, sem hang. |
| API | 🟢 `POST /Jobs`, `GET /Jobs` e `GET /Jobs/{id}` com validação e `ProblemDetails`. |
| Processamento | 🟡 Fila em memória e `JobWorker` (hosted service) implementados; fluxo não validado em runtime. |
| Scrapers | 🟡 Caraguatatuba, São Sebastião e Ubatuba implementados e registrados; `Indeed` (`JobPosting`) fora do MVP. |
| Persistência | 🟡 EF Core + PostgreSQL com três migrations; sem validação contra banco real. |
| Runtime local | 🟡 `compose.yaml` sobe PostgreSQL e MinIO (`pgsty/silo`); a API roda no host. |
| Especificações | 🟡 Spec `001` (`Job`/`JobExecution`) em revisão; `ADR-001` registrado. |
| Documentação-base | 🟢 Constituição, arquitetura, domínio e instruções para agentes. |

Legenda: 🟢 utilizável/validado, 🟡 parcial ou não validado, 🔴 bloqueado,
⚪ aguardando decisão ou conteúdo.

## Arquitetura observada

```mermaid
flowchart LR
    Client["Cliente"] --> API["ArgosSharp.Api"]
    API --> Application["ArgosSharp.Application"]
    API --> Infrastructure["ArgosSharp.Infrastructure"]
    Application --> Domain["ArgosSharp.Domain"]
    Infrastructure --> Application
    Infrastructure --> Domain
    Application --> Queue["Channel em memória"]
    Queue --> Worker["JobWorker"]
    Worker --> Processor["JobProcessorService"]
    Processor --> Scrapers["Scrapers municipais"]
    Worker --> Storage["MinIO / S3-compatible"]
    Infrastructure --> Db[("PostgreSQL")]
```

**FACT:** os projetos de produção seguem a direção de dependências mostrada
acima. **DECISION:** o estilo arquitetural alvo é Clean Architecture com
ports-and-adapters; a conformidade completa ainda não foi estabelecida.

### Projetos

- `ArgosSharp.Api`: host ASP.NET Core, controllers, DTOs, validators e composição
  de dependências.
- `ArgosSharp.Application`: casos de uso, orquestração, fila, worker, processor e
  contratos para adapters.
- `ArgosSharp.Domain`: entidades (`Job`, `JobExecution`, `Artifact`), enums,
  factories, value objects e invariantes.
- `ArgosSharp.Infrastructure`: HTTP, parser AngleSharp, mapeamento, scrapers,
  repositórios EF Core, storage S3 e exportação.
- `*.UnitTests`: testes unitários separados por API, Application, Domain e
  Infrastructure.

## HTTP

**FACT:** `JobsController` expõe:

- `POST /Jobs` → `201 Created` com `Location` e corpo `JobResponse`;
  `400 Bad Request` com `ValidationProblemDetails` quando inválido.
- `GET /Jobs` → `200 OK` com a coleção de `JobResponse`.
- `GET /Jobs/{id:int}` → `200 OK` com `JobResponse` ou `404 Not Found` com
  `ProblemDetails`.

**FACT:** `JobExecutionController` expõe `GET /JobExecution` e
`POST /JobExecution`; ambos retornam `200 OK` com a entidade/coleção. O contrato
de execução ainda não foi estabilizado nem validado em runtime.

**FACT:** os DTOs usam `JobParametersDto` na entrada e `JobResponse` na saída; o
mapeamento é feito por um `AutoMapper` `Profile` (`JobMapper`) registrado em
`MappingsDependencies`.

## Processamento em background

**FACT:** `JobExecutionQueue` é um singleton que envolve um `Channel` em memória.
`JobWorker` é registrado uma única vez como hosted service, cria um escopo de DI
por execução retirada da fila e delega a `IJobProcessorService`.

**INFERENCE:** o modelo é producer/consumer com escopo por item. Não há
backlog persistido, backpressure, prioridade ou retry implementados no MVP.

## Persistência e integrações

**FACT:** `ArgosDbContext` usa Npgsql e há três migrations:
`CreateJobTable`, `UpdatingTables` e `AddJobTimestamps`.

**FACT:** `ArtifactStorage` usa MinIO e cria o bucket quando ausente
(`MakeBucketAsync`).

**FACT:** as três implementações de `INewsArticlesScrapers` (Caraguatatuba, São
Sebastião e Ubatuba) estão registradas. A validação de `Sources` aceita qualquer
lista não vazia; a checagem contra os scrapers registrados ainda não está
implementada.

## Runtime local

`compose.yaml` define dois serviços:

- `postgres` (`postgres:17`), porta publicada em `127.0.0.1:${DB_PORT}:5432`;
- `minio` (`pgsty/silo`), portas `9000`/`9001`.

A API roda no host e lê o mesmo `.env` da raiz via `DotNetEnv`
(`LoadOptions.TraversePath()`). `DB_HOST=localhost` é o valor correto porque a
porta do banco é publicada apenas em `127.0.0.1`.

A containerização da API, o serviço one-shot de migrations e o healthcheck
fazem parte do runtime local planejado (E1-S9) e ainda não estão no
`compose.yaml`.

## Validação atual

Comandos usados em 2026-12-12:

```powershell
dotnet build ArgosSharp.slnx --nologo --no-incremental
dotnet test ArgosSharp.slnx --no-build --nologo --blame-hang --blame-hang-timeout 120s
```

Resultado:

- build com 0 erros e 0 warnings;
- 104 testes aprovados, 0 falhas, 0 ignorados:
  - Domain: 30;
  - Application: 15;
  - API: 22;
  - Infrastructure: 37;
- SDK pinado em `global.json` (10.0.0, `rollForward: latestMajor`); os projetos
  continuam com target `net8.0`.

### Limitações conhecidas

- PostgreSQL real não foi exercitado; subir containers neste ambiente falha por
  configuração de cgroups do Podman (`crun: controller 'pids' is not available`).
- `201 Created`/`404 Not Found` reais e a aplicação da migration seguem não
  verificados.
- `Sources` ainda não é validado contra os scrapers registrados (`ADR-001`).
- `JobRequest` ainda expõe `Enabled`, embora `JobResponse` não o retorne; a
  remoção está no escopo funcional do desenvolvedor.

## Fluxo de desenvolvimento

```mermaid
flowchart LR
    Requirement["Requisito"] --> Spec["Especificação"]
    Spec --> Review["Review da spec"]
    Review --> Plan["Plano técnico"]
    Plan --> Tasks["Tarefas"]
    Tasks --> Developer["Implementação pelo desenvolvedor"]
    Developer --> AIReview["Code review pela IA"]
    AIReview --> Developer
    Developer --> Mentor["Review pelo mentor"]
```

Agentes de IA atuam exclusivamente como tech lead, arquiteto e reviewer — nunca
como implementadores. Consulte [`../AGENTS.md`](../AGENTS.md) antes de trabalhar
no repositório.

## Documentação

- [Constituição do projeto](../specs/constitution.md)
- [Arquitetura atual](architecture/architecture.md)
- [Modelo de domínio observado](domain/domain-model.md)
- [Perguntas abertas e confirmações necessárias](architecture/open-questions.md)
- [Spec: separação Job/JobExecution](../specs/features/001-job-execution-separation/spec.md)
- [ADR-001: Sources para tipos de job](ADR-001-Sources-To-Types.md)
- [Kanban: epics e histórias](kanban/README.md)
- [Regras para agentes de IA](../AGENTS.md)

## Evidência documental

Os documentos usam quatro classificações:

- **FACT:** confirmado no código, configuração, testes ou saída de validação;
- **DECISION:** explicitamente confirmado pelo desenvolvedor;
- **INFERENCE:** interpretação provável que ainda precisa de confirmação;
- **UNKNOWN:** não há evidência suficiente.

Inferências e expectativas de testes não devem ser tratadas como requisitos.
