# Contexto atual

> Atualizado em 2026-12-15. Registro factual para handoff entre sessões/dev/IA.

## Estado verificado

- **FATO:** `dotnet build ArgosSharp.slnx` compila (último registro da sessão: 0 erros, 0 warnings).
- **FATO:** `dotnet test ArgosSharp.slnx` passou (último registro consolidado: 104 testes — Domain 30, Application 15, API 22, Infrastructure 37; após ajustes de testes na sessão: 109 passando). 
- **FATO:** Stryker executado em 2026-12-15 (`dotnet-stryker -- --solution ArgosSharp.slnx --concurrency 4`). Score **29,11%** (killed 126, survived 32, timeout 5, compile error 28, no coverage 287, ignored 83; 163 testados de 561). Relatório: `StrykerOutput/2026-12-15.02-09-45/reports/mutation-report.html`.
- **FATO:** `JobPosting`/`IndeedScraper` existem no código, mas estão fora do MVP (apenas `JobType.NewsArticles`).
- **DESCONHECIDO:** Execução ponta a ponta contra PostgreSQL/MinIO real não validada neste ambiente (migrations não aplicadas/execução não exercitada contra banco real na sessão).

## Última alteração (sessão)

- **FATO (código):** `CreateJobExecutionUseCase` captura falha de enfileiramento/persistência, marca execução como `Failed` e retorna a execução (não relança). *Impacto de contrato:* em falha de enfileiramento o controller passa a retornar `200 OK` com execução `Failed` (antes propagaria exceção/500) — confirmar semântica desejada.
- **FATO (código):** `JobProcessorService` captura exceção de processamento, marca `Failed` e persiste (não relança).
- **FATO (código):** Validação de `Sources` contra scrapers registrados por `JobType` via `IScraperContext.IsKnowSource(source, jobType)`; `CreateJobValidator` aplica quando `IScraperContext` é injetado (opcional).
- **FATO (código):** `JobExecution.CreatedAt` adicionado na entidade/configuração EF; `QueuedAt` não é mais exigido na configuração.
- **FATO (código):** `ValueComparer` de `Sources` (null-safe, sequência) aplicado em `JobConfiguration` e `JobExecutionConfiguration`.
- **FATO (testes):** testes adicionados/ajustados para `JobProcessorService` (status/timestamps), `JobsController` (404), `CreateJobValidator` (JobType/Priority inválidos, source vazia/não registrada/registrada).
- **FATO (docs):** documentação consolidada em `docs/`; `specs/` e `knowledge-base/` movidos para dentro de `docs/`; diagramas/rascunhos arquivados.

## Pendências conhecidas

- Gerar/aplicar migration EF para `JobExecution.CreatedAt` (coluna existe no modelo/config; migration não criada).
- Validar runtime real: Postgres/MinIO (Podman), aplicar migrations, `POST /Jobs` (201), `GET /Jobs/{id}` (200/404), `POST /JobExecution` e comportamento de falha.
- Revisar sobreviventes/no-coverage do Stryker e adicionar testes de valor (ex.: `CreateJobExecutionUseCase`, `ScraperContext.IsKnowSource`, casos de scrapers/mapper onde fizer sentido).
- Confirmar semântica de resposta quando enfileiramento falha (200 com `Failed` vs erro HTTP).
- Epic 2 (desktop local-first): spec/plan/tasks/acceptance criada em `docs/specs/features/002-desktop-local-first/` (rascunho). Confirmados: AppData `ArgosSharp`, storage path relativo, worker no mesmo processo com 2 consumers fixos, instalador, migrations dual-provider opção A (separadas por provider). Pendente: formato do instalador e organização exata das migrations por provider (S3/S6).
- Migração .NET 10 / pacotes (planejada pelo desenvolvedor, após estabilização).

## Decisões ativas (resumo)

- MVP: runtime local/containerização; sem AWS/SQS/RabbitMQ; só `JobType.NewsArticles`.
- API no host, Postgres/MinIO em container (Podman); `.env` na raiz; bucket S3/MinIO criado pela aplicação quando ausente.
- Desktop local-first (Epic 2): Windows, Blazor Hybrid (WPF), chama Application direto (API preservada para pitch); dual-provider EF Core (Postgres + SQLite) desde já; fila/estado durável no DB (sem LiteDB); execução `Processing` interrompida no fechamento => `Failed` com mensagem de interrompida; storage em `%LocalAppData%\ArgosSharp\artifacts\jobs\{jobId}\executions\{executionId}\...`; logs em `%LocalAppData%\ArgosSharp\logs\`; IDs `int/int`. (Confirmadas pelo desenvolvedor na conversa; registrar em `decisions/` ao formalizar.)
