# Critérios de aceite 006 — Exportações extras + licença local

> Cenários verificáveis derivados de [`spec.md`](spec.md). Execução sem depender de portais externos para os testes automatizados (**DECISÃO dev, 2026-12-28**); os cenários de UI podem ser validados com smoke local.

## A1 — Modo gratuito (sem licença)

**Given** que não existe `license.key` em `%LocalAppData%\ArgosSharp\data\` (ou ela está corrompida/expirada/de outra máquina)
**When** o usuário abre o Desktop, cria/executa um job de `NewsArticle` e consulta uma execução concluída
**Then** a execução gera `export.csv` e aparece como `Completed`, com **Abrir arquivo** e **Abrir pasta** funcionando
**And** `JSON`, `XLSX` e `SQL` não podem ser selecionados nem gerados, exibindo mensagem clara de que exigem licença Pro
**And** nenhum arquivo Pro é criado em disco
**And** todas as sources, jobs, histórico e o dashboard de saúde (005) continuam disponíveis

## A2 — Ativação Pro offline

**Given** o Desktop aberto sem licença e uma chave Pro válida, com validade de 30 dias e vinculada ao `MachineId` desta máquina, emitida externamente pelo dev
**When** o usuário informa a chave na tela de ativação
**Then** a chave é validada **offline** (Ed25519), sem chamada de rede, e o status exibido passa a `Pro` com a data de expiração
**And** o `MachineId` é exibido e pode ser copiado para emissão/renovação
**And** o estado persiste após fechar e reabrir o aplicativo
**And** `JSON`, `XLSX` e `SQL` passam a estar disponíveis para re-exportação de execuções concluídas

## A3 — Chave inválida, expirada ou de outra máquina

**Given** uma chave com assinatura inválida, conteúdo editado/truncado, `expiresAtUtc` no passado ou `machineId` diferente do computador atual
**When** o usuário tenta ativá-la (ou o arquivo fica corrompido/expirado entre execuções)
**Then** o aplicativo permanece em modo Gratuito, sem falha fatal e sem bloquear sources/jobs/histórico
**And** a mensagem explica o motivo específico (inválida / expirada / máquina divergente) em `pt-BR` ou `en-US`
**And** nenhuma execução é marcada como `Failed` por causa da licença
**And** ao desativar, o arquivo `license.key` é removido e o app volta a Gratuito

## A4 — Re-exportação JSON e reaproveitamento

**Given** licença Pro ativa e uma execução concluída de `NewsArticle` (ou `JobPosting`) com `export.csv` gravado
**When** o usuário escolhe o formato `JSON` nessa execução
**Then** é gravado e listado `export.json` UTF-8, válido para qualquer parser JSON, com os registros reconstruídos do CSV (incluindo `DateTime` e `Year` quando presentes)
**And** acentos e caracteres especiais são legíveis sem escape desnecessário
**And** o artefato abre pelo fluxo existente **Abrir arquivo**
**When** o usuário solicita `JSON` novamente para a mesma execução
**Then** o artefato `export.json` existente é **reaproveitado**, sem criar `export-2.json` nem duplicar registro

## A5 — Re-exportação XLSX

**Given** licença Pro ativa e uma execução concluída de `NewsArticle` (ou `JobPosting`)
**When** o usuário escolhe o formato `XLSX`
**Then** é gravado `export.xlsx` válido, com cabeçalho, uma linha por registro e os mesmos campos do CSV
**And** células com `=`, `<`, `&`, vírgulas e quebras de linha não corrompem a planilha
**And** o arquivo abre no Excel/LibreOffice pelo fluxo existente

## A6 — Re-exportação SQL

**Given** licença Pro ativa e uma execução concluída de `NewsArticle` (ou `JobPosting`)
**When** o usuário escolhe o formato `SQL`
**Then** é gravado `export.sql` em dialeto SQLite com `CREATE TABLE IF NOT EXISTS` e um `INSERT` por registro
**And** títulos com `'` (ex.: `O'Brien`), quebras de linha, `NULL` e unicode são escapados corretamente
**And** o script pode ser importado em SQLite sem erro de sintaxe
**And** o aplicativo **nunca executa** o script contra o banco

## A7 — Resultado vazio e tipos não suportados

**Given** uma execução sem notícias/vagas
**When** qualquer formato (`CSV`, `JSON`, `XLSX`, `SQL`) é gerado
**Then** o artefato é válido (cabeçalho/DDL presente, zero linhas de dados) e a execução é `Completed`

**Given** um `JobExecutionResult` com `JobType` sem mapeamento, ou um CSV reconstruído com cabeçalho desconhecido
**When** um exporter ou o reader é chamado
**Then** falha explícita com `NotSupportedException`, sem gerar arquivo inválido

## A8 — Idioma, licença do repositório e regressão

**Given** a preferência de idioma `en-US` (ou `pt-BR`)
**When** o usuário interage com o seletor de formato e a tela de licença
**Then** todos os rótulos e mensagens aparecem no idioma escolhido, sem chaves cruas na UI
**And** o repositório e o pacote distribuído contêm `LICENSE` (Elastic License 2.0) e `NOTICE`
**And** os testes `dotnet test ArgosSharp.slnx` passam integralmente, sem regressão no fluxo CSV existente nem nos bancos criados pelo `0.1.0-rc.2`
