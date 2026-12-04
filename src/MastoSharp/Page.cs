namespace Oire.MastoSharp;

/// <summary>
/// One page of a list the server pages through, with the paging of the pages beside it, read from
/// the response's <c>Link</c> header.
/// </summary>
/// <typeparam name="T">The type of the items.</typeparam>
/// <param name="Items">The page's items, newest first as the server sends them; never null.</param>
/// <param name="Next">
/// The paging of the next, older page (the header's <c>rel="next"</c>), or <see langword="null"/>
/// when there is none.
/// </param>
/// <param name="Previous">
/// The paging of the previous, newer page (the header's <c>rel="prev"</c>), or
/// <see langword="null"/> when there is none.
/// </param>
public sealed record Page<T>(IReadOnlyList<T> Items, Paging? Next, Paging? Previous);
