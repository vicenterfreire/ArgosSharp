# Plano — Completar i18n (API + Desktop)

## API
- `ApiTextCatalog`: tabela PT/EN + normalização de `Accept-Language` (pt*/en*, default pt-BR).
- `LocalizedValidationExtensions`: aplica mensagens localizadas no FluentValidation via `RootContextData`.
- `ValidatorsDependencies`/validators: usam chaves em vez de literais.
- `JobsController`: valida com contexto de idioma; retorna ProblemDetails localizado.

## Desktop
- `DesktopLocalizer`: adiciona mapeamento de mensagens conhecidas expostas por camadas inferiores (`ResolveErrorMessage`).
- `Main.razor`: exibe erro traduzido/mapeado.
- Sem alteração de contratos Domain/Application.

## Testes
- Atualizar testes de validator/controller para idioma default e `en-US`.
- Adicionar teste de localizador para mapeamento de erro conhecido/fallback.

## Riscos
- Mensagens não mapeadas caem no texto original (fallback seguro).
- Erros armazenados em execuções antigas permanecem no idioma original; exibição aplica mapeamento quando reconhecido.
