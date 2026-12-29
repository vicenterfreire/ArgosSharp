# Plano técnico 006 — Exportações extras + licença local

## Status

- **Estado:** plano proposto para revisão com o dev antes da implementação.
- **Data:** 2026-12-28.
- **Base:** [`spec.md`](spec.md) e [`docs/roadmap/006-export-and-license.md`](../../roadmap/006-export-and-license.md).

## Estado atual verificado (FATO)

- `src/ArgosSharp.Domain/Enums/ExportFormat.cs`: `JSON`, `CSV`, `EXCEL`.
- `src/ArgosSharp.Application/Interfaces/ResultExporters/IResultExporter.cs`: `CanHandle(ExportFormat)` e `Task<ResultExport> Export(JobExecutionResult)`.
- `src/ArgosSharp.Application/Services/ExporterService/ExportService.cs`: seleciona o primeiro exporter por `CanHandle` e lança `NotSupportedException` se ausente.
- `src/ArgosSharp.Infrastructure/ResultExporters/`: `CSVResultExporter` (registrado em `AddLocalInfrastructure()` e `AddInfrastructure()`) e `JsonResultExporter` (**não registrado**).
- `CSVResultExporter.ToRows` converte `NewsArticle`/`JobPosting` em `IEnumerable<Dictionary<string, object?>>` para atender ao CsvHelper 34 sem anotações no Domain.
- `src/ArgosSharp.Application/Services/JobProcessor/JobProcessorService.cs:31` fixa `ExportFormat.CSV` na chamada ao `IExportService`.
- `src/ArgosSharp.Application/Services/ArtifactsService/ArtifactsService.cs` grava via `IArtifactStorage` em `executions/{jobExecutionId}/{fileName}` e registra `Artifact` no SQLite; `StorageKey` validado por `LocalAppPaths`.
- `src/ArgosSharp.Desktop/App.xaml.cs` / `Configuration/HostBuilderExtensions.cs`: `ConfigureDesktop()` registra `LocalBootstrapper` (`EnsureCreated()`), `LocalJobWorker`, `IDesktopFacade` e `IDesktopLocalizer`.
- `src/ArgosSharp.Desktop/Main.razor` não possui seletor de formato nem tela de licença; `DesktopLocalizer` mantém tabelas `pt-BR`/`en-US` em código e preferência em `data/ui-language.txt`.
- `%LocalAppData%\ArgosSharp\data\argos.db` é o SQLite local; não há migrations separadas.

## Decisões confirmadas (DECISÃO dev, 2026-12-28)

1. **Planos:** `CSV` gratuito; `JSON`, `XLSX`, `SQL` exigem licença Pro.
2. **Formato SQL:** script `.sql` com `CREATE TABLE` + `INSERT`, não banco `.sqlite` nem `COPY`.
3. **Dependência XLSX:** autorizada a adição de `ClosedXML` (MIT) ao `ArgosSharp.Infrastructure`.
4. **Escopo:** agendamento de jobs / `hostAgent` / `NextRunUtc` **fora desta feature**, adiado.
5. **Princípios:** todas as sources livres; sem login/servidor/telemetria; falha de licença degrada para modo Gratuito sem bloquear o core.

## Decisões de arquitetura propostas (a confirmar com o dev)

- **D1 — Ponto de escolha do formato:** o formato é escolhido **ao criar/editar o job** (ou antes de iniciar a execução) e persistido no `Job` (`ExportFormat`, padrão `CSV`); `JobProcessorService` passa esse valor ao `IExportService`.
  - *Alternativa considerada:* re-exportar sob demanda a partir do CSV já salvo. Exige reinterpretar CSV (perda de tipagem) ou persistir `JobExecutionResult` bruto; mais risco e mudança de armazenamento. Recomenda-se D1.
