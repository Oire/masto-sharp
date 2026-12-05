using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The JSON body of <c>POST /api/v1/accounts</c>, made from <see cref="RegistrationParameters"/>;
/// the reason and the date of birth are left out when null. A class, not a record, so that no
/// generated <c>ToString</c> prints the password.
/// </summary>
internal sealed class RegistrationBody {
    public string Username { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    public bool Agreement { get; init; }

    public string Locale { get; init; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Reason { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateOnly? DateOfBirth { get; init; }
}
