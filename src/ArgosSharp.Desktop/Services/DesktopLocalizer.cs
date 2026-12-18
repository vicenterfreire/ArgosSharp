using System.Globalization;
using System.IO;
using ArgosSharp.Desktop.Configuration;
using ArgosSharp.Desktop.Shared;

namespace ArgosSharp.Desktop.Services;

/// <summary>
/// In-process PT/EN text table with the preference stored under the local
/// ArgosSharp data directory. No external packages or configuration needed.
/// </summary>
public sealed class DesktopLocalizer : IDesktopLocalizer
{
    private const string DefaultLanguage = "pt-BR";
    private const string EnglishLanguage = "en-US";

    private static readonly Dictionary<string, string[]> Texts = new(StringComparer.Ordinal)
    {
        ["App.Subtitle"] = ["Coleções, execuções e artefatos locais — sem serviços externos.", "Local collection jobs, executions and artifacts — no external services required."],
        ["Workspace"] = ["Área de trabalho", "Workspace"],
        ["Refresh"] = ["Atualizar", "Refresh"],
        ["NewJob"] = ["Novo job", "New job"],
        ["Form.Name"] = ["Nome", "Name"],
        ["Form.Name.Placeholder"] = ["Alertas de alagamento — litoral norte", "Flood alerts — North coast"],
        ["Form.Type"] = ["Tipo", "Type"],
        ["Form.SearchQuery"] = ["Termo de busca", "Search query"],
        ["Form.SearchQuery.Placeholder"] = ["alagamento", "flooding"],
        ["Form.Sources"] = ["Fontes", "Sources"],
        ["Form.NoSources"] = ["Nenhuma fonte registrada.", "No registered sources."],
        ["Form.Depth"] = ["Profundidade (páginas)", "Depth (pages)"],
        ["Form.Priority"] = ["Prioridade", "Priority"],
        ["Form.Enabled"] = ["Ativo", "Enabled"],
        ["Form.Create"] = ["Criar job", "Create job"],
        ["Jobs"] = ["Jobs", "Jobs"],
        ["Jobs.Empty"] = ["Nenhum job ainda. Crie um para começar.", "No jobs yet. Create one to get started."],
        ["Action.Run"] = ["Executar", "Run"],
        ["Action.Select"] = ["Selecionar", "Select"],
        ["Executions"] = ["Execuções", "Executions"],
        ["Executions.Empty"] = ["Nenhuma execução ainda.", "No executions yet."],
        ["Action.Details"] = ["Detalhes", "Details"],
        ["Action.OpenFolder"] = ["Abrir pasta", "Open folder"],
        ["Action.OpenFile"] = ["Abrir arquivo", "Open file"],
        ["Job.Meta"] = ["{0} · {1} fonte(s) · profundidade {2} · {3}", "{0} · {1} source(s) · depth {2} · {3}"],
        ["Job.Query"] = ["Busca: {0}", "Query: {0}"],
        ["Execution.Meta"] = ["Criado em {0} · {1} artefato(s)", "Created {0} · {1} artifact(s)"],
        ["Detail.Status"] = ["Status", "Status"],
        ["Detail.Created"] = ["Criado", "Created"],
        ["Detail.Queued"] = ["Enfileirado", "Queued"],
        ["Detail.Started"] = ["Iniciado", "Started"],
        ["Detail.Finished"] = ["Finalizado", "Finished"],
        ["Artifacts"] = ["Artefatos", "Artifacts"],
        ["Artifacts.Empty"] = ["Nenhum artefato produzido por esta execução ainda.", "No artifacts produced by this execution yet."],
        ["Status.Enqueued"] = ["Enfileirado", "Enqueued"],
        ["Status.Processing"] = ["Processando", "Processing"],
        ["Status.Completed"] = ["Concluído", "Completed"],
        ["Status.Failed"] = ["Falhou", "Failed"],
        ["Priority.Low"] = ["Baixa", "Low"],
        ["Priority.Normal"] = ["Normal", "Normal"],
        ["Priority.High"] = ["Alta", "High"],
        ["Message.WorkspaceRefreshed"] = ["Área de trabalho atualizada.", "Workspace refreshed."],
        ["Message.JobCreated"] = ["Job #{0} criado.", "Job #{0} created."],
        ["Message.ExecutionEnqueued"] = ["Execução #{0} enfileirada.", "Execution #{0} enqueued."],
        ["Message.FolderOpened"] = ["Pasta aberta: {0}", "Folder opened: {0}"],
        ["Message.FileOpened"] = ["Arquivo aberto: {0}", "File opened: {0}"],
        ["Error.JobNotFound"] = ["Job {0} não foi encontrado.", "Job {0} was not found."],
        ["Error.ExecutionNotFound"] = ["Execução {0} não foi encontrada.", "Execution {0} was not found."],
        ["Error.ArtifactNotFound"] = ["Artefato {0} não foi encontrado.", "Artifact {0} was not found."],
        ["Error.ArtifactFileNotFound"] = ["Arquivo de artefato não encontrado.", "Artifact file was not found."],
        ["Error.InvalidValue"] = ["Valor inválido para {0}: {1}", "Invalid value for {0}: {1}"],
        ["Error.Generic"] = ["Ocorreu um erro inesperado.", "An unexpected error occurred."],
        ["Error.JobNull"] = ["Job não encontrado.", "Job was not found."],
        ["Error.JobExecutionResultNull"] = ["A execução não produziu resultado.", "The execution produced no result."],
        ["Error.ExportFormatNotSupported"] = ["Formato de exportação não suportado.", "Export format is not supported."],
        ["Error.StoragePathInvalid"] = ["Caminho de artefato inválido.", "Artifact path is invalid."],
        ["Error.StoragePathNotRelative"] = ["Caminho de artefato deve ser relativo.", "Artifact path must be relative."],
        ["Error.StoragePathEscapesRoot"] = ["Caminho de artefato fora do diretório permitido.", "Artifact path escapes the allowed directory."],
        ["Error.StorageNotConfigured"] = ["Armazenamento não configurado.", "Storage is not configured."],
        ["Error.ArtifactStorageKeyInvalid"] = ["Chave de artefato inválida.", "Artifact storage key is invalid."],
        ["Error.ArtifactStorageKeyNotRelative"] = ["A chave de artefato deve ser relativa.", "Artifact storage key must be relative."],
        ["Error.ArtifactPathEscapesRoot"] = ["Caminho de artefato fora da raiz local.", "Artifact path escapes the local artifacts root."],
        ["Error.CsvExportNotSupported"] = ["Exportação CSV não suportada para este tipo de job.", "CSV export is not supported for this job type."],
        ["Label.UnknownJob"] = ["Job {0}", "Job {0}"],
        ["Language.Label"] = ["Idioma", "Language"]
    };

