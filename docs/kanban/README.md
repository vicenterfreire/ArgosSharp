# Kanban — ArgosSharp

Este diretório é o backlog de planejamento do ArgosSharp. Cada arquivo
`epic-N-<descricao>.md` contém **uma epic e todas as suas histórias**, no mesmo
formato usado nas issues do GitHub.

> **Papel da IA:** tech lead, arquiteto e reviewer. Nada aqui autoriza um agente
> a implementar código de produção ou testes. Ver [`AGENTS.md`](../../AGENTS.md).

## Convenções

| Item | Convenção |
|---|---|
| Epic | `epic-N-<descricao-em-kebab-case>.md` |
| Story | `E<n>-S<m> — <título curto>` dentro do arquivo da epic |
| Issue | Título `[EPIC] E<n> — ...` ou `[STORY] E<n>-S<m> — ...` |
| Status | `Backlog` → `Ready` → `In Progress` → `In Review` → `Done` |
| Dependências | Sempre declaradas por ID (`E1-S4`) e por issue (`#12`) |

## Epics

| Epic | Escopo | Status | Arquivo |
|---|---|---|---|
| E1 | MVP runtime local em Docker Compose, sem AWS | Backlog | [epic-1-mvp-runtime-local.md](epic-1-mvp-runtime-local.md) |

## Template de história

Copie de [`story-template.md`](story-template.md). Seções obrigatórias:

1. **Description** — formato “Como … quero … para …”.
2. **Context** — fatos e decisões que justificam a história, com as marcações
   `FACT`, `DECISION`, `INFERENCE` e `UNKNOWN`.
3. **In scope / Out of scope** — limite explícito.
4. **Acceptance Criteria** — caixas de seleção verificáveis.
5. **Technical notes** — restrições arquiteturais, não implementação pronta.
6. **Definition of Done** — build, testes, documentação e review.

## Criação das issues no GitHub

Os marcadores `{{GH_EPIC}}` e `{{GH_E<n>_S<m>}}` nos arquivos de epic são
substituídos pelos números reais quando as issues são criadas. Enquanto isso não
acontece, eles aparecem literalmente no Markdown.

Pré-requisito do token usado pelo `gh`:

- **fine-grained PAT:** permissão **Issues: Read and write** no repositório
  (estar como admin do repositório não substitui essa permissão);
- **classic PAT:** escopo `repo`.

Depois de ajustar o token, as issues podem ser criadas a partir das seções de
história deste diretório. O roteiro usado gera um corpo por história, cria a
epic e as 10 histórias, e por fim substitui os marcadores pelos números.

## Fluxo de trabalho

```mermaid
flowchart LR
    Backlog --> Ready
    Ready --> InProgress["In Progress"]
    InProgress --> InReview["In Review"]
    InReview -->|findings| InProgress
    InReview -->|aprovado| Done
```

- A IA pode revisar, especificar e apontar riscos; o desenvolvedor implementa,
  testa e abre o PR.
- Cada PR deve referenciar a issue da história (`Closes #N`).
- Decisões novas devem atualizar a issue **antes** da implementação
  correspondente, para não resolver pontos abertos silenciosamente.
