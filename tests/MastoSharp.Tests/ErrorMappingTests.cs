using System.Net;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests;

public class ErrorMappingTests {
    private const string Path = "/api/v1/test";
    private const string Uri = "https://social.example.com/api/v1/test";

    private readonly FakeHttpHandler handler = new();

    [Theory]
    [InlineData(400, typeof(MastodonBadRequestException), false)]
    [InlineData(401, typeof(MastodonUnauthorizedException), false)]
    [InlineData(403, typeof(MastodonForbiddenException), false)]
    [InlineData(404, typeof(MastodonNotFoundException), false)]
    [InlineData(410, typeof(MastodonNotFoundException), false)]
    [InlineData(409, typeof(MastodonConflictException), false)]
    [InlineData(422, typeof(MastodonValidationException), false)]
    [InlineData(429, typeof(MastodonRateLimitException), true)]
    [InlineData(500, typeof(MastodonServerException), true)]
    [InlineData(502, typeof(MastodonServerException), true)]
    [InlineData(503, typeof(MastodonServerException), true)]
    [InlineData(418, typeof(MastodonApiException), false)]
    public async Task EachStatus_MapsToItsException(int status, Type expectedType, bool transient) {
        handler.On(HttpMethod.Get, Uri).WithStatus((HttpStatusCode)status).WithFixture("mastodon/error.json");

        var exception = await GetFailureAsync();

        exception.Should().BeOfType(expectedType);
        var apiException = exception.Should().BeAssignableTo<MastodonApiException>().Subject;
        apiException.StatusCode.Should().Be((HttpStatusCode)status);
        apiException.Error.Should().Be("Record not found");
        apiException.ErrorDescription.Should().BeNull();
        apiException.IsTransient.Should().Be(transient);
        apiException.Message.Should().Contain(status.ToString(System.Globalization.CultureInfo.InvariantCulture))
            .And.Contain("Record not found");
    }

    [Fact]
    public async Task AnOAuthError_CarriesItsDescription() {
        handler.On(HttpMethod.Get, Uri)
            .WithStatus(HttpStatusCode.BadRequest)
            .WithBody("""{"error":"invalid_grant","error_description":"The grant is invalid."}""");

        var exception = await GetFailureAsync();

        var badRequest = exception.Should().BeOfType<MastodonBadRequestException>().Subject;
        badRequest.Error.Should().Be("invalid_grant");
        badRequest.ErrorDescription.Should().Be("The grant is invalid.");
        badRequest.Message.Should().Contain("invalid_grant").And.Contain("The grant is invalid.");
    }

    [Fact]
    public async Task A422_CarriesEachFieldsDetails() {
        handler.On(HttpMethod.Get, Uri)
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithFixture("mastodon/error-validation.json");

        var exception = await GetFailureAsync();

        var validation = exception.Should().BeOfType<MastodonValidationException>().Subject;
        validation.Error.Should().StartWith("Validation failed:");
        validation.Details.Keys.Should().BeEquivalentTo("username", "email");
        validation.Details["username"].Should().Equal(new ValidationErrorDetail {
            Error = "ERR_TAKEN",
            Description = "has already been taken",
        });
        validation.Details["email"].Select(detail => detail.Error).Should().Equal("ERR_INVALID", "ERR_BLOCKED");
    }

    [Fact]
    public async Task A410ForADeletedPost_IsANotFoundException_ThatKeepsItsStatus() {
        // GoToSocial answers 410 (Gone) for a post that was deleted, where Mastodon answers 404.
        handler.On(HttpMethod.Get, Uri).WithStatus(HttpStatusCode.Gone).WithBody("""{"error":"Gone"}""");

        var exception = await GetFailureAsync();

        var notFound = exception.Should().BeOfType<MastodonNotFoundException>().Subject;
        notFound.StatusCode.Should().Be(HttpStatusCode.Gone);
        notFound.Error.Should().Be("Gone");
        notFound.Message.Should().Contain("410");
    }

    [Fact]
    public void ANotFoundException_IsA404_UnlessGivenA410() {
        new MastodonNotFoundException("Record not found", null, null).StatusCode.Should().Be(HttpStatusCode.NotFound);
        new MastodonNotFoundException(HttpStatusCode.NotFound, null, null, null)
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        new MastodonNotFoundException(HttpStatusCode.Gone, null, null, null)
            .StatusCode.Should().Be(HttpStatusCode.Gone);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(403)]
    [InlineData(500)]
    public void ANotFoundException_RefusesAnyOtherStatus(int status) {
        var act = () => new MastodonNotFoundException((HttpStatusCode)status, null, null, null);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("statusCode");
    }

    [Fact]
    public async Task A422WithoutDetails_HasEmptyDetails() {
        handler.On(HttpMethod.Get, Uri)
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithBody("""{"error":"Invalid credentials"}""");

        var exception = await GetFailureAsync();

        exception.Should().BeOfType<MastodonValidationException>().Which.Details.Should().BeEmpty();
    }

    [Fact]
    public async Task AnErrorBodyThatIsNotJson_StillMapsByItsStatus() {
        handler.On(HttpMethod.Get, Uri)
            .WithStatus(HttpStatusCode.BadGateway)
            .WithBody("<html><body><h1>502 Bad Gateway</h1></body></html>");

        var exception = await GetFailureAsync();

        var serverException = exception.Should().BeOfType<MastodonServerException>().Subject;
        serverException.Error.Should().BeNull();
        serverException.ErrorDescription.Should().BeNull();
        serverException.IsTransient.Should().BeTrue();
    }