    private static readonly Dictionary<string, string> KnownErrorKeys = new(StringComparer.Ordinal)
    {
        ["Job is null"] = "Error.JobNull",
        ["Job execution result is null"] = "Error.JobExecutionResultNull",
        ["Storage path is invalid."] = "Error.StoragePathInvalid",
        ["Storage path must be relative."] = "Error.StoragePathNotRelative",
        ["Storage path escapes the configured storage root."] = "Error.StoragePathEscapesRoot",
        ["Invalid artifact storage key."] = "Error.ArtifactStorageKeyInvalid",
        ["Artifact storage key must be relative."] = "Error.ArtifactStorageKeyNotRelative",
        ["Artifact path escapes the local artifacts root."] = "Error.ArtifactPathEscapesRoot",
        ["Artifact file was not found."] = "Error.ArtifactFileNotFound",
        ["Arquivo de artefato não encontrado."] = "Error.ArtifactFileNotFound"
    };

    private readonly string _preferencePath;
    private string _currentLanguage;

    public DesktopLocalizer(ILocalAppPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        _preferencePath = Path.Combine(paths.DataDirectory, "ui-language.txt");
        _currentLanguage = ReadPreference();
    }

    public event EventHandler? LanguageChanged;

    public IReadOnlyList<UiLanguage> SupportedLanguages { get; } =
    [
        new(DefaultLanguage, "Português"),
        new(EnglishLanguage, "English")
    ];

    public string CurrentLanguage => _currentLanguage;

    public string ResolveErrorMessage(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return Get("Error.Generic");

        if (KnownErrorKeys.TryGetValue(message, out var key))
            return Get(key);

        if (message.StartsWith("Export format ", StringComparison.Ordinal) && message.EndsWith(" is not supported.", StringComparison.Ordinal))
            return Get("Error.ExportFormatNotSupported");

        if (message.StartsWith("CSV export is not supported for ", StringComparison.Ordinal))
            return Get("Error.CsvExportNotSupported");

        if (message.StartsWith("S3_BUCKET", StringComparison.Ordinal))
            return Get("Error.StorageNotConfigured");

        return message;
    }

    public string Get(string key, params object[] arguments)
    {
        if (!Texts.TryGetValue(key, out var values))
            return key;

        var text = values[_currentLanguage == EnglishLanguage ? 1 : 0];
        return arguments.Length == 0
            ? text
            : string.Format(CultureInfo.InvariantCulture, text, arguments);
    }

    public void SetLanguage(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        if (!SupportedLanguages.Any(x => x.Code == code))
            throw new ArgumentException($"Unsupported language: {code}", nameof(code));

        if (_currentLanguage == code)
            return;

        _currentLanguage = code;
        WritePreference(code);
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    private string ReadPreference()
    {
        try
        {
            if (!File.Exists(_preferencePath))
                return DefaultLanguage;

            var value = File.ReadAllText(_preferencePath).Trim();
            return SupportedLanguages.Any(x => x.Code == value) ? value : DefaultLanguage;
        }
        catch (IOException)
        {
            return DefaultLanguage;
        }
        catch (UnauthorizedAccessException)
        {
            return DefaultLanguage;
        }
    }

    private void WritePreference(string code)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_preferencePath)!);
            File.WriteAllText(_preferencePath, code);
        }
        catch (IOException)
        {
            // Language still changes for the current session.
        }
        catch (UnauthorizedAccessException)
        {
            // Language still changes for the current session.
        }
    }
}
