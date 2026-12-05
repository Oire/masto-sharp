using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Servers;

/// <summary>
/// A server's version, read from the many forms servers report: SemVer with a prerelease label
/// (<c>5.0.0-rc.3</c>) or build metadata (<c>5.0.0+glitch</c>), a git-describe build
/// (<c>3.15.2-12-gabc1234-develop</c>), build metadata after a space (<c>0.20.1 git-abc1234</c>),
/// two numbers alone (<c>2024.12</c>), and Akkoma's and Pleroma's
/// <c>2.7.2 (compatible; Akkoma 3.15.2)</c> (and Sharkey's
/// <c>3.0.0 (compatible; Sharkey 2025.4.8; like Akkoma)</c>), whose part after the name that
/// follows <c>compatible;</c> is the version.
/// </summary>
/// <remarks>
/// Versions sort as SemVer sorts them: a prerelease below its release, build metadata ignored. A
/// git-describe build is not a prerelease: it sorts at or above its release, by its
/// <see cref="CommitsSinceRelease"/>. Feature gates use <see cref="IsAtLeast"/>, which compares
/// only the three numbers.
/// </remarks>
/// <param name="Major">The major version number.</param>
/// <param name="Minor">The minor version number, 0 when the server reported none.</param>
/// <param name="Patch">The patch version number, 0 when the server reported none.</param>
[JsonConverter(typeof(ServerVersionConverter))]
public sealed partial record ServerVersion(int Major, int Minor, int Patch): IComparable<ServerVersion> {
    /// <summary>
    /// Gets the SemVer prerelease label, such as <c>beta.1</c> or <c>nightly.2026-05-01</c>, or
    /// <see langword="null"/> for a release.
    /// </summary>
    public string? Prerelease { get; init; }

    /// <summary>
    /// Gets how many commits a git-describe build is past its release (12 in
    /// <c>3.15.2-12-gabc1234-develop</c>), or <see langword="null"/> when the version is not such
    /// a build.
    /// </summary>
    public int? CommitsSinceRelease { get; init; }

    /// <summary>
    /// Gets the build metadata: the text after <c>+</c> or a space (<c>glitch</c>,
    /// <c>hometown-1.1.2</c>, <c>git-abc1234</c>), or a git-describe build's commit and branch
    /// (<c>gabc1234-develop</c>); <see langword="null"/> when there is none.
    /// </summary>
    public string? Build { get; init; }

