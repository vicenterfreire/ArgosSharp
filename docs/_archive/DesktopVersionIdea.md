Com a arquitetura bem isolada em Clean Architecture (Domain, Application, Infrastructure e Presentation/API), você já tem o cenário ideal: o projeto Desktop entra apenas como uma nova camada de **Presentation** (substituindo ou encapsulando o projeto `API`) e você cria novos **Adapters** na `Infrastructure` configurados via DI.

---

### 1. Resolvendo o MinIO (Object Storage / Artifacts)

Como você já aplica o padrão Strategy/Adapter para o banco de dados, faça exatamente o mesmo com a interface de armazenamento de arquivos (`IStorageService` ou `IArtifactRepository`):

* **Implementação Local (`LocalFileSystemStorageAdapter`):** Salva os arquivos diretamente em uma pasta gerenciada do sistema operacional usando `Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)` (ex: `%LocalAppData%\SeuApp\Artifacts\`).
* **Controle de Metadados:** O caminho relativo do arquivo salvo no disco fica registrado na sua tabela de artifacts no **SQLite**, mantendo o comportamento idêntico ao bucket/key do MinIO.
* **Bônus para o usuário leigo:** Como os arquivos estão localmente, você pode adicionar um botão *"Abrir pasta de arquivos"* na interface usando `Process.Start("explorer.exe", pastaDestino)`, algo que usuários não técnicos adoram.

---

### 2. Checklist de Tecnologias para o Prompt da sua IA (Workspace)

Você pode copiar e colar esta lista estruturada diretamente no contexto da IA do seu editor para ela gerar os novos projetos e adaptadores respeitando sua Clean Architecture:

#### A. Camada de Apresentação (Alternativas ao projeto `API`)

* **Opção 1 — Photino.NET + Kestrel Local (Recomendada se já existe Frontend Web):** Cria uma janela nativa leve usando o motor WebView do próprio SO (WebView2 no Windows, WebKit no Linux/macOS) sem o peso do Electron. O app sobe a sua própria `API` ASP.NET em uma porta dinâmica local (`localhost:0`) e renderiza o frontend atual dentro da janela nativa.
* **Opção 2 — Blazor Hybrid (WPF ou WinForms com `BlazorWebView`):** Elimina a necessidade de subir servidor HTTP (Kestrel). Os componentes Razor/HTML rodam no processo nativo e injetam diretamente os Casos de Uso (`Application`) via `IServiceProvider`.
* **Opção 3 — Avalonia UI (XAML Multiplataforma):** Ideal se quiser construir uma interface desktop nativa do zero (Windows, Linux e macOS) com visual moderno e suporte nativo a MVVM, conectando-se direto na camada `Application`.
* **Opção 4 — WPF ou WinForms com `Microsoft.Extensions.Hosting`:** Alternativa clássica focada apenas em Windows, utilizando `Host.CreateApplicationBuilder()` para manter o mesmo container de Injeção de Dependência do ASP.NET.

#### B. Adaptadores de Infraestrutura (Modo Local / Offline)

* **Banco de Dados:** `Microsoft.EntityFrameworkCore.Sqlite` (ou Dapper + `Microsoft.Data.Sqlite`) substituindo o Npgsql/PostgreSQL, apontando para um arquivo `.db` no `AppData`.
* **Mensageria / Filas:**
* `System.Threading.Channels` (Nativo do .NET): Melhor opção se as tarefas de scraping não precisarem sobreviver ao fechamento brusco do app.
* **LiteDB** ou **Hangfire.Storage.SQLite**: Melhor opção se você quiser persistência em disco das filas de raspagem (se o usuário fechar o PC no meio de uma raspagem, ela retoma ao reabrir).


* **Storage de Artifacts (Substituto do MinIO):** Adapter implementando `System.IO` gravando em diretório local padronizado (`LocalApplicationData`) com estrutura de subpastas por *JobId/Tenant*.
* **Motor de Raspagem:** **AngleSharp** (mantido 100% intacto, pois roda totalmente em memória sem dependências externas).

#### C. Empacotamento e Distribuição (Para Usuários Leigos)

* **Publicação:** `dotnet publish -c Release --self-contained true -p:PublishSingleFile=false` (embute o runtime do .NET para o usuário não precisar instalar SDK ou Runtime manualmente).
* **Instalador e Auto-Update:** **Velopack** (`vpk`) — cria um instalador de clique único e permite que o app baixe e aplique atualizações silenciosamente em segundo plano (essencial caso algum site mude o HTML e você precise atualizar os seletores do AngleSharp).

---

### Dica rápida sobre o AngleSharp no Desktop

Como o AngleSharp faz requisições HTTP diretamente da máquina do usuário (e não mais do IP de um datacenter/servidor), você ganha uma vantagem natural contra bloqueios de WAF/Cloudflare comuns em IPs de cloud. Apenas lembre-se de configurar um `HttpClient` com `User-Agent` de navegador comum e rate-limiting na fila local para não sobrecarregar a rede doméstica do usuário.
