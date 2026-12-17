# EPIC 1 — MVP runtime local (Docker Compose, sem AWS)

> Documento de planejamento (Kanban). Não autoriza implementação por agentes de
> IA: o desenvolvedor é o único responsável por código de produção e testes.
> Consulte [`AGENTS.md`](../../AGENTS.md).

## Metadados

| Campo | Valor |
|---|---|
| ID | E1 |
| Status | Backlog |
| Prioridade | Alta — destrava as demais fatias |
| Criado em | 2026-12-11 |
| Repositório | `vicenterfreire/ArgosSharp` |
| Spec base | [`001-job-execution-separation`](../specs/features/001-job-execution-separation/spec.md) |
| Decisão relacionada | [`001-sources-por-tipo-de-job`](../decisions/001-sources-por-tipo-de-job.md) |
| Issue | #8 |

## Goal

Entregar um runtime local mínimo, executável com `docker compose up --build`,
capaz de:

1. criar e manter definições de `Job` de notícias;
2. disparar uma execução para uma definição;
3. processar **uma** fonte de notícias de ponta a ponta;
4. exportar o resultado em CSV para o MinIO;
5. consultar status da execução e baixar o artefato gerado.

Sem AWS, sem SQS, sem RabbitMQ, sem scheduler, sem retry automático.

## Contexto

- **FACT:** o código já possui `Job`, `JobExecution`, `Artifact`, fila em memória
  (`Channel<JobExecution>`), `JobWorker`, `JobProcessorService`, scraper de
  notícias, exportador CSV e storage MinIO.
- **FACT:** o fluxo não funciona em runtime: a migration `UpdatingTables` cria
  `QueuedAt` como `NOT NULL`, mas a entidade insere a execução antes de
  `Enqueued()`; além disso não há FKs nem endpoint de consulta de execução.
- **FACT:** `compose.yaml` não possui serviço de API nem `Dockerfile`; declara
  apenas `postgres` e `minio` (`pgsty/silo`). Não há `env_file` de serviço: as
  variáveis vêm do `.env` na raiz do repositório, que alimenta a interpolação
  `${...}` do Compose.
- **FACT:** o worker não trata exceções; uma falha de scraper derruba o host. O
  teste `JobWorkerTests.ExecuteAsync_WhenQueueContainsJob_ShouldInvokeProcessorOnce`
  trava a suíte porque o segundo `DequeueAsync` não respeita cancelamento.
- **FACT (corrigido em 2026-12-12):** `ArtifactStorage` chamava `BucketExistsAsync`
  duas vezes e nunca criava o bucket; agora chama `MakeBucketAsync` quando ele não
  existe. O exportador ainda grava `ContentType = "csv"`.
- **FACT:** o parser devolve `TextContent`, mas os scrapers usam seletores
  `::text()`/`::attr(href)` e repassam texto (não HTML) ao mapper.
- **INFERENCE:** a ordem de fatias abaixo reduz retrabalho, porque o contrato
  HTTP do `Job` e o schema são pré-requisitos do fluxo de execução.

## Decisões aplicadas

Confirmadas pelo desenvolvedor em 2026-12-11 e 2026-12-12.

| ID | Decisão | Impacto |
|---|---|---|
| D1 | Issues criadas em `vicenterfreire/ArgosSharp`. | Rastreabilidade do backlog. |
| D2 | `Job.Name`: `trim` + não vazio; **não** precisa ser único. | Invariante de domínio e validação HTTP. |
| D3 | `Sources` validadas contra os scrapers registrados no momento da criação. | Erro de fonte inválida vira `400`, não falha tardia no worker. |
| D4 | MVP cobre **apenas** `JobType.NewsArticles`. | `JobPosting` não entra no fluxo “funciona” desta epic. |
| D5 | `Job` possui **update**; **não** existe enable/disable no MVP. | Sem endpoint nem regra de habilitação/desabilitação. |
| D6 | Migrations rodam como serviço **one-shot no Compose**, não no startup da API. | Startup da API não executa `Database.Migrate()`. |
| D7 | Worker roda **no mesmo container** da API. | Um único serviço `api` no Compose. |
| D8 | `Job` terá `CreatedAtUtc` e `UpdatedAtUtc`. | Timestamps em UTC no modelo, DTOs, schema e consultas. |
| D9 | O campo `Enabled` será **removido** do modelo, DTOs e schema no MVP. | Simplifica o modelo; substitui FR-002 apenas quanto a “estado de habilitado”. |
| D10 | `JobType` é **imutável** no update. | Update altera `Name`, `Parameters` e `Priority`. |
| D11 | Update via `PUT` (substituição do conjunto mutável). | `PATCH` parcial fica para depois. |
| D12 | `.env` na raiz do repositório é fonte única: `DotNetEnv` usa `LoadOptions.TraversePath()` e o Compose interpola do mesmo arquivo. | Um arquivo serve `dotnet run` e `docker compose`; `.env` passa a ser ignorado no git. |
| D13 | A API roda no host contra o Postgres em container (`DB_HOST=localhost`, porta publicada em `127.0.0.1`). | Dispensa o serviço `api` até a E1-S9. |
| D14 | O bucket S3 é criado pela aplicação quando ausente. | Primeira execução dispensa passo manual de `mc mb`. |

**Divergência registrada:** a spec 001 (FR-002) pede “estado de habilitado” no
`Job`. A decisão D9 remove o campo no MVP; a spec deve ser atualizada para
refletir a decisão, ou o campo deve voltar em uma feature futura com semântica
própria.

Não há decisões abertas bloqueando as histórias desta epic.

## Fora de escopo da epic