- **D2 — Enum e mapeamento único:** renomear/adicionar `ExportFormat.XLSX` e `ExportFormat.SQL` (mantendo `EXCEL` como legado ou substituindo-o, a confirmar) e extrair o mapeamento de linhas de `CSVResultExporter.ToRows` para um `IResultRowMapper` compartilhado em `Infrastructure`, usado por CSV, XLSX e SQL. Isso garante colunas idênticas entre formatos e evita duplicação.
- **D3 — Dialeto do script SQL:** gerar por padrão **SQLite** (`CREATE TABLE IF NOT EXISTS`, `INSERT INTO`, `'` escapado como `''`, `NULL` para nulos), com opção de dialeto **PostgreSQL** (identificadores entre aspas duplas, `ON CONFLICT DO NOTHING`) se o dev quiser importar no stack legado. Recomenda-se começar com SQLite + PostgreSQL selecionável no contrato, ou só SQLite se preferir simplificar.
- **D4 — Modelo de licença:** arquivo `%LocalAppData%\ArgosSharp\data\license.key` contendo payload (plano, emissão, expiração opcional) + assinatura **Ed25519** (ou HMAC se chave simétrica for aceita para uso próprio), com **chave pública embutida** no app e validação offline. Sem identificação de máquina obrigatória nesta primeira versão (**INFERÊNCIA**; a confirmar se o dev quer vincular a chave à máquina).
- **D5 — Validade da chave:** **DESCONHECIDO** — recomendação: payload assinado com campo `ExpiresAtUtc` opcional (vitalício quando ausente), sem infraestrutura de renovação.

## Componentes afetados e contratos

| Camada | Arquivo / contrato | Mudança |
|---|---|---|
| Domain | `Enums/ExportFormat.cs` | Adicionar `XLSX`, `SQL`; resolver legado `EXCEL`. |
| Domain | `Entity/Job.cs` (ou `JobParameters`) | Adicionar preferência de `ExportFormat` com default `CSV` (**D1**). |
| Application | `Interfaces/ResultExporters/IResultExporter.cs` | Manter assinatura; adicionar `ExportFormat` suportados via DI. |
| Application | `Services/ExporterService/IExportService.cs` | Manter `ExportAsync(JobExecutionResult, ExportFormat)`; gating de licença **antes** da chamada (facade), não dentro dos exporters. |
| Application | `Services/JobProcessor/JobProcessorService.cs` | Usar `job.ExportFormat` em vez de `ExportFormat.CSV` fixo. |
| Application | `Interfaces/License/ILicenseService` (**novo**) | `LicenseStatus GetStatus()`, `bool IsProEnabled()`, `void Activate(string key)`, `void Deactivate()`. |
| Infrastructure | `ResultExporters/JsonResultExporter.cs` | Registrar no DI; garantir UTF-8 sem escape desnecessário de acentos (`JavaScriptEncoder.UnsafeRelaxedJsonEscaping`). |
| Infrastructure | `ResultExporters/XlsxResultExporter.cs` (**novo**) | ClosedXML: cabeçalho em negrito, congelar primeira linha, autofilter, colunas ajustadas, `.xlsx` com `ContentType` OOXML. |
| Infrastructure | `ResultExporters/SqlResultExporter.cs` (**novo**) | Gerar `CREATE TABLE IF NOT EXISTS` + `INSERT` escapados, `.sql` / `application/sql`. |
| Infrastructure | `ResultExporters/ResultRowMapper.cs` (**novo**) | Mapeamento único `NewsArticle`/`JobPosting` → colunas nomeadas. |
| Infrastructure | `DependencyInjection.cs` | Registrar todos os `IResultExporter` e `ILicenseService` em `AddLocalInfrastructure()` (e `AddInfrastructure()` onde aplicável). |
| Desktop | `Configuration/HostBuilderExtensions.cs` | Registrar `ILicenseService` no composition root local. |
| Desktop | `Shared/IDesktopFacade.cs`, `Services/DesktopFacade.cs` | Expor formatos permitidos, formato do job, ativação/status de licença; bloquear formato Pro sem licença com mensagem localizada. |
| Desktop | `Shared/IDesktopLocalizer.cs`, `Services/DesktopLocalizer.cs` | Novas chaves PT/EN para seletor, bloqueio, ativação, status. |
| Desktop | `Main.razor` | Seletor de formato + painel/caixa de ativação de licença. |
| Docs | `docs/index.md`, `docs/CODE_INDEX.md`, `docs/CONTEXT.md`, `docs/roadmap/006...` | Manual do usuário, índice técnico e registro de decisões. |

### Persistência e artefatos

