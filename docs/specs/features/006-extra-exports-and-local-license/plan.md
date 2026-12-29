# Plano técnico 006 — Exportações extras + licença local

## Status

- **Estado:** plano proposto para revisão com o dev antes da implementação.
- **Data:** 2026-12-28 (revisado após decisões do dev no mesmo dia).
- **Base:** [`spec.md`](spec.md) e [`docs/roadmap/006-export-and-license.md`](../../roadmap/006-export-and-license.md).

## Estado atual verificado (FATO)

- `src/ArgosSharp.Domain/Enums/ExportFormat.cs`: `JSON`, `CSV`, `EXCEL`.
- `src/ArgosSharp.Application/Interfaces/ResultExporters/IResultExporter.cs`: `CanHandle(ExportFormat)` e `Task<ResultExport> Export(JobExecutionResult)`.
- `src/ArgosSharp.Application/Services/ExporterService/ExportService.cs`: seleciona o primeiro exporter por `CanHandle` e lança `NotSupportedException` se ausente.
- `src/ArgosSharp.Infrastructure/ResultExporters/`: `CSVResultExporter` (registrado em `AddLocalInfrastructure()` e `AddInfrastructure()`) e `JsonResultExporter` (**não registrado**).
- `CSVResultExporter.ToRows` converte `NewsArticle`/`JobPosting` em `IEnumerable<Dictionary<string, object?>>` para atender ao CsvHelper 34 sem anotações no Domain.
- `src/ArgosSharp.Application/Services/JobProcessor/JobProcessorService.cs:31` fixa `ExportFormat.CSV` e **não persiste** `JobExecutionResult` — apenas o artefato CSV via `IArtifactsService`.
- `ArtifactsService` grava via `IArtifactStorage` em `executions/{jobExecutionId}/{fileName}` e registra `Artifact` no SQLite; `StorageKey` é validado por `LocalAppPaths`.
- `src/ArgosSharp.Desktop/App.xaml.cs` / `Configuration/HostBuilderExtensions.cs`: `ConfigureDesktop()` registra `LocalBootstrapper` (`EnsureCreated()`), `LocalJobWorker`, `IDesktopFacade` e `IDesktopLocalizer`.
- `src/ArgosSharp.Desktop/Main.razor` não possui seletor de formato nem tela de licença; `DesktopLocalizer` mantém tabelas `pt-BR`/`en-US` em código e preferência em `data/ui-language.txt`.
- `%LocalAppData%\ArgosSharp\data\argos.db` é o SQLite local; não há migrations separadas.
- Não existe arquivo `LICENSE` no repositório.

## Decisões confirmadas (DECISÃO dev, 2026-12-28)

1. **Planos:** `CSV` gratuito; `JSON`, `XLSX`, `SQL` exigem licença Pro.
2. **Formato SQL:** script `.sql` com `CREATE TABLE IF NOT EXISTS` + `INSERT`, **dialeto SQLite por padrão** (facilitar transposição para outros bancos), nunca executado pelo app.
3. **Dependência XLSX:** `ClosedXML` (MIT) autorizado, apenas em `ArgosSharp.Infrastructure`.
4. **Enum:** substituir `ExportFormat.EXCEL` por `XLSX` (e adicionar `SQL`); NDJSON, XML, YAML e Parquet ficam **planejados**, sem implementação nem dependências novas agora.
5. **Ponto de escolha:** **re-exportação sob demanda** a partir de uma execução concluída; gating de licença no ponto de uso, para que usuário sem licença nunca tenha acesso a arquivos Pro.
6. **Licença:** Ed25519 (chave pública embutida, privada fora do app), **com expiração** (renda recorrente) e **vinculada à máquina**; validação 100% offline, sem login/servidor/telemetria; falha degrada para modo Gratuito.
7. **Escopo:** agendamento de jobs / `hostAgent` / `NextRunUtc` **fora desta feature**, adiado.

## Decisões de arquitetura (definidas ou a confirmar)