    [Fact]
    public async Task AnEmptyErrorBody_StillMapsByItsStatus() {
        handler.On(HttpMethod.Get, Uri).WithStatus(HttpStatusCode.Forbidden);

        var exception = await GetFailureAsync();

        exception.Should().BeOfType<MastodonForbiddenException>().Which.Error.Should().BeNull();
    }

    [Fact]
    public async Task AMalformedBody_IsAResponseException_WithTheStatusAndTheStartOfTheBody() {
        var body = "<html>" + new string('x', 1000) + "</html>";
        handler.On(HttpMethod.Get, Uri).WithBody(body);

        var exception = await GetFailureAsync();

        var responseException = exception.Should().BeOfType<MastodonResponseException>().Subject;
        responseException.StatusCode.Should().Be(HttpStatusCode.OK);
        responseException.BodyExcerpt.Should().Be(body[..512]);
        responseException.Message.Should().Contain(Path).And.NotContain("xxxx");
        responseException.IsTransient.Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[1, 2]")]
    public async Task ABodyThatIsNotTheExpectedEntity_IsAResponseException(string body) {
        handler.On(HttpMethod.Get, Uri).WithBody(body);

        var exception = await GetFailureAsync();

        exception.Should().BeOfType<MastodonResponseException>().Which.BodyExcerpt.Should().Be(body);
    }

    [Fact]
    public async Task AConnectionFailure_IsAConnectionException() {
        handler.On(HttpMethod.Get, Uri).Throws(new HttpRequestException("No such host is known."));

        var exception = await GetFailureAsync();

        var connectionException = exception.Should().BeOfType<MastodonConnectionException>().Subject;
        connectionException.IsTransient.Should().BeTrue();
        connectionException.InnerException.Should().BeOfType<HttpRequestException>();
    }

    [Fact]
    public async Task AFailureWhileReadingTheBody_IsAConnectionException_AfterTheRateLimitIsRead() {
        handler.On(HttpMethod.Get, Uri)
            .WithRateLimit(300, 120, "2026-12-04T12:05:00.000Z")
            .FailsWhileReadingTheBody(new IOException("The connection was reset."));
        var client = handler.CreateMastodonClient();

        var exception = await Record.ExceptionAsync(() => client.GetDetailAsync(Path));

        var connectionException = exception.Should().BeOfType<MastodonConnectionException>().Subject;
        connectionException.Message.Should().Contain("failed while reading the response");
        connectionException.IsTransient.Should().BeTrue();
        connectionException.InnerException.Should().NotBeNull();
        connectionException.InnerException!.GetBaseException().Should().BeOfType<IOException>();
        client.LastRateLimit!.Remaining.Should().Be(120);
    }

    [Fact]
    public async Task TheRequestTimeout_IsAConnectionException() {
        handler.On(HttpMethod.Get, Uri).WithDelay(TimeSpan.FromSeconds(10)).WithBody("{}");

        var options = new MastodonClientOptions { RequestTimeout = TimeSpan.FromMilliseconds(50) };

        var exception = await GetFailureAsync(options);

        exception.Should().BeOfType<MastodonConnectionException>().Which.Message.Should().Contain("0.05 seconds");
    }

    [Fact]
    public async Task ACallerHttpClientsOwnTimeout_IsAConnectionException() {
        handler.On(HttpMethod.Get, Uri).WithDelay(TimeSpan.FromSeconds(10)).WithBody("{}");
        using var httpClient = new HttpClient(handler, disposeHandler: false) {
            Timeout = TimeSpan.FromMilliseconds(50),
        };
        var client = new MastodonClient(
            new System.Uri("https://social.example.com"), "token",
            new MastodonClientOptions { HttpClient = httpClient });

        var exception = await Record.ExceptionAsync(() => client.GetDetailAsync(Path));

        exception.Should().BeOfType<MastodonConnectionException>();
    }

    [Fact]
    public async Task TheCallersOwnCancellation_StaysACancellation() {
        handler.On(HttpMethod.Get, Uri).WithDelay(TimeSpan.FromSeconds(10)).WithBody("{}");
        var client = handler.CreateMastodonClient();
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        var exception = await Record.ExceptionAsync(() => client.GetDetailAsync(Path, null, cancellation.Token));

        exception.Should().BeAssignableTo<OperationCanceledException>()
            .Which.CancellationToken.Should().Be(cancellation.Token);
    }

    [Fact]
    public async Task AnAlreadyCanceledToken_StaysACancellation() {
        handler.On(HttpMethod.Get, Uri).WithBody("{}");
        var client = handler.CreateMastodonClient();

        var exception = await Record.ExceptionAsync(
            () => client.GetDetailAsync(Path, null, new CancellationToken(canceled: true)));

        exception.Should().BeAssignableTo<OperationCanceledException>();
    }

    private Task<Exception?> GetFailureAsync(MastodonClientOptions? options = null) {
        var client = handler.CreateMastodonClient(options: options);

        return Record.ExceptionAsync(() => client.GetDetailAsync(Path));
    }
}
