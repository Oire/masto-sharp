using System.Text.Json.Serialization;
using Oire.MastoSharp.Auth;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;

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
[JsonSerializable(typeof(AccountWarning))]
[JsonSerializable(typeof(Appeal))]
[JsonSerializable(typeof(ApplicationInfo))]
[JsonSerializable(typeof(AppRegistration))]
[JsonSerializable(typeof(AuthorizationRequest))]
[JsonSerializable(typeof(AuthorizationServerMetadata))]
[JsonSerializable(typeof(CredentialAccount))]
[JsonSerializable(typeof(CustomEmoji))]
[JsonSerializable(typeof(DomainBlock))]
[JsonSerializable(typeof(ExtendedDescription))]
[JsonSerializable(typeof(FeatureApproval))]
[JsonSerializable(typeof(Filter))]
[JsonSerializable(typeof(FilterKeyword))]
[JsonSerializable(typeof(FilterResult))]
[JsonSerializable(typeof(FilterStatus))]
[JsonSerializable(typeof(GroupedNotificationsResults))]
[JsonSerializable(typeof(Instance))]
[JsonSerializable(typeof(InstanceAccountsConfiguration))]
[JsonSerializable(typeof(InstanceActivity))]
[JsonSerializable(typeof(InstanceApiVersions))]
[JsonSerializable(typeof(InstanceCollectionsConfiguration))]
[JsonSerializable(typeof(InstanceConfiguration))]
[JsonSerializable(typeof(InstanceContact))]
[JsonSerializable(typeof(InstanceFeedAccess))]
[JsonSerializable(typeof(InstanceIcon))]
[JsonSerializable(typeof(InstanceLanguage))]
[JsonSerializable(typeof(InstanceMediaAttachmentsConfiguration))]
[JsonSerializable(typeof(InstancePleroma))]
[JsonSerializable(typeof(InstancePleromaMetadata))]
[JsonSerializable(typeof(InstancePollsConfiguration))]
[JsonSerializable(typeof(InstanceRegistrations))]
[JsonSerializable(typeof(InstanceRule))]
[JsonSerializable(typeof(InstanceRuleTranslation))]
[JsonSerializable(typeof(InstanceStatusesConfiguration))]
[JsonSerializable(typeof(InstanceThumbnail))]
[JsonSerializable(typeof(InstanceThumbnailVersions))]
[JsonSerializable(typeof(InstanceTimelinesAccess))]
[JsonSerializable(typeof(InstanceTranslationConfiguration))]
[JsonSerializable(typeof(InstanceUrls))]
[JsonSerializable(typeof(InstanceUsage))]
[JsonSerializable(typeof(InstanceUsageUsers))]
[JsonSerializable(typeof(InstanceVapid))]
[JsonSerializable(typeof(LegacyInstance))]
[JsonSerializable(typeof(LegacyInstanceStats))]
[JsonSerializable(typeof(LegacyInstanceUrls))]
[JsonSerializable(typeof(MediaAttachment))]
[JsonSerializable(typeof(MediaFocus))]
[JsonSerializable(typeof(MediaMeta))]
[JsonSerializable(typeof(MediaMetaSize))]
[JsonSerializable(typeof(Notification))]
[JsonSerializable(typeof(NotificationEmojiReaction))]
[JsonSerializable(typeof(NotificationFallback))]
[JsonSerializable(typeof(NotificationGroup))]
[JsonSerializable(typeof(OAuthToken))]
[JsonSerializable(typeof(OAuthUserInfo))]
[JsonSerializable(typeof(OEmbed))]
[JsonSerializable(typeof(PartialAccountWithAvatar))]
[JsonSerializable(typeof(Poll))]
[JsonSerializable(typeof(PollOption))]
[JsonSerializable(typeof(PreviewCard))]
[JsonSerializable(typeof(PreviewCardAuthor))]
[JsonSerializable(typeof(PrivacyPolicy))]
[JsonSerializable(typeof(Quote))]
[JsonSerializable(typeof(QuoteApproval))]
[JsonSerializable(typeof(RelationshipSeveranceEvent))]
[JsonSerializable(typeof(Report))]
[JsonSerializable(typeof(Role))]
[JsonSerializable(typeof(ServerInfo))]
[JsonSerializable(typeof(ServerVersion))]
[JsonSerializable(typeof(Status))]
[JsonSerializable(typeof(StatusApplication))]
[JsonSerializable(typeof(StatusMention))]
[JsonSerializable(typeof(Tag))]
[JsonSerializable(typeof(TagHistory))]
[JsonSerializable(typeof(TermsOfService))]
[JsonSerializable(typeof(TranslationLanguage))]
[JsonSerializable(typeof(ValidationErrorDetail))]
[JsonSerializable(typeof(IReadOnlyList<Account>))]
[JsonSerializable(typeof(IReadOnlyList<CustomEmoji>))]
[JsonSerializable(typeof(IReadOnlyList<DomainBlock>))]
[JsonSerializable(typeof(IReadOnlyList<InstanceActivity>))]
[JsonSerializable(typeof(IReadOnlyList<InstanceLanguage>))]
[JsonSerializable(typeof(IReadOnlyList<InstanceRule>))]
[JsonSerializable(typeof(IReadOnlyList<Notification>))]
[JsonSerializable(typeof(IReadOnlyList<Status>))]
[JsonSerializable(typeof(IReadOnlyList<string>))]
[JsonSerializable(typeof(IReadOnlyList<TranslationLanguage>))]
public sealed partial class MastodonJsonContext: JsonSerializerContext;
