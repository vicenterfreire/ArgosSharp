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
- **Re-exportação sob demanda** por execução concluída (com gating no ponto de uso e snapshot interno dos dados tipados), em vez de fixar formato no `Job`.
- **Licença Ed25519 offline, com expiração (renda recorrente) e vínculo à máquina**; sem login/servidor/telemetria.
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

## Mecanismo de licença (INFERÊNCIA — a decidir)

- Ativação por **arquivo de chave local** (ex.: `%LocalAppData%\ArgosSharp\data\license.key`), validado **offline** com assinatura/HMAC e chave pública embutida no app.
- Sem chamada de rede, sem validação online obrigatória, sem identificação de máquina obrigatória (ou, se houver, apenas para limitar compartilhamento — decisão pendente).
- Tela simples no Desktop para colar/carregar a chave, mostrando plano ativo e data de validade (se houver).
- Falha de leitura ou chave inválida: app continua funcionando 100% no modo gratuito, sem bloquear o core.
- Recursos Pro são verificados no ponto de uso (ex.: antes de exportar em XLSX ou ativar agendamento), não escondendo sources nem jobs.

## Etapas verificáveis

Detalhamento em [`tasks.md`](../specs/features/006-extra-exports-and-local-license/tasks.md) e [`acceptance.md`](../specs/features/006-extra-exports-and-local-license/acceptance.md).

1. ~~**M4 — Arquitetura de agendamento + `hostAgent`**~~ **ADIADO** para iniciativa posterior (DECISÃO dev).
2. **M1 — Contrato de exportação:** mapeamento único de colunas, registro de `JsonResultExporter`, testes.
3. **M2 — XLSX (ClosedXML) e SQL (`CREATE TABLE` + `INSERT`):** exporters, DI e testes por formato.
4. **M3 — Licença local:** `ILicenseService` offline, leitura de `license.key`, tela de ativação e fallback gracioso.
5. **M5 — Seletor de formato + gating:** escolha do formato no Desktop, persistência, `JobProcessorService`, bloqueio Pro sem chave, i18n PT/EN.
6. **M6 — Documentação e validação:** manual, índice de código, roadmap e smoke com/sem licença.

## Riscos e decisões pendentes

- **Nova dependência NuGet:** **DECISÃO (dev, 2026-12-28):** `ClosedXML` autorizado para XLSX; PDF/QuestPDF seguem fora de escopo.
- **Segurança da chave:** chave pública embutida impede fraude casual, não impede engenharia reversa; adequado para licença de uso próprio/simples, não para modelo corporativo com SLA.
- **Licença do código:** não há `LICENSE` hoje (**FATO**). Decidir antes de distribuir qualquer chave paga o que é open-source e o que é licenciado.
- **Escopo de i18n:** novos textos da UI (seletor de formato, ativação) devem seguir `pt-BR`/`en-US` conforme feature 004.
- **DECISÃO pendente:** nº de máquinas por chave e política de troca de hardware, duração padrão da chave, emissor externo da chave e arquivo `LICENSE` do repositório (sugestão: MIT + `NOTICE`/`docs/licensing.md`, ou Elastic License 2.0). Opção A/B/C de agendamento fica para a iniciativa futura.
