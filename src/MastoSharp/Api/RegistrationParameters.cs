using System.Text;

namespace Oire.MastoSharp.Api;

/// <summary>
/// A new account, for <see cref="AccountsApi.RegisterAsync"/>. <see cref="ToString"/> leaves the
/// password out.
/// </summary>
public sealed record RegistrationParameters {
    /// <summary>Gets the account's user name, the part of the handle before the server (<c>username</c>).</summary>
    public required string Username { get; init; }

    /// <summary>Gets the e-mail address the server sends its confirmation to (<c>email</c>).</summary>
    public required string Email { get; init; }

    /// <summary>Gets the account's password (<c>password</c>). Treat it as a secret.</summary>
    public required string Password { get; init; }

    /// <summary>
    /// Gets whether the user agrees to the server's rules and terms of service (<c>agreement</c>);
    /// the server refuses the account without it.
    /// </summary>
    public required bool Agreement { get; init; }

    /// <summary>
    /// Gets the language of the confirmation e-mail, an ISO 639 code such as <c>en</c>
    /// (<c>locale</c>).
    /// </summary>
    public required string Locale { get; init; }

    /// <summary>
    /// Gets why the user wants to join (<c>reason</c>), which the moderators read when the server
    /// approves sign-ups by hand, or <see langword="null"/> (the default) for none.
    /// </summary>
    public string? Reason { get; init; }

    /// <summary>
    /// Gets the user's date of birth (<c>date_of_birth</c>), which a server with a minimum age
    /// requires, or <see langword="null"/> (the default) for none. Mastodon 4.4.
    /// </summary>
    public DateOnly? DateOfBirth { get; init; }

    internal RegistrationBody ToBody() => new() {
        Username = Username,
        Email = Email,
        Password = Password,
        Agreement = Agreement,
        Locale = Locale,
        Reason = string.IsNullOrEmpty(Reason) ? null : Reason,
        DateOfBirth = DateOfBirth,
    };

    // The password stays out of ToString, so it never reaches a log.
    private bool PrintMembers(StringBuilder builder) {
        builder.Append($"{nameof(Username)} = {Username}, {nameof(Email)} = {Email}, {nameof(Agreement)} = {Agreement}, ");
        builder.Append($"{nameof(Locale)} = {Locale}, {nameof(Reason)} = {Reason}, {nameof(DateOfBirth)} = {DateOfBirth:yyyy-MM-dd}");

        return true;
    }
}
