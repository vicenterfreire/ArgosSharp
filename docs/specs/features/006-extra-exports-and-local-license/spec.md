# Spec 006 — Exportações extras + licença local

## Status

- **Estado:** especificação aprovada para planejamento; implementação ainda não iniciada.
- **Data:** 2026-12-28 (revisada após decisões do dev no mesmo dia).
- **Origem:** **DECISÃO (dev, 2026-12-28)** — depois de 005 (saúde dos scrapers), focar no que é licenciável: formatos extras de exportação e licença local. Agendamento de jobs fica para uma iniciativa posterior.
- **Relação:** roadmap [`006-export-and-license.md`](../../roadmap/006-export-and-license.md); herda as decisões de produto de [`roadmap/README.md`](../../roadmap/README.md).

## Problema e objetivo

Hoje o Desktop gera **apenas CSV** por execução (`JobProcessorService` chama `ExportAsync(result, ExportFormat.CSV)`), mesmo existindo `ExportFormat.JSON` e `JsonResultExporter` no código sem registro no DI. Quem quer levar os dados coletados para planilhas ou bancos precisa converter manualmente.

**Objetivo:** oferecer formatos extras de exportação (JSON, XLSX e SQL) como recurso licenciável, com ativação **local**, offline e sem login, preservando o funcionamento completo do aplicativo no modo gratuito.

## Atores

- **Usuário final (dev ou terceiro):** cria/executa jobs no Desktop local, re-exporta execuções concluídas no formato desejado e, se desejar, ativa a licença Pro com uma chave local.
- **Aplicativo Desktop (`Argos.exe`):** valida a licença localmente, aplica a regra de acesso aos formatos e grava o artefato no armazenamento local.

## Requisitos funcionais

### RF-01 — Formatos de exportação

| Formato | Extensão | Plano na 006 | Conteúdo esperado |
|---|---|---|---|
| CSV | `.csv` | **Gratuito** | Comportamento atual inalterado (`NewsArticle` e `JobPosting`), sempre gerado ao concluir uma execução. |
| JSON | `.json` | **Pro** | Representação JSON UTF-8 dos dados da execução, válida e legível por qualquer parser. |
| XLSX | `.xlsx` | **Pro** | Planilha Excel com cabeçalho e uma linha por registro (`NewsArticle` e `JobPosting`). |
| SQL | `.sql` | **Pro** | Script de texto com `CREATE TABLE` e `INSERT` dos registros, pronto para importação; **nunca executado** pelo aplicativo. |
| NDJSON, XML, YAML, Parquet | `.ndjson`, `.xml`, `.yaml`, `.parquet` | **Planejado (fora da implementação da 006)** | Extensões previstas no contrato `IResultExporter`, sem código nesta entrega. |

**DECISÕES (dev, 2026-12-28):**
- *"Só CSV grátis; JSON + XLSX + SQL Pro"*.
- `SQL` = **script `.sql` INSERT** (`CREATE TABLE` + `INSERT`), não banco `.sqlite`/`.db` nem `COPY` PostgreSQL; **dialeto SQLite por padrão**, para facilitar transposição para outros bancos.
- **ClosedXML autorizado** para XLSX (única dependência NuGet nova da 006).
- NDJSON, XML, YAML e Parquet ficam **planejados** para iteração futura, sem implementação nem dependências novas agora.

- **RF-01.1:** todos os formatos implementados devem suportar `NewsArticle` e `JobPosting`; para `JobType` sem mapeamento, falhar com erro explícito em vez de produzir arquivo vazio ou inválido.
- **RF-01.2:** valores com aspas simples, quebras de linha, vírgulas, acentos e unicode devem ser preservados/escapeados corretamente em cada formato.
- **RF-01.3:** resultado vazio (zero notícias/vagas) produz artefato válido no formato escolhido (cabeçalho/DDL presente, sem linhas de dados), não erro.
- **RF-01.4:** o aplicativo nunca executa o script SQL gerado.

### RF-02 — Re-exportação sob demanda no Desktop

**DECISÃO (dev, 2026-12-28):** re-exportar sob demanda a partir de uma execução concluída, em vez de fixar o formato no `Job` antes da execução.

