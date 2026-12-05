using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Extensions;

/// <summary>
/// Who a rule of GoToSocial's interaction policies names (<see cref="InteractionPolicyRule"/>):
/// a group of accounts, or one account by its ActivityPub URI. An open set: a value the library
/// does not know, an account's URI included, is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>followers</c> or <c>https://example.org/users/bob</c>, or
/// <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<InteractionPolicyValue>))]
public readonly record struct InteractionPolicyValue(string? Value): IOpenEnum<InteractionPolicyValue> {
    /// <summary>Everyone (<c>public</c>).</summary>
    public static InteractionPolicyValue Public { get; } = new("public");

    /// <summary>The author's followers (<c>followers</c>).</summary>
    public static InteractionPolicyValue Followers { get; } = new("followers");

    /// <summary>The accounts the author follows (<c>following</c>).</summary>
    public static InteractionPolicyValue Following { get; } = new("following");

    /// <summary>
    /// The accounts that follow the author and that the author follows (<c>mutuals</c>), which
    /// GoToSocial reserves for later and does not apply yet.
    /// </summary>
    public static InteractionPolicyValue Mutuals { get; } = new("mutuals");

    /// <summary>The accounts the post mentions (<c>mentioned</c>).</summary>
    public static InteractionPolicyValue Mentioned { get; } = new("mentioned");

    /// <summary>The post's author (<c>author</c>).</summary>
    public static InteractionPolicyValue Author { get; } = new("author");

    /// <summary>The signed-in user, as the server answers for the user (<c>me</c>).</summary>
    public static InteractionPolicyValue Me { get; } = new("me");

    /// <summary>
    /// Gets whether the value names one account by its ActivityPub URI (an <c>http</c> or
    /// <c>https</c> address) rather than a group.
    /// </summary>
    public bool IsAccountUri =>
        Value is not null && (Value.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || Value.StartsWith("http://", StringComparison.OrdinalIgnoreCase));

    /// <summary>Creates the value that names one account by its ActivityPub URI.</summary>
    /// <param name="accountUri">The account's ActivityPub URI (<see cref="Models.Account.Uri"/>).</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="accountUri"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="accountUri"/> is not an absolute URI.</exception>
    public static InteractionPolicyValue ForAccount(Uri accountUri) {
        ArgumentNullException.ThrowIfNull(accountUri);

        return accountUri.IsAbsoluteUri
            ? new(accountUri.OriginalString)
            : throw new ArgumentException("An account's URI must be absolute.", nameof(accountUri));
    }

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static InteractionPolicyValue IOpenEnum<InteractionPolicyValue>.FromValue(string value) => new(value);
}
