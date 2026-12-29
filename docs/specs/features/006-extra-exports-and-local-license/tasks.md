# Tasks 006 — Exportações extras + licença local

> Tarefas pequenas e verificáveis para o **dev** (implementação e testes). Base: [`spec.md`](spec.md) e [`plan.md`](plan.md).
> Critérios de verificação em [`acceptance.md`](acceptance.md).

## T1 — Contrato, mapeamento e reconstrução do CSV

- [ ] T1.1 Substituir `ExportFormat.EXCEL` por `XLSX` e adicionar `SQL` em `src/ArgosSharp.Domain/Enums/ExportFormat.cs` (formatos NDJSON/XML/YAML/Parquet ficam **planejados**, sem código agora).
- [ ] T1.2 Extrair `CSVResultExporter.ToRows` para `ResultRowMapper` compartilhado em `src/ArgosSharp.Infrastructure/ResultExporters/`, preservando as colunas atuais de `NewsArticle` e `JobPosting`.
- [ ] T1.3 Corrigir `ContentType` do CSV para `text/csv` e validar abertura no Windows e round-trip do reader.
- [ ] T1.4 Registrar `JsonResultExporter` em `AddLocalInfrastructure()` e `AddInfrastructure()` (`src/ArgosSharp.Infrastructure/DependencyInjection.cs`) e ajustar serialização UTF-8/acentos.
- [ ] T1.5 Implementar `CsvExecutionResultReader` que reconstrói `NewsArticle`/`JobPosting` a partir do `export.csv` da execução (identificação por cabeçalho, parsing invariante de `DateTime`/`Year`, erro explícito para cabeçalho desconhecido), **sem snapshot paralelo**.
- [ ] T1.6 Adicionar testes unitários de `JsonResultExporter`, `ResultRowMapper` e `CsvExecutionResultReader` (aspas/vírgulas/quebras de linha, vazio, `JobType` não suportado).

**Verificação:** `dotnet test ArgosSharp.slnx` verde; CSV → reader → JSON gera artefato fiel sem tocar no schema do SQLite.

## T2 — Exporter XLSX (Pro)

- [ ] T2.1 Adicionar `PackageReference` `ClosedXML` ao `src/ArgosSharp.Infrastructure/ArgosSharp.Infrastructure.csproj` (versão compatível com a target do projeto).
- [ ] T2.2 Implementar `XlsxResultExporter : IResultExporter` usando `ResultRowMapper`: cabeçalho, primeira linha congelada, autofilter, colunas autoajustadas, `FileName = "export.xlsx"`, `ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"`, `Extension = ".xlsx"`.
- [ ] T2.3 Registrar `XlsxResultExporter` no DI.
- [ ] T2.4 Testar `NewsArticle`, `JobPosting`, resultado vazio, células com `=`/`<`/`&`, acentos e `JobType` não suportado.

**Verificação:** arquivo `.xlsx` abre no Excel/LibreOffice com cabeçalho e linhas corretas; testes verdes.

## T3 — Exporter SQL (Pro, dialeto SQLite)

- [ ] T3.1 Implementar `SqlResultExporter : IResultExporter`: `CREATE TABLE IF NOT EXISTS` + `INSERT INTO` por registro, escape de `'` → `''`, `NULL` para nulos, preservação de quebras de linha/unicode, `FileName = "export.sql"`, `ContentType = "application/sql"`, `Extension = ".sql"`.
- [ ] T3.2 Registrar `SqlResultExporter` no DI.
- [ ] T3.3 Testar escape (`O'Brien`, `\n`, `NULL`), resultado vazio (só DDL) e `JobType` não suportado; garantir que nada é executado contra o banco e que o script importa em SQLite.

**Verificação:** script gerado importa sem erro em SQLite; testes verdes.

## T4 — Licença local Ed25519 (30 dias, 1 máquina) + LICENSE/NOTICE

