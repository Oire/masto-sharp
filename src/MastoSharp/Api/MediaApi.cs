using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Media: uploading an image, a video, an animation or an audio track to attach to a status
/// (<see cref="PostStatusParameters.MediaIds"/>), waiting for the server to process it, and
/// reading, describing or deleting an upload before it is attached. Reached through
/// <see cref="MastodonClient.Media"/>.
/// </summary>
/// <remarks>
/// Media already attached to a status is edited through the status's edit, as Mastodon requires,
/// not through <see cref="UpdateAsync"/>.
/// </remarks>
public sealed class MediaApi {
    private const string UploadPath = "/api/v2/media";
    private const string MediaPath = "/api/v1/media";

    private static readonly MediaUploadOptions DefaultOptions = new();

    private readonly MastodonClient client;

    internal MediaApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Uploads a media file (<c>POST /api/v2/media</c>, multipart) within
    /// <see cref="MastodonClientOptions.UploadTimeout"/>, and by default waits until the server
    /// has processed it. Mastodon 3.1.3 (<see cref="Servers.ServerFeature.MediaV2"/>).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The server answers 200 for media it has processed, and 202 for media it is still
    /// processing (a video, a large image). On a 202 the upload polls
    /// <c>GET /api/v1/media/:id</c>, first after <see cref="MediaUploadOptions.PollInterval"/>
    /// and then at doubling intervals up to <see cref="MediaUploadOptions.MaxPollInterval"/>,
    /// until the server answers 200 or <see cref="MediaUploadOptions.ProcessingTimeout"/> runs
    /// out, a poll still waiting for its answer included. With <see cref="MediaUploadOptions.WaitForProcessing"/> off, it returns the 202
    /// attachment at once.
    /// </para>
    /// <para>
    /// The streams stay the caller's: the upload never disposes them. With
    /// <see cref="MastodonClientOptions.RequireMediaDescriptions"/> on, an upload without a
    /// description is refused before anything is sent.
    /// </para>
    /// </remarks>
    /// <param name="upload">The file, with its description, focal point and thumbnail.</param>
    /// <param name="options">
    /// How to wait for processing and where to report progress, or <see langword="null"/> for the
    /// defaults.
    /// </param>
    /// <param name="cancellationToken">Cancels the upload, or the wait for processing.</param>
    /// <returns>
    /// The attachment, ready to attach to a status: with its <see cref="MediaAttachment.Url"/>
    /// once processed, or without it when <see cref="MediaUploadOptions.WaitForProcessing"/> is
    /// off and the server is still processing it.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="upload"/> has an unreadable stream, an empty file name, a media type that
    /// is not one, or a focal point outside -1.0 to 1.0; its <c>Description</c> is missing while
    /// <see cref="MastodonClientOptions.RequireMediaDescriptions"/> is on (the exception names
    /// <c>Description</c>); or <paramref name="options"/> has an interval or a timeout that is not
    /// positive.
    /// </exception>
    /// <exception cref="MediaProcessingTimeoutException">
    /// The server did not finish processing the media within
    /// <see cref="MediaUploadOptions.ProcessingTimeout"/>; the exception carries its ID.
    /// </exception>
    /// <exception cref="MastodonValidationException">
    /// The server refused the file, such as a type it does not take or a file over its limit.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public async Task<MediaAttachment> UploadAsync(
        MediaUpload upload, MediaUploadOptions? options = null, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(upload);
        options ??= DefaultOptions;
        options.Validate(nameof(options));
        ValidateFile(upload.Content, upload.FileName, upload.ContentType, nameof(upload));

        if (upload.Thumbnail is { } thumbnail) {
            ValidateFile(thumbnail, nameof(upload));
        }

        ValidateFocus(upload.Focus, nameof(upload));

        if (client.Options.RequireMediaDescriptions && string.IsNullOrWhiteSpace(upload.Description)) {
            throw MissingDescription(nameof(MediaUpload.Description));
        }

        var content = new MultipartFormDataContent();
        AddFile(content, "file", upload.Content, upload.FileName, upload.ContentType, options.Progress);

        AddFile(content, "thumbnail", upload.Thumbnail);

        AddDescriptionAndFocus(content, upload.Description, upload.Focus);

