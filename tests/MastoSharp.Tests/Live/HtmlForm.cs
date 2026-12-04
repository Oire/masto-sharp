using System.Net;
using System.Text.RegularExpressions;

namespace Oire.MastoSharp.Tests.Live;

/// <summary>
/// A form read from a server's HTML for <see cref="LiveSignIn"/>: its address, method and fields.
/// Read with regular expressions, which is enough for the sign-in and authorization forms of the
/// servers the suite runs against.
/// </summary>
public sealed partial class HtmlForm {
    private readonly List<(string Type, string Name, string Value, bool Checked)> inputs;
    private readonly (string Name, string Value)? submit;

    private HtmlForm(
        Uri action, string method, List<(string Type, string Name, string Value, bool Checked)> inputs,
        (string Name, string Value)? submit) {
        Action = action;
        Method = method;
        this.inputs = inputs;
        this.submit = submit;
    }

    /// <summary>Gets the address the form posts to.</summary>
    public Uri Action { get; }

    /// <summary>Gets the form's method, in capitals.</summary>
    public string Method { get; }

    /// <summary>Gets whether the form has a password field.</summary>
    public bool HasPassword => inputs.Any(input => input.Type == "password");

    /// <summary>Gets whether the form stands for a DELETE (Rails' hidden <c>_method</c> field).</summary>
    public bool IsDelete => inputs.Any(input =>
        input.Name == "_method" && input.Value.Equals("delete", StringComparison.OrdinalIgnoreCase));

    /// <summary>Reads every form of a page.</summary>
    public static IReadOnlyList<HtmlForm> FindAll(string html, Uri page) {
        List<HtmlForm> forms = [];

        foreach (Match form in FormPattern().Matches(html)) {
            var attributes = ReadAttributes(form.Groups["attributes"].Value);
            var action = attributes.GetValueOrDefault("action");
            var method = attributes.GetValueOrDefault("method") ?? "GET";
            List<(string Type, string Name, string Value, bool Checked)> inputs = [];
            (string Name, string Value)? submit = null;

            foreach (Match field in FieldPattern().Matches(form.Groups["body"].Value)) {
                var fieldAttributes = ReadAttributes(field.Groups["attributes"].Value);
                var tag = field.Groups["tag"].Value.ToLowerInvariant();
                var type = (fieldAttributes.GetValueOrDefault("type") ?? (tag == "button" ? "submit" : "text"))
                    .ToLowerInvariant();
                var name = fieldAttributes.GetValueOrDefault("name");
                var value = fieldAttributes.GetValueOrDefault("value") ?? string.Empty;

                if (type == "submit") {
                    if (submit is null && name is not null) {
                        submit = (name, value);
                    }

                    continue;
                }

                if (name is not null) {
                    inputs.Add((type, name, value, fieldAttributes.ContainsKey("checked")));
                }
            }

            forms.Add(new HtmlForm(
                string.IsNullOrEmpty(action) ? page : new Uri(page, action), method.ToUpperInvariant(), inputs,
                submit));
        }

        return forms;
    }

    /// <summary>
    /// Gets the fields to post with the account's e-mail (in the e-mail or user name field) and
    /// password filled in, and every hidden field (a CSRF token among them) as the page gave it.
    /// </summary>
    public IReadOnlyList<KeyValuePair<string, string>> FieldsWithCredentials(string email, string password) {
        var fields = Fields(includeSubmit: false);

        for (var i = 0; i < inputs.Count; i++) {
            var (type, name, _, _) = inputs[i];

            if (type == "password") {
                fields[i] = new(name, password);
            } else if (type == "email" || (type == "text" && (name.Contains("email", StringComparison.OrdinalIgnoreCase)
                || name.Contains("username", StringComparison.OrdinalIgnoreCase)
                || name.Contains("login", StringComparison.OrdinalIgnoreCase)))) {
                fields[i] = new(name, email);
            }
        }

        return [.. fields.Where(field => field.Key.Length > 0)];
    }

    /// <summary>Gets the fields to post as the page gave them, with the first named submit button.</summary>
    public IReadOnlyList<KeyValuePair<string, string>> SubmitFields() =>
        [.. Fields(includeSubmit: true).Where(field => field.Key.Length > 0)];

    private List<KeyValuePair<string, string>> Fields(bool includeSubmit) {
        // One entry per input, in order, so FieldsWithCredentials can replace by index; an
        // unchecked box is an empty key, dropped afterwards.
        var fields = inputs.Select(input =>
            input.Type is "checkbox" or "radio" && !input.Checked
                ? new KeyValuePair<string, string>(string.Empty, string.Empty)
                : new KeyValuePair<string, string>(input.Name, input.Value)).ToList();

        if (includeSubmit && submit is { } button) {
            fields.Add(new(button.Name, button.Value));
        }

        return fields;
    }

    private static Dictionary<string, string> ReadAttributes(string text) {
        var attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (Match attribute in AttributePattern().Matches(text)) {
            var value = attribute.Groups["double"].Success ? attribute.Groups["double"].Value
                : attribute.Groups["single"].Success ? attribute.Groups["single"].Value
                : attribute.Groups["bare"].Value;
            attributes.TryAdd(attribute.Groups["name"].Value, WebUtility.HtmlDecode(value));
        }

        return attributes;
    }

    [GeneratedRegex(@"<form\b(?<attributes>[^>]*)>(?<body>.*?)</form>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex FormPattern();

    [GeneratedRegex(@"<(?<tag>input|button)\b(?<attributes>[^>]*)>", RegexOptions.IgnoreCase)]
    private static partial Regex FieldPattern();

    [GeneratedRegex(
        """(?<name>[A-Za-z_:][-A-Za-z0-9_:.\[\]]*)(?:\s*=\s*(?:"(?<double>[^"]*)"|'(?<single>[^']*)'|(?<bare>[^\s"'>]+)))?""")]
    private static partial Regex AttributePattern();
}
