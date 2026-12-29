# Plano técnico 006 — Exportações extras + licença local

## Status

- **Estado:** plano revisado com todas as decisões de arquitetura fechadas; pronto para implementação mediante confirmação final do dev.
- **Data:** 2026-12-28 (revisado após decisões do dev no mesmo dia).
- **Base:** [`spec.md`](spec.md) e [`docs/roadmap/006-export-and-license.md`](../../roadmap/006-export-and-license.md).

## Estado atual verificado (FATO)

- `src/ArgosSharp.Domain/Enums/ExportFormat.cs`: `JSON`, `CSV`, `EXCEL`.
- `src/ArgosSharp.Application/Interfaces/ResultExporters/IResultExporter.cs`: `CanHandle(ExportFormat)` e `Task<ResultExport> Export(JobExecutionResult)`.
- `src/ArgosSharp.Application/Services/ExporterService/ExportService.cs`: seleciona o primeiro exporter por `CanHandle` e lança `NotSupportedException` se ausente.
- `src/ArgosSharp.Infrastructure/ResultExporters/`: `CSVResultExporter` (registrado em `AddLocalInfrastructure()` e `AddInfrastructure()`) e `JsonResultExporter` (**não registrado**).
- `CSVResultExporter.ToRows` converte `NewsArticle`/`JobPosting` em `IEnumerable<Dictionary<string, object?>>` para atender ao CsvHelper 34 sem anotações no Domain: colunas `Title,DateTime,Year,Link,Abstract,Source` (`NewsArticle`) e `Title,Link,Description,Source` (`JobPosting`).
- `src/ArgosSharp.Application/Services/JobProcessor/JobProcessorService.cs:31` fixa `ExportFormat.CSV` e **não persiste** `JobExecutionResult` — apenas o artefato CSV via `IArtifactsService`.
- `IArtifactRepository.GetByJobExecutionIdAsync(int jobExecId)` já permite localizar artefatos existentes da execução; `ArtifactsService` grava via `IArtifactStorage` em `executions/{jobExecutionId}/{fileName}` e registra `Artifact` no SQLite; `StorageKey` é validado por `LocalAppPaths`.
- `src/ArgosSharp.Desktop/App.xaml.cs` / `Configuration/HostBuilderExtensions.cs`: `ConfigureDesktop()` registra `LocalBootstrapper` (`EnsureCreated()`), `LocalJobWorker`, `IDesktopFacade` e `IDesktopLocalizer`.
- `src/ArgosSharp.Desktop/Main.razor` não possui seletor de formato nem tela de licença; `DesktopLocalizer` mantém tabelas `pt-BR`/`en-US` em código e preferência em `data/ui-language.txt`.
- `%LocalAppData%\ArgosSharp\data\argos.db` é o SQLite local; não há migrations separadas.
- Não existe arquivo `LICENSE` nem `NOTICE` no repositório.

## Decisões confirmadas (DECISÃO dev, 2026-12-28)

1. **Planos:** `CSV` gratuito; `JSON`, `XLSX`, `SQL` exigem licença Pro.
2. **Formato SQL:** script `.sql` com `CREATE TABLE IF NOT EXISTS` + `INSERT`, **dialeto SQLite por padrão** (facilitar transposição para outros bancos), nunca executado pelo app.
3. **Dependência XLSX:** `ClosedXML` (MIT) autorizado, apenas em `ArgosSharp.Infrastructure`.
4. **Enum:** substituir `ExportFormat.EXCEL` por `XLSX` e adicionar `SQL`; NDJSON, XML, YAML e Parquet ficam **planejados**, sem implementação nem dependências novas agora.
5. **Ponto de escolha:** **re-exportação sob demanda** a partir do CSV de uma execução concluída; gating de licença no ponto de uso, para que usuário sem licença nunca tenha acesso a arquivos Pro.
6. **Fonte dos dados (A1):** **reconstruir os registros a partir do CSV**, sem snapshot interno nem nova escrita no fim do job. O custo é baixo porque os campos são majoritariamente strings (`NewsArticle` só tem `DateTime?` e `Year` tipados).
7. **Duplicidade (A2):** **reaproveitar artefato existente** quando já houver `export.{ext}` para a mesma execução e mesmo formato (sem `export-2.*`).
8. **Licença (A3/A4):** Ed25519 offline, **validade de 30 dias**, **1 máquina por chave** (`MachineId`); sem login/servidor/telemetria; troca de hardware/formatação exige reemissão manual; número de máquinas pode ser reaberto com feedback de usuários.
9. **Licença do repositório (A5):** **Elastic License 2.0 (`Elastic-2.0`) + `NOTICE`** (FATO: licença *source-available*, não aprovada pela OSI; preserva uso/modificação/redistribuição do código e proíbe oferecer como serviço gerenciado, circunventar o mecanismo de chave ou remover/obscurecer avisos).
10. **Escopo:** agendamento de jobs / `hostAgent` / `NextRunUtc` **fora desta feature**, adiado.