- **RF-02.1:** ao concluir um job, o aplicativo continua gerando **CSV** (inalterado); a re-exportação **reconstrói os registros a partir do próprio CSV** da execução, sem snapshot paralelo nem alteração de schema. Como os campos são majoritariamente texto (apenas `DateTime` e `Year` são tipados em `NewsArticle`), a reconstrução é de baixo custo. **DECISÃO (dev, 2026-12-28).**
- **RF-02.2:** o usuário seleciona uma execução concluída e escolhe o formato desejado; o artefato gerado é registrado como novo `Artifact` daquela execução e aparece em **Artefatos**, abrível por **Abrir arquivo** e **Abrir pasta**.
- **RF-02.3:** a verificação da licença acontece **no momento da re-exportação (ponto de uso)**: sem licença Pro válida, JSON/XLSX/SQL não podem ser gerados nem aparecem como opções disponíveis; nenhum arquivo Pro é criado.
- **RF-02.4:** se já existe artefato para **a mesma execução e o mesmo formato**, o aplicativo **reaproveita o arquivo existente** (sem criar `export-2.*` nem duplicar registro). **DECISÃO (dev, 2026-12-28).**
- **RF-02.5:** todos os textos novos da UI (rótulos, mensagens de bloqueio, ativação, expiração, código da máquina) devem seguir `pt-BR` / `en-US` conforme feature 004.

### RF-03 — Licença local

- **RF-03.1:** ativação por **arquivo/chave local**, validada **offline**; sem login, servidor de licenças, conta ou telemetria (**DECISÃO (dev)** em `docs/roadmap/README.md`).
- **RF-03.2:** a chave deve ser assinada com **Ed25519** (chave pública embutida no app; chave privada mantida fora do repositório/binário pelo dev), contendo plano, emissão, **expiração de 30 dias** (`ExpiresAtUtc`) e **`MachineId` vinculado a 1 máquina**. **DECISÕES (dev, 2026-12-28):** validade mensal de 30 dias para renda recorrente; 1 máquina por chave para reduzir compartilhamento (reabertura mediante feedback de usuários); troca de PC/formatação exige reemissão manual.
- **RF-03.3:** o Desktop deve oferecer uma tela simples para informar/colar a chave, exibir plano ativo, **código da máquina** (`MachineId`, copiável para envio ao dev na emissão/renovação) e data de expiração, além de permitir desativar (apaga a chave local).
- **RF-03.4:** ausência de chave, arquivo ilegível, assinatura inválida, chave **expirada** ou **`MachineId` divergente** deve manter o aplicativo **100% funcional no modo Gratuito** (CSV + todas as sources + jobs + histórico + dashboard de saúde 005), exibindo o motivo específico quando o usuário tentar usar um recurso Pro.
- **RF-03.5:** o estado da licença deve sobreviver ao reinício do aplicativo, usando `%LocalAppData%\ArgosSharp\data\license.key`.
- **RF-03.6:** o aplicativo não deve conter gerador de chaves nem chave privada; a emissão das chaves Pro é feita **fora do app** por uma ferramenta local do dev (detalhada no `plan.md`), usando a chave privada guardada fora do repositório. Não há servidor nem "cadastro" de chaves: a validade decorre da assinatura Ed25519 conferida com a chave pública embutida no `Argos.exe`.

## Requisitos não funcionais

- **RNF-01:** nenhuma chamada de rede para validar licença; validação determinística e rápida (< 100 ms).
- **RNF-02:** nenhuma dependência de infraestrutura externa (Postgres, MinIO, `.env`) para o Desktop.
- **RNF-03:** separação de responsabilidades: formatação de arquivo em `Infrastructure`, decisão de plano/gating fora dos exporters, UI apenas consome a facade (`IDesktopFacade`).
- **RNF-04:** testes unitários cobrindo cada formato e a regra de licença, sem depender de portais externos (**DECISÃO (dev, 2026-12-28)**, herdada de 005).
- **RNF-05:** arquivos gerados devem ter `FileName`, `ContentType` e `Extension` coerentes com o formato, para abrir corretamente no Windows.

## Regras de negócio e invariantes