- scheduler, `NextRunAt`, cron, prioridade/aging;
- retry automático, backoff, jitter, DLQ;
- autenticação/autorização;
- dashboard, SignalR, frontend;
- AWS (SQS, S3, ECS, RDS), RabbitMQ, Kafka, Floci;
- múltiplas instâncias da API, locking distribuído;
- paginação, filtros e ordenação avançada;
- migração de dados históricos.

## Definition of Done (epic)

- [ ] `docker compose up --build` sobe `postgres`, `minio`, `migrate` (one-shot)
      e `api`, e a API fica healthy.
- [ ] Fluxo manual completo funciona: criar job → criar execução → processar 1
      fonte → gerar CSV no MinIO → consultar status → baixar artefato.
- [ ] Falha de scraper/storage marca a execução como `Failed` sem derrubar o
      worker nem a API.
- [ ] Suíte de testes completa termina (sem hang) e o build não adiciona
      warnings novos.
- [ ] Nenhuma variável ou credencial AWS é obrigatória para subir o MVP.
- [ ] `docs/README.md` e a documentação de arquitetura refletem o estado
      entregue.
- [ ] Code review da IA (por severidade) e review do mentor realizados.

## Mapa de dependências

```mermaid
flowchart LR
    S1[E1-S1 Contrato HTTP do Job] --> S2[E1-S2 Invariantes do Job]
    S2 --> S3[E1-S3 Update do Job]
    S2 --> S4[E1-S4 Schema e migrations]
    S4 --> S5[E1-S5 Criar/consultar execução]
    S5 --> S6[E1-S6 Worker resiliente]
    S1 --> S7[E1-S7 Pipeline de 1 scraper]
    S6 --> S8[E1-S8 Export e artefato]
    S7 --> S8
    S4 --> S9[E1-S9 Compose baseline]
    S6 --> S9
    S1 --> S10[E1-S10 Hardening]
    S3 --> S10
    S8 --> S10
    S9 --> S10
```

**Ordem sugerida de PRs:** S1 → S2 → S3 → S4 → S5 → S6 → S7 → S8 → S9 → S10.
S7 pode andar em paralelo com S2–S6, pois só depende do contrato de dados de
E1-S1.

---

## E1-S1 — Contrato HTTP do Job

**Status:** Backlog
**Dependências:** nenhuma
**GitHub:** #9

### Description

Como cliente da API, quero criar, listar e consultar definições de `Job` por meio
de um contrato HTTP estável, para conseguir operar o MVP sem depender de
detalhes internos do domínio.

### Context

- **FACT:** `JobsController` expõe apenas `POST /Jobs` e `GET /Jobs`
  (`src/ArgosSharp.Api/Controllers/JobsController.cs`).
- **FACT:** `POST` declara `ActionResult<CreateJobResponse>`, mas retorna
  `Ok(job)` com a entidade de domínio; `CreateJobResponse` não é usado em
  `src/`.
- **FACT:** `CreateJobRequest` usa `ArgosSharp.Domain.ValueObjects.JobParameters`
  diretamente no contrato.
- **FACT:** a validação FluentValidation está comentada no controller e o
  registro `AddValidators()` está comentado em `Program.cs`.
- **FACT:** não existe `GET /Jobs/{id}`.
- **FACT:** `MainMiddleware` não está no pipeline e, se estivesse, engoliria a
  exceção sem responder erro ao cliente.
- **DECISION:** `Sources` inválidas devem ser rejeitadas na criação (D3).
- **DECISION:** o DTO de resposta expõe `createdAtUtc`/`updatedAtUtc` (D8) e não
  expõe `Enabled` (D9).

### In scope

- DTOs de request/response próprios da borda HTTP, sem expor entidade ou value
  object de domínio.
- `POST /Jobs` → `201 Created` com `Location`.
- `GET /Jobs` → `200 OK` com lista de DTOs.
- `GET /Jobs/{id}` → `200 OK` ou `404 Not Found`.
- Validação ativa na borda e erros em `ProblemDetails`.
- Mapeamento de violação de invariante de domínio para `400`, não `500`.

### Out of scope

- update/delete (E1-S3);
- paginação e filtros;
- autenticação;
- versionamento de API.

### Acceptance Criteria

- [ ] **Given** um payload válido de job `NewsArticles`, **When** `POST /Jobs`,
      **Then** a resposta é `201`, contém um DTO com `id`, `name`, `jobType`,
      `parameters`, `priority`, `createdAtUtc`, `updatedAtUtc` e o header
      `Location` aponta para `GET /Jobs/{id}`.
- [ ] **Given** um payload com `name` vazio/só espaços, `parameters` nulo,
      `sources` vazia, `depth < 1` ou `jobType` inválido, **When** `POST /Jobs`,
      **Then** a resposta é `400` com `ProblemDetails` e indicação do campo.
- [ ] **Given** um `id` inexistente, **When** `GET /Jobs/{id}`, **Then** a
      resposta é `404` em `ProblemDetails`.
- [ ] **Given** um `id` existente, **When** `GET /Jobs/{id}`, **Then** a resposta
      é `200` com o mesmo DTO da criação.
- [ ] **Given** `GET /Jobs`, **When** existem jobs, **Then** a resposta é `200`
      com a lista de DTOs, sem propriedades internas de persistência.
- [ ] A resposta nunca serializa a entidade `ArgosSharp.Domain.Entity.Job`.
- [ ] O build e os testes existentes continuam verdes.

### Technical notes

- O contrato HTTP **não** deve referenciar `ArgosSharp.Domain` diretamente; os
  DTOs pertencem à Application/API.
- O `CreateJobResponse` atual pode ser reaproveitado como `JobResponse` ou
  substituído; o nome final é decisão do desenvolvedor.
- Erros de validação devem usar o comportamento nativo de `[ApiController]`
  (`ValidationProblemDetails`) ou um filtro explícito — sem `catch` que engula a
  exceção.