- [ ] T4.1 Decidir a forma do emissor externo (console em `tools/` sem chave privada vs. script fora do repo) e onde a chave privada do dev será guardada; **nunca commitar a privada**.
- [ ] T4.2 Criar `ILicenseService` em `Application` (`GetStatus`, `IsProEnabled`, `Activate`, `Deactivate`, `GetMachineId`) e implementação offline validando Ed25519 com a **chave pública embutida no app**.
- [ ] T4.3 Implementar `MachineId`: hash SHA-256 de `MachineGuid` (`HKLM\SOFTWARE\Microsoft\Cryptography`) com fallback estável; payload `{ v, plan, machineId, issuedAtUtc, expiresAtUtc }` com validade padrão de **30 dias** e **1 máquina**.
- [ ] T4.4 Validar assinatura → `MachineId` → `ExpiresAtUtc` → plano; ausência/erro → `Free` sem exceção fatal. Persistir `%LocalAppData%\ArgosSharp\data\license.key` via `ILocalAppPaths`; `Deactivate` apaga o arquivo.
- [ ] T4.5 Registrar no `ConfigureDesktop()` e testar chave válida, adulterada, truncada, ausente, expirada e de outra máquina (par de chaves de teste gerado em memória no setup).
- [ ] T4.6 Criar `LICENSE` (texto integral da Elastic License 2.0, SPDX `Elastic-2.0`) e `NOTICE` (copyright, modelo *source-available*, chaves Pro emitidas pelo dev, sem SLA, atribuições de terceiros); incluí-los no pacote/ZIP distribuído.

**Verificação:** app inicia normalmente sem chave; chave inválida/expirada/outra máquina nunca derruba o app nem marca execuções como `Failed`.

## T5 — Re-exportação sob demanda, gating e UI

- [ ] T5.1 Expor `ReExportAsync(executionId, ExportFormat)` em `IDesktopFacade`/`DesktopFacade`: **checar licença antes de gerar**, consultar artefatos existentes (`IArtifactRepository.GetByJobExecutionIdAsync`) e **reaproveitar** `export.{ext}` se já existir para a mesma execução/formato; caso contrário ler `export.csv`, reconstruir `JobExecutionResult`, chamar `IExportService` e registrar novo `Artifact` via `IArtifactsService`.
- [ ] T5.2 Expor `GetExportFormatsAsync`, `GetLicenseStatusAsync`, `ActivateLicenseAsync`, `DeactivateLicenseAsync` e `GetMachineIdAsync` na facade.
- [ ] T5.3 Adicionar chaves PT/EN em `IDesktopLocalizer`/`DesktopLocalizer` (formatos, Pro bloqueado, ativação, expirada, máquina divergente, código da máquina) e testar paridade de idiomas.
- [ ] T5.4 Atualizar `Main.razor`: seletor de formato por execução concluída (com formatos Pro bloqueados sem licença) e painel simples de ativação/status/desativação da licença, exibindo `MachineId` copiável e expiração.
- [ ] T5.5 Garantir que o novo artefato aparece em **Artefatos** e **Abrir arquivo**/**Abrir pasta** continuam funcionando.
- [ ] T5.6 Testes: bloqueio sem licença, reaproveitamento sem duplicidade, criação na primeira re-exportação, expiração/máquina divergente → Free, paridade i18n.

**Verificação:** nenhuma alteração no schema SQLite do rc.2; sem licença nenhum arquivo Pro é criado; com licença, JSON/XLSX/SQL reexportam a partir do CSV.

## T6 — Documentação e entrega

- [ ] T6.1 Atualizar `docs/index.md` (manual: formatos, plano Gratuito/Pro, como obter/colar/renovar a chave de 30 dias e o `MachineId`, licença ELv2 + NOTICE).
- [ ] T6.2 Atualizar `docs/CODE_INDEX.md` e `docs/CONTEXT.md` com os novos componentes e decisões verificadas.
- [ ] T6.3 Atualizar `docs/roadmap/README.md` e `docs/roadmap/006-export-and-license.md` para refletir as decisões finais.
- [ ] T6.4 Rodar `dotnet build ArgosSharp.slnx`, `dotnet test ArgosSharp.slnx` e smoke manual no Desktop (sem chave, com chave válida, expirada e de outra máquina) antes de commits/release.

**Verificação:** critérios de [`acceptance.md`](acceptance.md) atendidos; sem regressão no fluxo CSV.

## T7 — Backlog planejado (sem código na 006)

- [ ] T7.1 NDJSON (`.ndjson`) — reutiliza serialização JSON, uma linha por registro; sem dependência nova.
- [ ] T7.2 XML (`.xml`) — `System.Xml.Linq` (built-in), mapeamento por `ResultRowMapper`.
- [ ] T7.3 YAML (`.yaml`) — exige autorizar `YamlDotNet` quando implementado.
- [ ] T7.4 Parquet (`.parquet`) — exige autorizar `Parquet.Net` e definir schema por `JobType`.

> Todos plugáveis via `IResultExporter.CanHandle` sem alterar contratos existentes; **não implementar nesta entrega**.
