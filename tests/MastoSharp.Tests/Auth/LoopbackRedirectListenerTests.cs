using System.Net;
using System.Net.Sockets;
using Oire.MastoSharp.Auth;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Auth;

public sealed class LoopbackRedirectListenerTests: IAsyncLifetime, IDisposable {
    private const string Code = "auth-code-Yu55eM";
    private const string State = "state-Pn20rT";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private readonly CapturingLoggerProvider logs = new();
    private readonly HttpClient browser = new(new SocketsHttpHandler { UseProxy = false }) { Timeout = Patience };
    private LoopbackRedirectListener listener = null!;

    public Task InitializeAsync() {
        listener = new LoopbackRedirectListener(new MastodonClientOptions { LoggerFactory = logs });
        listener.Start();

        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await listener.DisposeAsync();

    public void Dispose() => browser.Dispose();

    [Fact]
    public void RedirectUri_IsOnTheLoopbackAddress_WithAPortAndThePath() {
        listener.RedirectUri.Scheme.Should().Be("http");
        listener.RedirectUri.Host.Should().Be("127.0.0.1");
        listener.RedirectUri.Port.Should().BePositive();
        listener.RedirectUri.AbsolutePath.Should().Be("/callback");
    }

    [Fact]
    public async Task ACustomPath_IsTheOneListenedOn() {
        await using var other = new LoopbackRedirectListener();
        other.Start("/oauth/done");

        other.RedirectUri.AbsolutePath.Should().Be("/oauth/done");
    }

    [Theory]
    [InlineData("callback")]
    [InlineData("/callback?x=1")]
    public async Task APathWithoutASlashOrWithAQuery_IsRefused(string path) {
        await using var other = new LoopbackRedirectListener();

        var act = () => other.Start(path);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public async Task RedirectUri_BeforeStart_Throws() {
        await using var other = new LoopbackRedirectListener();

        var act = () => other.RedirectUri;

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void StartingTwice_Throws() {
        var act = () => listener.Start();

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public async Task TheRedirect_ReturnsTheCode_AndServesTheSuccessPage() {
        var wait = listener.WaitForCodeAsync(State);

        using var response = await browser.GetAsync(Redirect($"code={Code}&state={State}"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("text/html");
        response.Content.Headers.ContentType.CharSet.Should().Be("utf-8");
        (await response.Content.ReadAsStringAsync()).Should().Be(listener.SuccessHtml);
        (await wait.WaitAsync(Patience)).Should().Be(Code);
    }

    [Fact]
    public async Task AnIdleConnectionOpenedFirst_DoesNotHoldUpTheRedirect() {
        var wait = listener.WaitForCodeAsync(State);
        using var idle = new TcpClient();
        await idle.ConnectAsync(IPAddress.Loopback, listener.RedirectUri.Port);

        using var response = await browser.GetAsync(Redirect($"code={Code}&state={State}"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await wait.WaitAsync(TimeSpan.FromSeconds(2))).Should().Be(Code);
    }

    [Fact]
    public async Task AStrayRequestFirst_IsAnswered404_AndTheWaitGoesOn() {
        var wait = listener.WaitForCodeAsync(State);

        using var favicon = await browser.GetAsync(new Uri(listener.RedirectUri, "/favicon.ico"));
        using var post = await browser.PostAsync(Redirect($"code={Code}&state={State}"), content: null);

        favicon.StatusCode.Should().Be(HttpStatusCode.NotFound);
        post.StatusCode.Should().Be(HttpStatusCode.NotFound);
        wait.IsCompleted.Should().BeFalse();

        using var response = await browser.GetAsync(Redirect($"state={State}&code={Code}"));

        (await wait.WaitAsync(Patience)).Should().Be(Code);
    }

    [Theory]
    [InlineData("code=" + Code + "&state=someone-else")]
    // No state at all: the usual CSRF mistake checks the state only when there is one.
    [InlineData("code=" + Code)]
    // An error from another sign-in (a stale tab reloaded) does not end this one either.
    [InlineData("error=access_denied&state=someone-else")]
    [InlineData("error=access_denied")]
    public async Task ARedirectWithAnotherStateOrNone_ServesTheErrorPage_AndTheWaitGoesOn(string query) {
        var wait = listener.WaitForCodeAsync(State);

        using var response = await browser.GetAsync(Redirect(query));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Be(listener.ErrorHtml);
        wait.IsCompleted.Should().BeFalse();

        using var redirect = await browser.GetAsync(Redirect($"code=auth-code-Zx81kQ&state={State}"));

        (await wait.WaitAsync(Patience)).Should().Be("auth-code-Zx81kQ");
        logs.Lines.Should().AllSatisfy(line => line.Should().NotContain(Code));
    }

    [Fact]
    public async Task TheRightStateWithoutACode_ServesTheErrorPage_AndThrows() {
        var wait = listener.WaitForCodeAsync(State);

        using var response = await browser.GetAsync(Redirect($"state={State}"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var exception = (await wait.Awaiting(task => task.WaitAsync(Patience)).Should()
            .ThrowAsync<OAuthAuthorizationException>()).Which;
        exception.Error.Should().BeNull();
        exception.Message.Should().Contain("code");
    }

    [Fact]
    public async Task AccessDenied_ServesTheErrorPage_AndThrows() {
        var wait = listener.WaitForCodeAsync(State);

        using var response = await browser.GetAsync(Redirect(
            $"error=access_denied&error_description=The+resource+owner+denied+the+request.&state={State}"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Be(listener.ErrorHtml);
        var exception = (await wait.Awaiting(task => task.WaitAsync(Patience)).Should()
            .ThrowAsync<OAuthAuthorizationException>()).Which;
        exception.IsAccessDenied.Should().BeTrue();
        exception.ErrorDescription.Should().Be("The resource owner denied the request.");
    }

    [Fact]
    public async Task Cancellation_EndsTheWait() {
        using var cancellation = new CancellationTokenSource();
        var wait = listener.WaitForCodeAsync(State, cancellation.Token);

        await cancellation.CancelAsync();

        await wait.Awaiting(task => task.WaitAsync(Patience)).Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task WaitForCode_BeforeStart_Throws() {
        await using var other = new LoopbackRedirectListener();

        var act = () => other.WaitForCodeAsync(State);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task ThePagesGiven_AreTheOnesServed() {
        await using var custom = new LoopbackRedirectListener { SuccessHtml = "<p>Prêt</p>", ErrorHtml = "<p>Raté</p>" };
        custom.Start();
        var wait = custom.WaitForCodeAsync(State);

        using var response = await browser.GetAsync(new Uri($"{custom.RedirectUri}?code={Code}&state={State}"));

        (await response.Content.ReadAsStringAsync()).Should().Be("<p>Prêt</p>");
        (await wait.WaitAsync(Patience)).Should().Be(Code);
    }

    [Theory]
    [InlineData(true, "Signed in", "You are signed in")]
    [InlineData(false, "Sign-in failed", "The sign-in did not complete")]
    public void TheDefaultPages_HaveALanguageATitleAndAHeading(bool success, string title, string heading) {
        var html = success ? listener.SuccessHtml : listener.ErrorHtml;

        html.Should().StartWith("<!DOCTYPE html>").And.Contain("<html lang=\"en\">").And.Contain("<meta charset=\"utf-8\">");
        html.Should().Contain($"<title>{title}</title>").And.Contain($"<h1>{heading}</h1>");
    }

    [Fact]
    public async Task TheCode_NeverReachesTheLogs() {
        var wait = listener.WaitForCodeAsync(State);

        using var stray = await browser.GetAsync(new Uri(listener.RedirectUri, $"/other?code={Code}"));
        using var response = await browser.GetAsync(Redirect($"code={Code}&state={State}"));
        await wait.WaitAsync(Patience);

        logs.Lines.Should().NotBeEmpty().And.AllSatisfy(line => line.Should().NotContain(Code).And.NotContain(State));
    }

    private Uri Redirect(string query) => new($"{listener.RedirectUri}?{query}");
}
