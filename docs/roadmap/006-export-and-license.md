# Roadmap 006 — Exportações extras + licença local

## Status

- **Estado:** especificado e planejado; nenhuma implementação iniciada. Spec em [`docs/specs/features/006-extra-exports-and-local-license/`](../specs/features/006-extra-exports-and-local-license/spec.md).
- **Data:** 2026-12-28 (escopo revisado no mesmo dia pelo dev).
- **Origem:** **DECISÃO (dev, 2026-12-28)** — licença simples para liberar mais opções de exportação, depois da checagem diária (005).
- **Escopo revisado (DECISÃO dev, 2026-12-28):** foco em **exportações extras (JSON, XLSX, SQL) + licença local**. **Agendamento de jobs / `hostAgent` fica adiado para iniciativa posterior**; a análise abaixo permanece como registro para quando for retomado.
- **Dependência:** 005 (confiabilidade diária antes de oferecer opções pagas).

## Princípios (DECISÃO do dev)

1. **Todas as sources/regiões permanecem livres** em qualquer plano. Não cobrar por portal, não dividir core multi-região.
2. **Sem login, sem servidor, sem conta, sem telemetria.** A licença é local, no espírito zero-config/local-first do Desktop.
3. **Sem SLA, sem datasets prontos, sem "source packs".** O que se paga é conveniência em torno da mesma ferramenta, não acesso a dados ou promessa de reparo.
4. Sem público-alvo definido (**FATO**, dev usa a ferramenta para si); o mecanismo pode ficar pronto e ser usado pelo próprio dev ou oferecido depois.

## Estado atual verificado (FATO)

- `src/ArgosSharp.Domain/Enums/ExportFormat.cs` define `JSON`, `CSV` e `EXCEL`.
- `src/ArgosSharp.Infrastructure/DependencyInjection.cs` registra **apenas** `CSVResultExporter`; `JsonResultExporter` existe mas não está registrado; `EXCEL` não tem implementação.
- `ExportService` seleciona o `IResultExporter` por `CanHandle(format)` e lança `NotSupportedException` quando não há exporter.
- `Main.razor` não tem seletor de formato de exportação; o Desktop hoje abre o artefato gerado pela execução.
- Não existe arquivo `LICENSE` no repositório.

## Divisão confirmada (DECISÃO dev, 2026-12-28)

| Recurso | Gratuito | Licença Pro |
|---|---|---|
| Todas as sources/regiões, busca, jobs, histórico, execuções, dashboard de saúde (005) | ✅ | ✅ |
| Exportação CSV | ✅ | ✅ |
| Exportação JSON, XLSX e SQL (`CREATE TABLE` + `INSERT`) | — | ✅ |
| **Agendar jobs do usuário em horário definido** | — | **Adiado** para iniciativa posterior (fora da 006) |

**DECISÕES (dev, 2026-12-28):**
- *"Só CSV grátis; JSON + XLSX + SQL Pro"*.
- `SQL` = **script `.sql` INSERT em dialeto SQLite** (facilitar transposição), não banco `.sqlite`/`.db` nem `COPY` PostgreSQL.
- **ClosedXML autorizado** para XLSX (única dependência NuGet nova); `EXCEL` substituído por `XLSX`.
- **Re-exportação sob demanda** a partir do próprio `export.csv` da execução (sem snapshot), **reaproveitando** artefato já existente para mesma execução+formato, com gating no ponto de uso.
- **Licença Ed25519 offline, válida por 30 dias, vinculada a 1 máquina** (`MachineId`), emitida externamente pelo dev; sem login/servidor/telemetria; reabertura do nº de máquinas mediante feedback.
- **Elastic License 2.0 (`Elastic-2.0`) + `NOTICE`** (source-available, não OSI) para o repositório e pacote distribuído.
- **NDJSON, XML, YAML e Parquet planejados** para iteração futura (sem código nem dependências novas na 006).
- Agendamento de jobs fica para mais pra frente; foco atual é exportação + licença local.

**Distinção importante:** a checagem diária de saúde (005) é uma tarefa fixa do Windows, interna e não ligada à licença. O recurso Pro, quando implementado, será **o usuário agendar suas próprias execuções de jobs** em determinado horário.

## Agendamento de jobs e `hostAgent` (ADIADO — registro para iniciativa futura)

> **DECISÃO (dev, 2026-12-28):** agendamento de jobs do usuário saiu do escopo da 006 e fica para mais pra frente. O conteúdo abaixo preserva a análise de direção já registrada, **sem implementação nesta feature**.

**DECISÃO (dev, 2026-12-28):** usar o próprio Agendador de Tarefas do Windows para manter jobs em agendamento e rodar em determinado horário. Isso exige alteração no código para consumir uma arquitetura de agendamento e, provavelmente, um **host/agent específico** para disparar as execuções.

**FATO (estado atual):**
- `LocalJobWorker` roda **dentro do processo WPF** (`AppHost` criado em `App.xaml.cs`), com 2 consumidores da fila durável em SQLite (`LocalJobExecutionQueue`).
- Não existe hoje agendamento de `Job`, nem `NextRunUtc`, nem entrypoint headless; se o app estiver fechado, nenhum job é processado.

