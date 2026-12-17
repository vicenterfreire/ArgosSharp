# 003 — Direção desktop local-first (Epic 2)

- **Status:** aceita (direção); detalhes técnicos a especificar
- **Data:** 2026-12-15
- **Fonte:** conversa com desenvolvedor; base em `docs/_archive/DesktopVersionIdea.md`

## Contexto

Servidores/hosting não são atrativos no momento. O produto precisa ser viável para usuário leigo (pesquisador/jornalista), com instalação simples e execução local no Windows, sem perder a API como vitrine técnica (pitch).

## Decisão

- Dois objetivos convergentes: **API bem construída** (pitch) e **produto desktop local-first** viável.
- Foco **Windows** por agora; porta aberta para futura UI web; sem cross-platform neste momento.
- UI desktop: **Blazor Hybrid (WPF)** (web-tech/Razor; evita UI clássica rígida; reaproveitável para web).
- Desktop chama **Application/use cases diretamente** (sem hop HTTP). `ArgosSharp.Api` permanece intacta.
- **Dual-provider EF Core** (PostgreSQL + SQLite) desde já. **Opção A:** migrations separadas por provider (Postgres preservado; SQLite com histórico próprio).
- **Sem LiteDB**. DB relacional é a fonte de verdade (incluindo estado da fila/execução).
- **Não perder ao fechar** é requisito. Execução em `Processing` interrompida por fechamento => marcar como **`Failed`** com mensagem de interrompida no meio do processo (na retomada/startup).
- Storage local: `%LocalAppData%\ArgosSharp\artifacts\jobs\{jobId}\executions\{executionId}\...` (IDs, não nomes). Usuário abre pasta pela UI.
- `StoragePath` no DB: **relativo à raiz de artefatos**.
- DB local: `%LocalAppData%\ArgosSharp\data\argos.db`.
- Logs: `%LocalAppData%\ArgosSharp\logs\`.
- Instalação single-user, zero config externa, DB/artefatos/logs criados no primeiro start.
- Worker no mesmo processo da UI; **2 consumers fixos** inicialmente (configurável no futuro).
- Empacotamento: **instalador** (formato a definir na implementação).
- IDs: **`int/int`** (Job/JobExecution) por enquanto.

## Consequências / trabalho esperado

- Novo host de apresentação desktop (Windows) com DI/composição própria.
- Adapter de storage local implementando `IArtifactStorage`.
- Seleção de provider EF + estratégia de migrations por provider.
- Estratégia de recuperação/claim de execuções e tratamento de órfãos `Processing`.
- Cancelamento cooperativo no processamento/worker.
- Empacotamento Windows (self-contained/instalador) em etapa posterior.

## Pendências (viram spec)

- Modelo exato de fila durável (poll/claim), locking e re-enfileiramento de `Enqueued`.
- Mensagem/forma do erro de interrupção e transições permitidas.
- Organização exata das migrations separadas por provider (pasta/assembly/projeto) — detalhar na S3 (opção A confirmada).
- Contrato de “abrir pasta da execução” na UI.
- Definição de telemetria/log mínimo.
- Formato do instalador (Velopack/MSIX/Inno Setup).
