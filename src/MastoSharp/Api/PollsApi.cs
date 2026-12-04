using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Polls: reading one and voting in it. Mastodon 2.8 (<see cref="Servers.ServerFeature.Polls"/>).
/// A poll is posted with its status (<see cref="PostStatusParameters.Poll"/>). Reached through
/// <see cref="MastodonClient.Polls"/>.
/// </summary>
public sealed class PollsApi {
    private const string PollsPath = "/api/v1/polls";

    private readonly MastodonClient client;

    internal PollsApi(MastodonClient client) => this.client = client;

    /// <summary>Gets a poll, with its current results (<c>GET /api/v1/polls/:id</c>).</summary>
    /// <param name="id">The poll's ID (<see cref="Poll.Id"/>), not its status's.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The poll.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such poll, or the user may not see its status.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Poll> GetAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(PollPath(id), query: null, MastodonJsonContext.Default.Poll, cancellationToken);

    /// <summary>Votes in a poll (<c>POST /api/v1/polls/:id/votes</c>).</summary>
    /// <param name="id">The poll's ID (<see cref="Poll.Id"/>), not its status's.</param>
    /// <param name="choices">
    /// The indexes in <see cref="Poll.Options"/> of the options chosen (<c>choices</c>), counted
    /// from 0: one, or several when the poll is <see cref="Poll.Multiple"/>.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The poll, with the user's vote in <see cref="Poll.OwnVotes"/>.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="id"/> is empty, <paramref name="choices"/> is empty, or a choice is negative.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">There is no such poll, or the user may not see its status.</exception>
    /// <exception cref="MastodonValidationException">
    /// The poll has ended, the user has voted already, or a choice is not one of its options.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Poll> VoteAsync(string id, IReadOnlyList<int> choices, CancellationToken cancellationToken = default) {
        var path = PollPath(id) + "/votes";
        ArgumentNullException.ThrowIfNull(choices);

        if (choices.Count == 0) {
            throw new ArgumentException("A vote needs at least one choice.", nameof(choices));
        }

        if (choices.Any(static choice => choice < 0)) {
            throw new ArgumentException("A choice is an option's index, counted from 0.", nameof(choices));
        }

        return client.Http.SendJsonAsync(
            HttpMethod.Post, path, new VoteBody { Choices = choices }, InternalJsonContext.Default.VoteBody,
            MastodonJsonContext.Default.Poll, cancellationToken);
    }

    // Every method's ID parameter is named id, so the exception names the caller's parameter.
    private static string PollPath(string id) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return $"{PollsPath}/{Uri.EscapeDataString(id)}";
    }
}
