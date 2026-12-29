# Spec — Completar i18n (API + Desktop)

## Status
- Estado: implementado (aguardando decisão de commit/push do dev)
- Data: 2026-12-17
- Base: `main` (inclui desktop + i18n PT/EN)

## Problema
A UI desktop já possui i18n PT/EN, mas a API expõe mensagens hard-coded (ProblemDetails e validação) e o desktop exibe mensagens cruas de exceções de camadas inferiores.

## Objetivo
Garantir que textos expostos pela API e pelo Desktop sejam localizados em `pt-BR` e `en-US`.

## Requisitos funcionais
- RF-01: API localiza ProblemDetails e mensagens de validação por `Accept-Language` (`pt-BR`/`en-US`), fallback `pt-BR`.
- RF-02: Desktop traduz mensagens expostas de erro (incluindo mensagens conhecidas vindas de camadas inferiores) sem alterar contratos de domínio.
- RF-03: Mensagens técnicas/logs internos não são traduzidos.

## Fora de escopo
- Tradução de logs, nomes de rota/identificadores técnicos, conteúdo de artefatos.
- Novos idiomas.
- Troca de formato para `.resx`/pacotes externos.

## Decisões
- DECISÃO (dev): base `main`.
- DECISÃO (dev): escopo B na borda (apenas o que API/Desktop expõem).
- DECISÃO (dev): API usa `Accept-Language`.
- DECISÃO (dev): tabela em código.
- DECISÃO (dev): não traduzir internals de Domain/Application; mapear na borda.
- DECISÃO (dev): versão alvo `0.1.0-rc.2`.