- A borda não deve duplicar todas as invariantes do domínio: validar formato e
  obrigatoriedade; invariantes profundas continuam no domínio.

### Definition of Done

- [ ] Contrato documentado (OpenAPI/Swagger) corresponde ao comportamento.
- [ ] Testes de controller/use case cobrem sucesso, `400` e `404`.
- [ ] `dotnet build` e testes verdes.
- [ ] Issue atualizada com os checkboxes concluídos.

---

## E1-S2 — Invariantes e modelo do Job

**Status:** Backlog
**Dependências:** E1-S1
**GitHub:** #10

### Description

Como desenvolvedor do domínio, quero que a definição de `Job` tenha invariantes
explícitas e valide as fontes permitidas na criação, para impedir configurações
inválidas de entrarem no sistema.

### Context

- **FACT:** `Job` valida `name` nulo/vazio, `parameters` nulo e enums definidos
  (`src/ArgosSharp.Domain/Entity/Job.cs`), mas aceita `"   "` e não faz `trim`.
- **FACT:** `JobFactory` repete a validação de `name`, sem valor agregado.
- **FACT:** `JobParameters` aceita qualquer `string` como source e exige
  `Sources.Count > 0` e `Depth >= 1`.
- **FACT:** a fonte só é resolvida no processamento
  (`ScraperContext.NewsStrategies[source]`), gerando `KeyNotFoundException`
  tardia.
- **FACT:** os scrapers registrados hoje são `caraguatatuba`, `sao_sebastiao`,
  `ubatuba` (`NewsArticles`) e `indeed` (`JobPostings`).
- **FATO:** a decisão [`001-sources-por-tipo-de-job`](../decisions/001-sources-por-tipo-de-job.md) determina que `JobType` define quais
  `Sources` são válidas e que a validação deve ocorrer no backend.
- **DECISION:** D2 (nome com `trim`, não vazio, não único), D3 (validar sources
  contra scrapers registrados), D4 (MVP só `NewsArticles`).
- **DECISION:** D8 — `Job` terá `CreatedAtUtc` e `UpdatedAtUtc`.
- **DECISION:** D9 — o campo `Enabled` será removido do modelo, DTOs e schema no
  MVP, substituindo FR-002 quanto a “estado de habilitado”.
- **FACT:** `Job.Enabled`, `JobConfiguration` e a coluna `Jobs.Enabled` existem
  hoje; remover o campo exige migration, ajuste de contratos e testes.
- **INFERENCE:** a validação de sources pertence à Application, via uma port
  (por exemplo, um catálogo de fontes), para o Domain não depender de scrapers.

### In scope

- `trim` do `Name` e rejeição de string só com espaços.
- `Name` **não** único.
- `CreatedAtUtc` na criação e `UpdatedAtUtc` no update (UTC).
- Remoção de `Enabled` do modelo, DTOs e schema.
- Validação de `Sources` contra os scrapers registrados para o `JobType`, na
  criação.
- Restringir a criação a `JobType.NewsArticles` no MVP.
- Mensagem de erro que identifica a source inválida.
- Comparação de source sem distinção de caixa, preservando o identificador
  canônico do scraper (recomendado).

### Out of scope

- unicidade de nome;
- catálogo público de tipos/fontes para frontend;
- `JobPosting` ponta a ponta;
- limite máximo de `Depth` ou tamanho de `Query` (não decidido);
- normalização/deduplicação de sources.

### Acceptance Criteria

- [ ] **Given** `name = "  Notícias  "`, **When** o job é criado, **Then**
      `Name == "Notícias"`.
- [ ] **Given** `name = "   "`, **When** o job é criado, **Then** o domínio
      rejeita com erro de argumento.
- [ ] **Given** dois jobs com o mesmo `Name`, **When** ambos são criados,
      **Then** ambos são aceitos.
- [ ] **Given** um job criado, **When** consultado, **Then** `createdAtUtc` está
      preenchido em UTC e `updatedAtUtc` é nulo até o primeiro update.
- [ ] A entidade e o contrato público não expõem `Enabled`.
- [ ] **Given** `jobType = NewsArticles` e uma source não registrada, **When**
      `POST /Jobs`, **Then** a resposta é `400` e a mensagem cita a source
      inválida.
- [ ] **Given** `jobType = NewsArticles` e sources registradas, **When**
      `POST /Jobs`, **Then** o job é criado.
- [ ] **Given** `jobType = JobPosting`, **When** `POST /Jobs`, **Then** a
      resposta é `400` informando que o tipo não é suportado no MVP.
- [ ] O Domain continua sem referência a `ArgosSharp.Infrastructure` ou a
      scrapers concretos.

### Technical notes

- A lista de sources válidas deve derivar dos scrapers **registrados no DI**,
  não de uma constante duplicada.
- O ponto de extensão natural é uma interface na Application implementada na
  Infrastructure, injetada no `CreateJobUseCase`.
- `JobFactory` deve deixar de duplicar validações que o construtor de `Job` já
  faz, ou ser removido se não agrega.
- Erros de domínio devem ser traduzidos para `400` na borda (ver E1-S1).
- `CreatedAtUtc` é definido no creation boundary; `UpdatedAtUtc` começa nulo e só
  é alterado no update (E1-S3).
- A remoção de `Enabled` toca `Job`, `JobConfiguration`, a migration, os DTOs e
  os testes existentes; o schema correspondente é tratado em E1-S4.

### Definition of Done

- [ ] Testes de domínio cobrem `trim`, espaço-em-branco e nome duplicado.
- [ ] Testes de Application/API cobrem source inválida e `JobPosting` no MVP.
- [ ] Build e suíte verdes.
- [ ] Migration de remoção de `Enabled` e inclusão de timestamps alinhada com
      E1-S4.

