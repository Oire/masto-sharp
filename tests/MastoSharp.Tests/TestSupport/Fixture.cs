namespace Oire.MastoSharp.Tests.TestSupport;

/// <summary>
/// Reads the hand-written JSON fixtures under <c>Fixtures/</c>, which the build copies next to the
/// test assembly.
/// </summary>
public static class Fixture {
    /// <summary>Reads a fixture by its path under <c>Fixtures/</c>, such as <c>mastodon/status.json</c>.</summary>
    public static string Read(string relativePath) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", relativePath));
}
