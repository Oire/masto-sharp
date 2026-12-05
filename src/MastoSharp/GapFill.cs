namespace Oire.MastoSharp;

/// <summary>
/// What <see cref="Pagination.FetchNewerAsync{T}"/> found newer than a known ID.
/// </summary>
/// <typeparam name="T">The type of the items.</typeparam>
/// <param name="Items">
/// The items newer than the known ID, oldest first, with no gap between them; never null.
/// </param>
/// <param name="Complete">
/// True when every newer item was fetched; false when the fetch stopped at its maximum, in which
/// case the items newer than the last one were not fetched yet.
/// </param>
public sealed record GapFill<T>(IReadOnlyList<T> Items, bool Complete);
