using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Oire.MastoSharp.Http;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The request content of the two profile updates (<see cref="AccountsApi.UpdateCredentialsAsync"/>
/// and <see cref="ProfileApi.UpdateAsync"/>): JSON without images, and a multipart form with them,
/// whose text parts are the same JSON body flattened into Rails' bracketed names
/// (<c>source[privacy]</c>, <c>fields_attributes[0][name]</c>, <c>attribution_domains[]</c>).
/// </summary>
internal static class ProfileContent {
    /// <summary>Checks the images and the fields before anything is sent.</summary>
    public static void Validate(
        FileUpload? avatar, FileUpload? header, IReadOnlyList<ProfileFieldParameters>? fields,
        IReadOnlyList<string>? attributionDomains, string parameterName) {
        if (avatar is not null) {
            MediaApi.ValidateFile(avatar.Content, avatar.FileName, avatar.ContentType, parameterName);
        }

        if (header is not null) {
            MediaApi.ValidateFile(header.Content, header.FileName, header.ContentType, parameterName);
        }

        if (fields is not null && fields.Any(field => field?.Name is null || field.Value is null)) {
            throw new ArgumentException("Each profile field needs a name and a value; neither may be null.", parameterName);
        }

        if (attributionDomains is not null && attributionDomains.Any(domain => domain is null)) {
            throw new ArgumentException("An attribution domain may not be null.", parameterName);
        }
    }

    /// <summary>
    /// Makes the fields' body: <see langword="null"/> to leave them as they are, and for an empty
    /// list one blank field, which Mastodon skips, so the profile ends with none (a multipart form
    /// cannot carry an empty list).
    /// </summary>
    public static IReadOnlyList<FieldAttributeBody>? ToFieldsBody(IReadOnlyList<ProfileFieldParameters>? fields) =>
        fields switch {
            null => null,
            [] => [new FieldAttributeBody()],
            _ => [.. fields.Select(field => new FieldAttributeBody { Name = field.Name, Value = field.Value })],
        };

    /// <summary>
    /// Creates the request content: the body as JSON when there is no image, otherwise a multipart
    /// form of the body's flattened members and the images.
    /// </summary>
    public static HttpContent Create<TBody>(
        TBody body, JsonTypeInfo<TBody> bodyType, FileUpload? avatar, FileUpload? header) {
        if (avatar is null && header is null) {
            return MastodonHttp.CreateJsonContent(body, bodyType);
        }

        var content = new MultipartFormDataContent();

        using (var json = JsonSerializer.SerializeToDocument(body, bodyType)) {
            AddParts(content, name: null, json.RootElement);
        }

        AddFile(content, "avatar", avatar);
        AddFile(content, "header", header);

        return content;
    }

    // Rails reads a nested object as name[member], a list of objects as name[0][member] and a list
    // of values as name[] repeated; an empty list goes as one empty name[], which Mastodon drops.
    private static void AddParts(MultipartFormDataContent content, string? name, JsonElement value) {
        switch (value.ValueKind) {
            case JsonValueKind.Object:
                foreach (var member in value.EnumerateObject()) {
                    AddParts(content, name is null ? member.Name : $"{name}[{member.Name}]", member.Value);
                }

                break;
            case JsonValueKind.Array when value.GetArrayLength() == 0:
                content.Add(new StringContent(string.Empty), $"{name}[]");

                break;
            case JsonValueKind.Array:
                var index = 0;

                foreach (var item in value.EnumerateArray()) {
                    AddParts(
                        content,
                        item.ValueKind == JsonValueKind.Object
                            ? string.Create(CultureInfo.InvariantCulture, $"{name}[{index}]")
                            : $"{name}[]",
                        item);
                    index++;
                }

                break;
            case JsonValueKind.True:
                content.Add(new StringContent("true"), name!);

                break;
            case JsonValueKind.False:
                content.Add(new StringContent("false"), name!);

                break;
            case JsonValueKind.String:
                content.Add(new StringContent(value.GetString()!), name!);

                break;
            case JsonValueKind.Number:
                content.Add(new StringContent(value.GetRawText()), name!);

                break;
            default:
                // A null is left out, as in the JSON body.
                break;
        }
    }

    private static void AddFile(MultipartFormDataContent content, string name, FileUpload? file) {
        if (file is null) {
            return;
        }

        var part = new ProgressStreamContent(file.Content, progress: null);
        part.Headers.ContentType = MediaTypeHeaderValue.Parse(file.ContentType);
        content.Add(part, name, file.FileName);
    }
}
