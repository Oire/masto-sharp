# API coverage

Every method and entity on docs.joinmastodon.org's *Methods* and *Entities* pages, as of
Mastodon 5.0, grouped as the documentation groups them, each with the C# member or type that
covers it and the task of [the plan](plans/001-mastosharp-library.md) that adds it. A second part
lists the extensions the other servers add.

A ticked line names the member or type that covers it and the task that added it. An unticked
line says why it is not covered: *not planned* marks an endpoint the documentation lists as
removed, or deprecated with a replacement (each confirmed at Task 33), and *not covered* marks an
extension, or a part of one, that the library leaves out. The list was written from the
documentation's source (the `mastodon/documentation` repository) on 2026-12-04.

The C# names are those the plan gives, on the `MastodonClient` property of each API group
(`Timelines.GetHomeAsync` is `MastodonClient.Timelines.GetHomeAsync`). Four paths below spell
"favorite" the British way on the wire; they are described in words here, and their exact
spelling lives in one place, `Http/WireNames.cs`.

## Part 1: Mastodon

### Methods

#### Apps and sign-in

- [x] `POST /api/v1/apps`: `MastodonAuthorization.RegisterAppAsync` (Task 5)
- [x] `GET /api/v1/apps/verify_credentials`: `MastodonAuthorization.VerifyAppAsync`, returning `ApplicationInfo` (Task 5)
- [x] `GET /oauth/authorize` (`prompt`, `invite_code` and `force_login` included): `MastodonAuthorization.CreateAuthorizationRequest` (Task 5)
- [x] `POST /oauth/token` (`authorization_code`): `MastodonAuthorization.ExchangeCodeAsync` (Task 5)
- [x] `POST /oauth/token` (`client_credentials`): `MastodonAuthorization.GetAppTokenAsync` (Task 5)
- [x] `POST /oauth/revoke`: `MastodonAuthorization.RevokeTokenAsync` (Task 5)
- [x] `GET /oauth/userinfo` (4.4): `MastodonAuthorization.GetUserInfoAsync`, returning `OAuthUserInfo` (Task 5)
- [x] `GET /.well-known/oauth-authorization-server`: `MastodonAuthorization.GetServerMetadataAsync` (Task 5)
- [x] `POST /api/v1/emails/confirmations`: `Accounts.ResendConfirmationEmailAsync` (Task 16)

#### Accounts

- [x] `POST /api/v1/accounts` (deprecated in 5.0, still used by other servers): `Accounts.RegisterAsync` (Task 16)
- [x] `GET /api/v1/accounts/verify_credentials` (`allow_nonfunctional` included): `Accounts.VerifyCredentialsAsync` (Task 5)
- [x] `PATCH /api/v1/accounts/update_credentials`: `Accounts.UpdateCredentialsAsync`, with `UpdateCredentialsParameters` (Task 17)
- [x] `GET /api/v1/accounts/:id`: `Accounts.GetAsync` (Task 16)
- [x] `GET /api/v1/accounts`: `Accounts.GetManyAsync` (Task 16)
- [x] `GET /api/v1/accounts/:id/statuses`: `Accounts.GetStatusesAsync` (Task 7)
- [x] `GET /api/v1/accounts/:id/followers`: `Accounts.GetFollowersAsync` (Task 16)
- [x] `GET /api/v1/accounts/:id/following`: `Accounts.GetFollowingAsync` (Task 16)
- [x] `GET /api/v1/accounts/:id/featured_tags`: `Accounts.GetFeaturedTagsAsync` (Task 16)
- [x] `GET /api/v1/accounts/:id/lists`: `Accounts.GetListsContainingAsync` (Task 16)
- [x] `POST /api/v1/accounts/:id/follow`: `Accounts.FollowAsync` (Task 16)
- [x] `POST /api/v1/accounts/:id/unfollow`: `Accounts.UnfollowAsync` (Task 16)
- [x] `POST /api/v1/accounts/:id/remove_from_followers`: `Accounts.RemoveFromFollowersAsync` (Task 16)
- [x] `POST /api/v1/accounts/:id/block`: `Accounts.BlockAsync` (Task 16)
- [x] `POST /api/v1/accounts/:id/unblock`: `Accounts.UnblockAsync` (Task 16)
- [x] `POST /api/v1/accounts/:id/mute`: `Accounts.MuteAsync` (Task 16)
- [x] `POST /api/v1/accounts/:id/unmute`: `Accounts.UnmuteAsync` (Task 16)
- [x] `POST /api/v1/accounts/:id/pin` (deprecated): the fallback of `Accounts.EndorseAsync` (Task 16)
- [x] `POST /api/v1/accounts/:id/unpin` (deprecated): the fallback of `Accounts.UnendorseAsync` (Task 16)
- [x] `GET /api/v1/accounts/:id/endorsements`: `Accounts.GetEndorsementsAsync` (Task 16)
- [x] `POST /api/v1/accounts/:id/endorse`: `Accounts.EndorseAsync` (Task 16)
- [x] `POST /api/v1/accounts/:id/unendorse`: `Accounts.UnendorseAsync` (Task 16)
- [x] `POST /api/v1/accounts/:id/note`: `Accounts.SetNoteAsync` (Task 16)
- [x] `GET /api/v1/accounts/relationships`: `Accounts.GetRelationshipsAsync` (Task 16)
- [x] `GET /api/v1/accounts/familiar_followers`: `Accounts.GetFamiliarFollowersAsync` (Task 16)
- [x] `GET /api/v1/accounts/search`: `Accounts.SearchAsync` (Task 16)
- [x] `GET /api/v1/accounts/lookup`: `Accounts.LookupAsync` (Task 16)
- [ ] `GET /api/v1/accounts/:id/identity_proofs` (deprecated in 3.5): not planned, identity proofs are gone: Mastodon answers an empty list, and no server the library covers fills it (confirmed at Task 33)
- [x] `GET /api/v1/bookmarks`: `Timelines.GetBookmarksAsync` (Task 7)
- [x] The favorites list (`GET`, under `/api/v1/`): `Timelines.GetFavoritesAsync` (Task 7)
- [x] `GET /api/v1/mutes`: `Mutes.GetAsync`, returning `MutedAccount`s (Task 20)
- [x] `GET /api/v1/blocks`: `Blocks.GetAsync` (Task 20)
- [x] `GET /api/v1/domain_blocks`: `DomainBlocks.GetAsync` (Task 20)
- [x] `POST /api/v1/domain_blocks`: `DomainBlocks.BlockAsync` (Task 20)
- [x] `DELETE /api/v1/domain_blocks`: `DomainBlocks.UnblockAsync` (Task 20)
- [x] `POST /api/v1/reports`: `Reports.CreateAsync`, with `ReportParameters` (Task 20)
- [x] `GET /api/v1/follow_requests`: `FollowRequests.GetAsync` (Task 20)
- [x] `POST /api/v1/follow_requests/:account_id/authorize`: `FollowRequests.AuthorizeAsync` (Task 20)
- [x] `POST /api/v1/follow_requests/:account_id/reject`: `FollowRequests.RejectAsync` (Task 20)
- [x] `GET /api/v1/endorsements`: `Accounts.GetMyEndorsementsAsync` (Task 16)
- [x] `GET /api/v1/featured_tags`: `FeaturedTags.GetAsync` (Task 21)
- [x] `POST /api/v1/featured_tags`: `FeaturedTags.CreateAsync` (Task 21)
- [x] `DELETE /api/v1/featured_tags/:id`: `FeaturedTags.DeleteAsync` (Task 21)
- [x] `GET /api/v1/featured_tags/suggestions`: `FeaturedTags.GetSuggestionsAsync` (Task 21)
- [x] `GET /api/v1/followed_tags`: `Tags.GetFollowedAsync` (Task 21)
- [x] `GET /api/v1/preferences`: `Accounts.GetPreferencesAsync` (Task 17)
- [x] `GET /api/v1/profile`: `Profile.GetAsync` (Task 17)
- [x] `PATCH /api/v1/profile`: `Profile.UpdateAsync`, with `UpdateProfileParameters` (Task 17)
- [x] `DELETE /api/v1/profile/avatar`: `Profile.DeleteAvatarAsync` (Task 17)
- [x] `DELETE /api/v1/profile/header`: `Profile.DeleteHeaderAsync` (Task 17)
- [x] `GET /api/v2/suggestions`: `Suggestions.GetAsync`, returning `AccountSuggestion` with the `AccountSuggestionSource` open enum (Task 22)
- [x] `DELETE /api/v1/suggestions/:account_id`: `Suggestions.RemoveAsync` (Task 22)
- [x] `GET /api/v1/suggestions` (deprecated, v1): `Suggestions.GetLegacyAsync`, for servers without v2 (Task 22)
- [x] `GET /api/v1/tags/:name`: `Tags.GetAsync` (Task 21)
- [x] `POST /api/v1/tags/:name/follow`: `Tags.FollowAsync` (Task 21)
- [x] `POST /api/v1/tags/:name/unfollow`: `Tags.UnfollowAsync` (Task 21)
- [x] `POST /api/v1/tags/:id/feature`: `Tags.FeatureAsync` (Task 21)
- [x] `POST /api/v1/tags/:id/unfeature`: `Tags.UnfeatureAsync` (Task 21)

