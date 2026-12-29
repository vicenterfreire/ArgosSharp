# Tasks 006 — Exportações extras + licença local

> Tarefas pequenas e verificáveis para o **dev** (implementação e testes). Base: [`spec.md`](spec.md) e [`plan.md`](plan.md).
> Critérios de verificação em [`acceptance.md`](acceptance.md).

## T1 — Contrato e exporters existentes

- [ ] T1.1 Substituir `ExportFormat.EXCEL` por `XLSX` e adicionar `SQL` em `src/ArgosSharp.Domain/Enums/ExportFormat.cs` (formatos NDJSON/XML/YAML/Parquet ficam **planejados**, sem código agora).
- [ ] T1.2 Extrair `CSVResultExporter.ToRows` para `ResultRowMapper` compartilhado em `src/ArgosSharp.Infrastructure/ResultExporters/`, preservando as colunas atuais de `NewsArticle` e `JobPosting`.
- [ ] T1.3 Registrar `JsonResultExporter` em `AddLocalInfrastructure()` e `AddInfrastructure()` (`src/ArgosSharp.Infrastructure/DependencyInjection.cs`) e ajustar serialização UTF-8/acentos.
- [ ] T1.4 Corrigir `ContentType` do CSV para `text/csv` e validar abertura no Windows.
- [ ] T1.5 Adicionar testes unitários de `JsonResultExporter` e do `ResultRowMapper` (inclusive `JobType` não suportado e resultado vazio).

**Verificação:** `dotnet test ArgosSharp.slnx` verde; JSON e CSV geram artefatos válidos via `IExportService`.

## T2 — Exporter XLSX (Pro)

- [ ] T2.1 Adicionar `PackageReference` `ClosedXML` ao `src/ArgosSharp.Infrastructure/ArgosSharp.Infrastructure.csproj` (versão compatível com net11.0).
- [ ] T2.2 Implementar `XlsxResultExporter : IResultExporter` usando `ResultRowMapper`: cabeçalho, primeira linha congelada, autofilter, colunas autoajustadas, `FileName = "export.xlsx"`, `ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"`, `Extension = ".xlsx"`.
- [ ] T2.3 Registrar `XlsxResultExporter` no DI.
- [ ] T2.4 Testar `NewsArticle`, `JobPosting`, resultado vazio, células com `=`/`<`/`&`, acentos e `JobType` não suportado.

**Verificação:** arquivo `.xlsx` abre no Excel/LibreOffice com cabeçalho e linhas corretas; testes verdes.

## T3 — Exporter SQL (Pro, dialeto SQLite)

- [ ] T3.1 Implementar `SqlResultExporter : IResultExporter`: `CREATE TABLE IF NOT EXISTS` + `INSERT INTO` por registro, escape de `'` → `''`, `NULL` para nulos, preservação de quebras de linha/unicode, `FileName = "export.sql"`, `ContentType = "application/sql"`, `Extension = ".sql"`.
- [ ] T3.2 Registrar `SqlResultExporter` no DI.
- [ ] T3.3 Testar escape (`O'Brien`, `\n`, `NULL`), resultado vazio (só DDL) e `JobType` não suportado; garantir que nada é executado contra o banco e que o script importa em SQLite.

**Verificação:** script gerado importa sem erro em SQLite; testes verdes.

## T4 — Snapshot interno + re-exportação sob demanda

- [ ] T4.1 Confirmar A1 (snapshot canônico vs. reconstrução do CSV) e A2 (duplicidade: sufixo vs. reutilizar artefato).
- [ ] T4.2 Criar `IExecutionResultSnapshotStore` (Application) e implementação em `Desktop`/`Infrastructure` gravando `%LocalAppData%\ArgosSharp\data\snapshots\{jobExecutionId}.json` no fim de `JobProcessorService.ProcessJobAsync`, **sem** registrar como `Artifact` e validando caminho via `LocalAppPaths`.
- [ ] T4.3 Expor `ReExportAsync(executionId, ExportFormat)` em `IDesktopFacade`/`DesktopFacade`: checar licença **antes** de gerar, carregar snapshot, chamar `IExportService` e salvar novo `Artifact` na execução.
- [ ] T4.4 Garantir que `Main.razor` lista o novo artefato e **Abrir arquivo**/**Abrir pasta** continuam funcionando.
- [ ] T4.5 Testes: snapshot gravado/carregado, ausência de snapshot, bloqueio sem licença, criação de artefato na re-exportação e isolamento de caminho.

**Verificação:** nenhuma alteração no schema SQLite do rc.2; execução concluída re-exporta sob demanda sem perder tipos/datas.

## T5 — Licença local Ed25519 (expiração + máquina)

- [ ] T5.1 Confirmar A3 (nº de máquinas por chave, política de troca de hardware) e A4 (duração padrão/ferramenta de emissão externa ao app).
- [ ] T5.2 Criar `ILicenseService` em `Application` (`GetStatus`, `IsProEnabled`, `Activate`, `Deactivate`) e implementação offline validando Ed25519 (chave pública embutida, **sem chave privada no repositório/app**).
- [ ] T5.3 Validar payload `{ Plan, IssuedAtUtc, ExpiresAtUtc, MachineId, Version }`: assinatura, `MachineId` e expiração; ausência/erro → `Free` sem exceção fatal.
- [ ] T5.4 Persistir `%LocalAppData%\ArgosSharp\data\license.key` via `ILocalAppPaths`; `Deactivate` apaga o arquivo local.
- [ ] T5.5 Registrar no `ConfigureDesktop()` e testar chave válida, adulterada, truncada, ausente, expirada e de outra máquina.

**Verificação:** app inicia normalmente sem chave; chave inválida/expirada/outra máquina nunca derruba o app nem marca execuções como `Failed`.

## T6 — UI, gating, i18n e documentação

- [ ] T6.1 Adicionar chaves PT/EN em `IDesktopLocalizer`/`DesktopLocalizer` (formatos, Pro bloqueado, ativação, expirada, máquina divergente) e testar paridade de idiomas.
- [ ] T6.2 Atualizar `Main.razor`: seletor de formato por execução concluída (com formatos Pro bloqueados sem licença) e painel simples de ativação/status/desativação de licença.
- [ ] T6.3 Atualizar `docs/index.md` (manual: formatos, plano Gratuito/Pro, como ativar e renovar chave local), `docs/CODE_INDEX.md`, `docs/CONTEXT.md` e `docs/roadmap/006...`.
- [ ] T6.4 Decidir e registrar `LICENSE` do repositório (sugestão MIT + `NOTICE`/`docs/licensing.md`, ou Elastic License 2.0) antes de distribuir chaves.
- [ ] T6.5 Rodar `dotnet build ArgosSharp.slnx`, `dotnet test ArgosSharp.slnx` e smoke manual no Desktop (com e sem chave, chave expirada e máquina divergente).

**Verificação:** critérios de [`acceptance.md`](acceptance.md) atendidos; sem regressão no fluxo CSV.

## T7 — Backlog planejado (sem código na 006)

- [ ] T7.1 NDJSON (`.ndjson`) — reutiliza serialização JSON, uma linha por registro; sem dependência nova.
- [ ] T7.2 XML (`.xml`) — `System.Xml.Linq` (built-in), mapeamento por `ResultRowMapper`.
- [ ] T7.3 YAML (`.yaml`) — exige autorizar `YamlDotNet` quando implementado.
- [ ] T7.4 Parquet (`.parquet`) — exige autorizar `Parquet.Net` e definir schema por `JobType`.

> Todos plugáveis via `IResultExporter.CanHandle` sem alterar contratos existentes; **não implementar nesta entrega**.
