using FluentValidation;

namespace ArgosSharp.Api.Localization;

internal static class LocalizedValidationExtensions
{
    public static IRuleBuilderOptions<T, TProperty> WithApiMessage<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        string key)
    {
        return rule.Configure(ruleOptions =>
            ruleOptions.Current.SetErrorMessage((context, _) =>
                ApiTextCatalog.Get(LanguageFrom(context), key)));
    }

    public static IRuleBuilderOptions<T, TProperty> WithApiMessage<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        string key,
        Func<T, TProperty, object> argument)
    {
        return rule.Configure(ruleOptions =>
            ruleOptions.Current.SetErrorMessage((context, value) =>
                ApiTextCatalog.Get(LanguageFrom(context), key, argument((T)context.InstanceToValidate, value))));
    }

    private static string LanguageFrom<T>(ValidationContext<T> context)
    {
        if (context.RootContextData.TryGetValue(ApiTextCatalog.LanguageContextKey, out var value) && value is string language)
            return language;

        return ApiTextCatalog.DefaultLanguage;
    }
}
