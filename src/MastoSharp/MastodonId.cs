namespace Oire.MastoSharp;

/// <summary>
/// Orders the IDs servers give their items. IDs are strings and stay strings: Mastodon's are
/// numbers too large for many languages, GoToSocial's are ULIDs and Pleroma's are flake IDs, so
/// never parse one to a number.
/// </summary>
public static class MastodonId {
    /// <summary>
    /// Gets a comparer that orders IDs as <see cref="Compare"/> does, oldest first.
    /// </summary>
    public static IComparer<string?> Comparer { get; } = Comparer<string?>.Create(Compare);

    /// <summary>
    /// Compares two IDs: numeric IDs by length, then character by character; any other pair
    /// (ULIDs, flake IDs, or a numeric ID beside another kind) character by character, ordinally.
    /// <see langword="null"/> comes before every ID.
    /// </summary>
    /// <param name="x">The first ID.</param>
    /// <param name="y">The second ID.</param>
    /// <returns>
    /// Less than zero when <paramref name="x"/> is older, zero when the IDs are equal, more than
    /// zero when <paramref name="x"/> is newer.
    /// </returns>
    public static int Compare(string? x, string? y) {
        if (x is null || y is null) {
            return x is null ? (y is null ? 0 : -1) : 1;
        }

        if (IsNumeric(x) && IsNumeric(y) && x.Length != y.Length) {
            return x.Length.CompareTo(y.Length);
        }

        return string.CompareOrdinal(x, y);
    }

    private static bool IsNumeric(string id) => id.Length > 0 && !id.AsSpan().ContainsAnyExceptInRange('0', '9');
}
