# Spec 006 — Exportações extras + licença local

## Status

- **Estado:** especificação aprovada para planejamento; implementação ainda não iniciada.
- **Data:** 2026-12-28.
- **Origem:** **DECISÃO (dev, 2026-12-28)** — depois de 005 (saúde dos scrapers), focar no que é licenciável: formatos extras de exportação e licença local. Agendamento de jobs fica para uma iniciativa posterior.
- **Relação:** roadmap [`006-export-and-license.md`](../../roadmap/006-export-and-license.md); herda as decisões de produto de [`roadmap/README.md`](../../roadmap/README.md).

## Problema e objetivo

Hoje o Desktop gera **apenas CSV** por execução (`JobProcessorService` chama `ExportAsync(result, ExportFormat.CSV)`), mesmo existindo `ExportFormat.JSON` e `JsonResultExporter` no código sem registro no DI. Quem quer levar os dados coletados para planilhas ou bancos precisa converter manualmente.

**Objetivo:** oferecer formatos extras de exportação (JSON, XLSX e SQL) como recurso licenciável, com ativação **local**, offline e sem login, preservando o funcionamento completo do aplicativo no modo gratuito.

## Atores

- **Usuário final (dev ou terceiro):** cria/executa jobs no Desktop local, escolhe formato de exportação e, se desejar, ativa a licença Pro com uma chave local.
- **Aplicativo Desktop (`Argos.exe`):** valida a licença localmente, aplica a regra de acesso aos formatos e grava o artefato no armazenamento local.

## Requisitos funcionais

### RF-01 — Formatos de exportação

| Formato | Extensão | Plano | Conteúdo esperado |
|---|---|---|---|
| CSV | `.csv` | **Gratuito** | Comportamento atual inalterado (`NewsArticle` e `JobPosting`). |
| JSON | `.json` | **Pro** | Representação JSON UTF-8 dos dados da execução, válida e legível por any JSON parser. |
| XLSX | `.xlsx` | **Pro** | Planilha Excel com cabeçalho e uma linha por registro (`NewsArticle` e `JobPosting`). |
| SQL | `.sql` | **Pro** | Script de texto com `CREATE TABLE` e `INSERT` dos registros, pronto para importação; **nunca executado** pelo aplicativo. |

**DECISÃO (dev, 2026-12-28):** *"Só CSV grátis; JSON + XLSX + SQL Pro"*.

- **RF-01.1:** `SQL` é um **script `.sql` INSERT** (`CREATE TABLE` + `INSERT`), e não um arquivo `.sqlite`/`.db` nem `COPY` PostgreSQL. **DECISÃO (dev, 2026-12-28)**.
- **RF-01.2:** todos os formatos devem suportar `NewsArticle` e `JobPosting`; para `JobType` sem mapeamento, falhar com erro explícito em vez de produzir arquivo vazio ou inválido.
- **RF-01.3:** valores com aspas simples, quebras de linha, vírgulas, acentos e unicode devem ser preservados/escapeados corretamente em cada formato.
- **RF-01.4:** resultado vazio (zero notícias/vagas) produz artefato válido no formato escolhido (cabeçalho/estrutura presente, sem linhas de dados), não erro.

### RF-02 — Escolha do formato no Desktop

- **RF-02.1:** o usuário deve poder escolher o formato de exportação na interface do Desktop entre os formatos disponíveis para o plano ativo.
- **RF-02.2:** o formato escolhido deve ser aplicado à geração do artefato da execução e o artefato deve continuar abrível pelo fluxo existente (**Abrir arquivo** / **Abrir pasta**).
- **RF-02.3:** formatos Pro indisponíveis sem licença devem ser exibidos como bloqueados (ou ausentes) com mensagem clara, sem esconder sources, jobs ou histórico.
- **RF-02.4:** todos os textos novos da UI (rótulos, mensagens de bloqueio, ativação) devem seguir `pt-BR` / `en-US` conforme feature 004.

### RF-03 — Licença local