#### Filters

- [x] `GET /api/v2/filters`: `Filters.GetAllAsync` (Task 19)
- [x] `GET /api/v2/filters/:id`: `Filters.GetAsync` (Task 19)
- [x] `POST /api/v2/filters`: `Filters.CreateAsync` (Task 19)
- [x] `PUT /api/v2/filters/:id`: `Filters.UpdateAsync` (Task 19)
- [x] `DELETE /api/v2/filters/:id`: `Filters.DeleteAsync` (Task 19)
- [x] `GET /api/v2/filters/:filter_id/keywords`: `Filters.GetKeywordsAsync` (Task 19)
- [x] `POST /api/v2/filters/:filter_id/keywords`: `Filters.AddKeywordAsync` (Task 19)
- [x] `GET /api/v2/filters/keywords/:id`: `Filters.GetKeywordAsync` (Task 19)
- [x] `PUT /api/v2/filters/keywords/:id`: `Filters.UpdateKeywordAsync` (Task 19)
- [x] `DELETE /api/v2/filters/keywords/:id`: `Filters.DeleteKeywordAsync` (Task 19)
- [x] `GET /api/v2/filters/:filter_id/statuses`: `Filters.GetStatusesAsync` (Task 19)
- [x] `POST /api/v2/filters/:filter_id/statuses`: `Filters.AddStatusAsync` (Task 19)
- [x] `GET /api/v2/filters/statuses/:id`: `Filters.GetStatusAsync` (Task 19)
- [x] `DELETE /api/v2/filters/statuses/:id`: `Filters.DeleteStatusAsync` (Task 19)
- [x] `GET /api/v1/filters`: `LegacyFilters.GetAllAsync` (Task 19)
- [x] `GET /api/v1/filters/:id`: `LegacyFilters.GetAsync` (Task 19)
- [x] `POST /api/v1/filters`: `LegacyFilters.CreateAsync` (Task 19)
- [x] `PUT /api/v1/filters/:id`: `LegacyFilters.UpdateAsync` (Task 19)
- [x] `DELETE /api/v1/filters/:id`: `LegacyFilters.DeleteAsync` (Task 19)

#### Statuses

- [x] `POST /api/v1/statuses`: `Statuses.PostAsync` and `Statuses.ScheduleAsync` (Task 9)
- [x] `GET /api/v1/statuses/:id`: `Statuses.GetAsync` (Task 9)
- [x] `GET /api/v1/statuses`: `Statuses.GetManyAsync` (Task 9)
- [x] `DELETE /api/v1/statuses/:id`: `Statuses.DeleteAsync` (Task 9)
- [x] `GET /api/v1/statuses/:id/context`: `Statuses.GetContextAsync` (Task 9)
- [x] `POST /api/v1/statuses/:id/translate`: `Statuses.TranslateAsync` (Task 15)
- [x] `GET /api/v1/statuses/:id/reblogged_by`: `Statuses.GetRebloggedByAsync` (Task 9)
- [x] `GET /api/v1/statuses/:id/quotes`: `Statuses.GetQuotesAsync` (Task 15)
- [x] Who favorited a status (`GET /api/v1/statuses/:id/…_by`): `Statuses.GetFavoritedByAsync` (Task 9)
- [x] Favoriting a status (`POST /api/v1/statuses/:id/…`): `Statuses.FavoriteAsync` (Task 9)
- [x] Undoing a favorite (`POST /api/v1/statuses/:id/un…`): `Statuses.UnfavoriteAsync` (Task 9)
- [x] `POST /api/v1/statuses/:id/reblog`: `Statuses.ReblogAsync` (Task 9)
- [x] `POST /api/v1/statuses/:id/unreblog`: `Statuses.UnreblogAsync` (Task 9)
- [x] `POST /api/v1/statuses/:id/bookmark`: `Statuses.BookmarkAsync` (Task 9)
- [x] `POST /api/v1/statuses/:id/unbookmark`: `Statuses.UnbookmarkAsync` (Task 9)
- [x] `POST /api/v1/statuses/:id/quotes/:quoting_status_id/revoke`: `Statuses.RevokeQuoteAsync` (Task 15)
- [x] `POST /api/v1/statuses/:id/mute`: `Statuses.MuteConversationAsync` (Task 15)
- [x] `POST /api/v1/statuses/:id/unmute`: `Statuses.UnmuteConversationAsync` (Task 15)
- [x] `POST /api/v1/statuses/:id/pin`: `Statuses.PinAsync` (Task 15)
- [x] `POST /api/v1/statuses/:id/unpin`: `Statuses.UnpinAsync` (Task 15)
- [x] `PUT /api/v1/statuses/:id`: `Statuses.EditAsync` (Task 15)
- [x] `PUT /api/v1/statuses/:id/interaction_policy`: `Statuses.SetQuotePolicyAsync` (Task 15)
- [x] `GET /api/v1/statuses/:id/history`: `Statuses.GetHistoryAsync` (Task 15)
- [x] `GET /api/v1/statuses/:id/source`: `Statuses.GetSourceAsync` (Task 15)
- [ ] `GET /api/v1/statuses/:id/card` (removed in 3.0): not planned, the status carries its card (`Status.Card`; confirmed at Task 33)
- [x] `GET /api/v1_alpha/async_refreshes/:id`: `Statuses.GetAsyncRefreshAsync`, for the refresh `StatusContext.AsyncRefresh` reports (Task 9)
- [x] `POST /api/v2/media`: `Media.UploadAsync`, polling until processed (Task 10)
- [x] `GET /api/v1/media/:id`: `Media.GetAsync` (Task 10)
- [x] `PUT /api/v1/media/:id`: `Media.UpdateAsync` (Task 10)
- [x] `DELETE /api/v1/media/:id` (4.4): `Media.DeleteAsync` (Task 10)
- [ ] `POST /api/v1/media` (deprecated in 3.1.3): not planned, v2 replaces it on Mastodon 3.1.3 and later, and every server in the feature table has v2 (`ServerFeature.MediaV2`) (Task 10; confirmed at Task 33)
- [x] `GET /api/v1/polls/:id`: `Polls.GetAsync` (Task 15)
- [x] `POST /api/v1/polls/:id/votes`: `Polls.VoteAsync` (Task 15)
- [x] `GET /api/v1/scheduled_statuses`: `ScheduledStatuses.GetAsync` (Task 15)
- [x] `GET /api/v1/scheduled_statuses/:id`: `ScheduledStatuses.GetByIdAsync` (Task 15)
- [x] `PUT /api/v1/scheduled_statuses/:id`: `ScheduledStatuses.RescheduleAsync` (Task 15)
- [x] `DELETE /api/v1/scheduled_statuses/:id`: `ScheduledStatuses.CancelAsync` (Task 15)

#### Timelines

