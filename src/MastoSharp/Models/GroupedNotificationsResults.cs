using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Models;

/// <summary>
/// A page of grouped notifications: the groups, and the accounts and posts they refer to by ID,
/// each sent once however many groups refer to it. Mastodon 4.3
/// (<see cref="Servers.ServerFeature.GroupedNotifications"/>).
/// </summary>
public sealed record GroupedNotificationsResults {
    /// <summary>
    /// Gets the accounts the groups refer to, in full. Empty when there are none. The most recent
    /// account of each group is always here.
    /// </summary>
    public IReadOnlyList<Account> Accounts { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the accounts the groups refer to that were sent only in part, as a list of avatars
    /// needs them; only when asked for <see cref="Api.ExpandAccounts.PartialAvatars"/>, and empty
    /// otherwise.
    /// </summary>
    public IReadOnlyList<PartialAccountWithAvatar> PartialAccounts { get; init => field = value ?? []; } = [];

    /// <summary>Gets the posts the groups refer to. Empty when there are none.</summary>
    public IReadOnlyList<Status> Statuses { get; init => field = value ?? []; } = [];

    /// <summary>Gets the groups, newest first. Empty when there are none.</summary>
    public IReadOnlyList<NotificationGroup> NotificationGroups { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the paging of the next, older page, read from the response's <c>Link</c> header, or
    /// <see langword="null"/> when there is none. Not part of the JSON.
    /// </summary>
    [JsonIgnore]
    public Paging? Next { get; init; }

    /// <summary>
    /// Gets the paging of the previous, newer page, read from the response's <c>Link</c> header,
    /// or <see langword="null"/> when there is none. Not part of the JSON.
    /// </summary>
    [JsonIgnore]
    public Paging? Previous { get; init; }

    /// <summary>
    /// Finds an account the groups refer to (one of <see cref="NotificationGroup.SampleAccountIds"/>)
    /// in <see cref="Accounts"/>.
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <returns>
    /// The account, or <see langword="null"/> when it is not in <see cref="Accounts"/>; with
    /// <see cref="Api.ExpandAccounts.PartialAvatars"/>, look in <see cref="PartialAccounts"/>
    /// through <see cref="FindPartialAccount"/>.
    /// </returns>
    public Account? FindAccount(string id) => Accounts.FirstOrDefault(account => account.Id == id);

    /// <summary>Finds an account the groups refer to in <see cref="PartialAccounts"/>.</summary>
    /// <param name="id">The account's ID.</param>
    /// <returns>The partial account, or <see langword="null"/> when it is not there.</returns>
    public PartialAccountWithAvatar? FindPartialAccount(string id) =>
        PartialAccounts.FirstOrDefault(account => account.Id == id);

    /// <summary>
    /// Finds the post a group refers to (its <see cref="NotificationGroup.StatusId"/>) in
    /// <see cref="Statuses"/>.
    /// </summary>
    /// <param name="id">The post's ID, or <see langword="null"/>.</param>
    /// <returns>
    /// The post, or <see langword="null"/> when <paramref name="id"/> is <see langword="null"/> or
    /// the post is not there.
    /// </returns>
    public Status? FindStatus(string? id) =>
        id is null ? null : Statuses.FirstOrDefault(status => status.Id == id);
}
