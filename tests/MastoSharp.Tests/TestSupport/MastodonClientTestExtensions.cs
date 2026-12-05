using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Tests.TestSupport;

/// <summary>
/// Sends a GET through a client's pipeline (<c>client.Http</c>) without any API group, reading the
/// response as a small neutral model, <see cref="ValidationErrorDetail"/>: the error-mapping,
/// rate-limit and client tests test the pipeline itself, so no group's paths or models decide
/// whether they pass.
/// </summary>
internal static class MastodonClientTestExtensions {
    public static Task<ValidationErrorDetail> GetDetailAsync(
        this MastodonClient client, string path, QueryBuilder? query = null,
        CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(path, query, MastodonJsonContext.Default.ValidationErrorDetail, cancellationToken);
}
