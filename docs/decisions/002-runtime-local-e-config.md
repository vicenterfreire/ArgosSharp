# 002 — Runtime local e configuração (MVP)

- **Status:** aceita
- **Data:** 2026-12-12 (conversa; refletida no código/docs)
- **Fonte:** conversa com desenvolvedor; `compose.yaml`; `Program.cs`; `DatabaseConfiguration`; `ArtifactStorage`

## Contexto

O MVP precisa rodar localmente com baixo atrito, sem depender de serviços AWS, e com separação clara entre API e infraestrutura de apoio.

## Decisão

- **D12:** `.env` na raiz é a fonte única de configuração local; carregado via `DotNetEnv` (`TraversePath`) e usado por interpolação do Compose.
- **D13:** API roda no host; Postgres roda em container (`DB_HOST=localhost`, porta exposta em `127.0.0.1`).
- **D14:** bucket de storage (MinIO/S3 compatível) é criado pela aplicação quando ausente.
- Sem AWS/SQS/RabbitMQ no MVP; fila em memória (`Channel`) no runtime atual.

## Consequências

- `compose.yaml` na raiz sobe Postgres e MinIO (imagem `pgsty/silo`/serviços conforme arquivo).
- Segredos/config locais ficam em `.env` (não versionado); `.env.sample` versionado.
- O fluxo depende de container runtime local (Podman usado pelo desenvolvedor).

## Evidência no código (FATO)

- `compose.yaml`, `.env.sample`
- `src/ArgosSharp.Api/Program.cs` (DotNetEnv)
- `src/ArgosSharp.Infrastructure/Persistence/Configurations/DatabaseConfiguration.cs`
- `src/ArgosSharp.Infrastructure/Storage/ArtifactStorage.cs`