## Decisões de arquitetura detalhadas

- **A1 — Reconstrução do CSV (DECISÃO dev):**
  - Novo `CsvExecutionResultReader` (Infrastructure) lê `export.csv` da execução via `CsvHelper` (`CsvReader` para `Dictionary<string,string>` ou record dinâmico) e identifica o `JobType` pelo conjunto de colunas do cabeçalho.
  - Converte `DateTime` (`DateTime.TryParse` com `CultureInfo.InvariantCulture`, aceitando o formato gravado) e `Year` (`int.TryParse`); demais colunas seguem como `string`. Campos vazios preservam o comportamento atual (`DateTime?` nulo, `Abstract` vazio).
  - Se o CSV estiver ausente/ilegível ou o cabeçalho não corresponder a `NewsArticle`/`JobPosting`, falha explícita com mensagem localizada — sem gerar artefato inválido.
  - **Benefício:** `JobProcessorService` permanece praticamente inalterado; **nenhuma alteração no `Job` nem no schema SQLite**, compatível com bancos do `0.1.0-rc.2`.
- **A2 — Reaproveitamento de artefato (DECISÃO dev):**
  - `DesktopFacade.ReExportAsync(executionId, format)` consulta `IArtifactRepository.GetByJobExecutionIdAsync(executionId)`; se existir `Artifact` com `FileName == "export.{ext}"` e o arquivo existir em disco, retorna o `ArtifactView` correspondente sem gerar novo arquivo nem novo registro.
  - Caso contrário: checa licença → lê CSV → monta `JobExecutionResult` → `IExportService.ExportAsync` → `IArtifactsService.CreateAsync` → retorna novo `ArtifactView`.
- **A3 — Identificador da máquina (DECISÃO dev: 1 máquina por chave):**
  - `MachineId` = hash SHA-256 (truncado, ex.: 16 hex uppercase agrupados) de `MachineGuid` em `HKLM\SOFTWARE\Microsoft\Cryptography`, com fallback estável (volume serial do `C:` + `Environment.MachineName`) se o registro não estiver acessível.
  - A UI exibe o `MachineId` e oferece **Copiar código da máquina** para o usuário enviar ao dev na emissão/renovação.
  - Reavaliar N máquinas por chave apenas se houver feedback de usuários.