---

## E1-S3 — Update de Job

**Status:** Backlog
**Dependências:** E1-S2
**GitHub:** #11

### Description

Como cliente da API, quero editar a definição de um `Job` existente, para corrigir
nome, parâmetros ou prioridade sem criar outro job.

### Context

- **FACT:** `IJobRepository.UpdateAsync` e `JobRepository.UpdateAsync` existem,
  mas nenhum endpoint os utiliza.
- **FACT:** `Job` é imutável (`init`); editar exige reconstrução ou métodos de
  domínio.
- **FACT:** execuções copiam `Parameters` no momento da criação
  (`CreateJobExecutionUseCase`), portanto editar o job não altera execuções já
  criadas.
- **DECISION:** D5 — update existe; enable/disable não existe no MVP.
- **DECISION:** D10 — `JobType` é imutável no update.
- **DECISION:** D11 — update via `PUT` (substituição do conjunto mutável).
- **DECISION:** D8 — `UpdatedAtUtc` é atualizado a cada update.
- **INFERENCE:** como `Job` é imutável, o use case reconstrói os valores
  mutáveis; `Id` e `JobType` permanecem.

### In scope

- `PUT /Jobs/{id}` com `name`, `parameters` e `priority`.
- Reaplicar as invariantes de E1-S2 no update.
- `404` para job inexistente; `400` para payload inválido.
- `200` com o DTO atualizado.
- `UpdatedAtUtc` em todo update.

### Out of scope

- `PATCH` parcial;
- alterar `JobType`;
- enable/disable;
- histórico/versionamento de definições;
- concorrência otimista (`ETag`, `RowVersion`);
- edição de execuções.

### Acceptance Criteria

- [ ] **Given** um job existente e um payload válido, **When**
      `PUT /Jobs/{id}`, **Then** a resposta é `200` com os dados atualizados.
- [ ] **Given** um job inexistente, **When** `PUT /Jobs/{id}`, **Then** a
      resposta é `404`.
- [ ] **Given** um payload com `name` só com espaços ou source inválida,
      **When** `PUT /Jobs/{id}`, **Then** a resposta é `400` e o job permanece
      inalterado.
- [ ] **Given** um update válido, **When** uma execução anterior é consultada,
      **Then** seus `Parameters` continuam iguais aos copiados na criação.
- [ ] **Given** um update válido, **When** o job é consultado, **Then**
      `updatedAtUtc` avança e `createdAtUtc` não muda.
- [ ] O update não altera `JobType`.

### Technical notes

- Como `Job` é imutável, o use case deve carregar, validar e substituir os
  valores por uma nova instância ou por um método de domínio — decisão do
  desenvolvedor.
- `JobRepository.UpdateAsync` usa `DbContext.Update`, que marca todas as
  propriedades como modificadas; para o MVP é aceitável, mas registrar a
  limitação de concorrência.
- A validação de sources deve reutilizar exatamente a mesma regra da criação,
  para não divergir.

### Definition of Done

- [ ] Testes de use case/controller cobrem sucesso, `404`, `400` e imutabilidade
      de `JobType`.
- [ ] Build e suíte verdes.
- [ ] Contrato documentado no Swagger.

---

## E1-S4 — Schema e migrations coerentes

**Status:** Backlog
**Dependências:** E1-S2
**GitHub:** #12

### Description

Como desenvolvedor, quero que o schema do banco represente fielmente o ciclo de
vida de `Job`, `JobExecution` e `Artifact`, para que criar e processar execuções
funcione em runtime sem violar constraints.

### Context

- **FACT:** a migration `20260817124112_CreateJobTable` cria `Jobs`.
- **FACT:** a migration `20261210131322_UpdatingTables` adiciona `Jobs.JobType` e
  cria `JobExecutions` e `Artifacts`.
- **FACT:** `JobExecutions.QueuedAt` é `NOT NULL` sem default, mas a entidade
  `JobExecution` insere a execução antes de `Enqueued()`; `QueuedAt` é `null` no
  insert, então o fluxo real falha.
- **FACT:** não há FK entre `JobExecutions.JobId` e `Jobs.Id`, nem entre
  `Artifacts.JobExecutionId` e `JobExecutions.Id`; não há índices.
- **FACT:** `Program.cs` executa `Database.Migrate()` no startup.
- **FACT:** `JobType` é adicionado com `defaultValue: 0`; no enum atual `0` é
  `NewsArticles`.
- **DECISION:** D6 — migrations rodam como serviço one-shot no Compose.
- **DECISION:** D8 — `Job` terá `CreatedAtUtc`/`UpdatedAtUtc`.
- **DECISION:** D9 — remover `Enabled` do modelo e do schema.

### In scope

- Corrigir nullability/estado inicial de `QueuedAt` para refletir a ordem real
  `insert → enqueue`.
- Criar FKs e índices mínimos (`JobId`, `JobExecutionId`, status).
- Garantir que o snapshot do EF e as migrations não tenham divergências.
- Remover `Database.Migrate()` do startup da API.
- Definir o serviço `migrate` one-shot no Compose (E1-S9 consome).
- Incluir `CreatedAtUtc`/`UpdatedAtUtc` em `Jobs`.
- Remover a coluna `Jobs.Enabled` e o mapeamento correspondente.

### Out of scope

- migração de dados históricos;
- sharding/particionamento;
- retenção e limpeza de artefatos;
- múltiplos provedores de banco;
- seed de dados.

### Acceptance Criteria

- [ ] **Given** um banco Postgres vazio e as migrations aplicadas, **When** um
      job é criado e uma execução é inserida antes de `Enqueued()`, **Then** o
      insert não viola `NOT NULL` e a execução pode transicionar para
      `Enqueued`.
