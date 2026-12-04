using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Tests.TestSupport;

/// <summary>
/// Sends requests through a client's pipeline before any API group exists, reading the response as
/// a <see cref="ValidationErrorDetail"/>, the one public model the library has yet.
/// </summary>
internal static class MastodonClientTestExtensions {
    public static Task<ValidationErrorDetail> GetDetailAsync(
        this MastodonClient client, string path, QueryBuilder? query = null,
        CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(path, query, MastodonJsonContext.Default.ValidationErrorDetail, cancellationToken);
}
