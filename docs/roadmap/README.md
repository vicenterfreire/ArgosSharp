# Roadmap — ArgosSharp

> Atualizado em 2026-12-28. Registro de intenção e planejamento, **não** de funcionalidade implementada.
> As afirmações seguem a convenção de **FATO**, **DECISÃO**, **INFERÊNCIA** e **DESCONHECIDO** (`docs/README.md`).

## Ordem proposta

| # | Iniciativa | Status | Dependência | Documento |
|---|---|---|---|---|
| 005 | Checagem diária de saúde dos scrapers + dashboard web | **Implementada (primeira versão)**; agendamento Windows pendente de configuração no PC | Nenhuma; beneficia-se de PR #24/#25 mergeados | [005-daily-scraper-health-check.md](005-daily-scraper-health-check.md) |
| 006 | Exportações extras (JSON, XLSX, SQL) + licença local | **Spec/plan/tasks/acceptance prontos**; sem código | 005 (confiabilidade antes de cobrar por opções) | [006-export-and-license.md](006-export-and-license.md) · [spec](../specs/features/006-extra-exports-and-local-license/spec.md) |

**DECISÃO (dev, 2026-12-28):** as duas iniciativas entram no roadmap; a checagem diária vem primeiro, exportação + licença depois.

**DECISÕES (dev, 2026-12-28):**
- Checagem diária **sem HTML salvo / fixtures** (risco de falso positivo por não refletir o site atual); verificação do código acontece por feature, rodando os unit-tests a cada implementação.
- Falta de notícias para o termo de teste **não é erro**; o diagnóstico de saúde não pode depender de o termo retornar resultados.
- A checagem diária roda no **cron local do Windows** (notebook ligado ~99% do tempo); o agendamento é configurado pelo próprio dev no PC.
- **DECISÃO (dev, 2026-12-28):** dashboard web com card por scraper e borda lateral esquerda colorida; azul para `Sem notícias` aprovado.
- Agendamento de jobs do usuário em horário definido é **recurso da licença**, apoiado no Agendador de Tarefas do Windows e exigindo uma arquitetura de agendamento / `hostAgent` no código. **DECISÃO (dev, 2026-12-28):** fica **adiado** para iniciativa posterior; 006 foca em exportações extras + licença local.
- **DECISÕES (dev, 2026-12-28) para 006:** só CSV gratuito; JSON, XLSX e SQL (script `.sql` INSERT em dialeto SQLite) exigem licença Pro local/offline via re-exportação sob demanda a partir do CSV (reaproveitando artefato existente); `ClosedXML` autorizado para XLSX; licença Ed25519 com validade de 30 dias e 1 máquina por chave (emissão externa ao app); `LICENSE` = Elastic License 2.0 + `NOTICE`; NDJSON/XML/YAML/Parquet planejados para depois.
- **DECISÃO (dev, 2026-12-28):** o binário final do Desktop passa a se chamar **`Argos.exe`** (`<AssemblyName>Argos</AssemblyName>`), nome do produto. Projetos, namespaces e `%LocalAppData%\ArgosSharp\` permanecem com o nome atual por enquanto; o rename completo de solução/repositório para `Argos` fica para depois, se o dev decidir.

## Princípios que atravessam o roadmap

- **DECISÃO (dev):** todas as regiões/sources continuam livres, sempre. Não cobrar por portal nem bloquear o core multi-região.
- **DECISÃO (dev):** sem público-alvo definido; a ferramenta nasceu para uso próprio. A licença é uma opção simples de ativação local, não um produto corporativo.
- **DECISÃO (dev):** descartados datasets prontos, "vender fonte"/source packs e promessa de SLA.
- **FATO:** o Desktop é local-first, single-user e zero-config, chamando Application diretamente (`docs/CONTEXT.md`). **INFERÊNCIA:** a licença e os relatórios de saúde devem seguir o mesmo modelo — sem login, sem servidor e sem telemetria.

## Fora do roadmap imediato

- **FATO:** `0.1.0-rc.1` e `0.1.0-rc.2` publicados; o `0.1.0-rc.2` (2026-12-28, PR #26) introduz `Argos.exe` e o dashboard web de saúde. A decisão anterior de adiar o rc.2 até outros scrapers foi superada pelo dev ao autorizar este release.
- **FATO:** PR #24 (i18n API/Desktop) e PR #25 (scraper de São José dos Campos) abertas contra `main`, aguardando revisão/merge.
- **FATO:** `docs/specs/features/001..003` registram features concluídas; este diretório não substitui essas specs nem cria specs fictícias. Quando uma iniciativa virar implementação, seguir o fluxo de `docs/specs/features/NNN-.../` (`spec.md`, `plan.md`, `tasks.md`, `acceptance.md`) descrito em `AGENTS.md`.