- [ ] **Given** uma execução com `JobId` inexistente, **When** o insert é
      tentado, **Then** a FK impede a inconsistência.
- [ ] **Given** um artefato com `JobExecutionId` inexistente, **When** o insert
      é tentado, **Then** a FK impede a inconsistência.
- [ ] **Given** o schema aplicado, **When** `Jobs` é inspecionada, **Then** não
      existe coluna `Enabled` e existem `CreatedAtUtc`/`UpdatedAtUtc`.
- [ ] `dotnet ef migrations has-pending-model-changes` não aponta divergência
      entre modelo e snapshot.
- [ ] O startup da API não executa migrations; subir apenas a API contra banco
      sem schema falha de forma explícita, não silenciosa.
- [ ] O serviço `migrate` aplica o schema em banco vazio e termina com código
      `0`.

### Technical notes

- Preferir `QueuedAt` nullable (espelha a entidade) ou definir explicitamente o
  instante de enfileiramento no insert — a decisão deve ser consistente com
  E1-S5.
- Escolher `DeleteBehavior` das FKs de acordo com a ausência de endpoints de
  exclusão no MVP; registrar a escolha.
- `Npgsql` mapeia `DateTime` para `timestamp with time zone`; garantir `UTC` no
  domínio e na persistência.
- A remoção de `Enabled` deve usar `DropColumn` e atualizar o snapshot; não
  manter coluna órfã.
- O serviço `migrate` pode usar a mesma imagem da API com entrypoint próprio ou
  `dotnet ef database update`; não iniciar a API antes da conclusão.

### Definition of Done

- [ ] Migration nova (ou correção da existente) aplicada em banco limpo.
- [ ] Teste de integração de persistência cobre job + execução + artefato.
- [ ] `compose up` com `migrate` one-shot validado.
- [ ] Snapshot e migrations versionados juntos.

---

## E1-S5 — Criar e consultar JobExecution

**Status:** Backlog
**Dependências:** E1-S4
**GitHub:** #13

### Description

Como cliente da API, quero disparar uma execução de um job existente e consultar
seu status, para acompanhar o processamento assíncrono.

### Context

- **FACT:** `POST /JobExecution` recebe `JobId` + `Parameters` copiados do
  cliente e devolve `200 OK` com a entidade.
- **FACT:** o use case não verifica se o `Job` existe.
- **FACT:** a ordem atual é `insert (Created) → enqueue → Enqueued() → update`;
  o worker pode processar antes do update e o update pode regredir o status para
  `Enqueued`.
- **FACT:** não existe `GET /JobExecution/{id}`.
- **FACT:** o enum atual é `Created, Enqueued, Processing, Completed, Failed`,
  enquanto a spec 001 fala em `Pending, Queued, Running, Completed, Failed`.
- **INFERENCE:** a execução deve copiar `Parameters` da definição no servidor
  (spec 001 + comentário “inherit from Job”), e não aceitar parâmetros arbitrários
  do cliente.
- **INFERENCE:** `202 Accepted` é o status adequado para criação assíncrona.

### In scope

- `POST /Jobs/{jobId}/executions` criando a execução a partir da definição.
- Validação de existência do job (`404`).
- Ordem consistente entre persistência e enfileiramento, sem janela de status
  regredindo.
- `GET /JobExecutions/{id}` com status, timestamps, erro e ids.
- Propagação de `CancellationToken` da borda até repositório/fila.
- DTOs de execução sem expor entidade.

### Out of scope

- retry/reenfileiramento;
- cancelamento;
- listagem paginada de execuções;
- prioridade/ordenação de fila;
- idempotência de `POST`;
- scheduler.

### Acceptance Criteria

- [ ] **Given** um job existente, **When** `POST /Jobs/{jobId}/executions`,
      **Then** a resposta é `202` com `id`, `jobId`, `status` e `Location` para
      `GET /JobExecutions/{id}`.
- [ ] **Given** um job inexistente, **When**
      `POST /Jobs/{jobId}/executions`, **Then** a resposta é `404`.
- [ ] A execução criada copia `Query`, `Sources` e `Depth` da definição do job,
      não do corpo da requisição.
- [ ] **Given** uma execução recém-criada, **When** o worker a processa,
      **Then** o status persistido segue a ordem definida e nunca volta de
      `Processing` para `Enqueued`.
- [ ] **Given** falha ao enfileirar, **When** a criação termina, **Then** a
      execução não fica silenciosamente em `Created`: é marcada como `Failed`
      com erro **ou** a operação é revertida, e a API responde erro.
- [ ] **Given** um `id` inexistente, **When** `GET /JobExecutions/{id}`,
      **Then** a resposta é `404`.
- [ ] **Given** uma execução existente, **When** `GET /JobExecutions/{id}`,
      **Then** a resposta é `200` com o DTO de status.
- [ ] O worker nunca recebe uma execução cujo estado inicial ainda não foi
      persistido.

### Technical notes

- Alinhar os nomes do enum à spec 001 é desejável, mas pode ser uma migração de
  vocabulário separada; se mantiver `Created/Enqueued/Processing`, registrar a
  divergência na issue.
- Evitar `DbContext.Update` para transições de estado sem antes carregar a
  entidade rastreada; hoje o processor recebe uma instância destacada.
- A fila em memória pode perder itens no restart; registrar como limitação do
  MVP (não implementar recuperação nesta história).
- Não usar a entidade como corpo de resposta.

### Definition of Done

- [ ] Testes de use case cobrem job inexistente, cópia de parâmetros e falha de
      enqueue.
- [ ] Teste de contrato cobre `202` e `404`.
- [ ] Build e suíte verdes.

