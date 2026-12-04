namespace Oire.MastoSharp.Admin;

/// <summary>
/// A moderator's action against an account, for <see cref="AdminAccountsApi.ActAsync"/>. A member
/// left <see langword="null"/> is not sent.
/// </summary>
public sealed record AdminAccountActionParameters {
    /// <summary>Gets what to do (<c>type</c>).</summary>
    public required AdminAccountAction Type { get; init; }

    /// <summary>
    /// Gets the ID of the report that led to the action (<c>report_id</c>), which the action then
    /// resolves, or <see langword="null"/> (the default) for none.
    /// </summary>
    public string? ReportId { get; init; }

    /// <summary>
    /// Gets the ID of a warning preset whose text goes to the user (<c>warning_preset_id</c>), or
    /// <see langword="null"/> (the default) for none.
    /// </summary>
    public string? WarningPresetId { get; init; }

    /// <summary>
    /// Gets what the moderator tells the user about the action (<c>text</c>), or
    /// <see langword="null"/> (the default) for nothing.
    /// </summary>
    public string? Text { get; init; }

    /// <summary>
    /// Gets whether to e-mail the user about the action (<c>send_email_notification</c>), or
    /// <see langword="null"/> (the default) to leave it to the server.
    /// </summary>
    public bool? SendEmailNotification { get; init; }

    internal AdminAccountActionBody ToBody() => new() {
        Type = Type,
        ReportId = ReportId,
        WarningPresetId = WarningPresetId,
        Text = Text,
        SendEmailNotification = SendEmailNotification,
    };
}
