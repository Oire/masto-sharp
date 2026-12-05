using System.Net;
using System.Text.Json;
using Oire.MastoSharp.Auth;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Auth;

public class MastodonAuthorizationTests {
    private const string Server = "https://social.example.com";
    private const string ClientSecret = "client-secret-Zx81kP";
    private const string AccessToken = "access-token-Qp93sD";
    private const string Code = "auth-code-Yu55eM";

    private static readonly Uri ServerUri = new(Server);
    private static readonly Uri LoopbackUri = new("http://127.0.0.1:52817/callback");

    private readonly FakeHttpHandler handler = new();
    private readonly CapturingLoggerProvider logs = new();

    [Fact]
    public async Task RegisterApp_PostsAFormWithTheRedirectUrisOnOneLineEach() {
        handler.On(HttpMethod.Post, $"{Server}/api/v1/apps").WithFixture("mastodon/app.json");

        await CreateAuthorization().RegisterAppAsync(ServerUri, Parameters());

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be($"{Server}/api/v1/apps");
        request.Header("Content-Type").Should().StartWith("application/x-www-form-urlencoded");
        request.Header("Authorization").Should().BeNull();
        OAuthRedirect.Parse(request.Body!).Should().BeEquivalentTo(new Dictionary<string, string> {
            ["client_name"] = "Teapot",
            ["redirect_uris"] = "http://127.0.0.1:52817/callback\nurn:ietf:wg:oauth:2.0:oob",
            ["scopes"] = "read write push",
            ["website"] = "https://teapot.example.org",
        });
    }

    [Fact]
    public async Task RegisterApp_ReadsTheRegistration_WithZeroAsANeverExpiringSecret() {
        handler.On(HttpMethod.Post, $"{Server}/api/v1/apps").WithFixture("mastodon/app.json");

        var app = await CreateAuthorization().RegisterAppAsync(ServerUri, Parameters());

        app.Id.Should().Be("563419");
        app.Name.Should().Be("Teapot");
        app.Website.Should().Be("https://teapot.example.org");
        app.Scopes.Should().Equal("read", "write", "push");
        app.RedirectUris.Should().Equal("http://127.0.0.1:52817/callback", "urn:ietf:wg:oauth:2.0:oob");
        app.ClientId.Should().Be("client-id-7Hq2vN");
        app.ClientSecret.Should().Be(ClientSecret);
        app.ClientSecretExpiresAt.Should().BeNull();
    }

