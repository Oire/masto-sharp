using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class ProfileTests {
    private const string UpdateCredentialsUri = "https://social.example.com/api/v1/accounts/update_credentials";
    private const string ProfileUri = "https://social.example.com/api/v1/profile";
    private const string PreferencesUri = "https://social.example.com/api/v1/preferences";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task UpdateCredentials_WithoutImages_SendsJson_WithTheSourceNested() {
        handler.On(HttpMethod.Patch, UpdateCredentialsUri).WithFixture("mastodon/credential-account.json");

        await handler.CreateMastodonClient().Accounts.UpdateCredentialsAsync(new UpdateCredentialsParameters {
            DisplayName = "Alice",
            Note = "Writes about tea and trains.",
            AvatarDescription = "A blue teapot on a windowsill.",
            Locked = true,
            Bot = false,
            Discoverable = true,
            Indexable = false,
            HideCollections = true,
            Fields = [
                new ProfileFieldParameters { Name = "Website", Value = "https://alice.example.com" },
                new ProfileFieldParameters { Name = "Pronouns", Value = "she/her" },
            ],
            Privacy = StatusVisibility.Unlisted,
            Sensitive = true,
            Language = "en",
            QuotePolicy = QuoteApprovalPolicy.Followers,
            SpoilerField = false,
            AttributionDomains = ["alice.example.com"],
        });

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Patch);
        request.Uri.AbsoluteUri.Should().Be(UpdateCredentialsUri);
        request.Header("Authorization").Should().Be("Bearer token");
        request.Header("Content-Type").Should().StartWith("application/json");
        AssertJson(
            request.Body,
            """
            {"display_name":"Alice","note":"Writes about tea and trains.",
             "avatar_description":"A blue teapot on a windowsill.","locked":true,"bot":false,"discoverable":true,
             "indexable":false,"hide_collections":true,"attribution_domains":["alice.example.com"],
             "fields_attributes":[{"name":"Website","value":"https://alice.example.com"},
                                  {"name":"Pronouns","value":"she/her"}],
             "source":{"privacy":"unlisted","sensitive":true,"language":"en","quote_policy":"followers",
                       "spoiler_field":false}}
            """);
    }

    [Fact]
    public async Task UpdateCredentials_LeavesOutEveryNullMember() {
        handler.On(HttpMethod.Patch, UpdateCredentialsUri).WithFixture("mastodon/credential-account.json");

        await handler.CreateMastodonClient().Accounts.UpdateCredentialsAsync(
            new UpdateCredentialsParameters { DisplayName = "Alice" });

        AssertJson(handler.Requests.Single().Body, """{"display_name":"Alice"}""");
    }

    [Fact]
    public async Task UpdateCredentials_WithOnlyAPostingDefault_SendsOnlyThatInTheSource() {
        handler.On(HttpMethod.Patch, UpdateCredentialsUri).WithFixture("mastodon/credential-account.json");

        await handler.CreateMastodonClient().Accounts.UpdateCredentialsAsync(
            new UpdateCredentialsParameters { Sensitive = false });

        AssertJson(handler.Requests.Single().Body, """{"source":{"sensitive":false}}""");
    }

    [Fact]
    public async Task UpdateCredentials_ReturnsTheChangedAccount() {
        handler.On(HttpMethod.Patch, UpdateCredentialsUri).WithFixture("mastodon/credential-account.json");

        var account = await handler.CreateMastodonClient().Accounts.UpdateCredentialsAsync(
            new UpdateCredentialsParameters { Locked = false });

        account.Username.Should().Be("alice");
        account.Source.Privacy.Should().Be(StatusVisibility.Unlisted);
    }

    [Fact]
    public async Task UpdateCredentials_WithAnAvatarAndFields_SendsMultipartParts() {
        handler.On(HttpMethod.Patch, UpdateCredentialsUri).WithFixture("mastodon/credential-account.json");
        using var avatar = Text("the avatar's bytes");

        await handler.CreateMastodonClient().Accounts.UpdateCredentialsAsync(new UpdateCredentialsParameters {
            DisplayName = "Alice",
            Avatar = new FileUpload { Content = avatar, FileName = "teapot.png", ContentType = "image/png" },
            AvatarDescription = "A blue teapot on a windowsill.",
            Locked = true,
            Fields = [
                new ProfileFieldParameters { Name = "Website", Value = "https://alice.example.com" },
                new ProfileFieldParameters { Name = "Pronouns", Value = "she/her" },
            ],
            Privacy = StatusVisibility.Private,
            AttributionDomains = ["alice.example.com", "example.org"],
        });

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Patch);
        request.Uri.AbsoluteUri.Should().Be(UpdateCredentialsUri);

        var parts = MultipartBody.Parse(request);
        parts.Select(part => (part.Name, part.Content)).Should().Equal(
            ("display_name", "Alice"),
            ("avatar_description", "A blue teapot on a windowsill."),
            ("locked", "true"),
            ("attribution_domains[]", "alice.example.com"),
            ("attribution_domains[]", "example.org"),
            ("fields_attributes[0][name]", "Website"),
            ("fields_attributes[0][value]", "https://alice.example.com"),
            ("fields_attributes[1][name]", "Pronouns"),
            ("fields_attributes[1][value]", "she/her"),
            ("source[privacy]", "private"),
            ("avatar", "the avatar's bytes"));
        parts[^1].Should().BeEquivalentTo(new MultipartPart("avatar", "teapot.png", "image/png", "the avatar's bytes"));
        avatar.CanRead.Should().BeTrue("the stream stays the caller's, and is not disposed");
    }

    [Fact]
    public async Task UpdateCredentials_WithAHeaderAlone_SendsOnlyTheHeader() {
        handler.On(HttpMethod.Patch, UpdateCredentialsUri).WithFixture("mastodon/credential-account.json");
        using var header = Text("the header's bytes");

        await handler.CreateMastodonClient().Accounts.UpdateCredentialsAsync(new UpdateCredentialsParameters {
            Header = new FileUpload { Content = header, FileName = "rails.jpg", ContentType = "image/jpeg" },
        });

        MultipartBody.Parse(handler.Requests.Single()).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new MultipartPart("header", "rails.jpg", "image/jpeg", "the header's bytes"));
    }

    [Fact]
    public async Task UpdateCredentials_EmptyFieldsAndDomains_AsJson_SendOneBlankFieldAndAnEmptyList() {
        handler.On(HttpMethod.Patch, UpdateCredentialsUri).WithFixture("mastodon/credential-account.json");

        await handler.CreateMastodonClient().Accounts.UpdateCredentialsAsync(
            new UpdateCredentialsParameters { Fields = [], AttributionDomains = [] });

        AssertJson(
            handler.Requests.Single().Body,
            """{"attribution_domains":[],"fields_attributes":[{"name":"","value":""}]}""");
    }

    [Fact]
    public async Task UpdateCredentials_EmptyFieldsAndDomains_AsMultipart_SendBlankParts() {
        handler.On(HttpMethod.Patch, UpdateCredentialsUri).WithFixture("mastodon/credential-account.json");
        using var header = Text("bytes");

        await handler.CreateMastodonClient().Accounts.UpdateCredentialsAsync(new UpdateCredentialsParameters {
            Header = new FileUpload { Content = header, FileName = "rails.jpg", ContentType = "image/jpeg" },
            Fields = [],
            AttributionDomains = [],
        });

        MultipartBody.Parse(handler.Requests.Single()).Select(part => (part.Name, part.Content)).Should().Equal(
            ("attribution_domains[]", ""),
            ("fields_attributes[0][name]", ""),
            ("fields_attributes[0][value]", ""),
            ("header", "bytes"));
    }

    [Fact]
    public async Task UpdateCredentials_WithNothingToChange_IsRefused_BeforeSending() {
        var act = () => handler.CreateMastodonClient().Accounts.UpdateCredentialsAsync(
            new UpdateCredentialsParameters { Privacy = new StatusVisibility(null) });

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task UpdateCredentials_WithAnUnreadableImage_IsRefused_BeforeSending() {
        var closed = Text("bytes");
        await closed.DisposeAsync();

        var act = () => handler.CreateMastodonClient().Accounts.UpdateCredentialsAsync(new UpdateCredentialsParameters {
            Avatar = new FileUpload { Content = closed, FileName = "teapot.png", ContentType = "image/png" },
        });

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task UpdateCredentials_WithANullField_IsRefused_BeforeSending() {
        var act = () => handler.CreateMastodonClient().Accounts.UpdateCredentialsAsync(
            new UpdateCredentialsParameters { Fields = [new ProfileFieldParameters { Name = "Website", Value = null! }] });

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task UpdateCredentials_ARefusedChange_IsAValidationException_WithTheDetails() {
        handler.On(HttpMethod.Patch, UpdateCredentialsUri)
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithFixture("mastodon/error-validation.json");

        var act = () => handler.CreateMastodonClient().Accounts.UpdateCredentialsAsync(
            new UpdateCredentialsParameters { DisplayName = "Alice" });

        (await act.Should().ThrowAsync<MastodonValidationException>()).Which.Details.Should().ContainKey("username");
    }

    [Fact]
    public async Task GetPreferences_ReadsTheColonSeparatedKeys() {
        handler.On(HttpMethod.Get, PreferencesUri).WithFixture("mastodon/preferences.json");

        var preferences = await handler.CreateMastodonClient().Accounts.GetPreferencesAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(PreferencesUri);
        preferences.DefaultVisibility.Should().Be(StatusVisibility.Unlisted);
        preferences.DefaultSensitive.Should().BeTrue();
        preferences.DefaultLanguage.Should().Be("en");
        preferences.DefaultQuotePolicy.Should().Be(QuoteApprovalPolicy.Followers);
        preferences.DefaultSpoilerField.Should().BeFalse();
        preferences.ExpandMedia.Should().Be(MediaDisplay.ShowAll);
        preferences.ExpandSpoilers.Should().BeTrue();
        preferences.AutoplayGifs.Should().BeFalse();
    }

    [Fact]
    public async Task GetPreferences_FromAnOlderServer_ReadsWhatItSends_AndKeepsAnUnknownValue() {
        handler.On(HttpMethod.Get, PreferencesUri).WithBody(
            """
            {"posting:default:visibility":"public","posting:default:sensitive":false,"posting:default:language":null,
             "reading:expand:media":"blur_all","reading:expand:spoilers":false}
            """);

        var preferences = await handler.CreateMastodonClient().Accounts.GetPreferencesAsync();

        preferences.DefaultVisibility.Should().Be(StatusVisibility.Public);
        preferences.DefaultLanguage.Should().BeNull();
        preferences.DefaultQuotePolicy.Value.Should().BeNull();
        preferences.DefaultSpoilerField.Should().BeNull();
        preferences.ExpandMedia.Value.Should().Be("blur_all");
        preferences.ExpandMedia.Should().NotBe(MediaDisplay.Default);
        preferences.AutoplayGifs.Should().BeNull();
    }

    [Fact]
    public async Task GetProfile_ReadsTheProfile() {
        handler.On(HttpMethod.Get, ProfileUri).WithFixture("mastodon/profile.json");

        var profile = await handler.CreateMastodonClient().Profile.GetAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(ProfileUri);
        request.Header("Authorization").Should().Be("Bearer token");

        profile.Id.Should().Be("109302436954721982");
        profile.DisplayName.Should().Be("Alice :wave:");
        profile.Note.Should().Be("Writes about tea and trains.\nhttps://alice.example.com");
        profile.Fields.Should().HaveCount(2);
        profile.Fields[0].Value.Should().Be("https://alice.example.com");
        profile.Fields[0].VerifiedAt.Should().Be(new DateTimeOffset(2026, 11, 2, 9, 15, 30, TimeSpan.Zero));
        profile.Fields[1].VerifiedAt.Should().BeNull();
        profile.FormattedNote.Should().StartWith("<p>Writes about tea and trains.<br />");
        profile.FormattedFields[0].Value.Should().StartWith("<a href=\"https://alice.example.com\"");
        profile.Avatar.Should().EndWith("/original/teapot.png");
        profile.AvatarStatic.Should().EndWith("/original/teapot.png");
        profile.AvatarDescription.Should().Be("A blue teapot on a windowsill.");
        profile.Header.Should().BeNull();
        profile.HeaderStatic.Should().BeNull();
        profile.HeaderDescription.Should().BeEmpty();
        profile.Locked.Should().BeFalse();
        profile.Bot.Should().BeFalse();
        profile.HideCollections.Should().BeNull();
        profile.Discoverable.Should().BeTrue();
        profile.Indexable.Should().BeTrue();
        profile.ShowMedia.Should().BeTrue();
        profile.ShowMediaReplies.Should().BeFalse();
        profile.ShowFeatured.Should().BeTrue();
        profile.AttributionDomains.Should().Equal("alice.example.com", "example.org");
        var tag = profile.FeaturedTags.Should().ContainSingle().Which;
        tag.Name.Should().Be("trains");
        tag.StatusesCount.Should().Be(27);
    }

    [Fact]
    public async Task GetProfile_WithoutTheFormattedFormsOrFeaturedTags_ReadsThemAsEmpty() {
        handler.On(HttpMethod.Get, ProfileUri).WithBody("""{"id":"1","display_name":"Alice","note":"Hi"}""");

        var profile = await handler.CreateMastodonClient().Profile.GetAsync();

        profile.FormattedNote.Should().BeEmpty();
        profile.FormattedFields.Should().BeEmpty();
        profile.Fields.Should().BeEmpty();
        profile.FeaturedTags.Should().BeEmpty();
        profile.AttributionDomains.Should().BeEmpty();
        profile.AvatarDescription.Should().BeEmpty();
    }

    [Fact]
    public async Task GetProfile_OnAnOlderServer_IsNotFound() {
        var act = () => handler.CreateMastodonClient().Profile.GetAsync();

        await act.Should().ThrowAsync<MastodonNotFoundException>();
        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsolutePath.Should().Be("/api/v1/profile");
    }

    [Fact]
    public async Task UpdateProfile_WithoutImages_SendsJson_WithTheProfileTabs() {
        handler.On(HttpMethod.Patch, ProfileUri).WithFixture("mastodon/profile.json");

        var profile = await handler.CreateMastodonClient().Profile.UpdateAsync(new UpdateProfileParameters {
            Note = "Writes about tea and trains.",
            HeaderDescription = "",
            ShowMedia = true,
            ShowMediaReplies = false,
            ShowFeatured = true,
            Fields = [new ProfileFieldParameters { Name = "Website", Value = "https://alice.example.com" }],
        });

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Patch);
        request.Uri.AbsoluteUri.Should().Be(ProfileUri);
        AssertJson(
            request.Body,
            """
            {"note":"Writes about tea and trains.","header_description":"","show_media":true,
             "show_media_replies":false,"show_featured":true,
             "fields_attributes":[{"name":"Website","value":"https://alice.example.com"}]}
            """);
        profile.ShowFeatured.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateProfile_WithAnAvatarAndAHeader_SendsMultipartParts() {
        handler.On(HttpMethod.Patch, ProfileUri).WithFixture("mastodon/profile.json");
        using var avatar = Text("the avatar's bytes");
        using var header = Text("the header's bytes");

        await handler.CreateMastodonClient().Profile.UpdateAsync(new UpdateProfileParameters {
            Avatar = new FileUpload { Content = avatar, FileName = "teapot.png", ContentType = "image/png" },
            Header = new FileUpload { Content = header, FileName = "rails.jpg", ContentType = "image/jpeg" },
            HeaderDescription = "Railway tracks in the snow.",
            Bot = false,
        });

        var parts = MultipartBody.Parse(handler.Requests.Single());
        parts.Select(part => (part.Name, part.Content)).Should().Equal(
            ("header_description", "Railway tracks in the snow."),
            ("bot", "false"),
            ("avatar", "the avatar's bytes"),
            ("header", "the header's bytes"));
        parts[2].FileName.Should().Be("teapot.png");
        parts[3].ContentType.Should().Be("image/jpeg");
    }

    [Fact]
    public async Task UpdateProfile_WithNothingToChange_IsRefused_BeforeSending() {
        var act = () => handler.CreateMastodonClient().Profile.UpdateAsync(new UpdateProfileParameters());

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Theory]
    [InlineData("avatar")]
    [InlineData("header")]
    public async Task DeleteAnImage_SendsADelete_AndReadsTheAccount(string image) {
        handler.On(HttpMethod.Delete, $"{ProfileUri}/{image}").WithFixture("mastodon/credential-account.json");
        var profile = handler.CreateMastodonClient().Profile;

        var account = image == "avatar" ? await profile.DeleteAvatarAsync() : await profile.DeleteHeaderAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Delete);
        request.Uri.AbsoluteUri.Should().Be($"{ProfileUri}/{image}");
        request.Body.Should().BeNull();
        account.Username.Should().Be("alice");
    }

    private static MemoryStream Text(string content) => new(Encoding.UTF8.GetBytes(content));

    private static void AssertJson(string? actual, string expected) =>
        JsonNode.DeepEquals(JsonNode.Parse(actual!), JsonNode.Parse(expected)).Should().BeTrue(actual);
}
