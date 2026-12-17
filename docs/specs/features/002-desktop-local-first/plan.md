# Plano técnico — Desktop local-first (Windows)

## Status

- **Estado:** rascunho para revisão
- **Base:** `spec.md` desta feature + `docs/decisions/003-desktop-local-first.md`
- **Restrição:** este documento planeja; implementação é responsabilidade do desenvolvedor.

## Decisões confirmadas (DECISION)

- Windows foco; sem cross-platform agora; porta aberta para UI web futura.
- UI: Blazor Hybrid (WPF).
- Desktop chama Application/use cases diretamente; `ArgosSharp.Api` preservada.
- Dual-provider EF Core (PostgreSQL + SQLite) desde já.
- Sem LiteDB; DB relacional como fonte de verdade.
- Fila durável baseada em DB (sem `Channel` em memória no modo desktop).
- IDs `int/int`.
- Storage local: `%LocalAppData%\ArgosSharp\artifacts\jobs\{jobId}\executions\{executionId}\...`
- DB local: `%LocalAppData%\ArgosSharp\data\argos.db`.
- Storage path no DB: relativo à raiz de artefatos.
- Worker desktop: mesmo processo da UI, 2 consumers fixos (configurável no futuro).
- Empacotamento: instalador.
- Logs: `%LocalAppData%\ArgosSharp\logs\`.
- Bootstrap no primeiro start (zero config externa).
- Execução `Processing` interrompida por fechamento => `Failed` com mensagem de interrupção na retomada.

## Estado atual (FATO, referência)

- Fila atual: `JobExecutionQueue` usa `System.Threading.Channels` em memória (não durável).
- Worker atual: `JobWorker` (BackgroundService) consome fila; `JobProcessorService` marca Processing/Completed/Failed.
- Storage atual: `IArtifactStorage` implementado por `ArtifactStorage` (MinIO).
- Persistência atual: EF Core + Npgsql; migrations existentes são Npgsql; `DatabaseConfiguration` monta connection string Postgres.
- API atual: controllers chamam use cases; DI em `Program.cs` + `AddApplication()` + `AddInfrastructure()`.

## Arquitetura alvo

```mermaid
flowchart LR
    subgraph Desktop[ArgosSharp.Desktop - Windows]
        UI[Blazor Hybrid WPF UI]
        Host[Generic Host / DI]
        UI --> Host
    end

    subgraph Api[ArgosSharp.Api - preservada]
        Controllers[HTTP Controllers]
    end

    subgraph App[ArgosSharp.Application]
        UC[Use Cases / Services]
        Ports[Ports: Repos, IArtifactStorage, Queue/Worker contracts]
    end

    subgraph Infra[ArgosSharp.Infrastructure]
        EF[EF Core + Repos]
        SQLite[(SQLite local)]
        PG[(PostgreSQL)]
        LocalFS[LocalFileSystemArtifactStorage]
        MinIO[MinIO ArtifactStorage]
        Scrapers[Scrapers/Http/Parser/Exporters]
    end

    Host --> UC
    Controllers --> UC
    UC --> Ports
    Ports --> EF
    Ports --> LocalFS
    Ports --> MinIO
    EF --> SQLite
    EF --> PG
    UC --> Scrapers
