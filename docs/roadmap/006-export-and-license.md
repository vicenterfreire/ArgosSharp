# Roadmap 006 — Exportações extras + licença local

## Status

- **Estado:** planejado; nenhuma implementação iniciada.
- **Data:** 2026-12-28.
- **Origem:** **DECISÃO (dev, 2026-12-28)** — licença simples para liberar mais opções, principalmente mais formatos de exportação e agendamento de execuções; depois da checagem diária (005).
- **Dependência:** 005 (ter confiabilidade diária antes de oferecer opções pagas).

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

## Divisão proposta (INFERÊNCIA — aguardando decisão do dev)

| Recurso | Gratuito | Licença Pro |
|---|---|---|
| Todas as sources, busca, jobs, histórico, execuções, CSV | ✅ | ✅ |
| Exportação JSON | ✅ (já existe o exporter, só falta registrar) | ✅ |
| Outros formatos: XLSX/EXCEL, PDF/resumo, Parquet | — | ✅ |
| **Agendar jobs do usuário em horário definido** | — | ✅ |
| Visão do relatório de saúde / aviso de source quebrada | ver decisão abaixo | ✅ (padrão proposto) |
| Filtros salvos / remoção de duplicados (se fizer sentido depois) | — | ✅ |

Pontos a confirmar: se `JSON` fica gratuito ou Pro; quais formatos extras entram primeiro; se a checagem diária (005) e seu relatório são visíveis gratuitamente no Desktop, ficando Pro apenas o agendamento de jobs e/ou alertas automáticos.

**Distinção importante:** a checagem diária de saúde (005) é uma tarefa fixa do Windows, interna e não ligada à licença. O recurso Pro é **o usuário agendar suas próprias execuções de jobs** em determinado horário.

## Agendamento de jobs e `hostAgent` (DECISÃO de direção do dev)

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
| **A — Windows cria uma tarefa por job** | Desktop cria/atualiza tarefas no Agendador (ex.: `schtasks` / API) e o Windows chama `ArgosSharp.Desktop.exe --run-job <id>` | Não precisa de processo residente; mas exige sincronizar SQLite ↔ Agendador e lidar com permissões/N tarefas |
| **B — Agente residente** | Um `hostAgent` (serviço Windows ou app em background no logon) faz polling de `NextRunUtc` no SQLite e enfileira jobs vencidos | Estado único no SQLite, sem integração COM; mas depende do agente estar vivo e precisa tratar "perdido enquanto PC desligado" ao iniciar |
| **C — Híbrido (recomendação inicial)** | Uma única tarefa do Windows acorda o agente periodicamente (ex.: a cada minuto/hora); o agente consulta `NextRunUtc` no SQLite e dispara só o que venceu | Disparo confiável pelo Windows + estado único no SQLite + só uma tarefa agendada; adiciona um entrypoint headless compartilhado com 005 |

**INFERÊNCIA:** a opção C reaproveita o mesmo entrypoint headless proposto em 005 (`ArgosSharp.Desktop.exe --health-check` / `--scheduled-tick`), evitando manter duas arquiteturas de host paralelas. Se o dev preferir um `hostAgent` separado, vale extrair `ConfigureDesktop()` para um pacote/assembly compartilhado sem WPF para não arrastar `AddWpfBlazorWebView()` para um processo console. Ainda **DESCONHECIDO:** se a licença é verificada no agendamento (ao criar o schedule) ou no disparo de cada execução agendada.

## Mecanismo de licença (INFERÊNCIA — a decidir)

- Ativação por **arquivo de chave local** (ex.: `%LocalAppData%\ArgosSharp\data\license.key`), validado **offline** com assinatura/HMAC e chave pública embutida no app.
- Sem chamada de rede, sem validação online obrigatória, sem identificação de máquina obrigatória (ou, se houver, apenas para limitar compartilhamento — decisão pendente).
- Tela simples no Desktop para colar/carregar a chave, mostrando plano ativo e data de validade (se houver).
- Falha de leitura ou chave inválida: app continua funcionando 100% no modo gratuito, sem bloquear o core.
- Recursos Pro são verificados no ponto de uso (ex.: antes de exportar em XLSX ou ativar agendamento), não escondendo sources nem jobs.

## Etapas verificáveis

1. **M1 — Contrato de exportação:** registrar `JsonResultExporter`, confirmar assinatura de `IResultExporter`/`ExportService` e inventariar formatos suportados por `JobType`.
2. **M2 — Formato extra 1 (EXCEL/XLSX):** implementar exporter e testar com `NewsArticle`; avaliar se precisa de nova dependência NuGet (ver riscos).
3. **M3 — Seletor de formato no Desktop:** escolher formato na UI, gerar/abrir artefato correspondente, mensagens PT/EN via `DesktopLocalizer`.
4. **M4 — Arquitetura de agendamento + `hostAgent`:** modelo de `NextRunUtc` no SQLite, entrypoint headless/tick, dispatcher que enfileira jobs vencidos e integração com o Agendador de Tarefas do Windows; testes de job no horário, job fora do horário e recuperação após PC desligado.
5. **M5 — Licença local:** leitura/validação offline da chave, tela de ativação, persistência local e fallback gracioso.
6. **M6 — Gating dos recursos Pro:** liberar formatos extras e agendamento de jobs conforme a chave; testes de "sem chave" e "com chave".
7. **M7 — Documentação e distribuição:** atualizar `docs/index.md` (manual), `docs/CODE_INDEX.md`, `docs/CONTEXT.md` e decidir o arquivo `LICENSE` do repositório.

## Riscos e decisões pendentes

- **Nova dependência NuGet:** XLSX/PDF geralmente exigem biblioteca externa (ex.: ClosedXML/QuestPDF). `AGENTS.md` exige autorização explícita antes de adicionar dependências; **DECISÃO pendente** se vale a dependência ou se começa por um formato sem dependência nova (ex.: JSON/CSV aprimorado, Markdown/HTML).
- **Segurança da chave:** chave pública embutida impede fraude casual, não impede engenharia reversa; adequado para licença de uso próprio/simples, não para modelo corporativo com SLA.
- **Licença do código:** não há `LICENSE` hoje (**FATO**). Decidir antes de distribuir qualquer chave paga o que é open-source e o que é licenciado.
- **Escopo de i18n:** novos textos da UI (seletor de formato, ativação) devem seguir `pt-BR`/`en-US` conforme feature 004.
- **DECISÃO pendente:** plano exato Gratuito vs Pro, formatos prioritários, validade da chave (vitalícia vs anual), opção A/B/C de agendamento, e se o relatório/alerta de 005 fica Pro ou gratuito.
