# ArgosSharp Desktop — manual do usuário

Este é o manual do **usuário final** do aplicativo desktop local-first. Para o índice técnico do código, consulte [`CODE_INDEX.md`](CODE_INDEX.md).

> Versão de referência: **0.1.0-rc.1** (pré-release / release candidate).

## 1. O que o aplicativo faz

O ArgosSharp Desktop coleta notícias de fontes públicas previamente cadastradas, salva o resultado em arquivos no seu computador e mantém o histórico de execuções localmente.

Ele **não exige** Docker, PostgreSQL, MinIO, `.env` ou qualquer serviço externo configurado. A única rede acessada é a dos sites de notícias durante uma coleta.

## 2. Requisitos

- Windows 10 versão 1809 ou superior / Windows 11.
- [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) instalado. A maioria dos Windows já possui; se a janela abrir em branco, instale o runtime Evergreen.
- O pacote é portátil: não é necessário instalador nem permissão de administrador para executá-lo.

## 3. Primeiro uso

1. Baixe e extraia `ArgosSharp-0.1.0-rc.1-win-x64.zip` para uma pasta de sua escolha.
2. Execute `Argos.exe`. (Nas próximas builds o binário passa a ter esse nome; o ZIP `0.1.0-rc.1` ainda trazia `ArgosSharp.Desktop.exe`.)
3. Na primeira abertura o aplicativo cria automaticamente:
   - `%LocalAppData%\ArgosSharp\data\argos.db` — banco local;
   - `%LocalAppData%\ArgosSharp\artifacts\` — arquivos gerados;
   - `%LocalAppData%\ArgosSharp\logs\` — logs de diagnóstico.

Não é preciso criar pastas ou editar arquivos manualmente.

### Idioma

No canto superior direito da janela há o seletor **Idioma / Language**. Escolha `Português` ou `English`; a tela muda imediatamente e a escolha é lembrada na próxima abertura. O idioma inicial é português.

> Nesta versão, apenas a interface e as mensagens do aplicativo desktop são traduzidas. Textos de erro originados em regras de negócio mais profundas podem aparecer em português.

## 4. Tela principal

A janela possui três áreas:

- **Workspace** — botão `Refresh` para recarregar jobs, execuções e artefatos.
- **New job** — formulário de criação de coleta.
- **Jobs** e **Executions** — listas com histórico e ações.

## 5. Criar um job

Preencha o formulário **New job**:

| Campo | O que fazer |
| --- | --- |
| **Name** | Nome amigável, por exemplo `Alertas de alagamento`. |
| **Type** | Selecione `NewsArticles` (único tipo disponível nesta versão). |
| **Search query** | Termo de busca, por exemplo `ambiental`. |
| **Sources** | Marque uma ou mais fontes: `caraguatatuba`, `ubatuba`, `sao_sebastiao` ou `sao_jose_dos_campos`. |
| **Depth (pages)** | Quantidade máxima de páginas de paginação a consultar. Use `1` para testar rápido. |
| **Priority** | `Low`, `Normal` ou `High`. Define a ordem de processamento; não altera o resultado. |
| **Enabled** | Deixe marcado para que o job possa ser executado. |

Clique em **Create job**. O job aparece na lista **Jobs**.

> Se a lista **Sources** estiver vazia, reinicie o aplicativo. As fontes são registradas automaticamente na inicialização.

## 6. Executar uma coleta

1. Na lista **Jobs**, clique em **Run** no job desejado.
2. A lista **Executions** passa a mostrar uma nova execução com status:
   - `Enqueued` — aguardando processamento;
   - `Processing` — coletando e exportando;
   - `Completed` — artefato gerado;
   - `Failed` — houve erro; o detalhe aparece no painel da execução.
3. Use **Details** para abrir o painel da execução e conferir datas, erro e artefatos.
4. Use **Refresh** se quiser atualizar manualmente; enquanto há execuções ativas a tela atualiza sozinha.

Execuções enfileiradas sobrevivem ao fechamento do aplicativo. Se ele for fechado enquanto uma execução está `Processing`, ao reabrir ela será marcada como `Failed` com mensagem de interrupção — isso evita deixar um processo “preso” silenciosamente.

## 7. Abrir os resultados

No painel **Details** de uma execução concluída, a seção **Artifacts** lista os arquivos gerados.

- Clique no **nome do arquivo** para abri-lo no programa padrão do Windows (por exemplo, um `.csv` no Excel).
- Clique em **Open folder** na execução para abrir a pasta daquela execução no Explorer.

Os arquivos ficam em `%LocalAppData%\ArgosSharp\artifacts\`, organizados por IDs de job e execução. O nome amigável do job não é usado no caminho, para evitar problemas com acentos ou renomeação.

Para localizar rapidamente no Explorer, cole `%LocalAppData%\ArgosSharp` na barra de endereço.

## 8. Dados e privacidade

- Tudo permanece no perfil do usuário do Windows.
- Não há login, sincronização em nuvem ou envio de telemetria.
- Logs em `%LocalAppData%\ArgosSharp\logs\` podem ser enviados junto com um relatório de problema.

## 9. Solução de problemas

| Sintoma | O que fazer |
| --- | --- |
| Janela abre em branco | Instale/atualize o WebView2 Runtime e reinicie o aplicativo. |
| Nenhuma fonte aparece | Feche e abra novamente; a lista é carregada na inicialização. |
| Execução `Failed` | Abra **Details** e leia a mensagem de erro. Se for interrupção, clique em **Run** novamente. |
| Clique no arquivo não abre | Verifique se o arquivo ainda existe em `%LocalAppData%\ArgosSharp\artifacts\`; reexecute o job se necessário. |
| CSV sem dados | Confirme se o termo de busca e a fonte estão corretos e tente `Depth (pages)` maior que `1`. |

## 10. Limites desta versão

- Apenas `NewsArticles` e as três fontes listadas acima.
- Um usuário por máquina; sem autenticação.
- Sem edição avançada de jobs após a criação.
- Formato de instalador ainda não definido: esta pré-release é distribuída como ZIP portátil.

## 11. Dashboard de saúde dos scrapers

O ArgosSharp também oferece um dashboard web local para acompanhar se os portais mudaram de layout ou pararam de responder. Ele mostra **um card por fonte**, com a borda esquerda colorida por status: **verde = OK**, **azul = Sem notícias** (informativo, não é erro), **laranja = Atenção**, **vermelho = Quebrado**.

Como usar:

1. Execute `Argos.exe --health-dashboard` (abre o navegador em `http://localhost:5088`).
2. Para acessar de outro dispositivo na mesma rede (celular ou PC do trabalho), acesse `http://<IP-do-PC>:5088`. O servidor escuta em todas as interfaces por padrão; para restringir, use `--urls http://localhost:5088`.
3. O botão **Rodar checagem** executa a sondagem sob demanda. O relatório fica em `%LocalAppData%\ArgosSharp\health\latest.json`, com histórico em `health\history\`.

Para a checagem diária automática, agende no **Agendador de Tarefas do Windows** o comando:

```text
Argos.exe --health-check-once
```

Ele roda a sondagem uma vez, grava o relatório e encerra sem abrir janela. O dashboard lê esse arquivo e atualiza os cards automaticamente.

> Opcional: definir a variável de ambiente `ARGOS_HEALTH_TOKEN` exige o cabeçalho `X-Argos-Health-Token` (ou `?token=...` na URL) para abrir o dashboard e chamar `/api/health` e `/api/health/run`. Sem essa variável, o acesso é livre na rede local.
