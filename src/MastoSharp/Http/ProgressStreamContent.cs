using System.Buffers;
using System.Net;

namespace Oire.MastoSharp.Http;

/// <summary>
/// The content of a caller's stream, sent from the position it stood at, which reports the bytes
/// sent so far and never disposes the stream: unlike <see cref="StreamContent"/>, disposing this
/// content leaves the stream to its owner.
/// </summary>
internal sealed class ProgressStreamContent: HttpContent {
    private const int BufferSize = 81920;

    private readonly Stream stream;
    private readonly IProgress<long>? progress;
    private readonly long? startPosition;

    public ProgressStreamContent(Stream stream, IProgress<long>? progress) {
        this.stream = stream;
        this.progress = progress;
        startPosition = stream.CanSeek ? stream.Position : null;
    }

    protected override Task SerializeToStreamAsync(Stream target, TransportContext? context) =>
        SerializeToStreamAsync(target, context, CancellationToken.None);

    protected override async Task SerializeToStreamAsync(
        Stream target, TransportContext? context, CancellationToken cancellationToken) {
        // A request sent again (after a redirect, say) sends the same bytes again.
        if (startPosition is { } start && stream.Position != start) {
            stream.Position = start;
        }

        var buffer = ArrayPool<byte>.Shared.Rent(BufferSize);

        try {
            long sent = 0;
            int read;

            while ((read = await stream.ReadAsync(buffer.AsMemory(0, BufferSize), cancellationToken)
                       .ConfigureAwait(false)) > 0) {
                await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                sent += read;
                progress?.Report(sent);
            }
        } finally {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    protected override bool TryComputeLength(out long length) {
        if (startPosition is { } start) {
            length = stream.Length - start;

            return true;
        }

        length = 0;

        return false;
    }
}
