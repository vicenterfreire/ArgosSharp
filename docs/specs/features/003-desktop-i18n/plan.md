# Plano técnico — i18n do desktop

## Componentes afetados

- `src/ArgosSharp.Desktop/Shared/IDesktopLocalizer.cs` — contrato de localização exposto à UI e ao facade.
- `src/ArgosSharp.Desktop/Services/DesktopLocalizer.cs` — tabela PT/EN, leitura/escrita da preferência e evento de troca.
- `src/ArgosSharp.Desktop/Configuration/HostBuilderExtensions.cs` — registro singleton do localizador.
- `src/ArgosSharp.Desktop/MainWindow.xaml.cs` — injeta o localizador como parâmetro do componente.
- `src/ArgosSharp.Desktop/Main.razor` — troca textos fixos por chaves e adiciona seletor de idioma.
- `src/ArgosSharp.Desktop/Services/DesktopFacade.cs` — traduz mensagens produzidas pelo próprio facade.
- `tests/ArgosSharp.Desktop.UnitTests/Localization/` — testes do serviço.

## Contrato

```csharp
public interface IDesktopLocalizer
{
    IReadOnlyList<UiLanguage> SupportedLanguages { get; }
    string CurrentLanguage { get; }
    string Get(string key, params object[] arguments);
    void SetLanguage(string code);
    event EventHandler? LanguageChanged;
}
```

`UiLanguage` expõe `Code` (`pt-BR`/`en-US`) e `DisplayName` (`Português`/`English`). `Get` aplica `string.Format` com `CultureInfo.InvariantCulture` e devolve a própria chave quando não há tradução.

## Persistência

- Arquivo: `%LocalAppData%\ArgosSharp\data\ui-language.txt`.
- Conteúdo: somente o código do idioma.
- Leitura na construção; escrita em `SetLanguage`.
- Se o arquivo estiver ausente ou inválido, usa-se `pt-BR`.
- Falha de escrita não impede o uso do app; a troca vale apenas para a sessão.

## Integração

- `ConfigureDesktop()` registra `IDesktopLocalizer` como singleton, usando o `ILocalAppPaths` já registrado.
- `MainWindow` passa `Facade` e `Localizer` como parâmetros de `Main`.
- `Main.razor` assina `LanguageChanged`, chama `StateHasChanged` via `InvokeAsync` e se descarta no `Dispose`.
- `DesktopFacade` recebe o localizador por construtor; nenhuma assinatura pública de `IDesktopFacade` muda.

## Textos

Status e prioridade são traduzidos apenas na exibição (`StatusLabel`, `PriorityLabel`). Os valores persistidos e usados no polling continuam `Enqueued`/`Processing`/`Completed`/`Failed` e `Low`/`Normal`/`High`.

## Estratégia de testes

- Testes unitários para: idioma padrão, leitura da preferência, troca com evento, formatação com argumentos, código inválido e chave inexistente.
- Build e teste completos da solução.
- Smoke manual da UI: alternar PT → EN → PT e observar rótulos/status.

## Riscos

- Esquecer uma chave: mitigado pelo fallback que exibe a chave.
- Textos originados em camadas inferiores permanecem no idioma original; registrado como fora de escopo.
- `Process.Start` e caminhos locais não são afetados pela troca de idioma.

## Decisões confirmadas

- **DECISÃO (dev):** suportar somente inglês e português por agora.
- **DECISÃO (dev):** implementar a mudança na branch derivada do manual do usuário.
- **DECISÃO (impl):** tabela em código, sem nova dependência NuGet e sem arquivos `.resx`.