---

## E1-S6 — Worker e processor resilientes

**Status:** Backlog
**Dependências:** E1-S5
**GitHub:** #14

### Description

Como operador do sistema, quero que uma falha em uma execução não derrube o
worker nem a API, e que a execução seja marcada como `Failed` com o erro
correspondente.

### Context

- **FACT:** `JobWorker.ExecuteAsync` não tem `try/catch`; uma exceção em
  `ProcessJobAsync` encerra o `BackgroundService` e, por padrão, o host.
- **FACT:** `JobExecution.FailProcessing` existe, mas nunca é chamado.
- **FACT:** `JobProcessorService` passa `CancellationToken.None` para
  `artifactsService.CreateAsync`, ignorando o shutdown.
- **FACT:** `AddHostedService<JobWorker>()` está registrado duas vezes.
- **FACT:** o teste do worker trava porque o segundo `DequeueAsync` retorna uma
  `Task` que nunca completa e ignora o token de cancelamento.
- **INFERENCE:** no MVP, a quantidade de workers deve ser configurável com
  default `1`, mantendo a possibilidade de múltiplos.

### In scope

- `try/catch` por item no worker.
- Em falha: `FailProcessing` + persistência + log, e o loop continua.
- Propagar `CancellationToken` até processor, repositórios e storage.
- Quantidade de workers configurável; remover o registro duplicado.
- Corrigir o teste que trava (responsabilidade do desenvolvedor).
- Garantir que shutdown não deixe o listener preso.

### Out of scope

- retry/backoff;
- DLQ;
- timeout por execução/fonte;
- circuit breaker;
- recuperação de execuções `Enqueued` após restart.

### Acceptance Criteria

- [ ] **Given** um processor que lança exceção, **When** o worker processa a
      execução, **Then** a execução fica `Failed` com `Error` preenchido, o
      worker continua e a API permanece no ar.
- [ ] **Given** duas execuções na fila, a primeira com falha, **When** o worker
      processa, **Then** a segunda também é processada.
- [ ] **Given** shutdown solicitado durante o processamento, **When** o token é
      cancelado, **Then** o worker encerra sem deadlock.
- [ ] A suíte completa termina; o teste
      `ExecuteAsync_WhenQueueContainsJob_ShouldInvokeProcessorOnce` não trava.
- [ ] O número de workers é configurável e o default do MVP é `1`.
- [ ] Nenhuma execução é processada por dois workers ao mesmo tempo no cenário
      de teste.

### Technical notes

- O `BackgroundService` deve capturar exceções **por item**, não apenas ao redor
  do loop inteiro.
- `FailProcessing` já modela a transição; usar em vez de apenas logar.
- O teste deve devolver uma `Task` cancelável no segundo `DequeueAsync`
  (ex.: `Task.Delay(Timeout.Infinite, token)`), sem alterar a implementação para
  “passar no teste”.
- Se mantiver dois workers, documentar por que o MVP precisa disso; o custo é
  concorrência sobre o mesmo `Channel` e o mesmo banco.

### Definition of Done

- [ ] Teste de falha do worker adicionado.
- [ ] Teste de shutdown/cancelamento adicionado.
- [ ] Build e suíte completos verdes.
- [ ] Configuração de worker documentada.

---

## E1-S7 — Pipeline real de 1 scraper de notícias

**Status:** Backlog
**Dependências:** E1-S1 (contrato de dados)
**GitHub:** #15

### Description

Como usuário do MVP, quero que uma fonte de notícias real seja extraída
corretamente, para que a execução produza notícias com título, link e data
válidos em vez de placeholders.

### Context

- **FACT:** `IHtmlParser` expõe apenas `QueryText`/`QueryTexts`, que retornam
  `TextContent` (`AngleSharpHtmlParser`).
- **FACT:** os `ScraperSelectors` usam sintaxe `::text()` e `::attr(href)`, que o
  parser atual não implementa como seletor de extração.
- **FACT:** `CaraguatatubaScraper.GetNewsIfExists` retorna `TextContent` de cada
  `div.row`, e `NewsMapper.Map` reparseia esse texto como se fosse HTML.
- **FACT:** `NewsMapper` usa fallback `"No title"` e `"No link"`, que mascara
  falha de extração.
- **FACT:** os testes de scraper mockam o parser e não provam o pipeline com
  AngleSharp real e HTML representativo.
- **DECISION:** D4 — apenas `NewsArticles` no MVP.
- **INFERENCE:** a fonte do MVP é `caraguatatuba`, por ser a primeira
  implementada; confirmar com o desenvolvedor.

### In scope

- Definir o contrato de extração (texto, atributo, elemento) de forma explícita.
- Corrigir o fluxo “linha da listagem → HTML do item → mapper”.
- Resolver links relativos para URL absoluta.
- Definir regra para data ausente/inválida e para título/link ausentes.
- Teste de integração com HTML realista salvo em fixture e AngleSharp real.
- Uma fonte de notícias ponta a ponta.

### Out of scope

- as outras duas fontes de notícias;
- `JobPosting`/`Indeed`;
- deduplicação entre páginas/fontes;
- rate limit, robots.txt, proxy;
- XPath (mesmo com o pacote `AngleSharp.XPath` disponível);
- paginação além do necessário para a fixture.

### Acceptance Criteria

- [ ] **Given** uma fixture HTML realista de uma página de resultados,
      **When** o scraper processa com `depth = 1`, **Then** cada notícia tem
      título não vazio, URL absoluta e data válida conforme a regra definida.
- [ ] **Given** um item sem título ou sem link, **When** o mapper processa,
      **Then** o comportamento é explícito (item descartado **ou** falha
      registrada), nunca `"No title"`/`"No link"` silencioso.