- **RF-03.1:** ativação por **arquivo/chave local**, validada **offline**; sem login, servidor de licenças, conta ou telemetria (**DECISÃO (dev)** em `docs/roadmap/README.md`).
- **RF-03.2:** o Desktop deve oferecer uma tela simples para informar/colar a chave, exibir o plano ativo e permitir visualizar o status da licença.
- **RF-03.3:** ausência de chave, arquivo ilegível ou chave inválida/adulterada deve manter o aplicativo **100% funcional no modo Gratuito** (CSV + todas as sources + jobs + histórico + dashboard de saúde 005), exibindo apenas o motivo da não ativação quando o usuário tentar usar um recurso Pro.
- **RF-03.4:** a verificação do direito ao formato Pro ocorre **no ponto de uso** (seleção/geração do artefato), não bloqueando o core nem a inicialização.
- **RF-03.5:** o estado da licença deve sobreviver ao reinício do aplicativo, usando o armazenamento local já existente sob `%LocalAppData%\ArgosSharp\data\`.

## Requisitos não funcionais

- **RNF-01:** nenhuma chamada de rede para validar licença; validação determinística e rápida (< 100 ms).
- **RNF-02:** nenhuma dependência de infraestrutura externa (Postgres, MinIO, `.env`) para o Desktop, conforme comportamento atual.
- **RNF-03:** separação de responsabilidades: formatação de arquivo em `Infrastructure`, decisão de plano/gating fora dos exporters, UI apenas consome a facade (`IDesktopFacade`).
- **RNF-04:** testes unitários cobrindo cada formato e a regra de licença, sem depender de portais externos (**DECISÃO (dev, 2026-12-28)**, herdada de 005).
- **RNF-05:** arquivos gerados devem ter `FileName`, `ContentType` e `Extension` coerentes com o formato, para abrir corretamente no Windows.

## Regras de negócio e invariantes

1. **RN-01:** `CSV` é sempre permitido, com ou sem licença.
2. **RN-02:** `JSON`, `XLSX` e `SQL` exigem licença Pro válida.
3. **RN-03:** uma licença inválida **nunca** transforma uma execução em `Failed` nem remove artefatos já gerados; apenas impede a escolha/geração de formato Pro.
4. **RN-04:** todas as sources/regiões, a busca, o core multi-região, o histórico, o dashboard de saúde (005) e a exportação CSV permanecem livres em qualquer plano.
5. **RN-05:** o script SQL gerado é **dados**, não comando: o aplicativo não o executa, e valores de texto devem ser escapeados contra quebra de sintaxe/injeção no script.

## Escopo

### Dentro do escopo

- Registro/exposição do exporter JSON e implementação dos exporters XLSX (ClosedXML) e SQL (script `.sql`).
- Escolha de formato no Desktop e geração/abertura do artefato correspondente.
- Mecanismo de licença local offline, tela de ativação e gating dos formatos Pro.
- Testes unitários e documentação de usuário/índice de código.

### Fora do escopo

- **Agendamento de jobs do usuário e `hostAgent` / `NextRunUtc`:** **DECISÃO (dev, 2026-12-28)** — adiado para iniciativa posterior; ver `006-export-and-license.md` para o registro histórico de análise.
- Login, cadastro, servidor de licenças, telemetria, SLA, datasets prontos ou "source packs" (**DECISÃO (dev)**).
- Cobrança por portal/source ou bloqueio do core multi-região (**DECISÃO (dev)**).
- Outros formatos (PDF, Parquet, XML, Markdown) nesta entrega — o contrato `IResultExporter` deve permitir adicioná-los depois sem quebrar os existentes.

## Critérios de aceite (resumo)

Ver [`acceptance.md`](acceptance.md) para cenários Given/When/Then completos.

- Sem licença: CSV funciona; JSON/XLSX/SQL são bloqueados com mensagem clara; sources, jobs, histórico e dashboard 005 continuam funcionando.
- Com licença Pro válida: JSON, XLSX e SQL geram artefatos válidos para `NewsArticle` e `JobPosting`, inclusive caracteres especiais e resultado vazio; artefatos abrem pelo fluxo existente.
- Chave inválida/ausente/corrompida: modo Gratuito preservado, sem erro fatal e sem execução marcada como `Failed`.
- Todos os textos novos possuem versão `pt-BR` e `en-US`.

## Decisões e incertezas a registrar

- **DECISÃO (dev, 2026-12-28):** script `.sql` INSERT; ClosedXML autorizado para XLSX; CSV grátis, JSON/XLSX/SQL Pro; agendamento adiado.
- **DESCONHECIDO:** validade da chave (vitalícia vs. data de expiração embutida) e formato de entrega/geração da chave ao usuário. Recomendação a confirmar no plan: payload assinado com expiração opcional, sem validação online.
- **DESCONHECIDO:** arquivo `LICENSE` do repositório (hoje inexistente) e qual parte do código é open-source vs. licenciada — decidir antes de distribuir chaves.
