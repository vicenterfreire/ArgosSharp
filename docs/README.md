# Documentação — ArgosSharp

Ponto de entrada da documentação do projeto. O conteúdo é factual e separado por responsabilidade.

> **Estado verificado (2026-12-15):** `dotnet build ArgosSharp.slnx` e `dotnet test ArgosSharp.slnx` verdes (104 testes: Domain 30, Application 15, API 22, Infrastructure 37; após ajustes de teste na sessão: 109 verdes). Score Stryker 29,11% (`StrykerOutput/2026-12-15.02-09-45/reports/mutation-report.html`). Fluxo HTTP de Job validado por testes; execução ponta a ponta contra PostgreSQL/MinIO real **não validada** neste ambiente. `JobPosting`/Indeed fora do MVP.

## Mapa

| Documento | Conteúdo |
|---|---|
| [CONTEXT.md](CONTEXT.md) | Estado atual, últimas mudanças e pendências conhecidas (datado). |
| [CODE_INDEX.md](CODE_INDEX.md) | Índice do código: solução, projetos, pastas, entrypoints e contratos. |
| [domain/domain-model.md](domain/domain-model.md) | Modelo de domínio atual (baseado no código). |
| [decisions/](decisions/README.md) | Decisões registradas (uma por arquivo). |
| [diagrams/](diagrams/) | Diagramas Mermaid do estado atual/planejado. |
| [specs/](specs/constitution.md) | Constituição e specs de features (`specs/features/<nnn>-<nome>/`). |
| [kanban/](kanban/README.md) | Acompanhamento de épicos/histórias. |
| [roadmap/](roadmap/README.md) | Iniciativas planejadas (checagem diária, exportação + licença). |
| [knowledge-base/](knowledge-base/argossharp-codebase-notes.md) | Notas técnicas de apoio (podem conter observações históricas). |
| [_archive/](./_archive/) | Materiais históricos/superseded (não são fonte de verdade). |

## Convenções

- Marcar afirmações como **FATO** (confirmado no código/teste/build), **DECISÃO** (confirmada pelo desenvolvedor/doc aceito), **INFERÊNCIA** ou **DESCONHECIDO** quando houver dúvida.
- Não apresentar diagrama, nome de arquivo ou prática comum como decisão de arquitetura sem evidência.
- Specs ficam em `docs/specs/features/NNN-nome/` (`spec.md`, `plan.md`, `tasks.md`, `acceptance.md`).
- Decisões ficam em `docs/decisions/NNN-assunto.md`.