- [x] `GET /api/v1/timelines/public`: `Timelines.GetPublicAsync` (Task 7)
- [x] `GET /api/v1/timelines/tag/:hashtag`: `Timelines.GetHashtagAsync` (Task 7)
- [x] `GET /api/v1/timelines/home` (5.0's `exclude_*` filters included): `Timelines.GetHomeAsync` (Task 7)
- [x] `GET /api/v1/timelines/link`: `Timelines.GetLinkAsync` (Task 7)
- [x] `GET /api/v1/timelines/list/:list_id`: `Timelines.GetListAsync` (Task 7)
- [ ] `GET /api/v1/timelines/direct` (deprecated in 2.6, removed in 3.0): not planned, conversations (Task 14) replace it, on Mastodon and on the servers that still route it (Task 7; confirmed at Task 33)
- [x] `GET /api/v1/conversations`: `Conversations.GetAsync` (Task 14)
- [x] `DELETE /api/v1/conversations/:id`: `Conversations.DeleteAsync` (Task 14)
- [x] `POST /api/v1/conversations/:id/read`: `Conversations.MarkReadAsync` (Task 14)
- [x] `GET /api/v1/lists`: `Lists.GetAllAsync` (Task 18)
- [x] `GET /api/v1/lists/:id`: `Lists.GetAsync` (Task 18)
- [x] `POST /api/v1/lists`: `Lists.CreateAsync` (Task 18)
- [x] `PUT /api/v1/lists/:id`: `Lists.UpdateAsync` (Task 18)
- [x] `DELETE /api/v1/lists/:id`: `Lists.DeleteAsync` (Task 18)
- [x] `GET /api/v1/lists/:id/accounts`: `Lists.GetAccountsAsync` (Task 18; a `Paging.Limit` of 0 returns every member)
- [x] `POST /api/v1/lists/:id/accounts`: `Lists.AddAccountsAsync` (Task 18)
- [x] `DELETE /api/v1/lists/:id/accounts`: `Lists.RemoveAccountsAsync` (Task 18)
- [x] `GET /api/v1/markers`: `Markers.GetAsync`, returning `TimelineMarkers` (Task 14)
- [x] `POST /api/v1/markers`: `Markers.SaveAsync`, a 409 as `MastodonConflictException` (Task 14)

#### Streaming

- [x] WebSocket `/api/v1/streaming` (subscribe and unsubscribe messages, or `?stream=`): `Streaming.ConnectAsync` and `StreamingConnection` (Task 11)
- [x] `GET /api/v1/streaming/health`: `Streaming.IsHealthyAsync` (Task 11)
- [ ] Server-sent events (`GET /api/v1/streaming/user` and the other HTTP stream paths): not planned, the library streams over WebSockets, which every server with streaming serves (confirmed at Task 33)
- [x] Stream `user`: `StreamName.User` (Task 11)
- [x] Stream `user:notification`: `StreamName.UserNotification` (Task 11)
- [x] Stream `public`: `StreamName.Public` (Task 11)
- [x] Stream `public:local`: `StreamName.PublicLocal` (Task 11)
- [x] Stream `public:remote`: `StreamName.PublicRemote` (Task 11)
- [x] Streams `public:media`, `public:local:media` and `public:remote:media`: `StreamName.PublicMedia`, `StreamName.PublicLocalMedia` and `StreamName.PublicRemoteMedia` (Task 11)
- [x] Stream `hashtag`: `StreamName.Hashtag` (Task 11)
- [x] Stream `hashtag:local`: `StreamName.HashtagLocal` (Task 11)
- [x] Stream `list`: `StreamName.List` (Task 11)
- [x] Stream `direct`: `StreamName.Direct` (Task 11)
- [x] Event `update`: `StatusEvent` (Task 11)
- [x] Event `delete`: `DeleteEvent` (Task 11)
- [x] Event `notification`: `NotificationEvent` (Task 11)
- [x] Event `filters_changed`: `FiltersChangedEvent` (Task 11)
- [x] Event `conversation`: `ConversationEvent` (Task 11)
- [x] Event `status.update`: `StatusEditEvent` (Task 11)
- [x] Event `notifications_merged`: `NotificationsMergedEvent` (Task 11)
- [x] Event `announcement`: `AnnouncementEvent` (Task 25)
- [x] Event `announcement.reaction`: `AnnouncementReactionEvent`, with `AnnouncementId`, `Name` and `Count` (Task 25)
- [x] Event `announcement.delete`: `AnnouncementDeleteEvent` (Task 25)

#### Notifications

- [x] `GET /api/v1/notifications`: `Notifications.GetAsync`, with `NotificationParameters` (Task 8)
- [x] `GET /api/v1/notifications/:id`: `Notifications.GetByIdAsync` (Task 8; not a `GetAsync` overload, which the public API analyzer refuses beside the list's optional parameters); Sharkey's and Firefish's singular `/api/v1/notification/:id` there (Task 31a)
- [x] `POST /api/v1/notifications/clear`: `Notifications.ClearAsync` (Task 8)
- [x] `POST /api/v1/notifications/:id/dismiss`: `Notifications.DismissAsync` (Task 8); Sharkey's and Firefish's singular `/api/v1/notification/:id/dismiss` there (Task 31a)
- [ ] `POST /api/v1/notifications/dismiss` (removed in 3.0): not planned, replaced by the line above (confirmed at Task 33)
- [x] `GET /api/v1/notifications/unread_count`: `Notifications.GetUnreadCountAsync`, with `UnreadCountParameters` (Task 8)
- [x] `GET /api/v2/notifications/policy`: `Notifications.GetPolicyAsync` (Task 23)
- [x] `PATCH /api/v2/notifications/policy`: `Notifications.UpdatePolicyAsync`, with `NotificationPolicyParameters` (Task 23)
- [x] `GET /api/v1/notifications/requests`: `Notifications.GetRequestsAsync` (Task 23)
- [x] `GET /api/v1/notifications/requests/:id`: `Notifications.GetRequestAsync` (Task 23)
- [x] `POST /api/v1/notifications/requests/:id/accept`: `Notifications.AcceptRequestAsync` (Task 23)
- [x] `POST /api/v1/notifications/requests/:id/dismiss`: `Notifications.DismissRequestAsync` (Task 23)
- [x] `POST /api/v1/notifications/requests/accept`: `Notifications.AcceptRequestsAsync` (Task 23)
- [x] `POST /api/v1/notifications/requests/dismiss`: `Notifications.DismissRequestsAsync` (Task 23)
- [x] `GET /api/v1/notifications/requests/merged`: `Notifications.AreRequestsMergedAsync` (Task 23)
- [x] `GET /api/v2/notifications`: `GroupedNotifications.GetAsync`, with `GroupedNotificationParameters` (Task 8)
- [x] `GET /api/v2/notifications/:group_key`: `GroupedNotifications.GetGroupAsync` (Task 8)
- [x] `POST /api/v2/notifications/:group_key/dismiss`: `GroupedNotifications.DismissGroupAsync` (Task 8)
- [x] `GET /api/v2/notifications/:group_key/accounts`: `GroupedNotifications.GetGroupAccountsAsync` (Task 8)
- [x] `GET /api/v2/notifications/unread_count`: `GroupedNotifications.GetUnreadCountAsync`, with `GroupedUnreadCountParameters` (Task 8)
- [ ] `/api/v2_alpha/notifications` and its sub-paths (the 4.3 alpha): not planned, replaced by `/api/v2/notifications`, and no release still serves it (confirmed at Task 33)
- [x] `POST /api/v1/push/subscription`: `Push.SubscribeAsync`, with `PushSubscriptionParameters`, `PushAlerts` and `PushPolicy` (Task 26)
- [x] `GET /api/v1/push/subscription`: `Push.GetAsync` (Task 26)
- [x] `PUT /api/v1/push/subscription`: `Push.UpdateAsync` (Task 26)
- [x] `DELETE /api/v1/push/subscription`: `Push.UnsubscribeAsync` (Task 26)

#### Search

- [x] `GET /api/v2/search`: `Search.SearchAsync`, with `SearchParameters` and `SearchType` (Task 22)
- [ ] `GET /api/v1/search` (removed in 3.0): not planned, replaced by v2, which every server the library covers serves (confirmed at Task 33)

#### Instance and discovery

- [x] `GET /api/v2/instance`: `Instance.GetAsync`, and `ServerDetector` (Task 6)
- [x] `GET /api/v1/instance` (deprecated): the fallback of `Instance.GetAsync`, through `LegacyInstance`, and `Instance.GetLegacyAsync` (Task 6)
- [x] `GET /api/v1/instance/peers`: `Instance.GetPeersAsync` (Task 6)
- [x] `GET /api/v1/instance/activity`: `Instance.GetActivityAsync`, returning `InstanceActivity` (Task 6)
- [x] `GET /api/v1/instance/rules`: `Instance.GetRulesAsync` (Task 6)
- [x] `GET /api/v1/instance/domain_blocks`: `Instance.GetDomainBlocksAsync` (Task 6)
- [x] `GET /api/v1/instance/extended_description`: `Instance.GetExtendedDescriptionAsync` (Task 6)
- [x] `GET /api/v1/instance/privacy_policy`: `Instance.GetPrivacyPolicyAsync` (Task 6)
- [x] `GET /api/v1/instance/terms_of_service`: `Instance.GetTermsOfServiceAsync` (Task 6)
- [x] `GET /api/v1/instance/terms_of_service/:date`: `Instance.GetTermsOfServiceAsync(effectiveDate)` (Task 6)
- [x] `GET /api/v1/instance/translation_languages`: `Instance.GetTranslationLanguagesAsync`, returning `TranslationLanguage` pairs (Task 6)
- [x] `GET /api/v1/custom_emojis`: `Instance.GetCustomEmojisAsync` (Task 6)
- [x] `GET /api/v1/trends/tags`: `Trends.GetTagsAsync` (Task 22)
- [x] `GET /api/v1/trends/statuses`: `Trends.GetStatusesAsync` (Task 22)
- [x] `GET /api/v1/trends/links`: `Trends.GetLinksAsync` (Task 22)
- [x] `GET /api/v1/directory`: `Directory.GetAsync`, with `DirectoryParameters` and `DirectoryOrder` (Task 22)
- [x] `GET /api/v1/announcements`: `Announcements.GetAsync`, without a `with_dismissed` parameter, which no Mastodon version reads (Task 25)
- [x] `POST /api/v1/announcements/:id/dismiss`: `Announcements.DismissAsync` (Task 25)
- [x] `PUT /api/v1/announcements/:id/reactions/:name`: `Announcements.AddReactionAsync`; the 400 for reactions turned off (5.0) is a `MastodonBadRequestException` (Task 25)
- [x] `DELETE /api/v1/announcements/:id/reactions/:name`: `Announcements.RemoveReactionAsync` (Task 25)
- [x] `GET /health`: `Instance.IsHealthyAsync` (Task 6)
- [x] `GET /api/oembed`: `Instance.GetOEmbedAsync`, returning `OEmbed` (Task 6)
- [ ] `GET /api/proofs` (removed in 3.5): not planned, identity proofs are gone (confirmed at Task 33)

Named in the plan but not on the documentation's methods pages as of 2026-12-04: Mastodon serves
it since 4.0 (`Api::V1::Instances::LanguagesController`, which its web app reads), with each
language's `code` and `name`:

- [x] `GET /api/v1/instance/languages`: `Instance.GetLanguagesAsync`, returning `InstanceLanguage` (Task 6)

#### Annual reports

- [x] `GET /api/v1/annual_reports`: `AnnualReports.GetAllAsync` (Task 25)
- [x] `GET /api/v1/annual_reports/:year`: `AnnualReports.GetAsync`, returning `AnnualReportsResults` as the documentation's `WrappedAnnualReports` (Task 25)
- [x] `GET /api/v1/annual_reports/:year/state`: `AnnualReports.GetStateAsync`, returning the `AnnualReportState` open enum (Task 25)
- [x] `POST /api/v1/annual_reports/:year/read`: `AnnualReports.MarkReadAsync` (Task 25)
- [x] `POST /api/v1/annual_reports/:year/generate`: `AnnualReports.GenerateAsync`, `true` on 200 and `false` on 202 (Task 25)

#### Collections

- [x] `POST /api/v1/collections`: `Collections.CreateAsync` (Task 24)
- [x] `GET /api/v1/collections/:id`: `Collections.GetAsync` (Task 24)
- [x] `GET /api/v1/accounts/:account_id/collections`: `Collections.GetForAccountAsync` (Task 24)
- [x] `GET /api/v1/accounts/:account_id/in_collections`: `Collections.GetContainingAsync` (Task 24)
- [x] `PATCH /api/v1/collections/:id`: `Collections.UpdateAsync` (Task 24); it cannot remove the hashtag, which Mastodon does only for a JSON `null` (Task 33)
- [x] `DELETE /api/v1/collections/:id`: `Collections.DeleteAsync` (Task 24)
- [x] `POST /api/v1/collections/:collection_id/items`: `Collections.AddAccountAsync` (Task 24)
- [x] `DELETE /api/v1/collections/:collection_id/items/:id`: `Collections.RemoveItemAsync` (Task 24)
- [x] `POST /api/v1/collections/:collection_id/items/:id/revoke`: `Collections.RevokeAsync` (Task 24)

#### Admin

- [x] `GET /api/v1/admin/accounts` (v1): `Admin.Accounts.GetLegacyAsync`, with `AdminLegacyAccountParameters`, for servers before 3.5 (Task 27)
- [x] `GET /api/v2/admin/accounts`: `Admin.Accounts.GetAsync`, with `AdminAccountParameters` (Task 27)
- [x] `GET /api/v1/admin/accounts/:id`: `Admin.Accounts.GetByIdAsync` (Task 27)
- [x] `POST /api/v1/admin/accounts/:id/approve`: `Admin.Accounts.ApproveAsync` (Task 27)
- [x] `POST /api/v1/admin/accounts/:id/reject`: `Admin.Accounts.RejectAsync` (Task 27)
- [x] `DELETE /api/v1/admin/accounts/:id`: `Admin.Accounts.DeleteAsync` (Task 27)
- [x] `POST /api/v1/admin/accounts/:id/action`: `Admin.Accounts.ActAsync`, with `AdminAccountActionParameters` and the `AdminAccountAction` open enum (Task 27)
- [x] `POST /api/v1/admin/accounts/:id/enable`: `Admin.Accounts.EnableAsync` (Task 27)
- [x] `POST /api/v1/admin/accounts/:id/unsilence`: `Admin.Accounts.UnsilenceAsync` (Task 27)
- [x] `POST /api/v1/admin/accounts/:id/unsuspend`: `Admin.Accounts.UnsuspendAsync` (Task 27)
- [x] `POST /api/v1/admin/accounts/:id/unsensitive`: `Admin.Accounts.UnsensitiveAsync` (Task 27)
- [x] `GET /api/v1/admin/reports`: `Admin.Reports.GetAsync`, with `AdminReportParameters` (Task 27)
- [x] `GET /api/v1/admin/reports/:id`: `Admin.Reports.GetByIdAsync` (Task 27)
- [x] `PUT /api/v1/admin/reports/:id`: `Admin.Reports.UpdateAsync` (Task 27)
- [x] `POST /api/v1/admin/reports/:id/assign_to_self`: `Admin.Reports.AssignToSelfAsync` (Task 27)
- [x] `POST /api/v1/admin/reports/:id/unassign`: `Admin.Reports.UnassignAsync` (Task 27)
- [x] `POST /api/v1/admin/reports/:id/resolve`: `Admin.Reports.ResolveAsync` (Task 27)
- [x] `POST /api/v1/admin/reports/:id/reopen`: `Admin.Reports.ReopenAsync` (Task 27)
- [x] `GET /api/v1/admin/domain_blocks`: `Admin.DomainBlocks.GetAsync` (Task 28)
- [x] `GET /api/v1/admin/domain_blocks/:id`: `Admin.DomainBlocks.GetByIdAsync` (Task 28)
- [x] `POST /api/v1/admin/domain_blocks`: `Admin.DomainBlocks.CreateAsync`, with `AdminDomainBlockParameters` (Task 28)
- [x] `PUT /api/v1/admin/domain_blocks/:id`: `Admin.DomainBlocks.UpdateAsync` (Task 28)
- [x] `DELETE /api/v1/admin/domain_blocks/:id`: `Admin.DomainBlocks.DeleteAsync` (Task 28)
- [x] `GET /api/v1/admin/domain_allows`: `Admin.DomainAllows.GetAsync` (Task 28)
- [x] `GET /api/v1/admin/domain_allows/:id`: `Admin.DomainAllows.GetByIdAsync` (Task 28)
- [x] `POST /api/v1/admin/domain_allows`: `Admin.DomainAllows.CreateAsync` (Task 28)
- [x] `DELETE /api/v1/admin/domain_allows/:id`: `Admin.DomainAllows.DeleteAsync` (Task 28)
- [x] `GET /api/v1/admin/email_domain_blocks`: `Admin.EmailDomainBlocks.GetAsync` (Task 28)
- [x] `GET /api/v1/admin/email_domain_blocks/:id`: `Admin.EmailDomainBlocks.GetByIdAsync` (Task 28)
- [x] `POST /api/v1/admin/email_domain_blocks`: `Admin.EmailDomainBlocks.CreateAsync`, with the undocumented `allow_with_approval` of Mastodon 4.3 (Task 28)
- [x] `DELETE /api/v1/admin/email_domain_blocks/:id`: `Admin.EmailDomainBlocks.DeleteAsync` (Task 28)
- [x] `GET /api/v1/admin/ip_blocks`: `Admin.IpBlocks.GetAsync` (Task 28)
- [x] `GET /api/v1/admin/ip_blocks/:id`: `Admin.IpBlocks.GetByIdAsync` (Task 28)
- [x] `POST /api/v1/admin/ip_blocks`: `Admin.IpBlocks.CreateAsync`, with the `AdminIpBlockSeverity` open enum (Task 28)
- [x] `PUT /api/v1/admin/ip_blocks/:id`: `Admin.IpBlocks.UpdateAsync`, with `AdminIpBlockParameters` (Task 28); it cannot make an expiring block permanent, which Mastodon does only for a JSON `null` (Task 33)
- [x] `DELETE /api/v1/admin/ip_blocks/:id`: `Admin.IpBlocks.DeleteAsync` (Task 28)
- [x] `GET /api/v1/admin/canonical_email_blocks`: `Admin.CanonicalEmailBlocks.GetAsync` (Task 28)
- [x] `GET /api/v1/admin/canonical_email_blocks/:id`: `Admin.CanonicalEmailBlocks.GetByIdAsync` (Task 28)
- [x] `POST /api/v1/admin/canonical_email_blocks/test`: `Admin.CanonicalEmailBlocks.TestAsync` (Task 28)
- [x] `POST /api/v1/admin/canonical_email_blocks`: `Admin.CanonicalEmailBlocks.CreateAsync` (by address) and `CreateFromHashAsync` (by hash) (Task 28)
- [x] `DELETE /api/v1/admin/canonical_email_blocks/:id`: `Admin.CanonicalEmailBlocks.DeleteAsync` (Task 28)
- [x] `POST /api/v1/admin/dimensions`: `Admin.Metrics.GetDimensionsAsync`, with `AdminDimensionParameters` and the `AdminDimensionKey` open enum (Task 28)
- [x] `POST /api/v1/admin/measures`: `Admin.Metrics.GetMeasuresAsync`, with `AdminMeasureParameters` and the `AdminMeasureKey` open enum (Task 28)
- [x] `POST /api/v1/admin/retention`: `Admin.Metrics.GetRetentionAsync`, with the `AdminCohortFrequency` open enum (Task 28)
- [x] `GET /api/v1/admin/trends/links`: `Admin.Trends.GetLinksAsync` (Task 28)
- [x] `GET /api/v1/admin/trends/statuses`: `Admin.Trends.GetStatusesAsync` (Task 28)
- [x] `GET /api/v1/admin/trends/tags`: `Admin.Trends.GetTagsAsync` (Task 28)

Named in the plan but not on the documentation's methods pages as of 2026-12-04; Task 28 checked
each against Mastodon's routes, controllers and serializers (`config/routes/api.rb`):

- [x] Approving and rejecting trending links, statuses and tags (`POST /api/v1/admin/trends/…/:id/approve` and `…/reject`, Mastodon 4.2): `Admin.Trends.ApproveLinkAsync`, `RejectLinkAsync`, `ApproveStatusAsync`, `RejectStatusAsync`, `ApproveTagAsync`, `RejectTagAsync` (Task 28)
- [x] The link publishers (`GET /api/v1/admin/trends/links/publishers`, `POST …/:id/approve` and `…/reject`, Mastodon 4.2): `Admin.Trends.GetLinkPublishersAsync`, `ApproveLinkPublisherAsync`, `RejectLinkPublisherAsync`, with `AdminLinkPublisher` (Task 28)
- [x] `GET /api/v1/admin/tags`, `GET /api/v1/admin/tags/:id` and `PUT /api/v1/admin/tags/:id` (Mastodon 4.2): `Admin.Tags.GetAsync`, `GetByIdAsync` and `UpdateAsync`, with `AdminTagParameters` (Task 28)
- [x] `GET /api/v2/admin/server_checks` (5.0): `Admin.ServerChecks.GetAsync`, with `AdminServerCheck` and its open enums (Task 28)

### Entities

- [x] `Account`: `Account` (Task 4)
- [x] `CredentialAccount`: `CredentialAccount`, with `AccountSource` (Task 5)
- [x] `MutedAccount`: `MutedAccount`, an `Account` with `MuteExpiresAt`, which `Mutes.GetAsync` returns (Task 20)
- [x] `PartialAccountWithAvatar`: `PartialAccountWithAvatar` (Task 8)
- [x] `AccountRole`: `AccountRole` (Task 4)
- [x] `Field`: `AccountField` (Task 4)
- [x] `AccountState` (5.0): `AccountState`, with the `AccountStateErrorCode` open enum (Task 5)
- [x] `AccountWarning`: `AccountWarning`, with the `AccountWarningAction` open enum (Task 8)
- [x] `Appeal`: `Appeal`, the appeal of `AccountWarning`, with the `AppealState` open enum (Task 8)
- [x] `Admin::Account`: `AdminAccount`, its `role` the `Role` of Task 5 (Task 27)
- [x] `Admin::CanonicalEmailBlock`: `AdminCanonicalEmailBlock` (Task 28)
- [x] `Admin::Cohort` and `CohortData`: `AdminCohort` and `AdminCohortData` (Task 28)
- [x] `Admin::Dimension` and its data: `AdminDimension` and `AdminDimensionData` (Task 28)
- [x] `Admin::DomainAllow`: `AdminDomainAllow` (Task 28)
- [x] `Admin::DomainBlock`: `AdminDomainBlock`, its severity the `DomainBlockSeverity` of Task 6 (with `Noop` added) (Task 28)
- [x] `Admin::EmailDomainBlock`: `AdminEmailDomainBlock`, with `AdminEmailDomainBlockHistory` (Task 28)
- [x] `Admin::Ip`: `AdminIp` (Task 27)
- [x] `Admin::IpBlock`: `AdminIpBlock` (Task 28)
- [x] `Admin::Measure`: `AdminMeasure`, with `AdminMeasureData` (Task 28)
- [x] `Admin::Report`: `AdminReport` (Task 27)
- [x] `Admin::Tag` (on the `Tag` page): `AdminTag` (Task 28); the admin trends' links and statuses, which the documentation gives as `Trends::Link` and `Status`, are `AdminTrendsLink` and `AdminTrendsStatus`, with the `id` and `requires_review` Mastodon's admin serializers add (Task 28)
- [x] `Announcement`: `Announcement` (Task 25)
- [x] `Announcement::Account`: `AnnouncementAccount` (Task 25)
- [x] `Announcement::Status`: `AnnouncementStatus` (Task 25)
- [x] `AnnualReport`: `AnnualReport`, its `data` a `JsonElement` (Task 25)
- [x] `WrappedAnnualReports`: `AnnualReportsResults` (Task 25)
- [x] `Application`: `StatusApplication`, the name and website a status carries (Task 4); the whole entity is `ApplicationInfo`, which `apps/verify_credentials` returns (Task 5)
- [x] `CredentialApplication`: `AppRegistration` (Task 5)
- [x] `AsyncRefresh`: `AsyncRefresh`, with the `AsyncRefreshStatus` open enum; read from the context's `Mastodon-Async-Refresh` header too (Task 9)
- [x] `Collection`: `Collection` (Task 24)
- [x] `WrappedCollection` and `Collections`: unwrapped inside `CollectionsApi` (Task 24)
- [x] `CollectionItem`: `CollectionItem`, with the `CollectionItemState` open enum (Task 24)
- [x] `WrappedCollectionItem`: unwrapped inside `CollectionsApi` (Task 24)
- [x] `CollectionWithAccounts`: `CollectionWithAccounts` (Task 24)
- [x] `Context`: `StatusContext` (Task 9)
- [x] `Conversation`: `Conversation` (Task 11)
- [x] `CustomEmoji`: `CustomEmoji` (Task 4)
- [x] `DomainBlock` (the instance's moderated servers): `DomainBlock`, with `DomainBlockSeverity` (Task 6)
- [x] `Error`: `ErrorResponse`, read into the typed exceptions (Task 3)
- [x] `ExtendedDescription`: `ExtendedDescription` (Task 6)
- [x] `FamiliarFollowers`: `FamiliarFollowers` (Task 16)
- [x] `FeatureApproval` (4.6, `Account.feature_approval`): `FeatureApproval`, with `ApprovalAudience` and `ApprovalOutcome` (Task 4)
- [x] `FeaturedTag`: `FeaturedTag` (Task 16)
- [x] `Filter`: `Filter` (Task 4)
- [x] `FilterKeyword`: `FilterKeyword` (Task 4)
- [x] `FilterResult`: `FilterResult` (Task 4)
- [x] `FilterStatus`: `FilterStatus` (Task 4)
- [ ] `IdentityProof` (deprecated in 3.5): not planned, identity proofs are gone (confirmed at Task 33)
- [x] `Instance`: `Instance` and its parts, `configuration.collections`, `wrapstodon` and `configuration.vapid` included (Task 6)
- [x] `InstanceIcon`: `InstanceIcon`, a part of `Instance` (Task 6)
- [x] `List`: `MastodonList`, with the `ListRepliesPolicy` open enum (Task 16)
- [x] `Marker`: `Marker`, held per timeline in `TimelineMarkers` (Task 14)
- [x] `MediaAttachment`: `MediaAttachment`, with `MediaMeta`, `MediaMetaSize` and `MediaFocus` (Task 4)
- [x] `Notification`: `Notification`, with the `NotificationType` open enum (Task 8); `collection` as `Notification.Collection` (Task 24)
- [x] `NotificationFallback`: `NotificationFallback` (Task 8)
- [x] `GroupedNotificationsResults` (on the grouped notifications methods page): `GroupedNotificationsResults`, with `Next` and `Previous` from the `Link` header (Task 8)
- [x] `NotificationGroup` (on the grouped notifications methods page): `NotificationGroup` (Task 8); `collection` as `NotificationGroup.Collection` (Task 24)
- [x] `NotificationPolicy`: `NotificationPolicy`, with `NotificationPolicySummary` and the `NotificationPolicyValue` open enum (Task 23)
- [x] `NotificationRequest`: `NotificationRequest` (Task 23)
- [x] `Poll`: `Poll` (Task 4)
- [x] `Poll::Option`: `PollOption` (Task 4)
- [x] `Preferences`: `UserPreferences`, with the `MediaDisplay` open enum (Task 17)
- [x] `PreviewCard`: `PreviewCard` (Task 4)
- [x] `PreviewCardAuthor`: `PreviewCardAuthor` (Task 4)
- [x] `Trends::Link`: `TrendsLink`, a `PreviewCard` with `TrendsLinkHistory` (Task 22)
- [x] `PrivacyPolicy`: `PrivacyPolicy` (Task 6)
- [x] `Profile`: `Profile` (Task 17)
- [x] `Quote`: `Quote` (Task 4)
- [x] `QuoteApproval`: `QuoteApproval` (Task 4)
- [x] `Reaction`: `AnnouncementReaction` (Task 25)
- [x] `Relationship`: `Relationship` (Task 16)
- [x] `RelationshipSeveranceEvent`: `RelationshipSeveranceEvent`, with the `RelationshipSeveranceEventType` open enum (Task 8)
- [x] `Report`: `Report`, with the `ReportCategory` open enum (Task 8)
- [x] `Role`: `Role`, the role on `CredentialAccount` (Task 5); Task 27's admin entities use the same type
- [x] `Rule`: `InstanceRule`, with `InstanceRuleTranslation` (Task 6)
- [x] `ScheduledStatus`: `ScheduledStatus`, with `ScheduledStatusParams` and `ScheduledStatusParamsPoll` (Task 9)
- [x] `Search`: `SearchResults` (Task 22)
- [x] `ShallowQuote`: read into `Quote` by `QuoteConverter` (Task 4)
- [x] `ShallowTag`: `ShallowTag` (Task 24)
- [x] `Status`: `Status` (Task 4); `tagged_collections` as `Status.TaggedCollections` (Task 24)
- [x] `Status::Mention`: `StatusMention` (Task 4)
- [x] `Status::Tag`: `Tag` (Task 4)
- [x] `StatusEdit`: `StatusEdit`, with `StatusEditPoll` and `StatusEditPollOption` (Task 15)
- [x] `StatusSource`: `StatusSource` (Task 15)
- [x] `Suggestion`: `AccountSuggestion`, with the `AccountSuggestionSource` open enum (Task 22)
- [x] `Tag`: `Tag`, with `TagHistory` (Task 4)
- [x] `TermsOfService`: `TermsOfService` (Task 6)
- [x] `Token`: `OAuthToken` (Task 5)
- [x] `Translation`: `StatusTranslation` (Task 15)
- [x] `Translation::Poll`, `Translation::Poll::Option` and `Translation::Attachment`: `StatusTranslationPoll`, `StatusTranslationPollOption` and `StatusTranslationAttachment` (Task 15)
- [x] `V1::Filter`: `LegacyFilter` (Task 19)
- [x] `V1::Instance`: `LegacyInstance` (Task 6)
- [ ] `V1::NotificationPolicy` (deprecated): not planned, the documentation says it never shipped in a release, and v2 replaces it (Task 23; confirmed at Task 33)
- [x] `WebPushSubscription`: `WebPushSubscription`, its `alerts` a `PushAlerts` (Task 26)

## Part 2: The other servers

Each task records the source of each line (a documentation page or a changelog) when it covers
it, and corrects the path here if the source differs.

### Server detection

- [x] `/.well-known/nodeinfo` and the NodeInfo 2.0 and 2.1 documents: `ServerDetector` (Task 6)
- [x] `/.well-known/host-meta` (RFC 6415, XML or JSON): `ServerDetector`, for split-domain servers (Task 6)
- [x] `/.well-known/webfinger` (RFC 7033): `ServerDetector`, for a handle on a split-domain server (Task 6)
- [x] The instance document's `version` without NodeInfo: Akkoma's and Pleroma's `2.7.2 (compatible; Akkoma 3.15.2)` (Task 6), Mitra's `4.0.0 (compatible; Mitra 2.0.0)`, and Sharkey's `3.0.0 (compatible; Sharkey 2025.4.8; like Akkoma)` (its Mastodon layer's `endpoints/instance.ts`, `stable`, `develop` and the tags from `2023.9.1.beta4`; the tags up to `2025.2.2` have it without `; like Akkoma`, which `2025.4.2` has), read as the software named after `compatible;` and its own version: `ServerDetector`, `ServerVersion.TryParse` (Task 31a)

### Post formats

- [x] `configuration.statuses.supported_mime_types` (glitch-soc, GoToSocial and others) and `pleroma.metadata.post_formats` (Akkoma, Pleroma): `ServerInfo.PostFormats` (Task 6)
- [x] `content_type` on posting: `PostStatusParameters.ContentType` (Task 9)
- [x] `content_type` on editing and in the status source: `EditStatusParameters.ContentType` and `StatusSource.ContentType` (Task 15)

### Emoji reactions on posts

- [x] `pleroma:emoji_reaction` notifications (Akkoma, Pleroma), with `emoji` and `emoji_url`, and `emoji_reaction` notifications (Fedibird and other Mastodon forks), whose emoji comes in an `emoji_reaction` object (`name`, `url`, `static_url`, `domain`; Fedibird's `REST::NotificationSerializer`): `NotificationType.PleromaEmojiReaction`, `NotificationType.EmojiReaction`, `Notification.Emoji` and `Notification.EmojiUrl` (which read Fedibird's object when no `emoji` came), and `Notification.EmojiReaction` (`NotificationEmojiReaction`) (Task 8)
- [x] A status's reactions: `pleroma.emoji_reactions` (Akkoma, Pleroma: `name`, `count`, `me`, and `url` for a custom emoji; Akkoma 3.2 adds `account_ids`; Pleroma's *Differences in Mastodon API responses* and Akkoma's), the top-level `emoji_reactions` (Akkoma 3.2, "identical to `pleroma/emoji_reactions`", Akkoma's *Differences* page; Fedibird: `name`, `count`, `me`, `account_ids`, and `url`, `static_url` and `domain` for a custom emoji, `REST::StatusSerializer` and `REST::EmojiReactionSerializer` in `fedibird/mastodon`), the top-level `reactions` (Iceshrimp.NET: `name`, `count`, `me`, `url`, `static_url`, `accounts`, `account_ids`, its `StatusEntity` and `ReactionEntity`; Sharkey: `name`, `count`, `me`, `url`, `static_url`, its `MastodonConverters.convertStatus`), and `pleroma.emoji_reactions` on Mitra (`name`, `url`, `count`, `me`, its `docs/openapi.yaml`): `Status.EmojiReactions` (`EmojiReaction`), one list whatever the field, with each name written bare (`blobcat`, `blobcat@example.org`) (Task 29)
- [x] `PUT /api/v1/pleroma/statuses/:id/reactions/:emoji` (Akkoma, Pleroma, Mitra; Pleroma's and Akkoma's *Pleroma API* pages, Mitra's `docs/openapi.yaml`), returning the status: `Reactions.ReactAsync`, a custom emoji sent as `:shortcode:` (Task 29)
- [x] `DELETE /api/v1/pleroma/statuses/:id/reactions/:emoji` (Akkoma, Pleroma, Mitra; same sources), returning the status: `Reactions.UnreactAsync` (Task 29)
- [x] `GET /api/v1/pleroma/statuses/:id/reactions` (Akkoma, Pleroma, Mitra; same sources), each emoji with its `accounts`: `Reactions.GetAsync` (`EmojiReactionAccounts`). `…/reactions/:emoji`, documented for Unicode emoji only, is not used: `GetAsync` reads the whole list and keeps the emoji asked for itself, whatever its form (Task 29)
- [x] Fedibird (`config/routes.rb`, `Api::V1::Statuses::EmojiReactionsController` and `EmojiReactionedByAccountsController`, `EmojiReactionService`, in `fedibird/mastodon`'s `main`): `PUT /api/v1/statuses/:id/emoji_reactions/:emoji` (a custom emoji as `shortcode`, a remote one as `shortcode@domain`), returning the status: `Reactions.ReactAsync`; `POST /api/v1/statuses/:id/emoji_unreaction`, which takes back the account's one reaction to the status whatever the emoji, returning the status: `Reactions.UnreactAsync`; `GET /api/v1/statuses/:id/emoji_reactioned_by` (accounts only, paged by `max_id` and `since_id`, `limit` up to 80): `Reactions.GetAsync`, which joins its pages with the status's `account_ids` (Task 29)
- [x] Iceshrimp.NET (`Iceshrimp.Backend/Controllers/Mastodon/StatusController.cs` on `iceshrimp.dev`, branch `dev`): `POST /api/v1/statuses/:id/react/:emoji` and `POST /api/v1/statuses/:id/unreact/:emoji`, each returning the status: `Reactions.ReactAsync` and `Reactions.UnreactAsync`; `GET /api/v1/statuses/:id/reactions` (one item per account, `ChuckyaReactionEntity`: `id`, `name`, `url`, `static_url`, `account`; paged, `limit` up to 60): `Reactions.GetAsync`, which groups it by emoji and joins it with the status's `reactions` (Task 29)
- [x] Sharkey and Firefish (`packages/backend/src/server/api/mastodon/endpoints/status.ts`, read on 2026-12-04 from a GitHub mirror, since `activitypub.software` refused automated reads): `POST /api/v1/statuses/:id/react/:emoji` and `POST /api/v1/statuses/:id/unreact/:emoji`, each returning the status: `Reactions.ReactAsync` and `Reactions.UnreactAsync`. Their Mastodon layer has no list of who reacted, so `Reactions.GetAsync` throws `NotSupportedException` there. Firefish is taken to have Sharkey's routes, which Sharkey inherited from it; the live suite or a fixture confirms (Task 29)
- [ ] Friendica: its `develop` branch routes Pleroma's `GET /api/v1/pleroma/statuses/:id/reactions` and `GET`, `PUT` and `DELETE …/reactions/:emoji`, and the `POST /api/v1/statuses/:id/react/:emoji` and `…/unreact/:emoji` of Iceshrimp.NET and Sharkey (`static/routes.config.php`; Task 31 named Fedibird's paths, which it does not route), but no release carries them yet (neither 2026.05-1 nor `2026.08-rc`), so `ReactionsApi` still throws `NotSupportedException` on Friendica. When a release carries them, `ReactionsApi.GetStyle` gives Friendica the paths that release has and `FriendicaFeatures` answers `EmojiReactions` from that release (Task 31a)

### Pleroma's chats

Sources, read on 2026-12-04: Pleroma's *Chats* page (`docs-develop.pleroma.social/backend/development/API/chats/`), and its `ChatController`, `ChatOperation`, `ChatView` and `Chat.MessageReferenceView` from the official GitHub mirror (`pleroma-social/pleroma`, `develop`), since `git.pleroma.social` answered automated reads with 404. Akkoma removed chats in 2022.08 (its `CHANGELOG.md`, read from a GitHub mirror, since `akkoma.dev` refuses automated reads).

- [x] `GET /api/v2/pleroma/chats` (`with_muted`, `pinned`, paged by the `Link` header): `Chats.GetAsync` (Task 30)
- [x] `POST /api/v1/pleroma/chats/by-account-id/:id`: `Chats.GetOrCreateAsync` (Task 30)
- [x] `GET /api/v1/pleroma/chats/:id`: `Chats.GetByIdAsync` (Task 30)
- [x] `GET /api/v1/pleroma/chats/:id/messages` (paged by the `Link` header): `Chats.GetMessagesAsync` (Task 30)
- [x] `POST /api/v1/pleroma/chats/:id/messages` (`content`, `media_id`, the `Idempotency-Key` header): `Chats.SendAsync` with `ChatMessageParameters` (Task 30)
- [x] `DELETE /api/v1/pleroma/chats/:id/messages/:message_id`, returning the message: `Chats.DeleteMessageAsync` (Task 30)
- [x] `POST /api/v1/pleroma/chats/:id/read` (`last_read_id`, which Pleroma requires): `Chats.MarkReadAsync` (Task 30)
- [x] `POST /api/v1/pleroma/chats/:id/messages/:message_id/read`: `Chats.MarkMessageReadAsync` (Task 30)
- [x] `POST /api/v1/pleroma/chats/:id/pin` and `…/unpin`: `Chats.PinAsync` and `Chats.UnpinAsync` (Task 30)
- [ ] `GET /api/v1/pleroma/chats`, the unpaged list `v2` replaces: not covered, `Chats.GetAsync` reads `v2` (Task 30)
- [x] `Chat` (`id`, `account`, `unread`, `last_message`, `updated_at`, `pinned`) and `ChatMessage` (`id`, `chat_id`, `account_id`, `content`, `created_at`, `emojis`, `attachment`, `card`, `unread`, `idempotency_key`): `Chat` and `ChatMessage` (Task 30)
- [x] `pleroma:chat_mention` notifications, with `chat_message`: `NotificationType.PleromaChatMention` and `Notification.ChatMessage` (Task 30)
- [x] `pleroma:chat_update` stream events, whose payload is the chat, on `user:pleroma_chat`: `ChatUpdateEvent` and `StreamName.UserPleromaChat` (Task 30)

### Timelines and posting

Sources, read on 2026-12-04: Pleroma's and Akkoma's *Differences in Mastodon API responses* pages (Akkoma's from `docs.akkoma.dev/stable/`), Pleroma's `StatusOperation` and `StatusView` (`pleroma-social/pleroma`, `develop`), Akkoma's `StatusOperation` and `StatusView` read from a GitHub mirror of its `akkoma` branch (`animeavi/pleroma`), since `akkoma.dev` refuses automated reads, glitch-soc's `Api::V1::StatusesController` (`glitch-soc/mastodon`, `main`), and GoToSocial's `internal/api/model/status.go` (Codeberg, `main`: `local_only` on posting and on a status, left out of a status when false).

- [x] `GET /api/v1/timelines/bubble` (Akkoma): `Timelines.GetBubbleAsync` (Task 30)
- [x] `local_only` on posting and on a status (glitch-soc, Hometown, GoToSocial): `PostStatusParameters.LocalOnly` and `Status.LocalOnly` (Task 30)
- [x] The `local` visibility (Akkoma, Pleroma): `StatusVisibility.Local`, which `Status.LocalOnly` also reads (Task 30)
- [x] `expires_in` on posting (seconds, more than an hour) and `pleroma.expires_at` on a status, which only the author sees (Akkoma, Pleroma): `PostStatusParameters.ExpiresIn` and `Status.ExpiresAt` (Task 30)
- [x] Fedibird's expiring posts (`Api::V1::StatusesController`, `PostStatusService` and `REST::StatusSerializer` in `fedibird/mastodon`, branch `fedibird`): `expires_in` on posting in seconds, as Akkoma and Pleroma take it (more than 40 seconds), and the top-level `expires_at` on a status, shown to everyone: `PostStatusParameters.ExpiresIn` and `Status.ExpiresAt`, which reads the top-level value first. Fedibird's `expires_at` and `expires_action` (`mark` or `delete`) on posting are not covered (Task 31a)
- [x] `quote_id` on posting (Akkoma; Pleroma, where it is deprecated for `quoted_status_id` but still taken): `Statuses.PostAsync` and `Statuses.ScheduleAsync` send it to Akkoma and Pleroma, `quoted_status_id` to every other server (Task 30). Since Task 31a: `quote_id` also goes to Mitra (`docs/openapi.yaml`, `CHANGELOG.md`), Fedibird (`Api::V1::StatusesController`), Friendica (`Module/Api/Mastodon/Statuses.php`, the 2026.05 release and `develop`) and Sharkey (its Mastodon layer's `endpoints/status.ts`), which take only that name, and Firefish, treated like Sharkey, whose Mastodon layer came from Firefish's (review round 3); Pleroma 2.10.0 and later (its `CHANGELOG.md`: "Support `quoted_status_id` parameter in post creation request") and Akkoma 3.18.0 and later (its `StatusOperation` at `v3.18.0`, not at `v3.17.0`) get `quoted_status_id`, since both now mark `quote_id` deprecated, and earlier ones, or either with no version known, `quote_id`, which every release with quotes takes. Iceshrimp.NET takes both names and gets `quoted_status_id` (Task 31a)
- [x] The quote on a status: Akkoma's (and Fedibird's) top-level `quote`, the quoted status itself, with `quote_id`; Pleroma's top-level `quote`, Mastodon's form; Pleroma's `pleroma.quote`, `pleroma.quote_id` and `pleroma.quote_visible`: `Status.Quote`, one `Quote` on every server (Task 30)
- [x] The fields of `pleroma` on a status a client can use: `content` and `spoiler_text` (`text/plain`), `conversation_id`, `direct_conversation_id`, `in_reply_to_account_acct`, `parent_visible`, `pinned_at`: `Status.PlainTextContent`, `PlainTextSpoilerText`, `ConversationId`, `DirectConversationId`, `InReplyToAccountAcct`, `ParentVisible`, `PinnedAt` (Task 30)
- [x] The fields of `pleroma` on an account a client can use: `is_admin`, `is_moderator`, `background_image`, `accepts_chat_messages`, `favicon`, `unread_conversation_count`, `unread_notifications_count`: `Account.IsAdmin`, `IsModerator`, `BackgroundImage`, `AcceptsChatMessages`, `Favicon`, `UnreadConversationCount`, `UnreadNotificationsCount` (Task 30)
- [x] `pleroma.unread_count` on a marker (Akkoma, Pleroma): `Marker.UnreadCount` (Task 30)
- [ ] The rest of `pleroma` and `akkoma` (`local`, `context`, `thread_muted`, `bookmark_folder`, `list_id`, an account's `ap_id`, `tags`, `relationship`, `hide_*`, `settings_store`, `notification_settings`, Akkoma's `akkoma.source`, `akkoma.instance`, `status_ttl_days`, `permit_followback`): not covered, kept in the written object but not read, as unknown members are; `Muted`, `Uri`, `Relationship` and the Mastodon fields cover most of them (Task 30)

### GoToSocial's interaction policies

Sources, read on 2026-12-04: GoToSocial's `internal/api/model/interactionpolicy.go` and `interaction.go`, and its `interactionrequests` and `interactionpolicies` API modules, on Codeberg (`superseriousbusiness/gotosocial`, `main`, and the `v0.20.0` tag). The documentation pages for these endpoints under `docs.gotosocial.org/en/latest/api/` answered 404, so the Go sources were read instead. GoToSocial 0.20 renamed a rule's `always` and `with_approval` to `automatic_approval` and `manual_approval` and sent both; 0.21 sends only the new names.

- [x] `interaction_policy` on a status and on posting (`can_favourite`, `can_reply`, `can_reblog`, each with `automatic_approval` and `manual_approval`, or `always` and `with_approval` before 0.20): `Status.InteractionPolicy` and `PostStatusParameters.InteractionPolicy` (`InteractionPolicy`, `InteractionPolicyRule` with `AutomaticApproval` and `ManualApproval`, the `InteractionPolicyValue` open enum); a rule reads either pair, and the library sends both (Task 30)
- [x] `GET /api/v1/interaction_policies/defaults`: `InteractionPolicies.GetDefaultsAsync` (`DefaultInteractionPolicies`) (Task 30)
- [x] `PATCH /api/v1/interaction_policies/defaults` (each visibility, a null one put back to the server's default): `InteractionPolicies.UpdateDefaultsAsync` (Task 30)
- [x] `GET /api/v1/interaction_requests` (`status_id`, the three kinds, paged by the `Link` header): `InteractionRequests.GetAsync` with `InteractionRequestParameters` (Task 30)
- [x] `GET /api/v1/interaction_requests/:id`: `InteractionRequests.GetByIdAsync` (Task 30)
- [x] `POST /api/v1/interaction_requests/:id/authorize`: `InteractionRequests.AcceptAsync` (Task 30)
- [x] `POST /api/v1/interaction_requests/:id/reject`: `InteractionRequests.RejectAsync` (Task 30)
- [x] `InteractionRequest` (`id`, `type`, `created_at`, `account`, `status`, `reply`, `accepted_at`, `rejected_at`): `InteractionRequest`, its `type` the `InteractionRequestType` open enum (Task 30)

### The feature table

`ServerFeatures` answers each `ServerFeature` for the other servers from a table per server
(`Servers/<Server>Features.cs`, each entry with its source), written from the sources below. A
feature is supported from the release a source says added it (`FeatureGate.Since`), or from the
release a source first shows it in when none says which added it (`KnownIn`: unknown before);
it is unsupported where the server's routes, documentation or changelog show it lacks it
(`Never`, for every version: a later release that adds it needs the table updated), including
an endpoint that only ever answers an empty list or the server's "unimplemented" answer; and it is
unknown where no source settles it, where the server has it only in part (each table names what
is missing), or where it exists only on a development branch after the latest release. Versions
are the ones NodeInfo reports. Every source was read on 2026-12-04.

- [x] glitch-soc (build label `glitch`; `glitch-soc/mastodon`, `main`, at 5.1.0 in development): `config/routes/api.rb`, `Api::V1::StatusesController` and pull request 3364, which added `local_only` on posting in 4.6.0 (before it, local-only posts were made with an eye emoji). No reactions on posts (only on announcements), no chats, bubble timeline, expiring posts or interaction policies (Task 31)
- [x] Hometown (build label `hometown-…`; `hometown-fork/hometown`, `hometown-dev`, latest release `v4.7.7+hometown-1.4.2`): `config/routes/api.rb`, and `Api::V1::StatusesController` there and at `v1.0.0+2.9.3`, its first release, which already took `local_only`. The other five extensions are absent (Task 31)
- [x] GoToSocial (latest release 0.22.3): the release notes of every release through Codeberg's API, and `internal/api/` on `main` (`ebb44901`) and at every tag, on Codeberg; the API pages under `docs.gotosocial.org/en/latest/api/` answered 404. Unknown: `RemoveFromFollowers` and the accounts half of `MultipleAccountsAndStatuses` (only on `main` after 0.22.3), `AdminAccounts` (only the suspend action), `AdminReports` (no assigning or reopening), `AdminDomainBlocks` (suspensions only, without Mastodon's severity fields). Featured hashtags, announcements, trends and suggestions v2 answer only empty lists, so they count as unsupported (Task 31)
- [x] Akkoma (latest release 3.20.1, calendar release 2026.08; the changelog's headings give each calendar release's version): `CHANGELOG.md`, `router.ex` at every tag from `v3.0.0` to `v3.20.1`, the API specification, `StatusView` and `WebsocketHandler`, read from the GitHub mirror `external-mirrors/akkoma` (akkoma.dev refuses automated reads; `animeavi/pleroma`, used before, stops at 3.15.2), and the *Differences in Mastodon API responses* and *Akkoma API* pages on `docs.akkoma.dev/stable/`. Chats were removed in 3.1.0 (2022.08) and are unknown before it. `StreamingMultiplex` is unsupported: the socket takes `subscribe` since 3.2.0 but never `unsubscribe`, so `MultiplexMode.Auto` opens one socket per stream (review round 3). Unknown: `MultipleAccountsAndStatuses` (statuses only), `QuotesWrite` (`quoted_status_id` since 3.18.0, no list, policy or revocation), `OAuthSignUp` (the OAuth controller was not read) (Task 31)
- [x] Pleroma (latest release 2.12.0): `CHANGELOG.md` and `router.ex` at every tag from `v1.0.0` to `v2.12.0` and on `develop`, the API specification, `StatusView`, `WebsocketHandler` and the OAuth controller, from the GitHub mirror `pleroma-social/pleroma` (`git.pleroma.social` answered 404), and the *Differences* page on `docs-develop.pleroma.social`. Releases before 1.0.0 were not read, so what 1.0.0 has is unknown before it. Pleroma has grouped notifications (2.11.0) and the accounts and reports of Mastodon's admin API (2.11.0). Unknown: `UnreadCount` (only `/api/v2/notifications/unread_count`), `MultipleAccountsAndStatuses` (statuses only), `QuotesWrite` (`quoted_status_id` and the quotes list since 2.10.0, no policy or revocation), `AdminAccounts` (no unsilence, unsuspend or unsensitive), `AdminReports` (no update), `DeleteMedia` (only on `develop`). The mirror's tag `v3.0.0` is Akkoma's first release, not Pleroma's (Task 31)
- [x] Friendica (latest release 2026.05-1): `static/routes.config.php` at every release tag from 2019.12 to 2026.05, on `2026.08-rc` and on `develop`, the modules under `src/Module/Api/Mastodon/`, the entities under `src/Object/Api/Mastodon/`, `CHANGELOG`, and its Mastodon API page, which has moved from the `doc/API-Mastodon.md` the plan names to `doc/en/spec/api/mastodon.md` (and in places disagrees with the routes on `develop`; the routes were trusted). A route mapped to its `Unimplemented` module, or answered with empty data, counts as unsupported. Unknown: `ScheduledStatuses` (no rescheduling), `Polls` (read only), `Edit` (no history), and what only `2026.08-rc` or `develop` has: `MultipleAccountsAndStatuses`, `AuthorizationServerMetadata`, `DeleteMedia`, `AdminAccounts`, `AdminReports`, `AdminReportsUnresolvedFilter` and `EmojiReactions` (on `develop` only: Pleroma's paths and the `react` and `unreact` of Iceshrimp.NET and Sharkey, which `ReactionsApi` does not yet send to Friendica; see *Emoji reactions on posts*) (Task 31)
- [x] Mitra (latest release 6.1.0): the routes in `mitra_api/src/mastodon_api/`, `mitra_api/src/server.rs`, `docs/openapi.yaml` and `CHANGELOG.md` (which begins at 1.9.0), on Codeberg, `main`. Mitra has no streaming API. Unknown: `Edit` (no history), `NotificationPolicy` (read only), `MultipleAccountsAndStatuses` (statuses only), `ExclusiveLists` (every list is exclusive, which cannot be set), `AdminAccountsV2` (no filters). Its filters v2 answer an empty list and cannot be written, so they count as unsupported (Task 31)
- [x] Pixelfed (latest release 0.15.2): `routes/api.php`, `routes/web-api.php` and `routes/web.php` at every tag from `v0.10.0` to `v0.15.2` and on `dev`, `ApiV1Controller` at each tag, the other API controllers and the status transformers, and `CHANGELOG.md` (which stops at 0.14.3); `docs.pixelfed.org`'s API page answered 404. Filters v1, endorsements, trends, announcements and suggestions answer only empty lists. Unknown: `Polls` (served on the web session's routes, not the OAuth API, and not posted), `FiltersV2` (no keyword or status sub-resources), `QuotesWrite` (only the quote policy), `OAuthSignUp` (not read); `Conversations` is known from 0.14.2, when deleting and marking read came (Task 31)
- [x] Fedibird (`fedibird/mastodon`, branch `fedibird`, its default, based on Mastodon 4.2.13; `main` is a stale 3.4.1 base, and there are no releases): `config/routes.rb`, the API controllers, the serializers, `CustomFilter`, `PostStatusService` and `streaming/index.js`. It reports `0.1` in NodeInfo on every build (Mastodon's version is in NodeInfo's `metadata.upstream` and the instance document) and no `api_versions`, so each entry holds for every Fedibird. `ExpiringPosts`, unknown at first because `Status.ExpiresAt` did not read Fedibird's top-level `expires_at`, is supported since Task 31a, which reads it (Task 31)
- [x] Iceshrimp.NET (latest release 2026.1.4-beta): the routes, request schemas and entities of every controller under `Iceshrimp.Backend/Controllers/Mastodon/` and `…/Pleroma/`, the streaming `WebSocketConnection`, `Pages/OAuth/Authorize.razor` and `CHANGELOG.md`, on iceshrimp.dev, on `dev` and at the tags `v2024.1-beta1` to `beta4`, `v2025.1-beta5`, `v2026.1-beta` and `v2026.1.4-beta`. The betas of one year share their numbers (2024.1-beta1 to beta4 are all 2024.1.0), so `RemoveFromFollowers`, added in beta4, is known only from 2025.1. Unknown: `Announcements` (reacting answers 501), `LocalOnlyPosts` (taken on posting, but shown on a status only to a token marked as a Pleroma or Akkoma client), `QuotesWrite` (`quoted_status_id` since 2026.1, no policy, list or revocation on Mastodon's paths), and what only `dev` has: `Translation`, `ProfileApi`, `ExcludeDirect` (Task 31)
- [x] Sharkey (latest release 2025.4.8): its Mastodon layer (`packages/backend/src/server/api/mastodon/`), the bundled Misskey client it calls (`packages/megalodon/`), and the streaming, OAuth and well-known services, on `stable`, `develop` and the tags from `2023.9.1.beta4` to `2025.4.3`, and the release notes from 2024.3.1 to 2025.4.8, read through activitypub.software's GitLab API, which answered (its web pages refuse automated reads). A route whose Misskey call is not implemented (filters v1), or that answers only an empty list, counts as unsupported; Sharkey has no Mastodon streaming API. Unknown: `Conversations` (reading only), `Bookmarks` (listing only), `TrendingStatusesAndLinks` (links always empty), `Announcements` (dismissing reads the ID from the body), `AuthorizationServerMetadata` (Misskey's, with Misskey's permissions as scopes), `InstanceV2` (only on `develop`), and `ScheduledStatuses`, which the 2024.11.1 release notes announce for the Mastodon API while the code read passes `scheduled_at` on to nothing (Task 31)
- [ ] Firefish: not answered (every feature `Unknown`). Its source could not be read (firefish.dev's API answered 404, and no mirror was found), and its versions do not follow Sharkey's, so Sharkey's table is not used for it (Task 31)
- [ ] Hollo, snac, Takahē and other servers: not researched; every feature is `Unknown` (Task 31)
