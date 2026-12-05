using System.Runtime.CompilerServices;

namespace Oire.MastoSharp;

/// <summary>
/// Walks the pages of a list: forward from a known ID to fill a gap (after a reconnect, say), or
/// backward through every page.
/// </summary>
public static class Pagination {
    /// <summary>
    /// Fetches every item newer than <paramref name="newestKnownId"/>, up to
    /// <paramref name="maxItems"/>, by walking <c>min_id</c> pages forward through each page's
    /// <see cref="Page{T}.Previous"/> until a page is empty or has no newer page.
    /// </summary>
    /// <typeparam name="T">The type of the items.</typeparam>
    /// <param name="fetch">
    /// Fetches one page, such as
    /// <c>(paging, token) =&gt; client.Timelines.GetHomeAsync(paging: paging, cancellationToken: token)</c>.
    /// Each page is expected newest first, as Mastodon sends it.
    /// </param>
    /// <param name="newestKnownId">The ID of the newest item the caller already has.</param>
    /// <param name="maxItems">The most items to fetch; at least 1.</param>
    /// <param name="cancellationToken">Cancels the fetch.</param>
    /// <returns>
    /// The newer items, oldest first, and whether they are all of them. When the fetch stops at
    /// <paramref name="maxItems"/>, the items are the oldest ones, so a later call from the last of
    /// them continues without a gap.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxItems"/> is less than 1.</exception>
    public static async Task<GapFill<T>> FetchNewerAsync<T>(
        Func<Paging, CancellationToken, Task<Page<T>>> fetch, string newestKnownId, int maxItems,
        CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(fetch);
        ArgumentException.ThrowIfNullOrEmpty(newestKnownId);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxItems, 1);

        var items = new List<T>();
        Paging? paging = Paging.Newer(newestKnownId);

        while (paging is not null) {
            var page = await fetch(paging, cancellationToken).ConfigureAwait(false);

            if (page.Items.Count == 0) {
                break;
            }

            // A page comes newest first; the result is oldest first.
            for (var index = page.Items.Count - 1; index >= 0; index--) {
                items.Add(page.Items[index]);

                if (items.Count == maxItems) {
                    return new GapFill<T>(items, Complete: false);
                }
            }

            // A server that links a page to itself would otherwise loop forever.
            paging = page.Previous == paging ? null : page.Previous;
        }

        return new GapFill<T>(items, Complete: true);
    }

    /// <summary>
    /// Enumerates every item of a list, newest first, fetching each older page through
    /// <see cref="Page{T}.Next"/> only when the enumeration reaches it.
    /// </summary>
    /// <typeparam name="T">The type of the items.</typeparam>
    /// <param name="fetch">
    /// Fetches one page, such as
    /// <c>(paging, token) =&gt; client.Timelines.GetHomeAsync(paging: paging, cancellationToken: token)</c>.
    /// </param>
    /// <param name="start">
    /// The first page's paging, or <see langword="null"/> to start from the newest items.
    /// </param>
    /// <param name="cancellationToken">Cancels the enumeration.</param>
    /// <returns>The items, page after page, until a page is empty or has no older page.</returns>
    public static async IAsyncEnumerable<T> EnumerateAsync<T>(
        Func<Paging, CancellationToken, Task<Page<T>>> fetch, Paging? start = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(fetch);

        var paging = start ?? Paging.Latest();

        while (paging is not null) {
            var page = await fetch(paging, cancellationToken).ConfigureAwait(false);

            foreach (var item in page.Items) {
                yield return item;
            }

            paging = page.Items.Count == 0 || page.Next == paging ? null : page.Next;
        }
    }
}
