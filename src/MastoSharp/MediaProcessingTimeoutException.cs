using System.Globalization;

namespace Oire.MastoSharp;

/// <summary>
/// The server accepted an upload but did not finish processing it within
/// <see cref="Api.MediaUploadOptions.ProcessingTimeout"/>. The upload is not lost: the caller may
/// go on polling <see cref="MediaId"/> with <see cref="Api.MediaApi.GetAsync"/>, which returns
/// the attachment with its <see cref="Models.MediaAttachment.Url"/> once it is ready. Uploading
/// again would upload the file a second time, so <see cref="MastodonException.IsTransient"/> is
/// false.
/// </summary>
public sealed class MediaProcessingTimeoutException: MastodonException {
    /// <summary>Initializes the exception for a media attachment and the time waited for it.</summary>
    /// <param name="mediaId">The ID of the media attachment the server is still processing.</param>
    /// <param name="timeout">How long the upload waited for it.</param>
    public MediaProcessingTimeoutException(string mediaId, TimeSpan timeout)
        : base(string.Create(
            CultureInfo.InvariantCulture,
            $"The server did not finish processing media {mediaId} within {timeout.TotalSeconds:0.###} seconds.")) {
        MediaId = mediaId;
        Timeout = timeout;
    }

    /// <summary>Gets the ID of the media attachment the server is still processing.</summary>
    public string MediaId { get; }

    /// <summary>Gets how long the upload waited for the server to process the media.</summary>
    public TimeSpan Timeout { get; }
}