- **A4 — Formato da chave e emissão externa (DECISÃO dev: 30 dias, fora do app):**
  - **Par de chaves Ed25519 único, gerado uma vez pelo dev:** `private.pem` fica **fora do repositório e do `Argos.exe`** (sugestão: `%USERPROFILE%\.argos-licensing\`, protegido por senha/DPAPI); `public.key` é embutida como constante no `Argos.exe` via compilação.
  - **Não há "cadastro" nem servidor de chaves válidas:** a validade é criptográfica. O app aceita qualquer chave cuja assinatura seja verificável pela chave pública embutida. Rotacionar/revogar chaves exige distribuir um novo `Argos.exe` (ou lista de revogação embutida em novo release).
  - **Payload assinado:** `{ "v": 1, "plan": "Pro", "machineId": "...", "issuedAtUtc": "...", "expiresAtUtc": "..." }` com `expiresAtUtc = issuedAtUtc + 30 dias`.
  - **Formato da chave entregue:** `ARGOS-LICENSE-1.<base64url(payload)>.<base64url(assinatura Ed25519)>`, gravada pelo app em `%LocalAppData%\ArgosSharp\data\license.key` (ou colada na tela de ativação).
  - **Ferramenta de emissão (fora do `Argos.exe`):** pequeno console (ex.: `tools/Argos.LicenseIssuer/` no repositório **sem a chave privada**, lendo `--private-key <caminho>` do PC do dev) ou script local fora do repo. Entrada: `MachineId` do cliente e dias (`30` padrão); saída: texto da chave para envio manual. **A confirmar:** console versionado no repo (código do emissor é livre, sem segredo) vs. script totalmente fora do repo.
  - **Fluxo de emissão/renovação:** cliente copia `MachineId` no Desktop → envia ao dev → dev emite chave de 30 dias → cliente cola na tela de ativação → a cada renovação, nova chave substitui a anterior.
  - **Ordem de validação no app:** formato → assinatura Ed25519 com a pública embutida → `machineId` igual ao atual → `expiresAtUtc > DateTime.UtcNow` → `plan == "Pro"`. Qualquer falha → modo Gratuito com motivo específico.
  - **Limitações conhecidas:** relógio do sistema alterado pode estender a validade offline (mitigação futura opcional: registrar último timestamp visto para detectar rollback); revogação imediata não é possível sem novo release; patch do binário é possível (ELv2 proíbe contratualmente).
- **A5 — `LICENSE` + `NOTICE` (DECISÃO dev):**
  - `LICENSE` na raiz com o texto integral da **Elastic License 2.0** (SPDX `Elastic-2.0`, com linha de copyright do licensor ArgosSharp/dev).
  - `NOTICE` na raiz com: copyright, declaração de que a licença é *source-available* (não OSI), que **recursos Pro exigem chave emitida pelo dev**, ausência de SLA e atribuições das dependências de terceiros (CsvHelper, ClosedXML etc.).
  - Também incluir `LICENSE` e `NOTICE` no pacote/ZIP distribuído para cumprir a cláusula *Notices* da ELv2 (quem recebe qualquer parte do software recebe os termos).

## Componentes afetados e contratos

| Camada | Arquivo / contrato | Mudança |
|---|---|---|
| Domain | `Enums/ExportFormat.cs` | Substituir `EXCEL` por `XLSX`; adicionar `SQL`. NDJSON/XML/YAML/Parquet **não entram agora** (podem ser adicionados depois sem breaking change). |
| Application | `Interfaces/ResultExporters/IResultExporter.cs` | Manter assinatura; novos formatos registrados via DI. |
| Application | `Services/ExporterService/IExportService.cs` | Manter `ExportAsync(JobExecutionResult, ExportFormat)`; gating **antes** da chamada, não dentro dos exporters. |
| Application | `Services/JobProcessor/JobProcessorService.cs` | **Inalterado** quanto ao formato (`CSV`) e à persistência (sem snapshot). |
| Application | `Interfaces/License/ILicenseService` (**novo**) | `LicenseStatus GetStatus()`, `bool IsProEnabled()`, `bool Activate(string key)`, `void Deactivate()`, `string GetMachineId()`. |
| Application | `Interfaces/ExecutionResults/IExecutionResultReader` (**novo**) | `Task<JobExecutionResult> ReadAsync(Stream csv, CancellationToken)`, reconstrói `NewsArticle`/`JobPosting` a partir do CSV. |
| Infrastructure | `ResultExporters/ResultRowMapper.cs` (**novo**) | Mapeamento único `NewsArticle`/`JobPosting` → colunas nomeadas (CSV, XLSX, SQL). |
| Infrastructure | `ExecutionResults/CsvExecutionResultReader.cs` (**novo**) | Leitura do CSV + reconstrução tipada, usando as mesmas colunas de `ResultRowMapper`. |
| Infrastructure | `ResultExporters/JsonResultExporter.cs` | Registrar no DI; UTF-8 com `UnsafeRelaxedJsonEscaping` para acentos legíveis. |
| Infrastructure | `ResultExporters/XlsxResultExporter.cs` (**novo**) | ClosedXML: cabeçalho, congelar primeira linha, autofilter, colunas ajustadas, `.xlsx` / `application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`. |
| Infrastructure | `ResultExporters/SqlResultExporter.cs` (**novo**) | Dialeto SQLite: `CREATE TABLE IF NOT EXISTS` + `INSERT INTO`, `'` → `''`, `NULL`, unicode, `.sql` / `application/sql`. |
| Infrastructure | `DependencyInjection.cs` | Registrar todos os `IResultExporter`, `ILicenseService`, `IExecutionResultReader` em `AddLocalInfrastructure()` (e `AddInfrastructure()` onde aplicável). |
| Desktop | `Configuration/HostBuilderExtensions.cs` | Registrar `ILicenseService` no composition root local. |
| Desktop | `Shared/IDesktopFacade.cs`, `Services/DesktopFacade.cs` | Expor `GetExportFormatsAsync`, `ReExportAsync(executionId, format)` (reaproveita artefato + gating), `GetLicenseStatusAsync`, `ActivateLicenseAsync`, `DeactivateLicenseAsync`, `GetMachineIdAsync`. |
| Desktop | `Shared/IDesktopLocalizer.cs`, `Services/DesktopLocalizer.cs` | Novas chaves PT/EN (formatos, Pro bloqueado, ativação, expirada, máquina divergente, código da máquina). |
| Desktop | `Main.razor` | Seletor de formato por execução concluída + painel de ativação/status/desativação da licença com `MachineId` copiável. |
| Repo | `LICENSE`, `NOTICE`, `tools/` (decisão A4) | ELv2 + NOTICE; emissor externo ao app. |
| Docs | `docs/index.md`, `docs/CODE_INDEX.md`, `docs/CONTEXT.md`, `docs/roadmap/006...` | Manual, índice técnico e registro de decisões. |

### Persistência e artefatos

- **Banco SQLite (`Job`, `Artifact`):** **sem alteração de schema** nesta feature — compatível com bancos criados pelo `0.1.0-rc.2`.
- **Fonte da re-exportação:** `export.csv` já gravado na execução (via `IArtifactStorage`, lido por `LocalAppPaths`), sem arquivos paralelos nem snapshots.
- **Licença:** `%LocalAppData%\ArgosSharp\data\license.key` (texto assinado, sem segredo no app), lido em memória por `ILicenseService` Singleton; falha de leitura → `Free`.
- **Artefatos exportáveis:** continuam em `%LocalAppData%\ArgosSharp\artifacts\executions\{id}\`, com `FileName` (`export.csv`, `export.json`, `export.xlsx`, `export.sql`), registrados em `Artifact` e abertos por `LocalAppPaths.ResolveArtifactPath`.

### Integrações

- **ClosedXML:** única dependência NuGet nova, apenas em `ArgosSharp.Infrastructure`; sem rede em runtime.
- **Nenhuma integração externa de licença:** sem API, webhook, servidor ou telemetria.
- **`System.Security.Cryptography` (Ed25519):** disponível no .NET moderno (`Ed25519.Verify` / `Ed25519.Create`), sem pacote novo.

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
  - `CsvExecutionResultReader`: CSV com aspas/vírgulas/quebras de linha, `DateTime` e `Year`, `Abstract` vazio, CSV só com cabeçalho (resultado vazio), cabeçalho desconhecido → `NotSupportedException`.
  - `JsonResultExporter`: UTF-8, acentos, `NewsArticle`/`JobPosting`, vazio, tipo não suportado.
  - `XlsxResultExporter`: cabeçalho, linhas, vazio (cabeçalho presente), células com `=`/`<`/`&`, acentos, tipo não suportado.
  - `SqlResultExporter`: DDL + `INSERT`, escape de `'` (`O'Brien`), quebras de linha, `NULL`, unicode, vazio (só DDL), tipo não suportado, **nenhuma execução de SQL**.
  - `LicenseService`: Ed25519 válida, assinatura adulterada, payload truncado, ausente, **expirada (>30 dias)**, **`MachineId` divergente**, desativação. Chave de teste gerada em memória no setup (não comitar chave privada de produção).
- **Desktop.UnitTests:** gating (sem licença → só CSV; com licença Pro → JSON/XLSX/SQL), expiração/máquina divergente → Free, reaproveitamento de artefato existente (sem duplicidade), criação de artefato na primeira re-exportação, paridade de chaves i18n PT/EN.
- **Application.UnitTests:** `ExportService` delega ao exporter correto e lança `NotSupportedException` para formato sem exporter; `JobProcessorService` sem regressão.
- **Sem testes dependentes de portais reais** (decisão herdada de 005); verificação de feature por unit-tests + smoke local.

## Riscos e mitigação

| Risco | Impacto | Mitigação |
|---|---|---|
| `ClosedXML` aumenta tamanho do ZIP self-contained | Médio | Dependência única e MIT; medir tamanho do release; isolar em `Infrastructure`. |
| Reconstrução do CSV perde tipagem de `DateTime`/`Year` em casos ambíguos | Baixo | Formato gravado por `CsvHelper` com cultura invariante; testes de round-trip; falha explícita se parsing inválido. |
| `ContentType = "csv"` atual é não padrão | Baixo | Corrigir para `text/csv`, mantendo `.csv`; validar abertura no Windows e round-trip do reader. |
| Script SQL gerado com valores não escapados | Médio | Testes de escape (`'`, `\n`, `NULL`) e RN-05 (nunca executar). |
| Chave privada de emissão vazar | **Alto** | Nunca commitar nem embutir no app; guardar fora do repositório; procedimento de rotação da chave pública com novo release. |
| Chave local adulterada por engenharia reversa | Baixo (esperado) | Ed25519 + chave pública embutida impede fraude casual; ELv2 proíbe circunventar o mecanismo de chave; sem promessa de segurança corporativa. |
| Relógio do sistema alterado para burlar expiração de 30 dias | Baixo | Validação offline não consegue impedir 100%; aceitar como limitação documentada; mitigação futura opcional (detecção de rollback). |
| Troca de máquina/formatação invalida licença (1 máquina) | Médio | Reemissão manual mediante solicitação; questão reaberta com feedback de usuários. |
| ELv2 não é OSI open-source | Baixo/Médio | Decisão registrada; `NOTICE` deixa explícito o modelo *source-available*; reavaliar se o projeto passar a exigir licença OSI. |
| Novos textos sem tradução EN | Baixo | Teste de paridade de chaves `pt-BR`/`en-US` em `DesktopLocalizerTests`. |

## Etapas sugeridas (ordem)

1. Contrato de exportação + `ResultRowMapper` + `CsvExecutionResultReader` + registro de `JsonResultExporter`.
2. `XlsxResultExporter` (ClosedXML) e `SqlResultExporter` (SQLite) + testes por formato.
3. `ILicenseService` Ed25519 (30 dias + `MachineId` + `GetMachineId`) + `LICENSE`/`NOTICE` + emissor externo documentado + testes.
4. `ReExportAsync` na facade (gating + reaproveitamento de artefato) + seletor/painel de licença no Desktop + i18n.
5. Documentação, validação completa (build/test/smoke) e preparação de release.

## ADRs / decisões pendentes

- A4 (formato de entrega do emissor: console versionado em `tools/` sem a chave privada vs. script fora do repo; local de guarda da privada) e A5 (verificação final do texto de copyright do `LICENSE`/`NOTICE` antes do commit).
