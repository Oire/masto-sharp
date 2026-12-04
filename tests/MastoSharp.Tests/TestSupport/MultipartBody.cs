using System.Net.Http.Headers;

namespace Oire.MastoSharp.Tests.TestSupport;

/// <summary>
/// Reads a recorded <c>multipart/form-data</c> body into its parts, with each part's name, file
/// name, media type and content as text.
/// </summary>
public static class MultipartBody {
    private const string LineBreak = "\r\n";

    /// <summary>Reads the parts of a recorded request's multipart body, in order.</summary>
    public static IReadOnlyList<MultipartPart> Parse(RecordedRequest request) {
        var mediaType = MediaTypeHeaderValue.Parse(request.Header("Content-Type")!);
        mediaType.MediaType.Should().Be("multipart/form-data");

        var boundary = mediaType.Parameters.Single(parameter => parameter.Name == "boundary").Value!.Trim('"');
        var segments = request.Body!.Split("--" + boundary);

        // The first segment is the empty preamble, the last the closing "--".
        return segments[1..^1].Select(ParsePart).ToList();
    }

    private static MultipartPart ParsePart(string segment) {
        // Each part starts after the boundary's line break and ends before the next one's.
        var part = segment[LineBreak.Length..^LineBreak.Length];
        var headerEnd = part.IndexOf(LineBreak + LineBreak, StringComparison.Ordinal);
        var headers = part[..headerEnd].Split(LineBreak)
            .Select(line => line.Split(':', 2))
            .ToDictionary(pair => pair[0].Trim(), pair => pair[1].Trim(), StringComparer.OrdinalIgnoreCase);
        var disposition = ContentDispositionHeaderValue.Parse(headers["Content-Disposition"]);

        return new MultipartPart(
            disposition.Name!.Trim('"'),
            disposition.FileName?.Trim('"'),
            headers.GetValueOrDefault("Content-Type"),
            part[(headerEnd + (LineBreak.Length * 2))..]);
    }
}
