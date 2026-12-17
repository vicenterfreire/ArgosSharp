# Spec — Internacionalização do desktop (PT/EN)

## Status

- **Estado:** rascunho para revisão
- **Data:** 2026-12-17
- **Base:** branch `feature/002-e2-s5-desktop-i18n` (empilhada sobre o manual do usuário)

## Contexto

**FATO:** `Main.razor` contém rótulos e mensagens fixas, em inglês e português misturados. `DesktopFacade` também produz mensagens de erro em português.

**FATO:** o app desktop é local-first, single-user e não possui configuração externa. A preferência de idioma deve, portanto, ficar no perfil local do usuário.

## Problema

Um usuário que não lê português não consegue usar a UI com conforto, e um usuário brasileiro encontra uma interface parcialmente em inglês. Não existe seletor de idioma nem persistência da escolha.

## Objetivo

Permitir que a aplicação desktop funcione em **português** ou **inglês**, com escolha explícita na UI e preferência preservada entre execuções, sem alterar a API, o domínio ou a camada de aplicação.

## Atores

- **Usuário desktop local:** escolhe o idioma e usa o fluxo de jobs/execuções/artefatos no idioma escolhido.
- **Desenvolvedor:** adiciona novas chaves de texto sem acoplar a UI a arquivos de recurso externos.

## Requisitos funcionais

### RF-01 — Seletor de idioma
- A UI deve oferecer `Português` e `English`.
- O idioma inicial deve ser `pt-BR`.
- A troca deve atualizar toda a UI sem exigir reinício.

### RF-02 — Persistência local
- A escolha deve ser gravada em `%LocalAppData%\ArgosSharp\data\` e relida na próxima inicialização.
- Nenhuma variável de ambiente, `.env` ou serviço externo pode ser exigido.

### RF-03 — Textos da UI
- Rótulos, botões, placeholders, cabeçalhos, mensagens de status e mensagens de erro exibidas por `Main.razor` devem vir de uma tabela de textos.
- Status (`Enqueued`, `Processing`, `Completed`, `Failed`) e prioridades devem ter rótulos traduzidos; os valores internos permanecem inalterados.

### RF-04 — Mensagens do facade
- Mensagens produzidas pelo próprio `DesktopFacade` (job/execução/artefato não encontrado, arquivo ausente, valor inválido) devem usar a mesma tabela de textos.

### RF-05 — Ausência de chave
- Se uma chave não existir, a UI deve exibir a própria chave em vez de falhar, para tornar a pendência visível em testes/desenvolvimento.

## Requisitos não funcionais

- **RNF-01:** não adicionar pacotes NuGet; usar apenas recursos do .NET já presentes.
- **RNF-02:** a lógica de negócio em Domain/Application não deve mudar por causa de i18n.
- **RNF-03:** a fila, o storage e os caminhos locais não são afetados.
- **RNF-04:** testes unitários cobrem troca, persistência e formatação de textos.

## Regras de negócio

- **RN-01:** códigos de idioma suportados: `pt-BR` e `en-US`.
- **RN-02:** nomes de fontes (`caraguatatuba`, `ubatuba`, `sao_sebastiao`) e o tipo `NewsArticles` são identificadores técnicos e não são traduzidos.
- **RN-03:** o valor interno de status continua em inglês para manter `StatusClass`, polling e persistência compatíveis.

## Escopo

- Serviço de localização no projeto Desktop.
- Seletor de idioma na UI.
- Tradução dos textos controlados pelo Desktop.
- Testes unitários do serviço.

## Fora de escopo

- Outros idiomas e idiomas da direita para esquerda.
- Traduzir exceções originadas em Domain/Application/Infrastructure.
- Alterar a API HTTP.
- Traduzir o manual do usuário; ele permanece em português nesta entrega.

## Critérios de aceite (alto nível)

- Trocar para `English` traduz rótulos, botões, status e mensagens de status sem reiniciar.
- Reiniciar o app mantém o idioma escolhido.
- Trocar para `Português` retorna a UI ao estado original.
- `dotnet test ArgosSharp.slnx` continua verde.

## Riscos e questões em aberto

- **RISCO:** textos de erro vindos de camadas inferiores podem permanecer em português no modo inglês (fora de escopo por decisão de fronteira).
- **UNKNOWN:** necessidade de traduzir o manual do usuário para inglês em uma entrega futura.