- **A1 — Snapshot canônico interno (DECISÃO derivada de RF-02.1):** ao concluir a execução, além do CSV, gravar um snapshot dos dados originais tipados por execução em `%LocalAppData%\ArgosSharp\data\snapshots\{jobExecutionId}.json` (ou pasta interna equivalente), **fora da lista de artefatos exportáveis** e validado por `LocalAppPaths`.
  - *Por quê:* re-exportar a partir do CSV exigiria reparsear strings (perda de `DateTime`/`Year` e risco de ambiguidade); o snapshot preserva `JobExecutionResult` tipado para JSON/XLSX/SQL fiéis.
  - *Alternativa mais simples:* reconstruir linhas do próprio CSV (sem snapshot); aceitável apenas se o dev dispensar fidelidade de tipos. **A confirmar** se o custo de disco do snapshot é aceitável.
  - *Vantagem para o rc.2:* **nenhuma alteração no `Job` nem no schema SQLite** — não há risco de quebrar bancos existentes com `EnsureCreated()`.
- **A2 — Re-exportação e duplicidade:** `IDesktopFacade.ReExportAsync(executionId, ExportFormat)` verifica licença, carrega o snapshot, chama `IExportService` e registra o artefato via `IArtifactsService`. Se já existir artefato com o mesmo `FileName` na execução, **gerar nova versão com sufixo** (`export-2.json`, `export-3.json`) em vez de sobrescrever — **a confirmar** (alternativa: reutilizar o existente).
- **A3 — Identificador da máquina:** `MachineId` = hash SHA-256 de `MachineGuid` (`HKLM\SOFTWARE\Microsoft\Cryptography`), com fallback para combinação estável de volume serial + nome do computador se a chave de registro não estiver acessível. **DESCONHECIDO:** permitir 1 máquina por chave (recomendado) ou N; política em troca de hardware/formatação (recomendação: emitir nova chave manualmente).
- **A4 — Formato da chave:** arquivo texto `%LocalAppData%\ArgosSharp\data\license.key` contendo JSON Base64Url (ou texto delimitado) + assinatura Ed25519; payload: `{ Plan: "Pro", IssuedAtUtc, ExpiresAtUtc, MachineId, Version }`. Validação: assinatura → `MachineId` → `ExpiresAtUtc` → plano. **DESCONHECIDO:** duração padrão das chaves (30/90/365 dias) e emissor externo (pequeno gerador local do dev, fora do repositório/app).
- **A5 — Política do repositório (`LICENSE`):** sugestão **MIT** + `NOTICE`/`docs/licensing.md` ("recursos Pro exigem chave emitida pelo dev"), ou **Elastic License 2.0** se o objetivo for impedir revenda/hospedagem por terceiros. **Aguardando decisão do dev; não criar arquivo antes disso.**

## Componentes afetados e contratos

