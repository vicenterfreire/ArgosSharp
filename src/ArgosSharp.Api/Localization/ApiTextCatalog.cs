using System.Globalization;

namespace ArgosSharp.Api.Localization;

internal static class ApiTextCatalog
{
    public const string Portuguese = "pt-BR";
    public const string English = "en-US";
    public const string DefaultLanguage = Portuguese;
    public const string LanguageContextKey = "ApiTextCatalog.Language";

    private static readonly Dictionary<string, string[]> Texts = new(StringComparer.Ordinal)
    {
        ["Validation.NameRequired"] = ["Nome é obrigatório.", "Name is required."],
        ["Validation.InvalidJobType"] = ["Tipo de job inválido.", "Invalid job type."],
        ["Validation.InvalidPriority"] = ["Prioridade inválida.", "Invalid priority."],
        ["Validation.ParametersRequired"] = ["Parâmetros são obrigatórios.", "Parameters are required."],
        ["Validation.QueryRequired"] = ["O termo de busca é obrigatório.", "Query is required."],
        ["Validation.SourcesRequired"] = ["Informe ao menos uma fonte.", "At least one source is required."],
        ["Validation.SourceEmpty"] = ["A fonte não pode ser vazia.", "Source must not be empty."],
        ["Validation.DepthGreaterThanZero"] = ["A profundidade deve ser maior que 0.", "Depth must be greater than 0."],
        ["Validation.SourceNotRegistered"] = ["A fonte '{0}' não está registrada para o tipo de job selecionado.", "Source '{0}' is not registered for the selected job type."],
        ["Error.JobNotFound.Title"] = ["Job não encontrado", "Job not found"],
        ["Error.JobNotFound.Detail"] = ["Nenhum job com id {0} foi encontrado.", "No job with id {0} was found."]
    };

    public static string Normalize(string? acceptLanguageHeader)
    {
        if (string.IsNullOrWhiteSpace(acceptLanguageHeader))
            return DefaultLanguage;

        var candidates = acceptLanguageHeader
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part => part.Split(';', 2, StringSplitOptions.TrimEntries)[0]);

        foreach (var candidate in candidates)
        {
            if (candidate.Equals("pt", StringComparison.OrdinalIgnoreCase) ||
                candidate.Equals("pt-BR", StringComparison.OrdinalIgnoreCase) ||
                candidate.StartsWith("pt-", StringComparison.OrdinalIgnoreCase))
                return Portuguese;

            if (candidate.Equals("en", StringComparison.OrdinalIgnoreCase) ||
                candidate.Equals("en-US", StringComparison.OrdinalIgnoreCase) ||
                candidate.StartsWith("en-", StringComparison.OrdinalIgnoreCase))
                return English;
        }

        return DefaultLanguage;
    }

    public static string Get(string language, string key, params object[] arguments)
    {
        if (!Texts.TryGetValue(key, out var values))
            return key;

        var text = language == English ? values[1] : values[0];
        return arguments.Length == 0
            ? text
            : string.Format(CultureInfo.InvariantCulture, text, arguments);
    }
}

