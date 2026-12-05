namespace Oire.MastoSharp.Api;

/// <summary>
/// One profile field in the body of an update to the user's profile
/// (<c>fields_attributes</c>), made from <see cref="ProfileFieldParameters"/>.
/// </summary>
internal sealed record FieldAttributeBody {
    public string Name { get; init; } = string.Empty;

    public string Value { get; init; } = string.Empty;
}