- [ ] **Given** uma data inválida/ausente, **When** o mapper processa, **Then** a
      regra documentada é aplicada sem exceção não tratada.
- [ ] O teste de integração usa AngleSharp real e não mocka o parser para
      fabricar título/link.
- [ ] Uma execução `NewsArticles` com a fonte do MVP produz linhas reais no CSV.

### Technical notes

- O parser pode evoluir para devolver `IElement`/HTML do elemento e expor
  extração de atributo; o importante é que a responsabilidade fique explícita e
  testável.
- Evitar reparsear `TextContent` como HTML; preservar o HTML do item até o
  mapper.
- Se optar por descartar itens inválidos, registrar a contagem/linha no log para
  não esconder regressão de seletor.
- Guardar fixtures no projeto de testes ou em `tests/fixtures`.

### Definition of Done

- [ ] Fixture representativa versionada.
- [ ] Testes de parser + mapper + scraper integrados.
- [ ] Fonte do MVP escolhida e documentada na issue.
- [ ] Build e suíte verdes.

---

## E1-S8 — Exportação e artefato consultável

**Status:** Backlog
**Dependências:** E1-S6, E1-S7
**GitHub:** #16

### Description

Como cliente da API, quero consultar e baixar o CSV gerado por uma execução, para
usar o resultado fora do sistema.

### Context

- **FACT:** `ArtifactStorage.UploadAsync` verifica o bucket e, se ele não existe,
  chama `BucketExistsAsync` novamente em vez de `MakeBucketAsync`; o upload falha
  quando o bucket não existe.
- **FACT:** `CSVResultExporter` usa `ContentType = "csv"` em vez de `text/csv`.
- **FACT:** não existe controller de artefatos.
- **FACT:** `IArtifactRepository` já possui `GetByIdAsync` e
  `GetByJobExecutionIdAsync`; `IArtifactStorage` possui `DownloadAsync`.
- **FACT:** uma execução sem notícias gera stream vazio e `Artifact` rejeita
  `Size < 1`, fazendo a execução falhar no fim.
- **INFERENCE:** a listagem de artefatos por execução e o download são
  suficientes para o MVP.

### In scope

- Criar o bucket no MinIO de forma idempotente.
- Corrigir `ContentType` para `text/csv`.
- Garantir CSV válido (cabeçalho) mesmo com zero resultados.
- `GET /JobExecutions/{id}/artifacts` com metadados.
- `GET /JobExecutions/{id}/artifacts/{artifactId}/download` com o stream.
- `404` para execução/artefato inexistente.
- Tratar objeto ausente no storage com erro explícito.

### Out of scope

- upload manual de artefatos;
- múltiplos formatos (XLSX/JSON);
- URLs pré-assinadas;
- limpeza/retenção;
- streaming de arquivos grandes.

### Acceptance Criteria

- [ ] **Given** um MinIO sem o bucket configurado, **When** a primeira execução
      conclui, **Then** o bucket é criado e o CSV é enviado.
- [ ] **Given** uma execução `Completed` com notícias, **When**
      `GET /JobExecutions/{id}/artifacts`, **Then** a resposta lista nome, tipo,
      tamanho e caminho lógico do artefato.
- [ ] **Given** o artefato listado, **When** o download é solicitado, **Then** a
      resposta é `200` com `text/csv` e o conteúdo do CSV.
- [ ] **Given** uma execução sem notícias, **When** o processamento termina,
      **Then** a execução fica `Completed` e o artefato existe com CSV válido
      (cabeçalho), sem violar `Size >= 1`.
- [ ] **Given** execução ou artefato inexistente, **When** consultado,
      **Then** a resposta é `404`.
- [ ] **Given** que o objeto sumiu do storage, **When** o download é solicitado,
      **Then** a API responde erro explícito, não `200` vazio.

### Technical notes

- `BucketExists` + `MakeBucket` devem ser idempotentes e executar uma única vez
  por upload/startup.
- Considerar `ResultExport.FileName` único por execução (ex.: `{jobName}-{id}.csv`)
  para facilitar download; o storage key já é namespaceado por execution id.
- `ArtifactRepository.DeleteAsync` não chama `SaveChanges`; corrigir ou remover
  se não for usado no MVP (registrar em E1-S10 se ficar fora).
- Upload seguido de falha ao persistir metadados gera objeto órfão; registrar
  como limitação do MVP.

### Definition of Done

- [ ] Teste de artifact service/storage cobre bucket ausente e zero resultados.
- [ ] Teste de controller cobre listagem/download/`404`.
- [ ] Build e suíte verdes.

---

## E1-S9 — Compose baseline da API

**Status:** Backlog
**Dependências:** E1-S4, E1-S6
**GitHub:** #17

### Description

Como desenvolvedor, quero subir todo o MVP com um único `docker compose up
--build`, para validar o sistema localmente sem depender de AWS.

### Context

- **FACT:** `compose.yaml` (raiz) declara apenas `postgres` e `minio`; não há
  mais `env_file` de serviço — as variáveis de interpolação vêm do `.env` na raiz.
- **FACT:** não existe `Dockerfile` nem `.dockerignore` no repositório.
- **FACT:** a API escuta HTTP/HTTPS padrão e o pipeline usa
  `UseHttpsRedirection()`.
- **FACT:** não existe endpoint de health.
- **FACT:** os projetos miram `net8.0`; a máquina local usa SDK 10 sem
  `global.json`.
- **DECISION:** D6 (migrate one-shot), D7 (worker no mesmo container).

### In scope

