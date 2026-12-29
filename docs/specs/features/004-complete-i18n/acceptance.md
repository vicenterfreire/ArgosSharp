# Aceite — 004 complete i18n

## API
- Given Accept-Language `en-US`, when POST /jobs inválido, then mensagens de validação vêm em inglês.
- Given Accept-Language `pt-BR` ou ausente, when POST /jobs inválido, then mensagens vêm em português.
- Given Accept-Language `en-US`, when GET /jobs/{id} inexistente, then ProblemDetails title/detail vêm em inglês.

## Desktop
- Given UI em en-US, when ação gera erro conhecido de camada inferior, then mensagem exibida é traduzida/mapeada.
- Given mensagem desconhecida, then UI exibe mensagem original (sem quebrar).

## Regressão
- `dotnet build ArgosSharp.slnx` e `dotnet test ArgosSharp.slnx` passam.
