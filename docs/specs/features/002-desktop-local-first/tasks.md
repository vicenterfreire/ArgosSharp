# Tasks — Desktop local-first (Windows)

> Tarefas pequenas e verificáveis. Implementação pelo desenvolvedor.

## E2-S1 — Especificação (concluída como rascunho)

- [x] Criar `spec.md`, `plan.md`, `tasks.md`, `acceptance.md`.
- [x] Confirmar: raiz AppData `ArgosSharp`; `StoragePath` relativo à raiz de artefatos; worker no mesmo processo; 2 consumers fixos (configurável no futuro); instalador.
- [x] Confirmar estratégia de migrations dual-provider: opção A (migrations separadas por provider; Postgres mantido, SQLite com histórico próprio).

## E2-S2 — Storage local (filesystem)

- [ ] Criar adapter local que implemente `IArtifactStorage` (Infra) usando raiz em `%LocalAppData%\ArgosSharp\artifacts\`.
- [ ] Definir convenção de path por IDs: `jobs/{jobId}/executions/{executionId}/{fileName}` (relativo à raiz de artefatos).
- [ ] Sanitizar `fileName` e bloquear path traversal.
- [ ] Garantir criação de diretórios no primeiro uso.
- [ ] Adicionar testes unitários do adapter (caminho feliz, arquivo existente/colisão, nome inválido, diretório ausente).

## E2-S3 — Bootstrap + dual-provider EF Core

- [ ] Introduzir seleção de provider por host/composição (API: Postgres; Desktop: SQLite).
- [ ] Definir e aplicar estratégia de migrations por provider (sem quebrar migrations Npgsql existentes).
- [ ] Implementar bootstrap local (criação de pastas `data/`, `artifacts/`, `logs/`).
- [ ] Garantir criação/migração do DB local no primeiro start.
- [ ] Adicionar testes/roteiro de smoke para startup em SQLite e regressão em Postgres.

## E2-S4 — Fila durável + recuperação + cancelamento

- [ ] Trocar fila em memória por mecanismo durável baseado em DB no modo desktop.
- [ ] Implementar claim atômico de execução `Enqueued` -> `Processing`.
- [ ] Executar worker no mesmo processo da UI com 2 consumers fixos (configurável no futuro).
- [ ] No startup, recuperar `Enqueued` pendentes.
- [ ] No startup, marcar `Processing` órfão como `Failed` com mensagem de interrupção e `FinishedAt`.
- [ ] Propagar `CancellationToken` no worker/processor/export/storage.
- [ ] Garantir que fechamento solicite cancelamento cooperativo.
- [ ] Adicionar testes para claim único, recuperação de órfãos e não-perda de enfileirados.

## E2-S5 — Host Desktop (Blazor Hybrid WPF)

- [ ] Criar projeto `ArgosSharp.Desktop` (Windows) com Blazor Hybrid (WPF) + Generic Host/DI.
- [ ] Compor Application/Infrastructure no modo local (SQLite + storage local).
- [ ] Implementar fluxo mínimo UI: criar job, listar jobs, disparar execução, ver status.
- [ ] Implementar ação "abrir pasta da execução".
- [ ] Exibir erro/mensagem de execução interrompida.

## E2-S6 — Empacotamento

- [ ] Definir formato do instalador (ex.: Velopack/MSIX/Inno Setup).
- [ ] Configurar publish self-contained Windows + instalador.
- [ ] Validar instalação limpa em máquina/perfil sem dependências externas.
- [ ] Documentar passos de build/publish.

## E2-S7 — Hardening

- [ ] Configurar logs locais em `%LocalAppData%\ArgosSharp\logs\`.
- [ ] Revisar User-Agent/headers e política de rate limit do HttpClient.
- [ ] Tratar erros de UI (bootstrap, DB bloqueado, storage indisponível, site indisponível).
- [ ] Atualizar `docs/CODE_INDEX.md`, `docs/CONTEXT.md`, `docs/diagrams/` e decisões conforme implementado.

## Definição de pronto (épico)

- [ ] Critérios de aceite da feature atendidos.
- [ ] Testes automatizados relevantes passando.
- [ ] Sem regressão no fluxo API existente.
- [ ] Docs atualizadas com divergências/resoluções reais.
