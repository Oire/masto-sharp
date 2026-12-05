namespace Oire.MastoSharp.Servers;

/// <summary>The software a NodeInfo document names: its name and version.</summary>
internal sealed record NodeInfoSoftware {
    public string Name { get; init => field = value ?? string.Empty; } = string.Empty;

    public string Version { get; init => field = value ?? string.Empty; } = string.Empty;
}