**O que precisa ser adicionado:**
1. **Modelo de agendamento no SQLite:** por `Job`, horário/recorrência e `NextRunUtc` (ou tabela própria de `JobSchedule`), sem mudar a API.
2. **Dispatcher/agente:** lê os agendamentos vencidos e chama o fluxo existente de criação/enfileiramento de `JobExecution` (`CreateJobExecutionUseCase` / `ILocalJobExecutionQueue`), reaproveitando `LocalJobWorker` para processar.
3. **Gatilho do Windows:** algo precisa acordar o agente no horário certo, mesmo com a UI fechada.

**Opções de arquitetura (INFERÊNCIA — a decidir com o dev):**

| Opção | Como funciona | Prós / contras |
|---|---|---|
| **A — Windows cria uma tarefa por job** | Desktop cria/atualiza tarefas no Agendador (ex.: `schtasks` / API) e o Windows chama `Argos.exe --run-job <id>` | Não precisa de processo residente; mas exige sincronizar SQLite ↔ Agendador e lidar com permissões/N tarefas |
| **B — Agente residente** | Um `hostAgent` (serviço Windows ou app em background no logon) faz polling de `NextRunUtc` no SQLite e enfileira jobs vencidos | Estado único no SQLite, sem integração COM; mas depende do agente estar vivo e precisa tratar "perdido enquanto PC desligado" ao iniciar |
| **C — Híbrido (recomendação inicial)** | Uma única tarefa do Windows acorda o agente periodicamente (ex.: a cada minuto/hora); o agente consulta `NextRunUtc` no SQLite e dispara só o que venceu | Disparo confiável pelo Windows + estado único no SQLite + só uma tarefa agendada; adiciona um entrypoint headless compartilhado com 005 |

**INFERÊNCIA:** a opção C reaproveita o mesmo entrypoint headless proposto em 005 (`Argos.exe --health-check` / `--scheduled-tick`), evitando manter duas arquiteturas de host paralelas. Se o dev preferir um `hostAgent` separado, vale extrair `ConfigureDesktop()` para um pacote/assembly compartilhado sem WPF para não arrastar `AddWpfBlazorWebView()` para um processo console. Ainda **DESCONHECIDO:** se a licença é verificada no agendamento (ao criar o schedule) ou no disparo de cada execução agendada.

## Mecanismo de licença (DECISÃO dev, 2026-12-28)

- Ativação por **arquivo de chave local** (`%LocalAppData%\ArgosSharp\data\license.key`), validado **offline** com assinatura **Ed25519** e chave pública embutida no `Argos.exe`.
- **Validade de 30 dias** e **1 máquina por chave** (`MachineId` derivado de `MachineGuid` do Windows); troca de hardware/formatação exige reemissão manual; número de máquinas pode ser reaberto com feedback de usuários.
- **Emissão fora do app:** par de chaves mantido pelo dev (privada fora do repositório/binário); cliente copia o `MachineId` na UI, dev emite chave assinada de 30 dias por ferramenta local, cliente cola na tela de ativação. Não há servidor nem "cadastro" de chaves — a validade é criptográfica; revogação exige novo release.
- Tela simples no Desktop para colar a chave, exibir plano ativo, `MachineId` copiável, data de expiração e desativar.
- Falha de leitura, chave inválida, expirada ou de outra máquina: app continua funcionando 100% no modo gratuito, sem bloquear o core.
- Recursos Pro são verificados no ponto de uso (antes de gerar JSON/XLSX/SQL na re-exportação), não escondendo sources nem jobs.

## Etapas verificáveis

Detalhamento em [`tasks.md`](../specs/features/006-extra-exports-and-local-license/tasks.md) e [`acceptance.md`](../specs/features/006-extra-exports-and-local-license/acceptance.md).

1. ~~**M4 — Arquitetura de agendamento + `hostAgent`**~~ **ADIADO** para iniciativa posterior (DECISÃO dev).
2. **M1 — Contrato de exportação:** mapeamento único de colunas, leitura/reconstrução do CSV, registro de `JsonResultExporter`, testes.
3. **M2 — XLSX (ClosedXML) e SQL (`CREATE TABLE` + `INSERT` SQLite):** exporters, DI e testes por formato.
4. **M3 — Licença local + `LICENSE`/`NOTICE`:** `ILicenseService` Ed25519 (30 dias, `MachineId`), ferramenta de emissão externa, tela de ativação e fallback gracioso.
5. **M5 — Seletor de formato + gating:** re-exportação sob demanda com reaproveitamento de artefato, bloqueio Pro sem chave, i18n PT/EN.
6. **M6 — Documentação e validação:** manual, índice de código, roadmap e smoke com/sem licença.

## Riscos e decisões pendentes

- **Nova dependência NuGet:** **DECISÃO (dev, 2026-12-28):** `ClosedXML` autorizado para XLSX; PDF/QuestPDF seguem fora de escopo.
- **Segurança da chave:** chave pública embutida impede fraude casual, não impede engenharia reversa; adequado para licença de uso próprio/simples, não para modelo corporativo com SLA.
- **Licença do código:** **DECISÃO (dev, 2026-12-28):** `LICENSE` = Elastic License 2.0 + `NOTICE` (source-available, não OSI), incluídos no pacote distribuído; nunca distribuir a chave privada de emissão.
- **Escopo de i18n:** novos textos da UI (seletor de formato, ativação, `MachineId`) devem seguir `pt-BR`/`en-US` conforme feature 004.
- **DECISÃO pendente:** formato de entrega do emissor externo (console versionado em `tools/` sem a chave privada vs. script fora do repo) e local de guarda da chave privada. Opção A/B/C de agendamento fica para a iniciativa futura.
