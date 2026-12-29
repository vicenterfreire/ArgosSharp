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

- **RF-02.1:** ao concluir um job, o aplicativo continua gerando **CSV** e guardando, por execução, um **snapshot interno dos dados originais tipados** (não listado como artefato exportável na UI), para que re-exports futuros sejam fiéis — sem reparsear CSV e sem perder tipos/datas.
- **RF-02.2:** o usuário seleciona uma execução concluída e escolhe o formato desejado; o artefato gerado é registrado como novo `Artifact` daquela execução e aparece em **Artefatos**, abrível por **Abrir arquivo** e **Abrir pasta**.
- **RF-02.3:** a verificação da licença acontece **no momento da re-exportação (ponto de uso)**: sem licença Pro válida, JSON/XLSX/SQL não podem ser gerados nem aparecem como opções disponíveis; nenhum arquivo Pro é criado.
- **RF-02.4:** se já existe artefato no formato pedido, o aplicativo pode reutilizá-lo ou gerar nova versão sem duplicidade silenciosa (comportamento a definir no plan).
- **RF-02.5:** todos os textos novos da UI (rótulos, mensagens de bloqueio, ativação, expiração) devem seguir `pt-BR` / `en-US` conforme feature 004.

### RF-03 — Licença local

- **RF-03.1:** ativação por **arquivo/chave local**, validada **offline**; sem login, servidor de licenças, conta ou telemetria (**DECISÃO (dev)** em `docs/roadmap/README.md`).
- **RF-03.2:** a chave deve ser assinada com **Ed25519** (chave pública embutida no app; chave privada mantida fora do repositório/binário pelo dev), contendo plano, emissão, **expiração** (`ExpiresAtUtc`) e **`MachineId` vinculado à máquina**. **DECISÃO (dev, 2026-12-28):** com expiração, para renda recorrente, e vinculada à máquina para reduzir compartilhamento.
- **RF-03.3:** o Desktop deve oferecer uma tela simples para informar/colar a chave, exibir plano ativo, máquina vinculada e data de expiração, além de permitir desativar (apaga a chave local).
- **RF-03.4:** ausência de chave, arquivo ilegível, assinatura inválida, chave **expirada** ou **`MachineId` divergente** deve manter o aplicativo **100% funcional no modo Gratuito** (CSV + todas as sources + jobs + histórico + dashboard de saúde 005), exibindo o motivo específico quando o usuário tentar usar um recurso Pro.
- **RF-03.5:** o estado da licença deve sobreviver ao reinício do aplicativo, usando `%LocalAppData%\ArgosSharp\data\license.key`.
- **RF-03.6:** o aplicativo não deve conter gerador de chaves nem chave privada; a emissão das chaves Pro é externa (feita pelo dev).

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
6. **RN-06:** o snapshot interno usado para re-exportação não é exposto como artefato exportável nem pode ser usado para burlar o gating de formatos Pro.

## Escopo

### Dentro do escopo

- Registro/exposição do exporter JSON e implementação dos exporters XLSX (ClosedXML) e SQL (script SQLite).
- Snapshot interno por execução + re-exportação sob demanda no Desktop, com gating no ponto de uso.
- Mecanismo de licença local offline Ed25519 com expiração e vínculo à máquina, tela de ativação e fallback gracioso.
- Testes unitários e documentação de usuário/índice de código.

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

- **DECISÃO (dev, 2026-12-28):** re-exportação sob demanda; substituir `EXCEL` por `XLSX`; `.sql` INSERT em dialeto SQLite; `ClosedXML` autorizado; CSV grátis / JSON+XLSX+SQL Pro; Ed25519 com expiração e vínculo à máquina; agendamento adiado; NDJSON/XML/YAML/Parquet planejados.
- **DESCONHECIDO:** detalhes da licença (quantas máquinas por chave, política em troca de hardware/formatação) e mecanismo de emissão da chave pelo dev (ferramenta local própria fora do app).
- **DESCONHECIDO:** arquivo `LICENSE` do repositório (hoje inexistente) — sugestão do agente: **MIT + `docs/licensing.md`/`NOTICE`** deixando claro que chaves Pro são emitidas pelo dev; alternativa **Elastic License 2.0** se quiser coibir revenda/hospedagem por terceiros. Aguardando decisão do dev.
