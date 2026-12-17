# Critérios de aceite — i18n do desktop

## CA-01 — Idioma inicial

**Given** que não existe `ui-language.txt`  
**When** o aplicativo é iniciado  
**Then** `CurrentLanguage` é `pt-BR` e a UI mostra rótulos em português, como `Novo job`, `Criar job` e `Execuções`.

## CA-02 — Troca para inglês sem reinício

**Given** que a UI está em português  
**When** o usuário seleciona `English`  
**Then** rótulos, botões, status e mensagens de status são exibidos em inglês e `ui-language.txt` contém `en-US`.

## CA-03 — Status e prioridade

**Given** que uma execução está `Processing` e um job tem prioridade `High`  
**When** o idioma é `en-US`  
**Then** o badge mostra `Processing` e a prioridade `High`; quando o idioma é `pt-BR`, mostram `Processando` e `Alta`. Os valores internos usados pelo polling permanecem `Processing` e `High`.

## CA-04 — Persistência

**Given** que o usuário escolheu `en-US`  
**When** o aplicativo é fechado e aberto novamente  
**Then** a UI inicia em inglês sem nova escolha.

## CA-05 — Volta para português

**Given** que a UI está em inglês  
**When** o usuário seleciona `Português`  
**Then** a UI volta aos textos em português imediatamente.

## CA-06 — Mensagens do facade

**Given** que um artefato inexistente é aberto  
**When** o idioma é `en-US`  
**Then** a mensagem de erro exibida pelo facade é `Artifact {id} was not found.` (com o id preenchido).

## CA-07 — Chave ausente

**Given** que uma chave não existe na tabela  
**When** `Get` é chamado  
**Then** a própria chave é retornada, sem exceção.

## CA-08 — Validação automática

**Given** a solução completa  
**When** `dotnet build ArgosSharp.slnx` e `dotnet test ArgosSharp.slnx` são executados  
**Then** ambas terminam com 0 erros e 0 testes falhados.
