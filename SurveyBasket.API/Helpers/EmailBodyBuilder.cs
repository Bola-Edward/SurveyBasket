using Microsoft.AspNetCore.WebUtilities;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;

namespace SurveyBasket.API.Helpers;

public static class EmailBodyBuilder
{
    public static string? FrontendLink(string? frontendUrl, string path, Dictionary<string, string?>? query = null)
    {
        if (string.IsNullOrWhiteSpace(frontendUrl))
            return null;

        if (!Uri.TryCreate(frontendUrl, UriKind.Absolute, out var uri) ||
            uri.Scheme is not ("http" or "https") || !uri.IsWellFormedOriginalString() ||
            uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0)
            throw new InvalidOperationException("FrontendUrl must be an HTTP or HTTPS base URL.");

        var url = uri.AbsoluteUri.TrimEnd('/') + path;
        return query is null ? url : QueryHelpers.AddQueryString(url, query);
    }

    public static string GenerateEmailBody(string template, string? actionUrl, Dictionary<string, string> templateModel)
    {
        var body = File.ReadAllText(Path.Combine(Directory.GetCurrentDirectory(), "Templates", $"{template}.html"));
        var mode = actionUrl is null ? "api" : "frontend";
        body = Regex.Replace(body, @"{{#(frontend|api)}}(.*?){{/\1}}",
            match => match.Groups[1].Value == mode ? match.Groups[2].Value : string.Empty,
            RegexOptions.Singleline);

        // Replace only original template tokens, never placeholders inside user data.
        return Regex.Replace(body, @"{{\w+}}", match => HtmlEncoder.Default.Encode(
            match.Value == "{{action_url}}" ? actionUrl! : templateModel[match.Value]));
    }
}
