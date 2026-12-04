using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Push;

/// <summary>
/// Which notifications a Web Push subscription delivers (<c>data[alerts]</c>): one flag per
/// notification type, on the wire an object keyed by the type. A flag left <see langword="null"/>
/// is not sent, and the server treats it as off.
/// </summary>
/// <remarks>
/// The properties name the types Mastodon's documentation lists for push. Mastodon accepts any
/// notification type, and other servers have their own: <see cref="Other"/> holds those, keyed by
/// <see cref="NotificationType"/>, and the alerts the server answers with for a type without a
/// property here. The indexer reads either.
/// </remarks>
[JsonConverter(typeof(PushAlertsConverter))]
public sealed record PushAlerts {
    /// <summary>Gets whether mentions are pushed (<c>mention</c>).</summary>
    public bool? Mention { get; init; }

    /// <summary>
    /// Gets whether posts from accounts the user asked to be notified about are pushed
    /// (<c>status</c>). Mastodon 3.3 (<see cref="ServerFeature.FollowNotify"/>).
    /// </summary>
    public bool? Status { get; init; }

    /// <summary>Gets whether reblogs (boosts) of the user's posts are pushed (<c>reblog</c>).</summary>
    public bool? Reblog { get; init; }

    /// <summary>Gets whether new followers are pushed (<c>follow</c>).</summary>
    public bool? Follow { get; init; }

    /// <summary>Gets whether follow requests are pushed (<c>follow_request</c>). Mastodon 3.1.</summary>
    public bool? FollowRequest { get; init; }

    /// <summary>
    /// Gets whether favorites of the user's posts are pushed (<see cref="NotificationType.Favorite"/>,
    /// whose wire name spells the word the British way).
    /// </summary>
    public bool? Favorite { get; init; }

    /// <summary>Gets whether ended polls are pushed (<c>poll</c>). Mastodon 2.8.</summary>
    public bool? Poll { get; init; }

    /// <summary>
    /// Gets whether edits of posts the user interacted with are pushed (<c>update</c>). Mastodon 3.5
    /// (<see cref="ServerFeature.Edit"/>).
    /// </summary>
    public bool? Update { get; init; }

    /// <summary>
    /// Gets whether new sign-ups are pushed (<c>admin.sign_up</c>), for a user whose role may see
    /// them. Mastodon 3.5.
    /// </summary>
    public bool? AdminSignUp { get; init; }

    /// <summary>
    /// Gets whether new reports are pushed (<c>admin.report</c>), for a user whose role may see them.
    /// Mastodon 4.0.
    /// </summary>
    public bool? AdminReport { get; init; }

    /// <summary>
    /// Gets whether quotes of the user's posts are pushed (<c>quote</c>). Mastodon 4.5
    /// (<see cref="ServerFeature.QuotesWrite"/>).
    /// </summary>
    public bool? Quote { get; init; }

    /// <summary>
    /// Gets whether edits of posts the user quoted are pushed (<c>quoted_update</c>). Mastodon 4.5
    /// (<see cref="ServerFeature.QuotesWrite"/>).
    /// </summary>
    public bool? QuotedUpdate { get; init; }

    /// <summary>
    /// Gets the flags for notification types without a property here, keyed by the type, such as
    /// <see cref="NotificationType.SeveredRelationships"/> or a type the library does not know;
    /// empty by default. An entry for a type that has a property is sent only when that property
    /// is <see langword="null"/>, and one whose type has no value is not sent.
    /// </summary>
    public IReadOnlyDictionary<NotificationType, bool> Other {
        get;
        init => field = value ?? new Dictionary<NotificationType, bool>();
    } = new Dictionary<NotificationType, bool>();

    /// <summary>
    /// Gets the flag for a notification type: its property's, when it has one that is set, else
    /// its entry in <see cref="Other"/>.
    /// </summary>
    /// <param name="type">The notification type.</param>
    /// <returns>The flag, or <see langword="null"/> when none is set for the type.</returns>
    public bool? this[NotificationType type] {
        get {
            foreach (var (namedType, value) in Named()) {
                if (namedType == type && value is not null) {
                    return value;
                }
            }

            return Other.TryGetValue(type, out var other) ? other : null;
        }
    }

    /// <summary>
    /// Reads alerts from the wire's flags: a type with a property goes to it, any other to
    /// <see cref="Other"/>, in the order given.
    /// </summary>
    internal static PushAlerts FromWire(Dictionary<NotificationType, bool> flags) {
        bool? Take(NotificationType type) => flags.Remove(type, out var value) ? value : null;

        return new() {
            Mention = Take(NotificationType.Mention),
            Status = Take(NotificationType.Status),
            Reblog = Take(NotificationType.Reblog),
            Follow = Take(NotificationType.Follow),
            FollowRequest = Take(NotificationType.FollowRequest),
            Favorite = Take(NotificationType.Favorite),
            Poll = Take(NotificationType.Poll),
            Update = Take(NotificationType.Update),
            AdminSignUp = Take(NotificationType.AdminSignUp),
            AdminReport = Take(NotificationType.AdminReport),
            Quote = Take(NotificationType.Quote),
            QuotedUpdate = Take(NotificationType.QuotedUpdate),
            Other = flags,
        };
    }

    /// <summary>
    /// Gives the flags to send: the properties that are set, in a fixed order, then the entries of
    /// <see cref="Other"/> that have a type and no property set for it.
    /// </summary>
    internal IEnumerable<KeyValuePair<string, bool>> ToWire() {
        var named = Named();

        foreach (var (type, value) in named) {
            if (value is { } flag) {
                yield return new(type.Value!, flag);
            }
        }

        foreach (var (type, flag) in Other) {
            if (type.Value is { } name && !named.Any(entry => entry.Type == type && entry.Value is not null)) {
                yield return new(name, flag);
            }
        }
    }

    private (NotificationType Type, bool? Value)[] Named() => [
        (NotificationType.Mention, Mention),
        (NotificationType.Status, Status),
        (NotificationType.Reblog, Reblog),
        (NotificationType.Follow, Follow),
        (NotificationType.FollowRequest, FollowRequest),
        (NotificationType.Favorite, Favorite),
        (NotificationType.Poll, Poll),
        (NotificationType.Update, Update),
        (NotificationType.AdminSignUp, AdminSignUp),
        (NotificationType.AdminReport, AdminReport),
        (NotificationType.Quote, Quote),
        (NotificationType.QuotedUpdate, QuotedUpdate),
    ];
}
