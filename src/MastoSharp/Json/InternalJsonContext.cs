using System.Text.Json.Serialization;
using Oire.MastoSharp.Admin;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Extensions;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Push;
using Oire.MastoSharp.Servers;
using Oire.MastoSharp.Streaming;

namespace Oire.MastoSharp.Json;

/// <summary>
/// The source-generated JSON context for the library's internal wire types, such as the body of
/// an error response, which never reach a caller. They cannot be in the public
/// <see cref="MastodonJsonContext"/>, whose generated properties are public. Its options are the
/// same.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    NumberHandling = JsonNumberHandling.AllowReadingFromString,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip,
    Converters = [typeof(FlexibleDateConverter)])]
[JsonSerializable(typeof(ChatMessageBody))]
[JsonSerializable(typeof(ChatReadBody))]
[JsonSerializable(typeof(DefaultInteractionPoliciesBody))]
[JsonSerializable(typeof(Dictionary<string, string[]>))]
[JsonSerializable(typeof(AccountNoteBody))]
[JsonSerializable(typeof(AdminAccountActionBody))]
[JsonSerializable(typeof(AdminCanonicalEmailBlockBody))]
[JsonSerializable(typeof(AdminDimensionsBody))]
[JsonSerializable(typeof(AdminDomainBlockBody))]
[JsonSerializable(typeof(AdminDomainBody))]
[JsonSerializable(typeof(AdminIpBlockBody))]
[JsonSerializable(typeof(AdminMeasuresBody))]
[JsonSerializable(typeof(AdminReportUpdateBody))]
[JsonSerializable(typeof(AdminRetentionBody))]
[JsonSerializable(typeof(AdminTagBody))]
[JsonSerializable(typeof(AnnouncementReactionPayload))]
[JsonSerializable(typeof(CollectionBody))]
[JsonSerializable(typeof(CollectionItemBody))]
[JsonSerializable(typeof(DomainBlockBody))]
[JsonSerializable(typeof(EditStatusBody))]
[JsonSerializable(typeof(EmailConfirmationBody))]
[JsonSerializable(typeof(ErrorResponse))]
[JsonSerializable(typeof(FeaturedTagBody))]
[JsonSerializable(typeof(FilterBody))]
[JsonSerializable(typeof(FilterKeywordBody))]
[JsonSerializable(typeof(FilterStatusBody))]
[JsonSerializable(typeof(FollowBody))]
[JsonSerializable(typeof(ListAccountsBody))]
[JsonSerializable(typeof(LegacyFilterBody))]
[JsonSerializable(typeof(ListBody))]
[JsonSerializable(typeof(MuteBody))]
[JsonSerializable(typeof(NodeInfo))]
[JsonSerializable(typeof(NodeInfoLinks))]
[JsonSerializable(typeof(NotificationPolicyBody))]
[JsonSerializable(typeof(NotificationRequestIdsBody))]
[JsonSerializable(typeof(NotificationRequestsMerged))]
[JsonSerializable(typeof(PleromaAccountExtensions))]
[JsonSerializable(typeof(PleromaStatusExtensions))]
[JsonSerializable(typeof(PostStatusBody))]
[JsonSerializable(typeof(PushSubscriptionBody))]
[JsonSerializable(typeof(PushUpdateBody))]
[JsonSerializable(typeof(QuotePolicyBody))]
[JsonSerializable(typeof(ReblogBody))]
[JsonSerializable(typeof(RegistrationBody))]
[JsonSerializable(typeof(ReportBody))]
[JsonSerializable(typeof(RescheduleBody))]
[JsonSerializable(typeof(SaveMarkersBody))]
[JsonSerializable(typeof(TranslateBody))]
[JsonSerializable(typeof(UnreadCount))]
[JsonSerializable(typeof(UpdateCredentialsBody))]
[JsonSerializable(typeof(UpdateProfileBody))]
[JsonSerializable(typeof(VoteBody))]
[JsonSerializable(typeof(WebFingerResult))]
[JsonSerializable(typeof(WrappedAnnualReportState))]
[JsonSerializable(typeof(WrappedAsyncRefresh))]
[JsonSerializable(typeof(WrappedCollection))]
[JsonSerializable(typeof(WrappedCollectionItem))]
[JsonSerializable(typeof(WrappedCollections))]
[JsonSerializable(typeof(IReadOnlyList<ReactionAccountEntry>))]
internal sealed partial class InternalJsonContext: JsonSerializerContext;
