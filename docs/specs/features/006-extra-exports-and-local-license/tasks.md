# Tasks 006 — Exportações extras + licença local

> Tarefas pequenas e verificáveis para o **dev** (implementação e testes). Base: [`spec.md`](spec.md) e [`plan.md`](plan.md).
> Critérios de verificação em [`acceptance.md`](acceptance.md).

## T1 — Contrato e exporters existentes

- [ ] T1.1 Decidir D2 (`XLSX`/`SQL` vs. legado `EXCEL`) e atualizar `src/ArgosSharp.Domain/Enums/ExportFormat.cs`.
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

## T3 — Exporter SQL (Pro)

- [ ] T3.1 Confirmar D3 (dialeto SQLite por padrão; PostgreSQL opcional).
- [ ] T3.2 Implementar `SqlResultExporter : IResultExporter`: `CREATE TABLE IF NOT EXISTS` + `INSERT INTO` por registro, escape de `'` → `''`, `NULL` para nulos, preservação de quebras de linha/unicode, `FileName = "export.sql"`, `ContentType = "application/sql"`, `Extension = ".sql"`.
- [ ] T3.3 Registrar `SqlResultExporter` no DI.
- [ ] T3.4 Testar escape (`O'Brien`, ``, `\n`), resultado vazio (só DDL) e `JobType` não suportado; garantir que nada é executado contra o banco.

**Verificação:** script gerado importa sem erro em SQLite; testes verdes.

## T4 — Licença local offline

- [ ] T4.1 Confirmar D4/D5 (algoritmo de assinatura, validade, vínculo à máquina) e política do arquivo `LICENSE` do repositório.
- [ ] T4.2 Criar contrato `ILicenseService` em `Application` (`GetStatus`, `IsProEnabled`, `Activate`, `Deactivate`) e implementação offline em `Infrastructure`/`Desktop` lendo `%LocalAppData%\ArgosSharp\data\license.key` via `ILocalAppPaths`.
- [ ] T4.3 Validar assinatura, integridade e expiração opcional; ausência/erro → `Free` sem exceção fatal.
- [ ] T4.4 Registrar no `ConfigureDesktop()` e adicionar testes de chave válida, adulterada, truncada, ausente e expirada.

**Verificação:** app inicia normalmente sem chave; chave inválida nunca derruba o app nem marca execuções como `Failed`.

## T5 — Gating, seletor de formato e persistência

- [ ] T5.1 Decidir D1 (formato persistido no `Job` vs. alternativa) e política de migração/compatibilidade com bancos do rc.2.
- [ ] T5.2 Persistir `ExportFormat` do job (padrão `CSV`) e atualizar `JobProcessorService.cs:31` para usar o formato do job.
- [ ] T5.3 Expor em `IDesktopFacade` / `DesktopFacade`: formatos permitidos pelo plano, formato atual do job, ativação/status da licença; bloquear formato Pro sem licença com mensagem localizada.
- [ ] T5.4 Adicionar chaves PT/EN em `IDesktopLocalizer`/`DesktopLocalizer` (seletor, Pro bloqueado, ativação, status) e testar paridade de idiomas.
- [ ] T5.5 Atualizar `Main.razor`: seletor de formato no fluxo de job/execução e painel simples de ativação/consulta de licença.

**Verificação:** sem licença só CSV é selecionável; com licença Pro, JSON/XLSX/SQL são selecionados e o artefato correspondente aparece em **Artefatos** e abre por **Abrir arquivo**.

## T6 — Documentação e entrega

- [ ] T6.1 Atualizar `docs/index.md` (manual: formatos, plano Gratuito/Pro, como ativar chave local).
- [ ] T6.2 Atualizar `docs/CODE_INDEX.md` e `docs/CONTEXT.md` com os novos componentes e decisões verificadas.
- [ ] T6.3 Atualizar `docs/roadmap/README.md` e `docs/roadmap/006-export-and-license.md` para refletir o escopo reduzido (sem agendamento) e os formatos decididos.
- [ ] T6.4 Rodar `dotnet build ArgosSharp.slnx`, `dotnet test ArgosSharp.slnx` e smoke manual no Desktop (com e sem chave) antes de commits/release.
