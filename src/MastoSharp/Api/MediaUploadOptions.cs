namespace Oire.MastoSharp.Api;

/// <summary>
/// How <see cref="MediaApi.UploadAsync"/> waits for an upload the server is still processing,
/// and where it reports the bytes sent. Every member has a default, so <see langword="null"/>
/// options mean the defaults.
/// </summary>
public sealed record MediaUploadOptions {
    /// <summary>
    /// Gets whether to wait until the server has processed the media (the default,
    /// <see langword="true"/>), polling it, or to return the attachment the server answered with
    /// at once (<see langword="false"/>). An attachment still being processed has no
    /// <see cref="Models.MediaAttachment.Url"/>; <see cref="MediaApi.GetAsync"/> asks for it again.
    /// </summary>
    public bool WaitForProcessing { get; init; } = true;

    /// <summary>
    /// Gets the wait before the first poll of media the server is still processing. Each later
    /// wait doubles, up to <see cref="MaxPollInterval"/>. The default is one second.
    /// </summary>
    public TimeSpan PollInterval { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Gets the longest wait between two polls. The default is five seconds; a
    /// <see cref="PollInterval"/> longer than this is used as it is, without growing.
    /// </summary>
    public TimeSpan MaxPollInterval { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Gets how long to wait for the server to process the media, from its answer to the upload.
    /// The default is five minutes. Past it, the upload throws a
    /// <see cref="MediaProcessingTimeoutException"/> with the media's ID, and the caller may go on
    /// polling with <see cref="MediaApi.GetAsync"/>.
    /// </summary>
    public TimeSpan ProcessingTimeout { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Gets where to report how many bytes of <see cref="MediaUpload.Content"/> have been sent so
    /// far, or <see langword="null"/> (the default) for nowhere. The last report is the file's
    /// length from where the stream stood. A <see cref="Progress{T}"/> reports on the context it
    /// was created on, such as a user interface's thread.
    /// </summary>
    public IProgress<long>? Progress { get; init; }

    internal void Validate(string parameterName) {
        if (PollInterval <= TimeSpan.Zero) {
            throw new ArgumentException("The poll interval must be positive.", parameterName);
        }

        if (MaxPollInterval <= TimeSpan.Zero) {
            throw new ArgumentException("The longest poll interval must be positive.", parameterName);
        }

        if (ProcessingTimeout <= TimeSpan.Zero) {
            throw new ArgumentException("The processing timeout must be positive.", parameterName);
        }
    }
}