1. **RN-01:** `CSV` é sempre permitido, com ou sem licença.
2. **RN-02:** `JSON`, `XLSX` e `SQL` exigem licença Pro válida, não expirada e vinculada à máquina atual, **no momento da re-exportação**.
3. **RN-03:** licença inválida/expirada/máquina divergente **nunca** transforma uma execução em `Failed`, não remove artefatos já gerados e não bloqueia o core.
4. **RN-04:** todas as sources/regiões, a busca, o core multi-região, o histórico, o dashboard de saúde (005) e a exportação CSV permanecem livres em qualquer plano.
5. **RN-05:** o script SQL gerado é **dados**, não comando: o aplicativo não o executa, e valores de texto devem ser escapados contra quebra de sintaxe/injeção no script.
6. **RN-06:** o CSV gerado na execução é a única fonte de dados para re-exportação; nenhum arquivo paralelo/snapshot é gravado nem exposto ao usuário.

## Escopo

### Dentro do escopo

- Registro/exposição do exporter JSON e implementação dos exporters XLSX (ClosedXML) e SQL (script SQLite).
- Reconstrução dos registros a partir do CSV + re-exportação sob demanda no Desktop (reaproveitando artefato existente), com gating no ponto de uso.
- Mecanismo de licença local offline Ed25519 com expiração de 30 dias e vínculo a 1 máquina, tela de ativação, exibição do `MachineId` e fallback gracioso; emissor externo ao app documentado.
- `LICENSE` (Elastic License 2.0) + `NOTICE`, testes unitários e documentação de usuário/índice de código.

### Fora do escopo

- **Agendamento de jobs do usuário e `hostAgent` / `NextRunUtc`:** **DECISÃO (dev, 2026-12-28)** — adiado para iniciativa posterior; ver `006-export-and-license.md` para o registro histórico de análise.
- **Formatos NDJSON, XML, YAML e Parquet:** **DECISÃO (dev, 2026-12-28)** — deixados **planejados** no contrato `IResultExporter` para implementação futura, sem código/dependências nesta entrega.
- Login, cadastro, servidor de licenças, telemetria, SLA, datasets prontos ou "source packs" (**DECISÃO (dev)**).
- Cobrança por portal/source ou bloqueio do core multi-região (**DECISÃO (dev)**).

## Critérios de aceite (resumo)

Ver [`acceptance.md`](acceptance.md) para cenários Given/When/Then completos.

- Sem licença: CSV funciona; JSON/XLSX/SQL não podem ser gerados; sources, jobs, histórico e dashboard 005 continuam funcionando.
- Com licença Pro válida, não expirada e da máquina atual: JSON, XLSX e SQL geram artefatos válidos para `NewsArticle` e `JobPosting`, inclusive caracteres especiais e resultado vazio; artefatos abrem pelo fluxo existente.
- Chave inválida/ausente/corrompida/expirada/de outra máquina: modo Gratuito preservado, sem erro fatal e sem execução marcada como `Failed`.
- Todos os textos novos possuem versão `pt-BR` e `en-US`.

## Decisões e incertezas a registrar

- **DECISÃO (dev, 2026-12-28):** re-exportação sob demanda **reconstruindo do CSV**; **reaproveitar artefato** para mesma execução+formato; substituir `EXCEL` por `XLSX`; `.sql` INSERT em dialeto SQLite; `ClosedXML` autorizado; CSV grátis / JSON+XLSX+SQL Pro; **Ed25519 com validade de 30 dias e 1 máquina por chave**; **Elastic License 2.0 + `NOTICE`**; agendamento adiado; NDJSON/XML/YAML/Parquet planejados.
- **DECISÃO (dev, 2026-12-28):** número de máquinas por chave e política de troca de hardware podem ser reabertos mediante feedback de usuários; por enquanto 1 máquina e reemissão manual.
- **DESCONHECIDO / a confirmar:** forma de entrega da ferramenta de emissão (console local no repositório sem chave privada vs. script fora do repositório) e local de guarda da chave privada do dev.
- **FATO (verificação externa, 2026-12-28):** `Elastic-2.0` (SPDX) é uma licença *source-available*, **não aprovada pela OSI**; permite uso, cópia, modificação e redistribuição com 3 limitações (não oferecer como serviço gerenciado; não remover/circunventar o mecanismo de chave nem funcionalidades protegidas; preservar avisos e entregar cópia dos termos). `NOTICE` é complementar e compatível. Se "todas as sources sempre livres" for interpretado como **open-source OSI**, esta escolha diverge e deve ser reavaliada.
