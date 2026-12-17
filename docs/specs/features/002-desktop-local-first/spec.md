# Spec — Desktop local-first (Windows)

## Status

- **Estado:** rascunho para revisão
- **Data:** 2026-12-15
- **Base:** `docs/decisions/003-desktop-local-first.md`, `docs/_archive/DesktopVersionIdea.md`
- **Relacionado:** `docs/specs/features/001-job-execution-separation/` (modelo Job/JobExecution)

## Contexto

**FATO:** O ArgosSharp possui API ASP.NET Core, domínio/aplicação/infraestrutura separados, fila em memória (`Channel`) e storage em MinIO. O fluxo de Job/JobExecution existe, mas a execução ponta a ponta contra infraestrutura real não foi validada neste ambiente.

**DECISÃO:** O produto terá dois objetivos convergentes: (1) API bem construída para pitch técnico e (2) produto local-first viável para uso real. Hospedagem/servidores não são prioridade agora.

**DECISÃO:** Foco em Windows por enquanto, com porta aberta para futura UI web. Sem cross-platform neste momento.

## Problema

Usuários-alvo (ex.: pesquisadores/jornalistas) precisam executar coletas localmente, sem configurar Docker, Postgres, MinIO, `.env` ou serviços externos. O computador pode ser desligado/fechado durante uma execução longa; o sistema não pode perder o estado do trabalho nem deixar execuções "presas" silenciosamente.

## Objetivo

Entregar uma versão desktop local-first (Windows) que permita criar jobs, executar coletas e acessar artefatos gerados com instalação simples e zero configuração externa, preservando a API existente como vitrine/pitch.

## Atores

- **Usuário local (single-user):** cria/configura jobs, dispara execuções, acompanha status e abre artefatos.
- **Sistema (worker local):** processa execuções enfileiradas de forma durável.
- **Desenvolvedor/avaliador técnico:** executa a API existente para demonstração do contrato HTTP.

## Requisitos funcionais

### RF-01 — Instalação e primeiro uso sem configuração externa
- O sistema deve rodar em Windows sem exigir Docker, Postgres, MinIO ou edição manual de `.env`.
- No primeiro start, o sistema deve criar automaticamente os diretórios/dados locais necessários (DB, artefatos, logs).

### RF-02 — Gestão de Jobs
- O usuário deve poder criar e consultar jobs com os campos já suportados pelo domínio (nome, tipo, parâmetros, prioridade).
- O MVP desktop mantém o escopo atual: apenas `JobType.NewsArticles`.

### RF-03 — Execução de Job
- O usuário deve poder disparar uma execução para um job existente.
- A execução deve ter estado observável (ao menos: criada/enfileirada/em processamento/concluída/falhou).

### RF-04 — Fila durável
- Execuções enfileiradas não podem ser perdidas por fechamento normal do aplicativo ou reinício do computador.
- Ao reabrir o aplicativo, execuções pendentes elegíveis devem ser retomadas automaticamente.

### RF-05 — Recuperação de interrupção
- Se o aplicativo fechar durante uma execução em `Processing`, ao reabrir essa execução deve ser marcada como `Failed`.
- A execução interrompida deve registrar erro/mensagem indicando que foi interrompida no meio do processo.
- A interrupção não deve deixar o sistema em estado inconsistente nem bloquear novas execuções.

### RF-06 — Artefatos locais
- Os artefatos/resultados devem ser armazenados localmente no disco do usuário.
- O layout de armazenamento deve usar IDs (não nomes) para evitar problemas com caracteres/renomeação:
  - `%LocalAppData%\ArgosSharp\artifacts\jobs\{jobId}\executions\{executionId}\...`
- O `StoragePath` persistido no DB deve ser **relativo à raiz de artefatos** (não absoluto).
- O usuário deve conseguir abrir a pasta da execução pela UI (sem navegar manualmente pelo Explorer).

### RF-07 — UI desktop
- O sistema deve oferecer UI desktop no Windows (Blazor Hybrid/WPF, conforme decisão).
- A UI deve permitir o fluxo mínimo: criar job, disparar execução, visualizar status e abrir pasta de artefatos.

### RF-08 — Logs locais
- O sistema deve registrar logs locais em `%LocalAppData%\ArgosSharp\logs\`.

### RF-09 — API preservada
- A API HTTP existente (`ArgosSharp.Api`) deve permanecer funcional para o cenário de pitch/contrato HTTP.

## Requisitos não funcionais

- **RNF-01 (Local-first):** operação principal sem dependência de rede/serviços externos além dos sites alvo do scraping.
- **RNF-02 (Confiabilidade):** estado de execução persistido; sem perda de enfileiramento por fechamento.
- **RNF-03 (Usabilidade):** zero configuração externa para usuário final.
- **RNF-04 (Segurança local):** dados e artefatos ficam no perfil local do usuário (single-user).
- **RNF-05 (Manutenibilidade):** reusar regras de negócio existentes (Domain/Application) e separar composição desktop da API.
- **RNF-06 (Observabilidade mínima):** logs locais suficientes para diagnosticar falhas de execução/bootstrap.
- **RNF-07 (Desempenho inicial):** worker local no mesmo processo da UI, com 2 consumers fixos inicialmente (configurável no futuro).

## Regras de negócio

- **RN-01:** Apenas `JobType.NewsArticles` é suportado no MVP.
- **RN-02:** `Sources` devem ser válidas para o `JobType` do job (decisão 001).
- **RN-03:** Uma execução interrompida por fechamento não é "concluída"; ela vira `Failed` com mensagem de interrupção.
- **RN-04:** IDs (`JobId`/`JobExecutionId`) são identificadores técnicos usados no storage; nomes são metadados de exibição.

## Escopo

- Host desktop Windows local-first.
- Persistência local e storage local.
- Recuperação de execuções após fechamento.
- Fluxo mínimo de UI para job/execução/artefato.
- Preservação da API atual.

## Fora de escopo (neste épico)

- Cross-platform (Linux/macOS).
- Multiusuário, autenticação, permissões.
- Sincronização cloud/servidor remoto.
- Suporte a `JobPosting`/Indeed no MVP.
- Edição avançada de jobs além do necessário ao fluxo mínimo (detalhar no refinamento).
- Telemetria remota.
- Configuração de quantidade de consumers pela UI (futuro; inicial fixo em 2).

## Critérios de aceite (alto nível)

- Usuário instala/abre o app em Windows limpo (sem Docker/Postgres/MinIO) e consegue executar o fluxo mínimo.
- Criar job + disparar execução + ver status final funciona localmente.
- Artefato é salvo no caminho por IDs e pode ser aberto pela UI.
- Fechar o app durante processamento resulta, na reabertura, em execução `Failed` com mensagem de interrupção.
- Execuções enfileiradas sobrevivem ao fechamento/reabertura.
- API existente continua compilando/rodando seu cenário atual.

## Riscos e questões em aberto

- **Risco:** dual-provider EF Core exige estratégia de migrations/seleção de provider por host.
- **Risco:** definição de claim/poll atômico da fila no DB para evitar dupla execução.
- **Risco:** fechamento durante escrita de artefato pode gerar arquivo parcial (definir comportamento).
- **UNKNOWN:** formato do instalador (ex.: Velopack/MSIX/Inno Setup) — decidir na S6.
- **DECISÃO:** migrations dual-provider opção A (conjunto separado por provider; Postgres existente preservado). Organização exata (pasta/assembly) a detalhar na S3.
- **UNKNOWN:** UX de cancelamento manual (botão cancelar) — não requerido; fechamento já tem política definida.
