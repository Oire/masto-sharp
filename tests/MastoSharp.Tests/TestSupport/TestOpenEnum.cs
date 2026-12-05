using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Tests.TestSupport;

/// <summary>An open enum for testing <see cref="OpenEnumConverter{T}"/>.</summary>
internal readonly record struct TestOpenEnum(string? Value): IOpenEnum<TestOpenEnum> {
    public static TestOpenEnum Known { get; } = new("known");

    public static TestOpenEnum FromValue(string value) => new(value);
}