- **Licença:** arquivo texto `%LocalAppData%\ArgosSharp\data\license.key` (sem segredo no código além da chave pública), lido em memória por `ILicenseService` Singleton; falha de leitura → `Free`.
- **Preferência de formato:** coluna `ExportFormat` no `Job` no SQLite; como hoje se usa `EnsureCreated()`, **risco**: alterar entidade sem migration pode exigir recreação do banco local ou migração manual. Avaliar introduzir migration SQLite mínima ou armazenar a preferência em arquivo separado (`data/export-format.txt`) para evitar quebrar bancos existentes (**DECISÃO pendente**).
- **Artefatos:** continuam em `%LocalAppData%\ArgosSharp\artifacts\executions\{id}\`, com `FileName` por formato (`export.csv`, `export.json`, `export.xlsx`, `export.sql`); `LocalAppPaths.ResolveArtifactPath` continua validando o caminho.

### Integrações

- **ClosedXML:** única dependência NuGet nova, apenas em `ArgosSharp.Infrastructure`; sem chamada de rede em runtime.
- **Nenhuma integração externa de licença:** sem API, sem webhook, sem telemetria.

## Estratégia de testes

- **Infrastructure.UnitTests:**
  - `JsonResultExporter`: serialização UTF-8, acentos, datas, `NewsArticle`/`JobPosting`, resultado vazio, `JobType` não suportado.
  - `XlsxResultExporter`: cabeçalho, linhas, resultado vazio (cabeçalho presente), escapamento de células com `=`/`<`/`&`, `JobType` não suportado.
  - `SqlResultExporter`: `CREATE TABLE` + `INSERT`, escape de `'` (ex.: `O'Brien`), quebras de linha, `NULL`, unicode, resultado vazio (DDL sem INSERT), ausência de execução de comandos.
  - `ResultRowMapper`: paridade de colunas entre `NewsArticle` e `JobPosting`.
  - `LicenseService`: chave válida, chave adulterada, chave truncada, arquivo ausente, expiração (se adotada).
- **Desktop.UnitTests:** gating (sem licença → só CSV; com licença → todos), fallback gracioso para chave inválida, chaves i18n PT/EN presentes.
- **Application.UnitTests:** `JobProcessorService` usa o formato do `Job`; `ExportService` delega ao exporter correto e lança `NotSupportedException` para formato sem exporter.
- **Sem testes dependentes de portais reais** (conforme decisão de 005); verificação de feature por unit-tests + smoke local.

## Riscos e mitigação

| Risco | Impacto | Mitigação |
|---|---|---|
| `ClosedXML` aumenta tamanho do ZIP self-contained e superfície de dependências | Médio | Dependência única e MIT; medir tamanho do release; isolar em `Infrastructure`. |
| Mudança em `Job` + `EnsureCreated()` quebra bancos locais existentes | **Alto** | Preferir schema versionado/migration leve ou guardar preferência fora do `Job`; validar com banco criado pelo rc.2 antes de implementar. |
| `ContentType = "csv"` atual é não padrão (`text/csv`) | Baixo | Corrigir para `text/csv` junto com a feature, mantendo extensão `.csv`; validar abertura no Windows. |
| Script SQL gerado com valores não escapados | Médio | Testes de escape (`'`, `''`, `\n`, `NULL`) e regra RN-05 (nunca executar o script). |
| Chave local pode ser adulterada por engenharia reversa | Baixo (esperado) | Assinatura assimétrica impede fraude casual; documentar limitação, sem prometer segurança corporativa. |
| `LICENSE` ausente no repositório | Médio | Decidir antes de distribuir chaves; não criar arquivo retroativo sem decisão do dev. |
| Novos textos sem tradução EN | Baixo | Teste de paridade de chaves `pt-BR`/`en-US` em `DesktopLocalizerTests`. |

## Etapas sugeridas (ordem)

1. Contrato de exportação + mapeamento compartilhado + registro de `JsonResultExporter`.
2. `XlsxResultExporter` (ClosedXML) e `SqlResultExporter` + testes por formato.
3. `ILicenseService` offline + tela de ativação + gating na facade + i18n.
4. Seletor de formato no Desktop + persistência da preferência + `JobProcessorService`.
5. Documentação, validação completa (build/test/smoke) e preparação de release.

## ADRs / decisões pendentes

- D1 (formato no Job vs. re-export), D2 (`EXCEL` legado), D3 (dialeto SQL), D4 (Ed25519 vs. HMAC / vínculo à máquina), D5 (validade da chave), `LICENSE` do repositório e política de migração SQLite.
