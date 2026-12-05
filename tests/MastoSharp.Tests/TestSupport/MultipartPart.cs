namespace Oire.MastoSharp.Tests.TestSupport;

/// <summary>One part of a multipart form body, as <see cref="MultipartBody.Parse"/> reads it.</summary>
public sealed record MultipartPart(string Name, string? FileName, string? ContentType, string Content);
