# Tarefas — i18n do desktop

- [x] Criar spec, plano, tarefas e critérios de aceite.
- [x] Adicionar `IDesktopLocalizer` e `UiLanguage` em `Shared`.
- [x] Implementar `DesktopLocalizer` com tabelas PT/EN, persistência e evento de troca.
- [x] Registrar o localizador no `ConfigureDesktop()`.
- [x] Passar o localizador para `Main` em `MainWindow`.
- [x] Substituir textos fixos de `Main.razor` por chaves e adicionar o seletor de idioma.
- [x] Traduzir mensagens próprias de `DesktopFacade` sem mudar `IDesktopFacade`.
- [x] Atualizar `docs/CODE_INDEX.md`, `docs/CONTEXT.md` e `docs/index.md` com o seletor de idioma.
- [x] Adicionar testes unitários do localizador.
- [x] Rodar `dotnet build ArgosSharp.slnx` e `dotnet test ArgosSharp.slnx`.
- [ ] Abrir PR para revisão.
