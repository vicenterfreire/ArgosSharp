# 001 — Sources por tipo de job

- **Status:** aceita
- **Data:** 2026-12-11 (confirmada em conversa; registrada aqui)
- **Fonte:** conversa com desenvolvedor; validação no código (`JobType`, `IScraperContext`/`ScraperContext`, validators)

## Contexto

`Job.Sources` representa as fontes selecionadas para execução. Havia dúvida se as fontes seriam acopladas ao `JobType`, se poderiam variar por execução e se a validação deveria aceitar qualquer fonte.

## Decisão

- As **sources** de um `Job` devem ser validadas contra o **catálogo de scrapers registrados para o `JobType`** do job.
- `JobType` define qual catálogo é válido (ex.: scrapers de notícias para `JobType.NewsArticles`).
- Uma source válida é identificada pelo nome do scraper (`IScraperStrategy.Name`) registrado para aquele `JobType`.
- O MVP suporta apenas `JobType.NewsArticles`.

## Consequências

- `JobType` não deve ser alterado em update enquanto a validação de sources depender dele.
- A validação precisa conhecer o contexto de scrapers (catálogo por tipo) — ver `IScraperContext.IsKnowSource`.
- Novos scrapers/fontes devem ser registrados no DI/catálogo do tipo correspondente.
- Scrapers/`JobType` fora do MVP (ex.: `JobPosting`/Indeed) não são aceitos no fluxo MVP.

## Evidência no código (FATO)

- `src/ArgosSharp.Application/UseCase/Scraper/IScraperContext.cs` (`IsKnowSource`)
- `src/ArgosSharp.Application/UseCase/Scraper/ScraperContext.cs`
- `src/ArgosSharp.Api/Validators/CreateJobValidator.cs`
- `src/ArgosSharp.Domain/Enums/JobType.cs`