```

## Componentes afetados (planejado)

- **Novo:** `src/ArgosSharp.Desktop` (host Windows, Blazor Hybrid WPF, composição DI, UI mínima).
- **Application:** ajustar contratos de fila/processamento para suportar execução durável/claim e cancelamento cooperativo (`CancellationToken`) sem acoplar a UI.
- **Infrastructure:** 
  - storage local (`IArtifactStorage`) para filesystem;
  - composição EF Core por provider (SQLite/Postgres);
  - migrations/estratégia por provider;
  - bootstrap de diretórios/DB;
  - recuperação de execuções órfãs/enfileiradas.
- **Api:** manter; possivelmente compartilhar composição comum sem quebrar comportamento.
- **Domain:** idealmente sem mudança; avaliar apenas se necessário para metadados de interrupção (evitar churn).
- **Docs:** CONTEXT/CODE_INDEX/decisions/diagrams atualizados conforme implementação real.

## Plano por fatias

### S1 — Especificação e decisões de detalhe (este pacote)
- Fechar critérios de aceite e casos de borda.
- Confirmar convenções de path, mensagem de interrupção e política de retomada.

### S2 — Storage local
- Implementar `IArtifactStorage` para filesystem local.
- Path determinístico por IDs; sanitização de nome; criação de diretório.
- Testes unitários do adapter (sucesso, sobrescrita/colisão, nome inválido/path traversal, criação de pasta).

### S3 — Bootstrap local + SQLite/dual-provider
- Definir composição por host (API => Postgres; Desktop => SQLite).
- Criar estratégia de migrations por provider (assemblies/contexts/migrations separadas ou abordagem equivalente; decisão técnica a detalhar na implementação).
- Bootstrap: garantir `%LocalAppData%\ArgosSharp\`, `data/`, `artifacts/`, `logs/` e criação/migração do DB no start.

### S4 — Fila durável e recuperação
- Substituir/abstrair fila em memória no modo desktop por fila baseada em DB.
- Claim atômico de execução `Enqueued` para evitar dupla execução por workers concorrentes.
- No startup: reprocessar `Enqueued` elegíveis; converter `Processing` órfão em `Failed` com mensagem de interrupção.
- Propagar `CancellationToken` no processamento/export/storage.

### S5 — Host desktop + UI mínima
- Criar host Blazor Hybrid (WPF) com DI.
- Telas/fluxo mínimo: listar/criar job, criar execução, listar/atualizar status, abrir pasta de artefato.
- Sem dependência de Kestrel/HTTP para o fluxo local.

### S6 — Empacotamento
- Publicação self-contained Windows.
- Smoke test de instalação limpa (manual/roteiro).

### S7 — Hardening
- Rate limit/User-Agent no HttpClient (se aplicável), tratamento de erro/logs, UX de falhas.

## Fila durável (diretriz técnica)

**DECISÃO:** DB é fonte de verdade; sem LiteDB. **DECISÃO:** worker no mesmo processo da UI, com 2 consumers fixos inicialmente (configurável em implementação futura).

Diretriz de implementação (para detalhar pelo dev na tarefa):
- `Enqueued` representa pronto para claim.
- Worker reclama transacionalmente uma execução elegível e marca `Processing` antes de executar.
- Claim deve ser atômico (evitar dois workers no mesmo item).
- Reabertura: `Processing` sem worker ativo local é tratado como órfão => `Failed` + mensagem de interrupção + `FinishedAt`.
- Reabertura: `Enqueued` permanece elegível.
- Falhas de enqueue/processamento devem persistir estado observável.

## Storage local (diretriz técnica)

- Base: `%LocalAppData%\ArgosSharp\artifacts\jobs\{jobId}\executions\{executionId}\`
- `StoragePath`/key relativo à raiz de artefatos persistido no DB (não caminho absoluto acoplado à máquina). **DECISÃO confirmada.**
- Sanitizar nome de arquivo; rejeitar traversal (`..`, separadores inválidos).
- Abrir pasta: ação de UI usa path resolvido localmente.

## Dual-provider EF Core (diretriz)

**FATO:** composição atual fixa `UseNpgsql` e migrations são Npgsql.

Diretrizes:
- Seleção de provider por host/configuração.
- Migrations por provider (recomendação inicial) para evitar incompatibilidades de tipo/SQL.
- Manter compatibilidade do host API/Postgres.
- Testar startup/migrations em ambos os providers.

## Riscos

- **R1 (alto):** migrations dual-provider virarem acopladas ao Npgsql. (Mitigação: opção A confirmada — migrations separadas por provider.)
- **R2 (alto):** condição de corrida no claim da fila.
- **R3 (médio):** interrupção durante export/gravação deixa artefato parcial.
- **R4 (médio):** acoplamento acidental do Desktop à Infra concreta/API.
- **R5 (médio):** UI Blazor Hybrid adicionar complexidade de build/empacotamento Windows.

## Estratégia de testes (dev implementa)

- Unit: adapter de storage local, recuperação/claim de fila, marcação de órfãos, mapeamentos/validações afetadas.
- Integração: repositórios/DbContext em SQLite (e regressão Postgres quando aplicável).
- Smoke: bootstrap primeiro start; fechar durante `Processing` simulado => reabrir marca `Failed` interrompida.
- Regressão: suíte existente permanece verde.

## Decisões confirmadas (refinamento)

1. **Raiz AppData:** `ArgosSharp` (confirmado).
2. **`StoragePath` no DB:** relativo à raiz de artefatos (confirmado). A raiz física é resolvida pelo host/composição.
3. **Migrations dual-provider:** **Opção A confirmada** — manter migrations Postgres existentes e criar conjunto de migrations separado para SQLite (histórico por provider).
4. **Worker desktop:** mesmo processo da UI (hosted service no Generic Host do app), com **2 consumers fixos** inicialmente (confirmado). Tornar configurável no futuro.
5. **Empacotamento:** instalador (confirmado). Formato específico (ex.: Velopack/MSIX/Inno Setup) a definir na S6.

### Q3 — Migrations dual-provider (confirmado)

**FATO:** as migrations existentes (`Infrastructure/Persistence/Migrations`) foram geradas para Npgsql/Postgres. SQLite tem diferenças de tipos/SQL.

**DECISÃO:** Opção **A** — manter migrations Postgres existentes e criar conjunto de migrations SQLite separado para o provider SQLite, selecionado pela composição do host. Cada provider usa seu próprio histórico de migrations.

Detalhe de implementação ainda a definir na S3 (organização de pastas/assembly/projeto), sem alterar o comportamento Postgres existente.
