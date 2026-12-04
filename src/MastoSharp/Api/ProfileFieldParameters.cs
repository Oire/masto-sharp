namespace Oire.MastoSharp.Api;

/// <summary>
/// A field to set on the user's profile (its metadata), for
/// <see cref="UpdateCredentialsParameters.Fields"/> and <see cref="UpdateProfileParameters.Fields"/>.
/// Both are plain text; the server turns an address in the value into a link, and verifies it when
/// the page there links back to the profile.
/// </summary>
public sealed record ProfileFieldParameters {
    /// <summary>
    /// Gets the field's name (<c>name</c>). Mastodon takes up to 255 characters by default
    /// (<c>profile_field_name_limit</c> in the instance document).
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the field's value (<c>value</c>). Mastodon takes up to 255 characters by default
    /// (<c>profile_field_value_limit</c> in the instance document).
    /// </summary>
    public required string Value { get; init; }
}