        var (attachment, processed) = await client.Http
            .SendWithResponseAsync(
                HttpMethod.Post, UploadPath, content, MastodonJsonContext.Default.MediaAttachment, WithState,
                cancellationToken, client.Options.UploadTimeout)
            .ConfigureAwait(false);

        return processed || !options.WaitForProcessing
            ? attachment
            : await WaitForProcessingAsync(attachment.Id, options, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Gets a media attachment that is not yet attached to a status
    /// (<c>GET /api/v1/media/:id</c>), to see whether the server has finished processing it.
    /// </summary>
    /// <param name="id">The attachment's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The attachment: with its <see cref="MediaAttachment.Url"/> once processed, without it while
    /// the server is still processing it (which the server answers with 206).
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">
    /// The user has no such upload, or it is attached to a status already.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<MediaAttachment> GetAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(ItemPath(id), query: null, MastodonJsonContext.Default.MediaAttachment, cancellationToken);

    /// <summary>
    /// Changes the description, the focal point or the thumbnail of media not yet attached to a
    /// status (<c>PUT /api/v1/media/:id</c>, multipart). Only what is given is sent.
    /// </summary>
    /// <remarks>
    /// Media already attached to a status cannot be changed here: Mastodon takes those changes
    /// only through the status's edit, with the media's attributes.
    /// </remarks>
    /// <param name="id">The attachment's ID.</param>
    /// <param name="description">
    /// The new description (alt text), or <see langword="null"/> (the default) to leave it as it
    /// is. An empty one clears it, which
    /// <see cref="MastodonClientOptions.RequireMediaDescriptions"/> refuses.
    /// </param>
    /// <param name="focus">
    /// The new focal point, each coordinate from -1.0 to 1.0, or <see langword="null"/> (the
    /// default) to leave it as it is.
    /// </param>
    /// <param name="thumbnail">
    /// The new custom preview, or <see langword="null"/> (the default) to leave it as it is. Its
    /// stream stays the caller's. With a thumbnail, the request may take
    /// <see cref="MastodonClientOptions.UploadTimeout"/>.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The changed attachment.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="id"/> is empty; nothing is given to change; <paramref name="focus"/> is
    /// outside -1.0 to 1.0; <paramref name="thumbnail"/> has an unreadable stream, an empty file
    /// name or a media type that is not one; or <paramref name="description"/> is empty or white
    /// space while <see cref="MastodonClientOptions.RequireMediaDescriptions"/> is on.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">
    /// The user has no such upload, or it is attached to a status already.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<MediaAttachment> UpdateAsync(
        string id, string? description = null, MediaFocus? focus = null, FileUpload? thumbnail = null,
        CancellationToken cancellationToken = default) {
        var path = ItemPath(id);

        if (description is null && focus is null && thumbnail is null) {
            throw new ArgumentException("Give a description, a focal point or a thumbnail to change.");
        }

        ValidateFocus(focus, nameof(focus));

        if (thumbnail is not null) {
            ValidateFile(thumbnail, nameof(thumbnail));
        }

        if (client.Options.RequireMediaDescriptions && description is not null
            && string.IsNullOrWhiteSpace(description)) {
            throw MissingDescription(nameof(description));
        }

        var content = new MultipartFormDataContent();

        AddFile(content, "thumbnail", thumbnail);

        AddDescriptionAndFocus(content, description, focus);

        return client.Http.SendAsync(
            HttpMethod.Put, path, query: null, content, MastodonJsonContext.Default.MediaAttachment, cancellationToken,
            thumbnail is null ? null : client.Options.UploadTimeout);
    }

    /// <summary>
    /// Deletes media not yet attached to a status (<c>DELETE /api/v1/media/:id</c>), such as an
    /// upload the user removed from a draft. Mastodon 4.4
    /// (<see cref="Servers.ServerFeature.DeleteMedia"/>); a server deletes unattached uploads on
    /// its own after a while anyway.
    /// </summary>
    /// <param name="id">The attachment's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the server has deleted the media.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no such upload.</exception>
    /// <exception cref="MastodonValidationException">The media is attached to a status.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task DeleteAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(HttpMethod.Delete, ItemPath(id), query: null, content: null, cancellationToken);

