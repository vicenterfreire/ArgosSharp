# Acceptance — Desktop local-first (Windows)

## A1 — Primeiro start sem configuração externa

```gherkin
Given um usuário em Windows sem Docker/Postgres/MinIO configurados
And o aplicativo ArgosSharp Desktop é iniciado pela primeira vez
When o bootstrap local é executado
Then os diretórios locais de dados, artefatos e logs são criados
And o banco local é criado/migrado com sucesso
And o aplicativo fica pronto para uso sem editar .env
```

## A2 — Criar job e disparar execução

```gherkin
Given o aplicativo desktop iniciado com banco local válido
When o usuário cria um job NewsArticles com parâmetros válidos
And dispara uma execução para esse job
Then o job é persistido localmente
And uma JobExecution é criada com estado inicial observável
And a execução entra na fila/processamento sem dependência de serviços externos
```

## A3 — Execução concluída gera artefato local

```gherkin
Given uma execução enfileirada para um job NewsArticles válido
When o worker local processa a execução com sucesso
Then o status final da execução fica Completed
And o artefato é salvo em %LocalAppData%\ArgosSharp\artifacts\jobs\{jobId}\executions\{executionId}\
And o usuário consegue abrir a pasta da execução pela UI
```

## A4 — Fechamento durante processamento (não perder/consistência)

```gherkin
Given uma execução no estado Processing
When o aplicativo é fechado/interrompido durante o processamento
And o usuário abre o aplicativo novamente
Then a execução interrompida é marcada como Failed
And o erro/mensagem indica que a execução foi interrompida no meio do processo
And a execução não permanece presa em Processing
```

## A5 — Fila durável sobrevive a fechamento

```gherkin
Given uma execução no estado Enqueued
When o aplicativo é fechado antes do processamento
And o usuário abre o aplicativo novamente
Then a execução enfileirada continua persistida
And o worker local retoma a elegibilidade de processamento automaticamente
```

## A6 — Falha de processamento não derruba o app

```gherkin
Given uma execução enfileirada
When ocorre um erro durante scraping/export/storage
Then a execução é marcada como Failed com erro observável
And o aplicativo continua operando
And outras execuções não ficam bloqueadas indevidamente
```

## A7 — API preservada (regressão de objetivo de pitch)

```gherkin
Given o host ArgosSharp.Api configurado para o modo atual (Postgres/infra existente)
When o desenvolvedor executa o fluxo HTTP de criação/consulta de job
Then a API continua compilando e respondendo conforme o contrato atual esperado
And a introdução do desktop não remove a capacidade de demonstração da API
```

## A8 — Localização de logs

```gherkin
Given o aplicativo desktop em execução
When ocorre bootstrap, processamento ou falha
Then eventos relevantes são registrados em %LocalAppData%\ArgosSharp\logs\
```

## Checklist de validação (manual + automatizada)

- [ ] Build da solução passa.
- [ ] Testes existentes passam.
- [ ] Testes novos do storage local/fila/recuperação passam.
- [ ] Smoke test de primeiro start em perfil limpo.
- [ ] Smoke test de fechamento durante processamento.
- [ ] Smoke test de abertura de pasta da execução pela UI.
