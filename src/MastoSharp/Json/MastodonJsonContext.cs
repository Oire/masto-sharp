using System.Text.Json.Serialization;
using Oire.MastoSharp.Auth;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Json;

/// <summary>
/// The source-generated JSON context for every model and request body the library reads and
/// writes. It is public so that a caller can serialize and deserialize the models (for a cache,
/// say) without reflection, which keeps a trimmed or NativeAOT application working.
/// </summary>
/// <remarks>
/// Its naming policy turns the models' PascalCase properties into Mastodon's snake_case
/// (<c>SpoilerText</c> is <c>spoiler_text</c>); numbers are also read from strings, as some
/// servers send them; members the models do not know are ignored; times read in every form the
/// servers send them (a full timestamp, a date alone, Unix seconds) and write as ISO 8601.
/// </remarks>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    NumberHandling = JsonNumberHandling.AllowReadingFromString,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip,
    Converters = [typeof(FlexibleDateConverter)])]
[JsonSerializable(typeof(Account))]
[JsonSerializable(typeof(AccountField))]
[JsonSerializable(typeof(AccountRole))]
[JsonSerializable(typeof(AccountSource))]
[JsonSerializable(typeof(AccountState))]
[JsonSerializable(typeof(ApplicationInfo))]
[JsonSerializable(typeof(AppRegistration))]
[JsonSerializable(typeof(AuthorizationRequest))]
[JsonSerializable(typeof(AuthorizationServerMetadata))]
[JsonSerializable(typeof(CredentialAccount))]
[JsonSerializable(typeof(CustomEmoji))]
[JsonSerializable(typeof(FeatureApproval))]
[JsonSerializable(typeof(Filter))]
[JsonSerializable(typeof(FilterKeyword))]
[JsonSerializable(typeof(FilterResult))]
[JsonSerializable(typeof(FilterStatus))]
[JsonSerializable(typeof(MediaAttachment))]
[JsonSerializable(typeof(MediaFocus))]
[JsonSerializable(typeof(MediaMeta))]
[JsonSerializable(typeof(MediaMetaSize))]
[JsonSerializable(typeof(OAuthToken))]
[JsonSerializable(typeof(OAuthUserInfo))]
[JsonSerializable(typeof(Poll))]
[JsonSerializable(typeof(PollOption))]
[JsonSerializable(typeof(PreviewCard))]
[JsonSerializable(typeof(PreviewCardAuthor))]
[JsonSerializable(typeof(Quote))]
[JsonSerializable(typeof(QuoteApproval))]
[JsonSerializable(typeof(Role))]
[JsonSerializable(typeof(Status))]
[JsonSerializable(typeof(StatusApplication))]
[JsonSerializable(typeof(StatusMention))]
[JsonSerializable(typeof(Tag))]
[JsonSerializable(typeof(TagHistory))]
[JsonSerializable(typeof(ValidationErrorDetail))]
public sealed partial class MastodonJsonContext: JsonSerializerContext;
