using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.Extensions.Time.Testing;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class MediaApiTests {
    private const string Base = "https://social.example.com";
    private const string UploadUri = Base + "/api/v2/media";
    private const string ImageId = "113598200000000001";
    private const string VideoId = "113598200000000002";
    private const string ImageUri = Base + "/api/v1/media/" + ImageId;
    private const string VideoUri = Base + "/api/v1/media/" + VideoId;

    private readonly FakeHttpHandler handler = new();
    private readonly FakeTimeProvider clock = new();

    public MediaApiTests() => handler.Clock = clock;

    [Fact]
    public async Task Upload_SendsTheFileDescriptionFocusAndThumbnail_AsMultipartParts() {
        handler.On(HttpMethod.Post, UploadUri).WithFixture("mastodon/media-processed.json");
        using var file = Text("the image's bytes");
        using var thumbnail = Text("the thumbnail's bytes");
        var previousCulture = CultureInfo.CurrentCulture;
        // A culture with a decimal comma: the focus must still be written with points.
        CultureInfo.CurrentCulture = new CultureInfo("fr-FR");

        try {
            await CreateClient().Media.UploadAsync(new MediaUpload {
                Content = file,
                FileName = "harbor.jpg",
                ContentType = "image/jpeg",
                Description = "Fishing boats moored in a small harbor at dawn.",
                Focus = new MediaFocus { X = 0.5, Y = -0.25 },
                Thumbnail = new FileUpload { Content = thumbnail, FileName = "cover.png", ContentType = "image/png" },
            });
        } finally {
            CultureInfo.CurrentCulture = previousCulture;
        }

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(UploadUri);
        request.Header("Authorization").Should().Be("Bearer token");

        var parts = MultipartBody.Parse(request);
        parts.Select(part => part.Name).Should().Equal("file", "thumbnail", "description", "focus");
        parts[0].Should().BeEquivalentTo(
            new MultipartPart("file", "harbor.jpg", "image/jpeg", "the image's bytes"));
        parts[1].Should().BeEquivalentTo(
            new MultipartPart("thumbnail", "cover.png", "image/png", "the thumbnail's bytes"));
        parts[2].FileName.Should().BeNull();
        parts[2].Content.Should().Be("Fishing boats moored in a small harbor at dawn.");
        parts[3].Content.Should().Be("0.5,-0.25");
    }

    [Fact]
    public async Task Upload_WithOnlyAFile_SendsOnlyTheFile() {
        handler.On(HttpMethod.Post, UploadUri).WithFixture("mastodon/media-processed.json");
        using var file = Text("bytes");

        await CreateClient().Media.UploadAsync(Image(file, description: null));

        MultipartBody.Parse(handler.Requests.Single()).Select(part => part.Name).Should().Equal("file");
    }

    [Fact]
    public async Task Upload_A200_ReturnsTheAttachment_WithoutPolling() {
        handler.On(HttpMethod.Post, UploadUri).WithFixture("mastodon/media-processed.json");
        using var file = Text("bytes");

        var attachment = await CreateClient().Media.UploadAsync(Image(file));

        handler.Requests.Should().ContainSingle();
        attachment.Id.Should().Be(ImageId);
        attachment.Type.Should().Be(MediaType.Image);
        attachment.Url.Should().EndWith("/original/harbor.jpg");
        attachment.PreviewUrl.Should().EndWith("/small/harbor.jpg");
        attachment.RemoteUrl.Should().BeNull();
        attachment.Meta!.Original!.Width.Should().Be(1600);
        attachment.Meta.Small!.Size.Should().Be("640x360");
        attachment.Meta.Focus.Should().Be(new MediaFocus { X = 0.5, Y = -0.25 });
        attachment.Description.Should().StartWith("Fishing boats");
        attachment.Blurhash.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Upload_A202_PollsWhileTheServerAnswers206_UntilItAnswers200() {
        handler.On(HttpMethod.Post, UploadUri)
            .WithStatus(HttpStatusCode.Accepted)
            .WithFixture("mastodon/media-processing.json");
        handler.On(HttpMethod.Get, VideoUri)
            .WithStatus(HttpStatusCode.PartialContent)
            .WithFixture("mastodon/media-processing.json")
            .Then(HttpStatusCode.PartialContent, "mastodon/media-processing.json")
            .Then(HttpStatusCode.OK, "mastodon/media-video-processed.json");
        using var file = Text("bytes");
        var started = clock.GetUtcNow();

        var attachment = await RunWithClockAsync(CreateClient().Media.UploadAsync(Video(file)));

        handler.Requests.Select(request => (request.Method, request.Uri.AbsoluteUri)).Should().Equal(
            (HttpMethod.Post, UploadUri), (HttpMethod.Get, VideoUri), (HttpMethod.Get, VideoUri),
            (HttpMethod.Get, VideoUri));
        // One second, then two, then four: the intervals double.
        PollTimes(started).Should().Equal(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(7));
        attachment.Id.Should().Be(VideoId);
        attachment.Type.Should().Be(MediaType.Video);
        attachment.Url.Should().EndWith("/original/waves.mp4");
        attachment.Meta!.Duration.Should().Be(12.4);
        attachment.Meta.Original!.FrameRate.Should().Be("30/1");
        attachment.Meta.AudioChannels.Should().Be("stereo");
    }

    [Fact]
    public async Task Upload_WithoutWaitingForProcessing_ReturnsThe202Attachment_AtOnce() {
        handler.On(HttpMethod.Post, UploadUri)
            .WithStatus(HttpStatusCode.Accepted)
            .WithFixture("mastodon/media-processing.json");
        using var file = Text("bytes");

        var attachment = await CreateClient().Media
            .UploadAsync(Video(file), new MediaUploadOptions { WaitForProcessing = false });

        handler.Requests.Should().ContainSingle();
        attachment.Id.Should().Be(VideoId);
        attachment.Url.Should().BeNull();
        attachment.Meta.Should().BeNull();
    }

    [Fact]
    public async Task Upload_StillProcessingAfterTheTimeout_ThrowsWithTheMediaId() {
        handler.On(HttpMethod.Post, UploadUri)
            .WithStatus(HttpStatusCode.Accepted)
            .WithFixture("mastodon/media-processing.json");
        handler.On(HttpMethod.Get, VideoUri)
            .WithStatus(HttpStatusCode.PartialContent)
            .WithFixture("mastodon/media-processing.json");
        using var file = Text("bytes");
        var options = new MediaUploadOptions { ProcessingTimeout = TimeSpan.FromSeconds(10) };
        var started = clock.GetUtcNow();

        var upload = CreateClient().Media.UploadAsync(Video(file), options);
        var act = () => RunWithClockAsync(upload);

        var exception = (await act.Should().ThrowAsync<MediaProcessingTimeoutException>()).Which;
        exception.MediaId.Should().Be(VideoId);
        exception.Timeout.Should().Be(TimeSpan.FromSeconds(10));
        exception.IsTransient.Should().BeFalse();
        exception.Message.Should().Contain(VideoId);
        (clock.GetUtcNow() - started).Should().BeGreaterThanOrEqualTo(TimeSpan.FromSeconds(10));
        // Polled after 1, 3 and 7 seconds; the last wait is cut to the time left, which leaves none
        // for another poll.
        PollTimes(started).Should().Equal(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(7));
    }

    [Fact]
    public async Task Upload_APollStillWaitingWhenTheProcessingTimeoutRunsOut_ThrowsWithTheMediaId() {
        handler.On(HttpMethod.Post, UploadUri)
            .WithStatus(HttpStatusCode.Accepted)
            .WithFixture("mastodon/media-processing.json");
        // A poll the server never answers in time; only a cancellation ends it.
        handler.On(HttpMethod.Get, VideoUri)
            .WithDelay(TimeSpan.FromHours(1))
            .WithStatus(HttpStatusCode.OK)
            .WithFixture("mastodon/media-video-processed.json");
        using var file = Text("bytes");
        var options = new MediaUploadOptions { ProcessingTimeout = TimeSpan.FromSeconds(10) };
        var started = clock.GetUtcNow();

        var act = () => RunWithClockAsync(CreateClient().Media.UploadAsync(Video(file), options));

        // The request timeout (30 seconds) would end the poll with a connection exception; the
        // processing timeout comes first.
        var exception = (await act.Should().ThrowAsync<MediaProcessingTimeoutException>()).Which;
        exception.MediaId.Should().Be(VideoId);
        exception.Timeout.Should().Be(TimeSpan.FromSeconds(10));
        (clock.GetUtcNow() - started).Should().BeGreaterThanOrEqualTo(TimeSpan.FromSeconds(10))
            .And.BeLessThan(TimeSpan.FromSeconds(11));
        PollTimes(started).Should().Equal(TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Upload_TheIntervalStopsDoubling_AtMaxPollInterval() {
        handler.On(HttpMethod.Post, UploadUri)
            .WithStatus(HttpStatusCode.Accepted)
            .WithFixture("mastodon/media-processing.json");
        handler.On(HttpMethod.Get, VideoUri)
            .WithStatus(HttpStatusCode.PartialContent)
            .WithFixture("mastodon/media-processing.json");
        using var file = Text("bytes");
        var options = new MediaUploadOptions {
            PollInterval = TimeSpan.FromSeconds(1),
            MaxPollInterval = TimeSpan.FromSeconds(2),
            ProcessingTimeout = TimeSpan.FromSeconds(10),
        };
        var started = clock.GetUtcNow();

        var act = () => RunWithClockAsync(CreateClient().Media.UploadAsync(Video(file), options));

        await act.Should().ThrowAsync<MediaProcessingTimeoutException>();
        // One second, then two each time: five polls in ten seconds, where doubling would make three.
        PollTimes(started).Should().Equal(
            TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(7),
            TimeSpan.FromSeconds(9));
    }

    // When each poll was sent, on the fake clock, counted from the start of the upload.
    private List<TimeSpan> PollTimes(DateTimeOffset started) =>
        [
            .. handler.Requests
                .Where(request => request.Method == HttpMethod.Get)
                .Select(request => request.ReceivedAt!.Value - started),
        ];

    [Fact]
    public async Task Upload_CanceledWhilePolling_ThrowsOperationCanceled() {
        handler.On(HttpMethod.Post, UploadUri)
            .WithStatus(HttpStatusCode.Accepted)
            .WithFixture("mastodon/media-processing.json");
        handler.On(HttpMethod.Get, VideoUri)
            .WithStatus(HttpStatusCode.PartialContent)
            .WithFixture("mastodon/media-processing.json");
        using var file = Text("bytes");
        using var cancellation = new CancellationTokenSource();

        var upload = CreateClient().Media.UploadAsync(Video(file), options: null, cancellation.Token);

        // Let it poll once, then cancel while it waits for the next poll.
        while (handler.Requests.Count < 2 && !upload.IsCompleted) {
            clock.Advance(TimeSpan.FromMilliseconds(500));
            await Task.Delay(5);
        }

        await cancellation.CancelAsync();
        var act = () => upload;

        (await act.Should().ThrowAsync<OperationCanceledException>())
            .Which.CancellationToken.Should().Be(cancellation.Token);
        handler.Requests.Count(request => request.Method == HttpMethod.Get).Should().Be(1);
    }

    [Fact]
    public async Task Upload_ReportsTheBytesSent_UpToTheStreamsLength_AndLeavesTheStreamOpen() {
        handler.On(HttpMethod.Post, UploadUri).WithFixture("mastodon/media-processed.json");
        // Larger than one copy buffer, so the progress is reported more than once.
        using var file = Text(new string('x', 200_000));
        var progress = new RecordingProgress();

        await CreateClient().Media.UploadAsync(Image(file), new MediaUploadOptions { Progress = progress });

        progress.Reports.Should().HaveCountGreaterThan(1).And.BeInAscendingOrder();
        progress.Reports[^1].Should().Be(200_000);
        file.CanRead.Should().BeTrue("the stream stays the caller's, and is not disposed");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t ")]
    public async Task Upload_RequiringDescriptions_RefusesOneWithout_BeforeSendingAnything(string? description) {
        using var file = Text("bytes");
        var media = CreateClient(new MastodonClientOptions { RequireMediaDescriptions = true }).Media;

        var act = () => media.UploadAsync(Image(file, description));

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("Description");
        handler.Requests.Should().BeEmpty();
        file.Position.Should().Be(0);
    }

    [Fact]
    public async Task Upload_RequiringDescriptions_LetsADescribedUploadThrough() {
        handler.On(HttpMethod.Post, UploadUri).WithFixture("mastodon/media-processed.json");
        using var file = Text("bytes");
        var media = CreateClient(new MastodonClientOptions { RequireMediaDescriptions = true }).Media;

        var attachment = await media.UploadAsync(Image(file, "Boats in a harbor."));

        attachment.Id.Should().Be(ImageId);
        handler.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task Upload_NotRequiringDescriptions_SendsOneWithout() {
        handler.On(HttpMethod.Post, UploadUri).WithFixture("mastodon/media-processed.json");
        using var file = Text("bytes");

        var attachment = await CreateClient().Media.UploadAsync(Image(file, description: null));

        attachment.Id.Should().Be(ImageId);
        handler.Requests.Should().ContainSingle();
    }

    [Theory]
    [InlineData(1.5, 0)]
    [InlineData(0, -1.01)]
    [InlineData(double.NaN, 0)]
    public async Task Upload_WithAFocusOutOfRange_IsRefused(double x, double y) {
        using var file = Text("bytes");
        var upload = Image(file) with { Focus = new MediaFocus { X = x, Y = y } };

        var act = () => CreateClient().Media.UploadAsync(upload);

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("upload");
        handler.Requests.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a media type")]
    public async Task Upload_WithAMalformedMediaType_IsRefused(string contentType) {
        using var file = Text("bytes");
        var upload = Image(file) with { ContentType = contentType };

        var act = () => CreateClient().Media.UploadAsync(upload);

        await act.Should().ThrowAsync<ArgumentException>();
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Upload_WithAPollIntervalThatIsNotPositive_IsRefused() {
        using var file = Text("bytes");

        var act = () => CreateClient().Media
            .UploadAsync(Image(file), new MediaUploadOptions { PollInterval = TimeSpan.Zero });

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("options");
    }

    [Fact]
    public async Task Upload_RefusedByTheServer_IsAValidationException() {
        handler.On(HttpMethod.Post, UploadUri)
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithBody("""{"error":"Validation failed: File content type is invalid"}""");
        using var file = Text("bytes");

        var act = () => CreateClient().Media.UploadAsync(Image(file));

        (await act.Should().ThrowAsync<MastodonValidationException>())
            .Which.Error.Should().Contain("content type");
    }

    [Fact]
    public async Task Get_SendsItsPath_AndReadsTheAttachment() {
        handler.On(HttpMethod.Get, ImageUri).WithFixture("mastodon/media-processed.json");

        var attachment = await CreateClient().Media.GetAsync(ImageId);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(ImageUri);
        attachment.Id.Should().Be(ImageId);
        attachment.Url.Should().NotBeNull();
    }

    [Fact]
    public async Task Get_WhileProcessing_ReturnsTheAttachmentWithoutItsUrl() {
        handler.On(HttpMethod.Get, VideoUri)
            .WithStatus(HttpStatusCode.PartialContent)
            .WithFixture("mastodon/media-processing.json");

        var attachment = await CreateClient().Media.GetAsync(VideoId);

        attachment.Id.Should().Be(VideoId);
        attachment.Url.Should().BeNull();
    }

    [Fact]
    public async Task Update_SendsOnlyWhatIsGiven() {
        handler.On(HttpMethod.Put, ImageUri).WithFixture("mastodon/media-processed.json");

        var attachment = await CreateClient().Media.UpdateAsync(ImageId, description: "Boats in a harbor at dawn.");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Put);
        request.Uri.AbsoluteUri.Should().Be(ImageUri);
        MultipartBody.Parse(request).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new MultipartPart("description", null, "text/plain; charset=utf-8",
                "Boats in a harbor at dawn."));
        attachment.Id.Should().Be(ImageId);
    }

    [Fact]
    public async Task Update_SendsTheFocusAndTheThumbnail() {
        handler.On(HttpMethod.Put, VideoUri).WithFixture("mastodon/media-video-processed.json");
        using var thumbnail = Text("png bytes");

        await CreateClient().Media.UpdateAsync(
            VideoId, focus: new MediaFocus { X = -1, Y = 0.125 },
            thumbnail: new FileUpload { Content = thumbnail, FileName = "cover.png", ContentType = "image/png" });

        var parts = MultipartBody.Parse(handler.Requests.Single());
        parts.Select(part => part.Name).Should().Equal("thumbnail", "focus");
        parts[0].Should().BeEquivalentTo(new MultipartPart("thumbnail", "cover.png", "image/png", "png bytes"));
        parts[1].Content.Should().Be("-1,0.125");
        thumbnail.CanRead.Should().BeTrue();
    }

    [Fact]
    public async Task Update_WithEmptyDescription_ClearsIt_WhenDescriptionsAreNotRequired() {
        handler.On(HttpMethod.Put, ImageUri).WithFixture("mastodon/media-processed.json");

        await CreateClient().Media.UpdateAsync(ImageId, description: string.Empty);

        MultipartBody.Parse(handler.Requests.Single()).Should().ContainSingle()
            .Which.Should().Match<MultipartPart>(part => part.Name == "description" && part.Content.Length == 0);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Update_RequiringDescriptions_RefusesToClearOne(string description) {
        var media = CreateClient(new MastodonClientOptions { RequireMediaDescriptions = true }).Media;

        var act = () => media.UpdateAsync(ImageId, description);

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("description");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Update_RequiringDescriptions_LeavesADescriptionNotGivenAsItIs() {
        handler.On(HttpMethod.Put, ImageUri).WithFixture("mastodon/media-processed.json");
        var media = CreateClient(new MastodonClientOptions { RequireMediaDescriptions = true }).Media;

        await media.UpdateAsync(ImageId, focus: new MediaFocus { X = 0, Y = 0 });

        MultipartBody.Parse(handler.Requests.Single()).Select(part => part.Name).Should().Equal("focus");
    }

    [Fact]
    public async Task Update_WithNothingToChange_IsRefused() {
        var act = () => CreateClient().Media.UpdateAsync(ImageId);

        await act.Should().ThrowAsync<ArgumentException>();
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Delete_SendsItsPath() {
        handler.On(HttpMethod.Delete, ImageUri).WithBody("{}");

        await CreateClient().Media.DeleteAsync(ImageId);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Delete);
        request.Uri.AbsoluteUri.Should().Be(ImageUri);
    }

    [Fact]
    public async Task AnEmptyId_IsRefused() {
        var media = CreateClient().Media;

        await FluentActions.Awaiting(() => media.GetAsync(string.Empty)).Should().ThrowAsync<ArgumentException>();
        await FluentActions.Awaiting(() => media.DeleteAsync(string.Empty)).Should().ThrowAsync<ArgumentException>();
        await FluentActions.Awaiting(() => media.UpdateAsync(string.Empty, "text")).Should()
            .ThrowAsync<ArgumentException>();
        handler.Requests.Should().BeEmpty();
    }

    private MastodonClient CreateClient(MastodonClientOptions? options = null) =>
        handler.CreateMastodonClient(options: (options ?? new MastodonClientOptions()) with { TimeProvider = clock });

    // Moves the fake clock on in small steps until the task completes, so that every delay the
    // client waits through (each poll's) passes without real waiting.
    private async Task<T> RunWithClockAsync<T>(Task<T> task) {
        for (var step = 0; !task.IsCompleted; step++) {
            step.Should().BeLessThan(10_000, "the task should complete");
            clock.Advance(TimeSpan.FromMilliseconds(100));
            await Task.Delay(1);
        }

        return await task;
    }

    private static MemoryStream Text(string content) => new(Encoding.UTF8.GetBytes(content));

    private static MediaUpload Image(Stream content, string? description = "Boats in a harbor.") => new() {
        Content = content,
        FileName = "harbor.jpg",
        ContentType = "image/jpeg",
        Description = description,
    };

    private static MediaUpload Video(Stream content) => new() {
        Content = content,
        FileName = "waves.mp4",
        ContentType = "video/mp4",
        Description = "Waves breaking on the harbor wall.",
    };
}