| Camada | Arquivo / contrato | Mudança |
|---|---|---|
| Domain | `Enums/ExportFormat.cs` | Substituir `EXCEL` por `XLSX`; adicionar `SQL`. NDJSON/XML/YAML/Parquet **não entram agora** (podem ser adicionados depois sem breaking change). |
| Application | `Interfaces/ResultExporters/IResultExporter.cs` | Manter assinatura; novos formatos registrados via DI. |
| Application | `Services/ExporterService/IExportService.cs` | Manter `ExportAsync(JobExecutionResult, ExportFormat)`; gating **antes** da chamada, não dentro dos exporters. |
| Application | `Services/JobProcessor/JobProcessorService.cs` | Continua gerando `CSV` (inalterado) e passa a gravar o snapshot interno do `JobExecutionResult`. |
| Application | `Interfaces/License/ILicenseService` (**novo**) | `LicenseStatus GetStatus()`, `bool IsProEnabled()`, `bool Activate(string key)`, `void Deactivate()`. |
| Application | `Interfaces/ExecutionResults/IExecutionResultSnapshotStore` (**novo**) | `SaveAsync(int executionId, JobExecutionResult, CancellationToken)`, `LoadAsync(int executionId, CancellationToken)`. |
| Infrastructure | `ResultExporters/ResultRowMapper.cs` (**novo**) | Mapeamento único `NewsArticle`/`JobPosting` → colunas nomeadas (CSV, XLSX, SQL). |
| Infrastructure | `ResultExporters/JsonResultExporter.cs` | Registrar no DI; UTF-8 com `UnsafeRelaxedJsonEscaping` para acentos legíveis. |
| Infrastructure | `ResultExporters/XlsxResultExporter.cs` (**novo**) | ClosedXML: cabeçalho, congelar primeira linha, autofilter, colunas ajustadas, `.xlsx` / `application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`. |
| Infrastructure | `ResultExporters/SqlResultExporter.cs` (**novo**) | Dialeto SQLite: `CREATE TABLE IF NOT EXISTS` + `INSERT INTO`, `'` → `''`, `NULL`, unicode, `.sql` / `application/sql`. |
| Infrastructure | `DependencyInjection.cs` | Registrar todos os `IResultExporter`, `ILicenseService` e o snapshot store em `AddLocalInfrastructure()` (e `AddInfrastructure()` onde aplicável). |
| Desktop | `Configuration/HostBuilderExtensions.cs` | Registrar `ILicenseService` no composition root local. |
| Desktop | `Shared/IDesktopFacade.cs`, `Services/DesktopFacade.cs` | Expor `GetExportFormatsAsync`, `ReExportAsync(executionId, format)` (com gating), `GetLicenseStatusAsync`, `ActivateLicenseAsync`, `DeactivateLicenseAsync`. |
| Desktop | `Shared/IDesktopLocalizer.cs`, `Services/DesktopLocalizer.cs` | Novas chaves PT/EN (formatos, Pro bloqueado, ativação, expirada, máquina divergente). |
| Desktop | `Main.razor` | Seletor de formato por execução concluída + painel simples de ativação/status da licença. |
| Docs | `docs/index.md`, `docs/CODE_INDEX.md`, `docs/CONTEXT.md`, `docs/roadmap/006...` | Manual, índice técnico e registro de decisões. |

### Persistência e artefatos