    [Fact]
    public void AnExpiringSecret_ReadsAsATime() {
        var app = JsonSerializer.Deserialize(
            Fixture.Read("mastodon/app-expiring.json"), MastodonJsonContext.Default.AppRegistration)!;

        app.ClientSecretExpiresAt.Should().Be(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero));
        app.Website.Should().BeNull();
    }

    [Fact]
    public async Task RegisterApp_OnAServerThatListsNeitherScopesNorRedirectUris_KeepsTheRegisteredOnes() {
        handler.On(HttpMethod.Post, $"{Server}/api/v1/apps").WithBody(
            """{"id":"1","name":"Teapot","redirect_uri":"urn:ietf:wg:oauth:2.0:oob","client_id":"id","client_secret":"secret"}""");

        var app = await CreateAuthorization().RegisterAppAsync(ServerUri, Parameters());

        app.Scopes.Should().Equal("read", "write", "push");
        app.RedirectUris.Should().Equal("http://127.0.0.1:52817/callback", "urn:ietf:wg:oauth:2.0:oob");
        app.ClientSecretExpiresAt.Should().BeNull();
    }

    [Fact]
    public async Task RegisterApp_WithoutARedirectUri_IsRefusedBeforeSending() {
        var act = () => CreateAuthorization().RegisterAppAsync(ServerUri, Parameters() with { RedirectUris = [] });

        await act.Should().ThrowAsync<ArgumentException>();
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task RegisterApp_RefusedByTheServer_IsAValidationException() {
        handler.On(HttpMethod.Post, $"{Server}/api/v1/apps")
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithBody("""{"error":"Validation failed: Redirect URI must be an absolute URI."}""");

        var act = () => CreateAuthorization().RegisterAppAsync(ServerUri, Parameters());

        (await act.Should().ThrowAsync<MastodonValidationException>())
            .Which.Error.Should().Be("Validation failed: Redirect URI must be an absolute URI.");
    }

    [Fact]
    public async Task GetServerMetadata_ReadsEveryField() {
        handler.On(HttpMethod.Get, $"{Server}/.well-known/oauth-authorization-server")
            .WithFixture("mastodon/oauth-authorization-server.json");

        var metadata = await CreateAuthorization().GetServerMetadataAsync(ServerUri);

        metadata.Should().NotBeNull();
        metadata!.Issuer.Should().Be("https://social.example.com/");
        metadata.ServiceDocumentation.Should().Be("https://docs.joinmastodon.org/");
        metadata.AuthorizationEndpoint.Should().Be("https://auth.example.com/oauth/authorize");
        metadata.TokenEndpoint.Should().Be("https://auth.example.com/oauth/token");
        metadata.AppRegistrationEndpoint.Should().Be($"{Server}/api/v1/apps");
        metadata.RevocationEndpoint.Should().Be($"{Server}/oauth/revoke");
        metadata.UserInfoEndpoint.Should().Be($"{Server}/oauth/userinfo");
        metadata.ScopesSupported.Should().Contain(["read", "write:statuses", "profile", "admin:write"]);
        metadata.ResponseTypesSupported.Should().Equal("code");
        metadata.ResponseModesSupported.Should().Equal("query", "fragment", "form_post");
        metadata.CodeChallengeMethodsSupported.Should().Equal("S256");
        metadata.GrantTypesSupported.Should().Equal("authorization_code", "client_credentials");
        metadata.TokenEndpointAuthMethodsSupported.Should().Equal("client_secret_basic", "client_secret_post");
        metadata.PromptValuesSupported.Should().Equal(OAuthPrompt.Create, OAuthPrompt.Login);
    }

    [Fact]
    public async Task GetServerMetadata_BeforeMastodon50_HasNoPromptValues() {
        handler.On(HttpMethod.Get, $"{Server}/.well-known/oauth-authorization-server")
            .WithFixture("mastodon/oauth-authorization-server-no-pkce.json");

        var metadata = await CreateAuthorization().GetServerMetadataAsync(ServerUri);

        metadata!.PromptValuesSupported.Should().BeEmpty();
        metadata.CodeChallengeMethodsSupported.Should().BeEmpty();
        metadata.UserInfoEndpoint.Should().BeNull();
    }

    [Fact]
    public async Task GetServerMetadata_OnAServerWithoutIt_IsNull() {
        // No route: the fake handler answers 404, as Mastodon before 4.3 does.
        var metadata = await CreateAuthorization().GetServerMetadataAsync(ServerUri);

        metadata.Should().BeNull();
    }

    [Fact]
    public async Task GetServerMetadata_AnsweredWithAPageThatIsNotJson_IsNull() {
        handler.On(HttpMethod.Get, $"{Server}/.well-known/oauth-authorization-server")
            .WithBody("<!DOCTYPE html><html><body>Not here</body></html>");

        var metadata = await CreateAuthorization().GetServerMetadataAsync(ServerUri);

        metadata.Should().BeNull();
    }

    [Fact]
    public async Task GetServerMetadata_OnAServerError_Throws() {
        handler.On(HttpMethod.Get, $"{Server}/.well-known/oauth-authorization-server")
            .WithStatus(HttpStatusCode.ServiceUnavailable);

        var act = () => CreateAuthorization().GetServerMetadataAsync(ServerUri);

        await act.Should().ThrowAsync<MastodonServerException>();
    }

    [Fact]
    public void TheAuthorizationUrl_WithoutMetadata_UsesTheDefaultEndpoints_AndAnS256Challenge() {
        var request = MastodonAuthorization.CreateAuthorizationRequest(
            ServerUri, App(), LoopbackUri, OAuthScopes.Parse("read write"));

        request.Url.GetLeftPart(UriPartial.Path).Should().Be($"{Server}/oauth/authorize");
        request.TokenEndpoint.Should().Be(new Uri($"{Server}/oauth/token"));
        request.RedirectUri.Should().Be(LoopbackUri);
        request.CodeVerifier.Should().HaveLength(64);
        request.State.Should().HaveLength(43);
        OAuthRedirect.Parse(request.Url.Query).Should().BeEquivalentTo(new Dictionary<string, string> {
            ["response_type"] = "code",
            ["client_id"] = "client-id-7Hq2vN",
            ["redirect_uri"] = "http://127.0.0.1:52817/callback",
            ["scope"] = "read write",
            ["state"] = request.State,
            ["code_challenge"] = Pkce.CreateChallenge(request.CodeVerifier!),
            ["code_challenge_method"] = "S256",
        });
    }

    [Fact]
    public void TheAuthorizationUrl_WritesTheScopesWithEncodedSpaces() {
        var request = MastodonAuthorization.CreateAuthorizationRequest(
            ServerUri, App(), AuthorizationRequest.OutOfBandRedirectUri, OAuthScopes.Parse("read push"));

        request.Url.Query.Should().Contain("scope=read%20push")
            .And.Contain("redirect_uri=urn%3Aietf%3Awg%3Aoauth%3A2.0%3Aoob");
    }

    [Fact]
    public void EachAuthorization_HasItsOwnStateAndVerifier() {
        var first = MastodonAuthorization.CreateAuthorizationRequest(ServerUri, App(), LoopbackUri, Scopes());
        var second = MastodonAuthorization.CreateAuthorizationRequest(ServerUri, App(), LoopbackUri, Scopes());

        second.State.Should().NotBe(first.State);
        second.CodeVerifier.Should().NotBe(first.CodeVerifier);
    }

    [Fact]
    public void TheAuthorizationUrl_WithMetadata_UsesItsEndpoints() {
        var request = MastodonAuthorization.CreateAuthorizationRequest(
            ServerUri, App(), LoopbackUri, Scopes(), Metadata("mastodon/oauth-authorization-server.json"));

        request.Url.GetLeftPart(UriPartial.Path).Should().Be("https://auth.example.com/oauth/authorize");
        request.TokenEndpoint.Should().Be(new Uri("https://auth.example.com/oauth/token"));
        OAuthRedirect.Parse(request.Url.Query).Should().ContainKey("code_challenge");
    }

    [Fact]
    public async Task HttpEndpointsInTheMetadataOfAnHttpsServer_AreUsedOverHttps() {
        // A proxy that writes http:// into the server's links: the secret, the code and the
        // verifier must not go over plain HTTP.
        handler.On(HttpMethod.Post, "https://auth.example.com:8443/oauth/token").WithFixture("mastodon/token.json");
        var metadata = Metadata("mastodon/oauth-authorization-server.json") with {
            AuthorizationEndpoint = "http://auth.example.com/oauth/authorize",
            TokenEndpoint = "http://auth.example.com:8443/oauth/token",
        };

        var request = MastodonAuthorization.CreateAuthorizationRequest(ServerUri, App(), LoopbackUri, Scopes(), metadata);
        await CreateAuthorization().ExchangeCodeAsync(App(), request, Code);

        request.Url.GetLeftPart(UriPartial.Path).Should().Be("https://auth.example.com/oauth/authorize");
        request.TokenEndpoint.Should().Be(new Uri("https://auth.example.com:8443/oauth/token"));
        handler.Requests.Single().Uri.AbsoluteUri.Should().Be("https://auth.example.com:8443/oauth/token");
    }

    [Fact]
    public void HttpEndpointsInTheMetadataOfAnHttpServer_AreKept() {
        var metadata = Metadata("mastodon/oauth-authorization-server.json") with {
            AuthorizationEndpoint = "http://localhost:8080/oauth/authorize",
            TokenEndpoint = "http://localhost:8080/oauth/token",
        };

        var request = MastodonAuthorization.CreateAuthorizationRequest(
            new Uri("http://localhost:8080"), App(), LoopbackUri, Scopes(), metadata);

        request.Url.GetLeftPart(UriPartial.Path).Should().Be("http://localhost:8080/oauth/authorize");
        request.TokenEndpoint.Should().Be(new Uri("http://localhost:8080/oauth/token"));
    }

    [Fact]
    public void TheAuthorizationUrl_WithMetadataWithoutS256_SendsNoChallenge() {
        var request = MastodonAuthorization.CreateAuthorizationRequest(
            ServerUri, App(), LoopbackUri, Scopes(), Metadata("mastodon/oauth-authorization-server-no-pkce.json"));

        request.CodeVerifier.Should().BeNull();
        var query = OAuthRedirect.Parse(request.Url.Query);
        query.Should().NotContainKey("code_challenge").And.NotContainKey("code_challenge_method");
        query.Should().ContainKey("state");
    }

    [Fact]
    public void SigningUp_SendsPromptCreate_AndTheInviteCode() {
        var request = MastodonAuthorization.CreateAuthorizationRequest(
            ServerUri, App(), LoopbackUri, Scopes(),
            parameters: new AuthorizationParameters { Prompt = OAuthPrompt.Create, InviteCode = "Xy7Bq2Lm" });

        var query = OAuthRedirect.Parse(request.Url.Query);
        query["prompt"].Should().Be("create");
        query["invite_code"].Should().Be("Xy7Bq2Lm");
        query.Should().NotContainKey("force_login").And.NotContainKey("lang");
    }

    [Fact]
    public void PromptLogin_ForceLogin_AndTheLanguage_AreSent() {
        var request = MastodonAuthorization.CreateAuthorizationRequest(
            ServerUri, App(), LoopbackUri, Scopes(),
            parameters: new AuthorizationParameters { Prompt = OAuthPrompt.Login, ForceLogin = true, Language = "fr" });

        var query = OAuthRedirect.Parse(request.Url.Query);
        query["prompt"].Should().Be("login");
        query["force_login"].Should().Be("true");
        query["lang"].Should().Be("fr");
        query.Should().NotContainKey("invite_code");
    }

    [Fact]
    public async Task ExchangeCode_PostsTheCodeAndVerifier_ToTheRequestsTokenEndpoint() {
        handler.On(HttpMethod.Post, "https://auth.example.com/oauth/token").WithFixture("mastodon/token.json");
        var request = MastodonAuthorization.CreateAuthorizationRequest(
            ServerUri, App(), LoopbackUri, Scopes(), Metadata("mastodon/oauth-authorization-server.json"));

        var token = await CreateAuthorization().ExchangeCodeAsync(App(), request, Code);

        var sent = handler.Requests.Single();
        sent.Method.Should().Be(HttpMethod.Post);
        sent.Uri.AbsoluteUri.Should().Be("https://auth.example.com/oauth/token");
        sent.Header("Content-Type").Should().StartWith("application/x-www-form-urlencoded");
        OAuthRedirect.Parse(sent.Body!).Should().BeEquivalentTo(new Dictionary<string, string> {
            ["grant_type"] = "authorization_code",
            ["code"] = Code,
            ["client_id"] = "client-id-7Hq2vN",
            ["client_secret"] = ClientSecret,
            ["redirect_uri"] = "http://127.0.0.1:52817/callback",
            ["code_verifier"] = request.CodeVerifier!,
        });
        token.AccessToken.Should().Be(AccessToken);
        token.TokenType.Should().Be("Bearer");
        token.Scope.Should().Be("read write push");
        token.CreatedAt.Should().Be(new DateTimeOffset(2026, 12, 3, 12, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task ExchangeCode_WithoutAVerifier_SendsNone() {
        handler.On(HttpMethod.Post, $"{Server}/oauth/token").WithFixture("mastodon/token.json");
        var request = MastodonAuthorization.CreateAuthorizationRequest(
            ServerUri, App(), LoopbackUri, Scopes(), Metadata("mastodon/oauth-authorization-server-no-pkce.json"));

        await CreateAuthorization().ExchangeCodeAsync(App(), request, Code);

        OAuthRedirect.Parse(handler.Requests.Single().Body!).Should().NotContainKey("code_verifier");
    }

    [Fact]
    public async Task ExchangeCode_WithARefusedCode_IsABadRequest_WithTheOAuthError() {
        handler.On(HttpMethod.Post, $"{Server}/oauth/token")
            .WithStatus(HttpStatusCode.BadRequest)
            .WithFixture("mastodon/oauth-error.json");
        var request = MastodonAuthorization.CreateAuthorizationRequest(ServerUri, App(), LoopbackUri, Scopes());

        var act = () => CreateAuthorization().ExchangeCodeAsync(App(), request, Code);

        var exception = (await act.Should().ThrowAsync<MastodonBadRequestException>()).Which;
        exception.Error.Should().Be("invalid_grant");
        exception.ErrorDescription.Should().StartWith("The provided authorization grant is invalid");
        exception.Message.Should().NotContain(Code).And.NotContain(ClientSecret);
    }

    [Fact]
    public async Task ATokenResponseThatCannotBeRead_KeepsNoExcerptOfItsBody() {
        // A scope sent as an array: the body holds the token, which must not reach BodyExcerpt.
        handler.On(HttpMethod.Post, $"{Server}/oauth/token")
            .WithBody($$"""{"access_token":"{{AccessToken}}","token_type":"Bearer","scope":["read"],"created_at":1}""");

        var act = () => CreateAuthorization().GetAppTokenAsync(ServerUri, App(), OAuthScopes.Parse("read"));

        var exception = (await act.Should().ThrowAsync<MastodonResponseException>()).Which;
        exception.BodyExcerpt.Should().BeEmpty();
        exception.Message.Should().NotContain(AccessToken);
    }

    [Fact]
    public async Task AnAppRegistrationThatCannotBeRead_KeepsNoExcerptOfItsBody() {
        handler.On(HttpMethod.Post, $"{Server}/api/v1/apps")
            .WithBody($$"""{"id":"1","name":["Sample"],"client_id":"client-id-7Hq2vN","client_secret":"{{ClientSecret}}"}""");

        var act = () => CreateAuthorization().RegisterAppAsync(ServerUri, Parameters());

        var exception = (await act.Should().ThrowAsync<MastodonResponseException>()).Which;
        exception.BodyExcerpt.Should().BeEmpty();
        exception.Message.Should().NotContain(ClientSecret);
    }

    [Fact]
    public async Task GetAppToken_UsesTheClientCredentialsGrant() {
        handler.On(HttpMethod.Post, $"{Server}/oauth/token").WithFixture("mastodon/token.json");

        var token = await CreateAuthorization().GetAppTokenAsync(ServerUri, App(), OAuthScopes.Parse("read write"));

        OAuthRedirect.Parse(handler.Requests.Single().Body!).Should().BeEquivalentTo(new Dictionary<string, string> {
            ["grant_type"] = "client_credentials",
            ["client_id"] = "client-id-7Hq2vN",
            ["client_secret"] = ClientSecret,
            ["scope"] = "read write",
        });
        token.AccessToken.Should().Be(AccessToken);
    }

    [Fact]
    public async Task RevokeToken_PostsTheTokenWithTheClientCredentials() {
        handler.On(HttpMethod.Post, $"{Server}/oauth/revoke").WithBody("{}");

        await CreateAuthorization().RevokeTokenAsync(ServerUri, App(), AccessToken);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be($"{Server}/oauth/revoke");
        request.Header("Authorization").Should().BeNull();
        OAuthRedirect.Parse(request.Body!).Should().BeEquivalentTo(new Dictionary<string, string> {
            ["client_id"] = "client-id-7Hq2vN",
            ["client_secret"] = ClientSecret,
            ["token"] = AccessToken,
        });
    }

    [Fact]
    public async Task RevokeToken_NotTheAppsToken_IsForbidden() {
        handler.On(HttpMethod.Post, $"{Server}/oauth/revoke")
            .WithStatus(HttpStatusCode.Forbidden)
            .WithBody("""{"error":"unauthorized_client","error_description":"You are not authorized to revoke this token"}""");

        var act = () => CreateAuthorization().RevokeTokenAsync(ServerUri, App(), AccessToken);

        (await act.Should().ThrowAsync<MastodonForbiddenException>()).Which.Error.Should().Be("unauthorized_client");
    }

    [Fact]
    public async Task VerifyApp_SendsTheToken_AndReadsTheApp() {
        handler.On(HttpMethod.Get, $"{Server}/api/v1/apps/verify_credentials").WithFixture("mastodon/application.json");

        var app = await CreateAuthorization().VerifyAppAsync(ServerUri, AccessToken);

        handler.Requests.Single().Header("Authorization").Should().Be($"Bearer {AccessToken}");
        app.Id.Should().Be("563419");
        app.Name.Should().Be("Teapot");
        app.Website.Should().Be("https://teapot.example.org");
        app.Scopes.Should().Equal("read", "write", "push");
        app.RedirectUris.Should().Equal("urn:ietf:wg:oauth:2.0:oob");
    }

    [Fact]
    public async Task GetUserInfo_SendsTheToken_AndReadsTheClaims() {
        handler.On(HttpMethod.Get, $"{Server}/oauth/userinfo").WithFixture("mastodon/oauth-userinfo.json");

        var userInfo = await CreateAuthorization().GetUserInfoAsync(ServerUri, AccessToken);

        handler.Requests.Single().Header("Authorization").Should().Be($"Bearer {AccessToken}");
        userInfo.Issuer.Should().Be("https://social.example.com/");
        userInfo.Subject.Should().Be("https://social.example.com/users/alice");
        userInfo.Name.Should().Be("Alice :wave:");
        userInfo.PreferredUsername.Should().Be("alice");
        userInfo.Profile.Should().Be("https://social.example.com/@alice");
        userInfo.Picture.Should().Be("https://files.example.com/accounts/avatars/alice/original/a1.png");
    }

    [Theory]
    [InlineData("auth-code-Yu55eM")]
    [InlineData("  auth-code-Yu55eM \r\n")]
    [InlineData("http://127.0.0.1:52817/callback?code=auth-code-Yu55eM&state=abc")]
    [InlineData(" https://app.example.org/done?state=abc&code=auth-code-Yu55eM#top ")]
    [InlineData("code=auth-code-Yu55eM&state=abc")]
    public void ParseCode_ReadsABareCodeOrAPastedAddress(string pasted) =>
        MastodonAuthorization.ParseCode(pasted).Should().Be(Code);

    [Fact]
    public void ParseCode_OfAnErrorAddress_ThrowsWithTheError() {
        var act = () => MastodonAuthorization.ParseCode(
            "http://127.0.0.1:52817/callback?error=access_denied&error_description=The+resource+owner+denied+the+request.");

        var exception = act.Should().Throw<OAuthAuthorizationException>().Which;
        exception.Error.Should().Be("access_denied");
        exception.IsAccessDenied.Should().BeTrue();
        exception.ErrorDescription.Should().Be("The resource owner denied the request.");
    }

    [Fact]
    public void ParseCode_OfAnAddressWithoutACode_Throws() {
        var act = () => MastodonAuthorization.ParseCode("https://app.example.org/done?state=abc");

        act.Should().Throw<OAuthAuthorizationException>().Which.Error.Should().BeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ParseCode_OfNothing_IsAnArgumentException(string pasted) {
        var act = () => MastodonAuthorization.ParseCode(pasted);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public async Task NoSecret_ReachesTheLogs_OrAnyToString() {
        handler.On(HttpMethod.Post, $"{Server}/api/v1/apps").WithFixture("mastodon/app.json");
        handler.On(HttpMethod.Post, $"{Server}/oauth/token").WithFixture("mastodon/token.json");
        handler.On(HttpMethod.Post, $"{Server}/oauth/revoke").WithBody("{}");
        var authorization = CreateAuthorization();

        var app = await authorization.RegisterAppAsync(ServerUri, Parameters());
        var request = MastodonAuthorization.CreateAuthorizationRequest(ServerUri, app, LoopbackUri, Scopes());
        var token = await authorization.ExchangeCodeAsync(app, request, Code);
        await authorization.RevokeTokenAsync(ServerUri, app, token.AccessToken);

        string[] secrets = [ClientSecret, AccessToken, Code, request.CodeVerifier!];
        logs.Lines.Should().NotBeEmpty();

        foreach (var text in logs.Lines.Concat([app.ToString(), token.ToString(), request.ToString()])) {
            foreach (var secret in secrets) {
                text.Should().NotContain(secret);
            }
        }

        app.ToString().Should().Contain("client-id-7Hq2vN");
        token.ToString().Should().Contain("read write push");
        request.ToString().Should().Contain(request.State);
    }

    [Theory]
    [InlineData("mastodon/app.json")]
    [InlineData("mastodon/app-expiring.json")]
    public void AnAppRegistration_RoundTrips(string fixture) =>
        AssertRoundTrips(fixture, MastodonJsonContext.Default.AppRegistration);

    [Fact]
    public void TheOtherSignInModels_RoundTrip() {
        AssertRoundTrips("mastodon/token.json", MastodonJsonContext.Default.OAuthToken);
        AssertRoundTrips("mastodon/application.json", MastodonJsonContext.Default.ApplicationInfo);
        AssertRoundTrips("mastodon/oauth-userinfo.json", MastodonJsonContext.Default.OAuthUserInfo);
        AssertRoundTrips("mastodon/oauth-authorization-server.json", MastodonJsonContext.Default.AuthorizationServerMetadata);
        AssertRoundTrips(
            "mastodon/oauth-authorization-server-no-pkce.json", MastodonJsonContext.Default.AuthorizationServerMetadata);
    }

    [Fact]
    public void AnAuthorizationRequest_SurvivesSerialization_ForAnAppThatKeepsIt() {
        var request = MastodonAuthorization.CreateAuthorizationRequest(ServerUri, App(), LoopbackUri, Scopes());

        var json = JsonSerializer.Serialize(request, MastodonJsonContext.Default.AuthorizationRequest);
        var read = JsonSerializer.Deserialize(json, MastodonJsonContext.Default.AuthorizationRequest)!;

        read.Should().Be(request);
        json.Should().Contain("\"code_verifier\"").And.Contain("\"token_endpoint\"");
    }

    [Fact]
    public void TheNeverExpiringSecret_WritesBackAsZero() {
        var app = JsonSerializer.Deserialize(Fixture.Read("mastodon/app.json"), MastodonJsonContext.Default.AppRegistration)!;

        using var json = JsonDocument.Parse(JsonSerializer.Serialize(app, MastodonJsonContext.Default.AppRegistration));

        json.RootElement.GetProperty("client_secret_expires_at").GetInt64().Should().Be(0);
    }

    private MastodonAuthorization CreateAuthorization() =>
        new(new MastodonClientOptions { HttpClient = handler.CreateClient(), LoggerFactory = logs });

    private static AppRegistrationParameters Parameters() => new() {
        ClientName = "Teapot",
        RedirectUris = [LoopbackUri, AuthorizationRequest.OutOfBandRedirectUri],
        Scopes = new OAuthScopes(OAuthScopes.Read, OAuthScopes.Write, OAuthScopes.Push),
        Website = "https://teapot.example.org",
    };

    private static AppRegistration App() =>
        JsonSerializer.Deserialize(Fixture.Read("mastodon/app.json"), MastodonJsonContext.Default.AppRegistration)!;

    private static OAuthScopes Scopes() => new(OAuthScopes.Read, OAuthScopes.Write);

    private static AuthorizationServerMetadata Metadata(string fixture) =>
        JsonSerializer.Deserialize(Fixture.Read(fixture), MastodonJsonContext.Default.AuthorizationServerMetadata)!;

    private static void AssertRoundTrips<T>(string fixture, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> typeInfo) {
        var first = JsonSerializer.Serialize(JsonSerializer.Deserialize(Fixture.Read(fixture), typeInfo)!, typeInfo);
        var second = JsonSerializer.Serialize(JsonSerializer.Deserialize(first, typeInfo)!, typeInfo);

        second.Should().Be(first);
    }
}