    private async Task<MediaAttachment> WaitForProcessingAsync(
        string id, MediaUploadOptions options, CancellationToken cancellationToken) {
        var timeProvider = client.Options.TimeProvider;
        var started = timeProvider.GetTimestamp();
        var path = ItemPath(id);
        var longest = options.MaxPollInterval > options.PollInterval ? options.MaxPollInterval : options.PollInterval;
        var interval = options.PollInterval;

        while (true) {
            var remaining = Remaining();

            if (remaining <= TimeSpan.Zero) {
                throw new MediaProcessingTimeoutException(id, options.ProcessingTimeout);
            }

            await Task.Delay(interval < remaining ? interval : remaining, timeProvider, cancellationToken)
                .ConfigureAwait(false);

            // The poll gets only the time left, so it cannot run past the processing timeout.
            remaining = Remaining();

            if (remaining <= TimeSpan.Zero) {
                throw new MediaProcessingTimeoutException(id, options.ProcessingTimeout);
            }

            using var deadline = new CancellationTokenSource(remaining, timeProvider);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);
            MediaAttachment attachment;
            bool processed;

            try {
                (attachment, processed) = await client.Http
                    .GetWithHeadersAsync(
                        path, query: null, MastodonJsonContext.Default.MediaAttachment, WithState, linked.Token)
                    .ConfigureAwait(false);
            } catch (OperationCanceledException) when (
                deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested) {
                throw new MediaProcessingTimeoutException(id, options.ProcessingTimeout);
            }

            if (processed) {
                return attachment;
            }

            interval = interval * 2 < longest ? interval * 2 : longest;
        }

        TimeSpan Remaining() => options.ProcessingTimeout - timeProvider.GetElapsedTime(started);
    }

    // 202 (an upload) and 206 (a poll) mean the server is still processing the media.
    private static (MediaAttachment Attachment, bool Processed) WithState(
        MediaAttachment attachment, HttpResponseMessage response) =>
        (attachment, response.StatusCode is not (HttpStatusCode.Accepted or HttpStatusCode.PartialContent));

    private static string ItemPath(string id) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return $"{MediaPath}/{Uri.EscapeDataString(id)}";
    }

    internal static ArgumentException MissingDescription(string parameterName) =>
        new(
            "A media description is required (MastodonClientOptions.RequireMediaDescriptions is on), "
            + "and this one is missing, empty or white space.",
            parameterName);

    internal static void ValidateFile(Stream? stream, string? fileName, string? contentType, string parameterName) {
        if (stream is null || !stream.CanRead) {
            throw new ArgumentException("The file's stream must be readable.", parameterName);
        }

        if (string.IsNullOrWhiteSpace(fileName)) {
            throw new ArgumentException("The file needs a name.", parameterName);
        }

        if (!MediaTypeHeaderValue.TryParse(contentType, out _)) {
            throw new ArgumentException("The file's media type is missing or malformed.", parameterName);
        }
    }

    internal static void ValidateFile(FileUpload file, string parameterName) =>
        ValidateFile(file.Content, file.FileName, file.ContentType, parameterName);

    internal static void ValidateFocus(MediaFocus? focus, string parameterName) {
        if (focus is not null && (!IsCoordinate(focus.X) || !IsCoordinate(focus.Y))) {
            throw new ArgumentException("Each coordinate of a focal point runs from -1.0 to 1.0.", parameterName);
        }

        static bool IsCoordinate(double value) => value is >= -1.0 and <= 1.0;
    }

    // Adds a file part, when there is a file; a thumbnail or a profile image, which report no progress.
    internal static void AddFile(MultipartFormDataContent content, string name, FileUpload? file) {
        if (file is not null) {
            AddFile(content, name, file.Content, file.FileName, file.ContentType, progress: null);
        }
    }

    private static void AddFile(
        MultipartFormDataContent content, string name, Stream stream, string fileName, string contentType,
        IProgress<long>? progress) {
        var file = new ProgressStreamContent(stream, progress);
        file.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        content.Add(file, name, fileName);
    }

    private static void AddDescriptionAndFocus(MultipartFormDataContent content, string? description, MediaFocus? focus) {
        if (description is not null) {
            content.Add(new StringContent(description), "description");
        }

        if (focus is not null) {
            content.Add(new StringContent(FormatFocus(focus)), "focus");
        }
    }

    // Mastodon reads a focal point as "x,y", in the invariant culture.
    internal static string FormatFocus(MediaFocus focus) =>
        string.Create(CultureInfo.InvariantCulture, $"{focus.X},{focus.Y}");
}