    /// <summary>Reads a version as a server reports it.</summary>
    /// <param name="text">The version, such as <c>4.6.0-beta.1</c>.</param>
    /// <param name="version">The version read, or <see langword="null"/> when the text is not a version.</param>
    /// <returns>Whether the text is a version.</returns>
    public static bool TryParse(string? text, [NotNullWhen(true)] out ServerVersion? version) {
        version = null;

        if (string.IsNullOrWhiteSpace(text)) {
            return false;
        }

        var trimmed = text.Trim();
        var compatible = CompatiblePattern().Match(trimmed);

        if (compatible.Success) {
            trimmed = compatible.Groups["version"].Value;
        }

        if (trimmed.StartsWith('v') || trimmed.StartsWith('V')) {
            trimmed = trimmed[1..];
        }

        string? build = null;
        var buildStart = trimmed.IndexOfAny(['+', ' ']);

        if (buildStart >= 0) {
            build = trimmed[(buildStart + 1)..].Trim();
            trimmed = trimmed[..buildStart];

            if (build.Length == 0) {
                build = null;
            }
        }

        string? suffix = null;
        var suffixStart = trimmed.IndexOf('-', StringComparison.Ordinal);

        if (suffixStart >= 0) {
            suffix = trimmed[(suffixStart + 1)..];
            trimmed = trimmed[..suffixStart];

            if (suffix.Length == 0) {
                return false;
            }
        }

        var numbers = trimmed.Split('.');

        if (numbers.Length > 3) {
            return false;
        }

        var parts = new int[3];

        for (var index = 0; index < numbers.Length; index++) {
            if (numbers[index].Length == 0 || !numbers[index].All(char.IsAsciiDigit)
                || !int.TryParse(numbers[index], NumberStyles.None, CultureInfo.InvariantCulture, out parts[index])) {
                return false;
            }
        }

        string? prerelease = null;
        int? commits = null;

        if (suffix is not null) {
            var describe = GitDescribePattern().Match(suffix);

            if (describe.Success
                && int.TryParse(
                    describe.Groups["commits"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var count)) {
                commits = count;
                build = build is null ? describe.Groups["build"].Value : $"{describe.Groups["build"].Value}+{build}";
            } else {
                prerelease = suffix;
            }
        }

        version = new ServerVersion(parts[0], parts[1], parts[2]) {
            Prerelease = prerelease,
            CommitsSinceRelease = commits,
            Build = build,
        };

        return true;
    }

    /// <summary>
    /// Gets whether this version is at least the given one, comparing only the major, minor and
    /// patch numbers: a prerelease and a git-describe build both count as their release, so a
    /// <c>4.5.0-beta.1</c> passes a 4.5.0 gate.
    /// </summary>
    /// <param name="major">The major version number.</param>
    /// <param name="minor">The minor version number.</param>
    /// <param name="patch">The patch version number.</param>
    /// <returns>Whether this version's numbers are at least the given ones.</returns>
    public bool IsAtLeast(int major, int minor = 0, int patch = 0) =>
        (Major, Minor, Patch).CompareTo((major, minor, patch)) >= 0;

    /// <summary>
    /// Compares two versions as SemVer does: by the numbers, then a prerelease below its release,
    /// then by the git-describe commit count. Build metadata is ignored.
    /// </summary>
    /// <param name="other">The version to compare with.</param>
    /// <returns>
    /// Less than zero, zero, or more than zero, as this version sorts before, with or after the other.
    /// </returns>
    public int CompareTo(ServerVersion? other) {
        if (other is null) {
            return 1;
        }

        var numbers = (Major, Minor, Patch).CompareTo((other.Major, other.Minor, other.Patch));

        if (numbers != 0) {
            return numbers;
        }

        var prerelease = ComparePrerelease(Prerelease, other.Prerelease);

        return prerelease != 0 ? prerelease : (CommitsSinceRelease ?? 0).CompareTo(other.CommitsSinceRelease ?? 0);
    }

    /// <summary>
    /// Writes the version back in the form it was read, with a space before build metadata written as <c>+</c>.
    /// </summary>
    /// <returns>The version, such as <c>3.15.2-12-gabc1234-develop</c>.</returns>
    public override string ToString() {
        var builder = new StringBuilder();
        builder.Append(CultureInfo.InvariantCulture, $"{Major}.{Minor}.{Patch}");

        if (Prerelease is not null) {
            builder.Append('-').Append(Prerelease);
        }

        if (CommitsSinceRelease is { } commits) {
            builder.Append(CultureInfo.InvariantCulture, $"-{commits}-").Append(Build);
        } else if (Build is not null) {
            builder.Append('+').Append(Build);
        }

        return builder.ToString();
    }

    /// <summary>Gets whether one version sorts before another.</summary>
    /// <param name="left">The first version.</param>
    /// <param name="right">The second version.</param>
    /// <returns>Whether <paramref name="left"/> sorts before <paramref name="right"/>.</returns>
    public static bool operator <(ServerVersion? left, ServerVersion? right) => Compare(left, right) < 0;

    /// <summary>Gets whether one version sorts after another.</summary>
    /// <param name="left">The first version.</param>
    /// <param name="right">The second version.</param>
    /// <returns>Whether <paramref name="left"/> sorts after <paramref name="right"/>.</returns>
    public static bool operator >(ServerVersion? left, ServerVersion? right) => Compare(left, right) > 0;

    /// <summary>Gets whether one version sorts before another or with it.</summary>
    /// <param name="left">The first version.</param>
    /// <param name="right">The second version.</param>
    /// <returns>Whether <paramref name="left"/> sorts before <paramref name="right"/> or with it.</returns>
    public static bool operator <=(ServerVersion? left, ServerVersion? right) => Compare(left, right) <= 0;

    /// <summary>Gets whether one version sorts after another or with it.</summary>
    /// <param name="left">The first version.</param>
    /// <param name="right">The second version.</param>
    /// <returns>Whether <paramref name="left"/> sorts after <paramref name="right"/> or with it.</returns>
    public static bool operator >=(ServerVersion? left, ServerVersion? right) => Compare(left, right) >= 0;

    private static int Compare(ServerVersion? left, ServerVersion? right) =>
        left is null ? (right is null ? 0 : -1) : left.CompareTo(right);

    // SemVer's precedence: a release above a prerelease; identifiers compared one by one, numbers
    // numerically and below text, and a shorter list below a longer one it begins.
    private static int ComparePrerelease(string? left, string? right) {
        if (left is null || right is null) {
            return left is null ? (right is null ? 0 : 1) : -1;
        }

        var leftParts = left.Split('.');
        var rightParts = right.Split('.');

        for (var index = 0; index < Math.Min(leftParts.Length, rightParts.Length); index++) {
            var leftIsNumber = TryParseNumber(leftParts[index], out var leftNumber);
            var rightIsNumber = TryParseNumber(rightParts[index], out var rightNumber);

            var result = (leftIsNumber, rightIsNumber) switch {
                (true, true) => leftNumber.CompareTo(rightNumber),
                (true, false) => -1,
                (false, true) => 1,
                _ => string.CompareOrdinal(leftParts[index], rightParts[index]),
            };

            if (result != 0) {
                return result;
            }
        }

        return leftParts.Length.CompareTo(rightParts.Length);
    }

    private static bool TryParseNumber(string text, out long number) =>
        long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);

    [GeneratedRegex(@"\(compatible;\s*\S+\s+(?<version>[^)\s;]+)[^)]*\)", RegexOptions.CultureInvariant)]
    private static partial Regex CompatiblePattern();

    [GeneratedRegex(@"^(?<commits>\d+)-(?<build>g[0-9a-fA-F]{4,40}(?:-.+)?)$", RegexOptions.CultureInvariant)]
    private static partial Regex GitDescribePattern();
}
