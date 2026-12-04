namespace Oire.MastoSharp.Json;

/// <summary>
/// A string-backed value type with known values that keeps any other value it is given (an open
/// enum), so that a value a server adds later reads instead of failing. <see cref="OpenEnumConverter{T}"/>
/// reads and writes it.
/// </summary>
/// <typeparam name="TSelf">The open enum type itself.</typeparam>
internal interface IOpenEnum<TSelf> where TSelf : struct, IOpenEnum<TSelf> {
    /// <summary>Gets the wire value, or null for the default instance.</summary>
    string? Value { get; }

    /// <summary>Creates the instance for a wire value, known or not.</summary>
    static abstract TSelf FromValue(string value);
}