- **Banco SQLite (`Job`, `Artifact`):** **sem alteração de schema** nesta feature — compatível com bancos criados pelo `0.1.0-rc.2`.
- **Snapshot interno:** arquivo por execução sob `%LocalAppData%\ArgosSharp\data\snapshots\`, gravado no mesmo fluxo de conclusão do job, **não listado em `IArtifactRepository`** e inacessível como artefato exportável; caminho validado por `LocalAppPaths`.
- **Licença:** `%LocalAppData%\ArgosSharp\data\license.key` (texto assinado, sem segredo no app), lido em memória por `ILicenseService` Singleton; falha de leitura → `Free`.
- **Artefatos exportáveis:** continuam em `%LocalAppData%\ArgosSharp\artifacts\executions\{id}\`, com `FileName` (`export.csv`, `export.json`, `export.xlsx`, `export.sql`), registrados em `Artifact` e abertos por `LocalAppPaths.ResolveArtifactPath`.

### Integrações

- **ClosedXML:** única dependência NuGet nova, apenas em `ArgosSharp.Infrastructure`; sem rede em runtime.
- **Nenhuma integração externa de licença:** sem API, webhook, servidor ou telemetria.

### Formatos planejados (fora da implementação da 006)

| Formato | Dependência prevista | Observação |
|---|---|---|
| NDJSON (`.ndjson`) | Nenhuma (uma linha JSON por registro) | Bom para append/streaming e logs; reusa serialização do JSON. |
| XML (`.xml`) | `System.Xml.Linq` (built-in) | Integrações legadas; escapamento padrão XML. |
| YAML (`.yaml`) | `YamlDotNet` (a autorizar quando implementado) | Legível por humanos; exige decisão de dependência futura. |
| Parquet (`.parquet`) | `Parquet.Net` (a autorizar quando implementado) | Colunar/analytics; exige definição de schema por `JobType`. |

Todos se encaixam em `IResultExporter.CanHandle` + `ResultRowMapper`, sem alterar o contrato existente.

## Estratégia de testes

- **Infrastructure.UnitTests:**
  - `ResultRowMapper`: colunas de `NewsArticle`/`JobPosting` e `JobType` não suportado.
  - `JsonResultExporter`: UTF-8, acentos, `NewsArticle`/`JobPosting`, vazio, tipo não suportado.
  - `XlsxResultExporter`: cabeçalho, linhas, vazio (cabeçalho presente), células com `=`/`<`/`&`, acentos, tipo não suportado.
  - `SqlResultExporter`: DDL + `INSERT`, escape de `'` (`O'Brien`), quebras de linha, `NULL`, unicode, vazio (só DDL), tipo não suportado, **nenhuma execução de SQL**.
  - `LicenseService`: Ed25519 válida, assinatura adulterada, payload truncado, ausente, **expirada**, **`MachineId` divergente**, desativação.
  - `ExecutionResultSnapshotStore`: gravar/carregar por execução, ausência de snapshot, isolamento de caminho (traversal).
- **Desktop.UnitTests:** gating (sem licença → só CSV; com licença Pro → JSON/XLSX/SQL), expiração/máquina divergente → Free, geração de novo artefato na re-exportação, paridade de chaves i18n PT/EN.
- **Application.UnitTests:** `JobProcessorService` grava CSV + snapshot; `ExportService` delega ao exporter correto e lança `NotSupportedException` para formato sem exporter.
- **Sem testes dependentes de portais reais** (decisão herdada de 005); verificação de feature por unit-tests + smoke local.

## Riscos e mitigação

| Risco | Impacto | Mitigação |
|---|---|---|
| `ClosedXML` aumenta tamanho do ZIP self-contained | Médio | Dependência única e MIT; medir tamanho do release; isolar em `Infrastructure`. |
| Snapshot interno duplica dados no disco | Médio | Gravar só por execução concluída, sob `data\snapshots\`; Documentar limpeza manual/opcional; alternativa (reconstruir do CSV) se o dev preferir. |
| `ContentType = "csv"` atual é não padrão | Baixo | Corrigir para `text/csv`, mantendo `.csv`; validar abertura no Windows. |
| Script SQL gerado com valores não escapados | Médio | Testes de escape (`'`, `\n`, `NULL`) e RN-05 (nunca executar). |
| Chave local pode ser adulterada por engenharia reversa | Baixo (esperado) | Ed25519 + chave pública embutida impede fraude casual; sem promessa de segurança corporativa. |
| Relógio do sistema alterado para burlar expiração | Baixo | Validação offline não consegue impedir 100%; aceitar como limitação do modelo sem servidor, documentada. |
| Troca de máquina/formatação invalida licença | Médio | Definir política de reemissão manual (e eventual N ativações) antes de vender chaves. |
| `LICENSE` ausente no repositório | Médio | Decisão do dev antes de distribuir chaves; sugestões em A5. |
| Novos textos sem tradução EN | Baixo | Teste de paridade de chaves `pt-BR`/`en-US` em `DesktopLocalizerTests`. |

## Etapas sugeridas (ordem)

1. Contrato de exportação + mapeamento compartilhado + registro de `JsonResultExporter`.
2. `XlsxResultExporter` (ClosedXML) e `SqlResultExporter` (SQLite) + testes por formato.
3. Snapshot interno por execução + `ReExportAsync` na facade com gating + i18n.
4. `ILicenseService` Ed25519 (expiração + `MachineId`) + tela de ativação + testes.
5. Documentação, validação completa (build/test/smoke) e preparação de release.

## ADRs / decisões pendentes

- A1 (snapshot vs. reconstruir do CSV), A2 (duplicidade de artefato na re-exportação), A3 (nº de máquinas por chave e troca de hardware), A4 (duração/emissor das chaves), A5 (`LICENSE` do repositório).