- `Dockerfile` multi-stage (`sdk:8.0` → `aspnet:8.0`) e `.dockerignore`.
- Serviço `api` no Compose, com worker no mesmo container.
- Serviço `migrate` one-shot, com a API dependendo da conclusão.
- Healthcheck da API (`GET /health`).
- Variáveis de ambiente explícitas no Compose (`DB_*`, `S3_*`, `ASPNETCORE_URLS`).
- Manter o `.env` da raiz como fonte única de interpolação; dentro do container,
  `DB_HOST` precisa apontar para o serviço `postgres`, não para `localhost`.
- Ajustar `UseHttpsRedirection` para o cenário HTTP interno do container.
- Porta publicada documentada (sugestão: `8080`).

### Out of scope

- TLS/reverse proxy;
- orquestração Kubernetes/ECS;
- segredos de produção;
- multi-stage com testes;
- observabilidade (OpenTelemetry, Prometheus);
- réplicas múltiplas.

### Acceptance Criteria

- [ ] **Given** um checkout limpo e Docker instalado, **When**
      `docker compose up --build`, **Then** `postgres`, `minio`, `migrate` e
      `api` sobem; `migrate` termina com `0` e a API fica healthy.
- [ ] `GET http://localhost:8080/health` responde `200` quando o banco está
      acessível e `503` quando não está.
- [ ] O Swagger fica acessível em `/swagger`.
- [ ] `POST /Jobs` funciona no container e o job é persistido no Postgres.
- [ ] O worker inicia no mesmo processo da API e processa uma execução.
- [ ] Nenhuma credencial/variável AWS é obrigatória.
- [ ] `floci` não faz parte do baseline.
- [ ] O CSV é gravado no MinIO do Compose.

### Technical notes

- `depends_on` com `condition: service_completed_successfully` para o
  `migrate` (Compose v2).
- Healthcheck pode usar `curl`/`wget` na imagem runtime ou um endpoint
  `AddHealthChecks` com Npgsql/MinIO.
- Configurar `ASPNETCORE_URLS=http://+:8080` e não redirecionar para HTTPS
  dentro do container.
- `DotNetEnv.Env.Load(options: LoadOptions.TraversePath())` é inofensivo no
  container (não há `.env` acima da aplicação), mas as variáveis devem vir do
  Compose.
- Não usar `.env` com valores fixos de produção; o baseline é local.

### Definition of Done

- [ ] `docker compose up --build` validado do zero (volume removido).
- [ ] README/compose documentam portas, variáveis e credenciais locais.
- [ ] Healthcheck estável (sem flapping).

---

## E1-S10 — Hardening e limpeza do baseline

**Status:** Backlog
**Dependências:** E1-S1 a E1-S9
**GitHub:** #18

### Description

Como mantenedor, quero remover dívidas óbvias do baseline, para que o MVP seja
legível, sem warnings conhecidos e sem dependências vulneráveis ou mortas.

### Context

- **FACT:** o build de 2026-12-11 termina com 0 erros e aproximadamente 34
  warnings (nulabilidade e afins).
- **FACT:** `AngleSharp 1.4.0` possui advisory `GHSA-pgww-w46g-26qg`.
- **FACT:** há pacotes possivelmente não usados (`AutoMapper`, `ClosedXML`,
  `Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.AspNetCore.Hosting 2.3.x`).
- **FACT:** `MainMiddleware` não está no pipeline e engole exceções.
- **FACT:** `IJobExecutionQueue`/`JobExecutionQueue` estão marcados
  `[Obsolete("Use SQSQueue instead.")]`, mas não existe SQS.
- **FACT:** `IJobWorker` é uma interface vazia.
- **FACT:** `JobParameters` chama `ArgumentNullException.ThrowIfNull(depth)` em um
  `int`, e `JobFactory` duplica validação.
- **FACT:** `docs/README.md` descreve um estado antigo (não compila, JSON
  persistence, um único scraper registrado).

### In scope

- Tratar warnings de nulabilidade e warnings novos.
- Atualizar/avaliar `AngleSharp` e dependências vulneráveis.
- Remover pacotes não usados e versões inconsistentes.
- Decidir o destino de `MainMiddleware` (corrigir e registrar, ou remover).
- Remover `[Obsolete("Use SQSQueue instead.")]` enquanto não houver SQS, ou
  documentar a intenção.
- Remover `IJobWorker` vazio e duplicações triviais.
- Atualizar `docs/README.md` e `docs/architecture` para o estado entregue.
- Unificar versões de NUnit/test SDK/Coverlet, se houver divergência.
- Adicionar `global.json` fixando o SDK usado (decisão do desenvolvedor).

### Out of scope

- novas features;
- refatorações grandes de arquitetura;
- cobertura/mutation score novos;
- CI/CD completo (pode virar história separada).

### Acceptance Criteria

- [ ] `dotnet build` termina sem warnings **novos**; warnings remanescentes estão
      justificados na issue.
- [ ] Nenhum pacote direto com advisory conhecido sem decisão registrada.
- [ ] Pacotes não usados removidos ou justificados.
- [ ] `MainMiddleware`: ou está no pipeline e responde `ProblemDetails`, ou foi
      removido.
- [ ] Não há mensagem `[Obsolete]` apontando para implementação inexistente sem
      explicação.
- [ ] `docs/README.md` reflete o estado real (build, testes, compose, endpoints).
- [ ] Suíte completa verde e sem hang.

### Technical notes

- Não misturar esta história com correções funcionais; ela é o “último
  quilômetro” depois do fluxo funcionar.
- `global.json` com `rollForward` explícito evita diferença entre máquina local,
  CI e container.
- A atualização do AngleSharp pode exigir ajustes no parser; nesse caso, tratar
  em E1-S7 e apenas registrar aqui.

### Definition of Done

- [ ] Lista de warnings/dependências tratada e registrada na issue.
- [ ] Docs atualizados.
- [ ] Build e suíte verdes.
