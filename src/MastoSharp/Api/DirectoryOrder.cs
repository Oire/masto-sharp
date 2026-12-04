namespace Oire.MastoSharp.Api;

/// <summary>
/// How the profile directory orders its accounts (<see cref="DirectoryParameters.Order"/>).
/// </summary>
public enum DirectoryOrder {
    /// <summary>The most recently active first (<c>active</c>, the server's default).</summary>
    Active,

    /// <summary>The newest accounts first (<c>new</c>).</summary>
    New,
}
