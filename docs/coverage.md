# API coverage

Every method and entity on docs.joinmastodon.org's *Methods* and *Entities* pages, as of
Mastodon 5.0, grouped as the documentation groups them, each with the C# member or type that
covers it and the task of [the plan](plans/001-mastosharp-library.md) that adds it. A second part
lists the extensions the other servers add.

A line is ticked by the task that covers it. Where the plan does not yet name a member, the
line says which task decides: that task adds the method or records here why it does not. A line
marked *not planned* is an endpoint the documentation lists as removed, or deprecated with a
replacement; Task 33 confirms each and records the reason. The list was written from the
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
- [ ] `PATCH /api/v1/accounts/update_credentials`: `Accounts.UpdateCredentialsAsync` (Task 17)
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
- [ ] `GET /api/v1/accounts/:id/identity_proofs` (deprecated in 3.5): not planned, identity proofs are gone (Task 33)
- [x] `GET /api/v1/bookmarks`: `Timelines.GetBookmarksAsync` (Task 7)
- [x] The favorites list (`GET`, under `/api/v1/`): `Timelines.GetFavoritesAsync` (Task 7)
- [ ] `GET /api/v1/mutes`: `Mutes.GetAsync` (Task 20)
- [ ] `GET /api/v1/blocks`: `Blocks.GetAsync` (Task 20)
- [ ] `GET /api/v1/domain_blocks`: `DomainBlocks.GetAsync` (Task 20)
- [ ] `POST /api/v1/domain_blocks`: `DomainBlocks.BlockAsync` (Task 20)
- [ ] `DELETE /api/v1/domain_blocks`: `DomainBlocks.UnblockAsync` (Task 20)
- [ ] `POST /api/v1/reports`: `Reports.CreateAsync` (Task 20)
- [ ] `GET /api/v1/follow_requests`: `FollowRequests.GetAsync` (Task 20)
- [ ] `POST /api/v1/follow_requests/:account_id/authorize`: `FollowRequests.AuthorizeAsync` (Task 20)
- [ ] `POST /api/v1/follow_requests/:account_id/reject`: `FollowRequests.RejectAsync` (Task 20)
- [x] `GET /api/v1/endorsements`: `Accounts.GetMyEndorsementsAsync` (Task 16)
- [ ] `GET /api/v1/featured_tags`: `FeaturedTags.GetAsync` (Task 21)
- [ ] `POST /api/v1/featured_tags`: `FeaturedTags.CreateAsync` (Task 21)
- [ ] `DELETE /api/v1/featured_tags/:id`: `FeaturedTags.DeleteAsync` (Task 21)
- [ ] `GET /api/v1/featured_tags/suggestions`: `FeaturedTags.GetSuggestionsAsync` (Task 21)
- [ ] `GET /api/v1/followed_tags`: `Tags.GetFollowedAsync` (Task 21)
- [ ] `GET /api/v1/preferences`: `Accounts.GetPreferencesAsync` (Task 17)
- [ ] `GET /api/v1/profile`: `Profile.GetAsync` (Task 17)
- [ ] `PATCH /api/v1/profile`: `Profile.UpdateAsync` (Task 17)
- [ ] `DELETE /api/v1/profile/avatar`: Task 17 decides
- [ ] `DELETE /api/v1/profile/header`: Task 17 decides
- [ ] `GET /api/v2/suggestions`: `Suggestions.GetAsync` (Task 22)
- [ ] `DELETE /api/v1/suggestions/:account_id`: `Suggestions.RemoveAsync` (Task 22)
- [ ] `GET /api/v1/suggestions` (deprecated, v1): Task 22 decides
- [ ] `GET /api/v1/tags/:name`: `Tags.GetAsync` (Task 21)
- [ ] `POST /api/v1/tags/:name/follow`: `Tags.FollowAsync` (Task 21)
- [ ] `POST /api/v1/tags/:name/unfollow`: `Tags.UnfollowAsync` (Task 21)
- [ ] `POST /api/v1/tags/:id/feature`: `Tags.FeatureAsync` (Task 21)
- [ ] `POST /api/v1/tags/:id/unfeature`: `Tags.UnfeatureAsync` (Task 21)

#### Filters

- [ ] `GET /api/v2/filters`: `Filters.GetAllAsync` (Task 19)
- [ ] `GET /api/v2/filters/:id`: `Filters.GetAsync` (Task 19)
- [ ] `POST /api/v2/filters`: `Filters.CreateAsync` (Task 19)
- [ ] `PUT /api/v2/filters/:id`: `Filters.UpdateAsync` (Task 19)
- [ ] `DELETE /api/v2/filters/:id`: `Filters.DeleteAsync` (Task 19)
- [ ] `GET /api/v2/filters/:filter_id/keywords`: `Filters.GetKeywordsAsync` (Task 19)
- [ ] `POST /api/v2/filters/:filter_id/keywords`: `Filters.AddKeywordAsync` (Task 19)
- [ ] `GET /api/v2/filters/keywords/:id`: `Filters.GetKeywordAsync` (Task 19)
- [ ] `PUT /api/v2/filters/keywords/:id`: `Filters.UpdateKeywordAsync` (Task 19)
- [ ] `DELETE /api/v2/filters/keywords/:id`: `Filters.DeleteKeywordAsync` (Task 19)
- [ ] `GET /api/v2/filters/:filter_id/statuses`: `Filters.GetStatusesAsync` (Task 19)
- [ ] `POST /api/v2/filters/:filter_id/statuses`: `Filters.AddStatusAsync` (Task 19)
- [ ] `GET /api/v2/filters/statuses/:id`: `Filters.GetStatusAsync` (Task 19)
- [ ] `DELETE /api/v2/filters/statuses/:id`: `Filters.DeleteStatusAsync` (Task 19)
- [ ] `GET /api/v1/filters`: `LegacyFilters.GetAllAsync` (Task 19)
- [ ] `GET /api/v1/filters/:id`: `LegacyFilters.GetAsync` (Task 19)
- [ ] `POST /api/v1/filters`: `LegacyFilters.CreateAsync` (Task 19)
- [ ] `PUT /api/v1/filters/:id`: `LegacyFilters.UpdateAsync` (Task 19)
- [ ] `DELETE /api/v1/filters/:id`: `LegacyFilters.DeleteAsync` (Task 19)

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
- [ ] `GET /api/v1/statuses/:id/card` (removed in 3.0): not planned, the status carries its card (Task 33)
- [x] `GET /api/v1_alpha/async_refreshes/:id`: `Statuses.GetAsyncRefreshAsync`, for the refresh `StatusContext.AsyncRefresh` reports (Task 9)
- [x] `POST /api/v2/media`: `Media.UploadAsync`, polling until processed (Task 10)
- [x] `GET /api/v1/media/:id`: `Media.GetAsync` (Task 10)
- [x] `PUT /api/v1/media/:id`: `Media.UpdateAsync` (Task 10)
- [x] `DELETE /api/v1/media/:id` (4.4): `Media.DeleteAsync` (Task 10)
- [ ] `POST /api/v1/media` (deprecated in 3.1.3): not planned, v2 replaces it on Mastodon 3.1.3 and later and on the other servers the library covers (Task 10; Task 33 confirms)
- [x] `GET /api/v1/polls/:id`: `Polls.GetAsync` (Task 15)
- [x] `POST /api/v1/polls/:id/votes`: `Polls.VoteAsync` (Task 15)
- [x] `GET /api/v1/scheduled_statuses`: `ScheduledStatuses.GetAllAsync` (Task 15)
- [x] `GET /api/v1/scheduled_statuses/:id`: `ScheduledStatuses.GetAsync` (Task 15)
- [x] `PUT /api/v1/scheduled_statuses/:id`: `ScheduledStatuses.RescheduleAsync` (Task 15)
- [x] `DELETE /api/v1/scheduled_statuses/:id`: `ScheduledStatuses.CancelAsync` (Task 15)

#### Timelines

- [x] `GET /api/v1/timelines/public`: `Timelines.GetPublicAsync` (Task 7)
- [x] `GET /api/v1/timelines/tag/:hashtag`: `Timelines.GetHashtagAsync` (Task 7)
- [x] `GET /api/v1/timelines/home` (5.0's `exclude_*` filters included): `Timelines.GetHomeAsync` (Task 7)
- [x] `GET /api/v1/timelines/link`: `Timelines.GetLinkAsync` (Task 7)
- [x] `GET /api/v1/timelines/list/:list_id`: `Timelines.GetListAsync` (Task 7)
- [ ] `GET /api/v1/timelines/direct` (deprecated in 2.6, removed in 3.0): not planned, conversations (Task 14) replace it (Task 7; Task 33 confirms)
- [x] `GET /api/v1/conversations`: `Conversations.GetAsync` (Task 14)
- [x] `DELETE /api/v1/conversations/:id`: `Conversations.DeleteAsync` (Task 14)
- [x] `POST /api/v1/conversations/:id/read`: `Conversations.MarkReadAsync` (Task 14)
- [ ] `GET /api/v1/lists`: `Lists.GetAllAsync` (Task 18)
- [ ] `GET /api/v1/lists/:id`: `Lists.GetAsync` (Task 18)
- [ ] `POST /api/v1/lists`: `Lists.CreateAsync` (Task 18)
- [ ] `PUT /api/v1/lists/:id`: `Lists.UpdateAsync` (Task 18)
- [ ] `DELETE /api/v1/lists/:id`: `Lists.DeleteAsync` (Task 18)
- [ ] `GET /api/v1/lists/:id/accounts`: `Lists.GetAccountsAsync` (Task 18)
- [ ] `POST /api/v1/lists/:id/accounts`: `Lists.AddAccountsAsync` (Task 18)
- [ ] `DELETE /api/v1/lists/:id/accounts`: `Lists.RemoveAccountsAsync` (Task 18)
- [x] `GET /api/v1/markers`: `Markers.GetAsync`, returning `TimelineMarkers` (Task 14)
- [x] `POST /api/v1/markers`: `Markers.SaveAsync`, a 409 as `MastodonConflictException` (Task 14)

#### Streaming

- [x] WebSocket `/api/v1/streaming` (subscribe and unsubscribe messages, or `?stream=`): `Streaming.ConnectAsync` and `StreamingConnection` (Task 11)
- [x] `GET /api/v1/streaming/health`: `Streaming.IsHealthyAsync` (Task 11)
- [ ] Server-sent events (`GET /api/v1/streaming/user` and the other HTTP stream paths): not planned, the library streams over WebSockets (Task 33)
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
- [ ] Event `announcement`: `AnnouncementEvent` (Task 25)
- [ ] Event `announcement.reaction`: `AnnouncementReactionEvent` (Task 25)
- [ ] Event `announcement.delete`: `AnnouncementDeleteEvent` (Task 25)

#### Notifications

- [x] `GET /api/v1/notifications`: `Notifications.GetAsync`, with `NotificationParameters` (Task 8)
- [x] `GET /api/v1/notifications/:id`: `Notifications.GetByIdAsync` (Task 8; not a `GetAsync` overload, which the public API analyzer refuses beside the list's optional parameters)
- [x] `POST /api/v1/notifications/clear`: `Notifications.ClearAsync` (Task 8)
- [x] `POST /api/v1/notifications/:id/dismiss`: `Notifications.DismissAsync` (Task 8)
- [ ] `POST /api/v1/notifications/dismiss` (removed in 3.0): not planned, replaced by the line above (Task 33)
- [x] `GET /api/v1/notifications/unread_count`: `Notifications.GetUnreadCountAsync`, with `UnreadCountParameters` (Task 8)
- [ ] `GET /api/v2/notifications/policy`: `Notifications.GetPolicyAsync` (Task 23)
- [ ] `PATCH /api/v2/notifications/policy`: `Notifications.UpdatePolicyAsync` (Task 23)
- [ ] `GET /api/v1/notifications/requests`: `Notifications.GetRequestsAsync` (Task 23)
- [ ] `GET /api/v1/notifications/requests/:id`: `Notifications.GetRequestAsync` (Task 23)
- [ ] `POST /api/v1/notifications/requests/:id/accept`: `Notifications.AcceptRequestAsync` (Task 23)
- [ ] `POST /api/v1/notifications/requests/:id/dismiss`: `Notifications.DismissRequestAsync` (Task 23)
- [ ] `POST /api/v1/notifications/requests/accept`: `Notifications.AcceptRequestsAsync` (Task 23)
- [ ] `POST /api/v1/notifications/requests/dismiss`: `Notifications.DismissRequestsAsync` (Task 23)
- [ ] `GET /api/v1/notifications/requests/merged`: `Notifications.GetRequestsMergedAsync` (Task 23)
- [x] `GET /api/v2/notifications`: `GroupedNotifications.GetAsync`, with `GroupedNotificationParameters` (Task 8)
- [x] `GET /api/v2/notifications/:group_key`: `GroupedNotifications.GetGroupAsync` (Task 8)
- [x] `POST /api/v2/notifications/:group_key/dismiss`: `GroupedNotifications.DismissGroupAsync` (Task 8)
- [x] `GET /api/v2/notifications/:group_key/accounts`: `GroupedNotifications.GetGroupAccountsAsync` (Task 8)
- [x] `GET /api/v2/notifications/unread_count`: `GroupedNotifications.GetUnreadCountAsync`, with `GroupedUnreadCountParameters` (Task 8)
- [ ] `/api/v2_alpha/notifications` and its sub-paths (the 4.3 alpha): not planned, replaced by `/api/v2/notifications` (Task 33)
- [ ] `POST /api/v1/push/subscription`: `Push.SubscribeAsync` (Task 26)
- [ ] `GET /api/v1/push/subscription`: `Push.GetAsync` (Task 26)
- [ ] `PUT /api/v1/push/subscription`: `Push.UpdateAsync` (Task 26)
- [ ] `DELETE /api/v1/push/subscription`: `Push.UnsubscribeAsync` (Task 26)

#### Search

- [ ] `GET /api/v2/search`: `Search.SearchAsync` (Task 22)
- [ ] `GET /api/v1/search` (removed in 3.0): not planned, replaced by v2 (Task 33)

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
- [ ] `GET /api/v1/trends/tags`: `Trends.GetTagsAsync` (Task 22)
- [ ] `GET /api/v1/trends/statuses`: `Trends.GetStatusesAsync` (Task 22)
- [ ] `GET /api/v1/trends/links`: `Trends.GetLinksAsync` (Task 22)
- [ ] `GET /api/v1/directory`: `Directory.GetAsync` (Task 22)
- [ ] `GET /api/v1/announcements`: `Announcements.GetAllAsync` (Task 25)
- [ ] `POST /api/v1/announcements/:id/dismiss`: `Announcements.DismissAsync` (Task 25)
- [ ] `PUT /api/v1/announcements/:id/reactions/:name`: `Announcements.AddReactionAsync` (Task 25)
- [ ] `DELETE /api/v1/announcements/:id/reactions/:name`: `Announcements.RemoveReactionAsync` (Task 25)
- [x] `GET /health`: `Instance.IsHealthyAsync` (Task 6)
- [x] `GET /api/oembed`: `Instance.GetOEmbedAsync`, returning `OEmbed` (Task 6)
- [ ] `GET /api/proofs` (removed in 3.5): not planned, identity proofs are gone (Task 33)

Named in the plan but not on the documentation's methods pages as of 2026-12-04: Mastodon serves
it since 4.0 (`Api::V1::Instances::LanguagesController`, which its web app reads), with each
language's `code` and `name`:

- [x] `GET /api/v1/instance/languages`: `Instance.GetLanguagesAsync`, returning `InstanceLanguage` (Task 6)

#### Annual reports

- [ ] `GET /api/v1/annual_reports`: `AnnualReports.GetAllAsync` (Task 25)
- [ ] `GET /api/v1/annual_reports/:year`: `AnnualReports.GetAsync` (Task 25)
- [ ] `GET /api/v1/annual_reports/:year/state`: `AnnualReports.GetStateAsync` (Task 25)
- [ ] `POST /api/v1/annual_reports/:year/read`: `AnnualReports.MarkReadAsync` (Task 25)
- [ ] `POST /api/v1/annual_reports/:year/generate`: `AnnualReports.GenerateAsync` (Task 25)

#### Collections

- [ ] `POST /api/v1/collections`: `Collections.CreateAsync` (Task 24)
- [ ] `GET /api/v1/collections/:id`: `Collections.GetAsync` (Task 24)
- [ ] `GET /api/v1/accounts/:account_id/collections`: `Collections.GetForAccountAsync` (Task 24)
- [ ] `GET /api/v1/accounts/:account_id/in_collections`: `Collections.GetContainingAsync` (Task 24)
- [ ] `PATCH /api/v1/collections/:id`: `Collections.UpdateAsync` (Task 24)
- [ ] `DELETE /api/v1/collections/:id`: `Collections.DeleteAsync` (Task 24)
- [ ] `POST /api/v1/collections/:collection_id/items`: `Collections.AddAccountAsync` (Task 24)
- [ ] `DELETE /api/v1/collections/:collection_id/items/:id`: `Collections.RemoveItemAsync` (Task 24)
- [ ] `POST /api/v1/collections/:collection_id/items/:id/revoke`: `Collections.RevokeAsync` (Task 24)

#### Admin

- [ ] `GET /api/v1/admin/accounts` (v1): Task 27 decides; the plan uses v2
- [ ] `GET /api/v2/admin/accounts`: `Admin.Accounts.GetAsync` (Task 27)
- [ ] `GET /api/v1/admin/accounts/:id`: `Admin.Accounts.GetAsync(id)` (Task 27)
- [ ] `POST /api/v1/admin/accounts/:id/approve`: `Admin.Accounts.ApproveAsync` (Task 27)
- [ ] `POST /api/v1/admin/accounts/:id/reject`: `Admin.Accounts.RejectAsync` (Task 27)
- [ ] `DELETE /api/v1/admin/accounts/:id`: `Admin.Accounts.DeleteAsync` (Task 27)
- [ ] `POST /api/v1/admin/accounts/:id/action`: `Admin.Accounts.ActAsync` (Task 27)
- [ ] `POST /api/v1/admin/accounts/:id/enable`: `Admin.Accounts.EnableAsync` (Task 27)
- [ ] `POST /api/v1/admin/accounts/:id/unsilence`: `Admin.Accounts.UnsilenceAsync` (Task 27)
- [ ] `POST /api/v1/admin/accounts/:id/unsuspend`: `Admin.Accounts.UnsuspendAsync` (Task 27)
- [ ] `POST /api/v1/admin/accounts/:id/unsensitive`: `Admin.Accounts.UnsensitiveAsync` (Task 27)
- [ ] `GET /api/v1/admin/reports`: `Admin.Reports.GetAsync` (Task 27)
- [ ] `GET /api/v1/admin/reports/:id`: `Admin.Reports.GetAsync(id)` (Task 27)
- [ ] `PUT /api/v1/admin/reports/:id`: `Admin.Reports.UpdateAsync` (Task 27)
- [ ] `POST /api/v1/admin/reports/:id/assign_to_self`: `Admin.Reports.AssignToSelfAsync` (Task 27)
- [ ] `POST /api/v1/admin/reports/:id/unassign`: `Admin.Reports.UnassignAsync` (Task 27)
- [ ] `POST /api/v1/admin/reports/:id/resolve`: `Admin.Reports.ResolveAsync` (Task 27)
- [ ] `POST /api/v1/admin/reports/:id/reopen`: `Admin.Reports.ReopenAsync` (Task 27)
- [ ] `GET /api/v1/admin/domain_blocks`: `AdminDomainBlocksApi` (Task 28)
- [ ] `GET /api/v1/admin/domain_blocks/:id`: `AdminDomainBlocksApi` (Task 28)
- [ ] `POST /api/v1/admin/domain_blocks`: `AdminDomainBlocksApi` (Task 28)
- [ ] `PUT /api/v1/admin/domain_blocks/:id`: `AdminDomainBlocksApi` (Task 28)
- [ ] `DELETE /api/v1/admin/domain_blocks/:id`: `AdminDomainBlocksApi` (Task 28)
- [ ] `GET /api/v1/admin/domain_allows`: `AdminDomainAllowsApi` (Task 28)
- [ ] `GET /api/v1/admin/domain_allows/:id`: `AdminDomainAllowsApi` (Task 28)
- [ ] `POST /api/v1/admin/domain_allows`: `AdminDomainAllowsApi` (Task 28)
- [ ] `DELETE /api/v1/admin/domain_allows/:id`: `AdminDomainAllowsApi` (Task 28)
- [ ] `GET /api/v1/admin/email_domain_blocks`: `AdminEmailDomainBlocksApi` (Task 28)
- [ ] `GET /api/v1/admin/email_domain_blocks/:id`: `AdminEmailDomainBlocksApi` (Task 28)
- [ ] `POST /api/v1/admin/email_domain_blocks`: `AdminEmailDomainBlocksApi` (Task 28)
- [ ] `DELETE /api/v1/admin/email_domain_blocks/:id`: `AdminEmailDomainBlocksApi` (Task 28)
- [ ] `GET /api/v1/admin/ip_blocks`: `AdminIpBlocksApi` (Task 28)
- [ ] `GET /api/v1/admin/ip_blocks/:id`: `AdminIpBlocksApi` (Task 28)
- [ ] `POST /api/v1/admin/ip_blocks`: `AdminIpBlocksApi` (Task 28)
- [ ] `PUT /api/v1/admin/ip_blocks/:id`: `AdminIpBlocksApi` (Task 28)
- [ ] `DELETE /api/v1/admin/ip_blocks/:id`: `AdminIpBlocksApi` (Task 28)
- [ ] `GET /api/v1/admin/canonical_email_blocks`: `AdminCanonicalEmailBlocksApi` (Task 28)
- [ ] `GET /api/v1/admin/canonical_email_blocks/:id`: `AdminCanonicalEmailBlocksApi` (Task 28)
- [ ] `POST /api/v1/admin/canonical_email_blocks/test`: `AdminCanonicalEmailBlocksApi.TestAsync` (Task 28)
- [ ] `POST /api/v1/admin/canonical_email_blocks`: `AdminCanonicalEmailBlocksApi` (Task 28)
- [ ] `DELETE /api/v1/admin/canonical_email_blocks/:id`: `AdminCanonicalEmailBlocksApi` (Task 28)
- [ ] `POST /api/v1/admin/dimensions`: `AdminMetricsApi.GetDimensionsAsync` (Task 28)
- [ ] `POST /api/v1/admin/measures`: `AdminMetricsApi.GetMeasuresAsync` (Task 28)
- [ ] `POST /api/v1/admin/retention`: `AdminMetricsApi.GetRetentionAsync` (Task 28)
- [ ] `GET /api/v1/admin/trends/links`: `AdminTrendsApi` (Task 28)
- [ ] `GET /api/v1/admin/trends/statuses`: `AdminTrendsApi` (Task 28)
- [ ] `GET /api/v1/admin/trends/tags`: `AdminTrendsApi` (Task 28)

Named in the plan but not on the documentation's methods pages as of 2026-12-04; Task 28 checks
each against Mastodon's routes and its 5.0 developer notes:

- [ ] Approving and rejecting trending links, statuses and tags (`/api/v1/admin/trends/…/:id/approve` and `…/reject`): `AdminTrendsApi` (Task 28)
- [ ] `GET /api/v1/admin/tags`, `GET /api/v1/admin/tags/:id` and `PUT /api/v1/admin/tags/:id`: `AdminTagsApi` (Task 28)
- [ ] `GET /api/v2/admin/server_checks` (5.0): `AdminServerChecksApi.GetAsync` (Task 28)

### Entities

- [x] `Account`: `Account` (Task 4)
- [x] `CredentialAccount`: `CredentialAccount`, with `AccountSource` (Task 5)
- [ ] `MutedAccount`: Task 20 decides, with `Mutes.GetAsync`
- [x] `PartialAccountWithAvatar`: `PartialAccountWithAvatar` (Task 8)
- [x] `AccountRole`: `AccountRole` (Task 4)
- [x] `Field`: `AccountField` (Task 4)
- [x] `AccountState` (5.0): `AccountState`, with the `AccountStateErrorCode` open enum (Task 5)
- [x] `AccountWarning`: `AccountWarning`, with the `AccountWarningAction` open enum (Task 8)
- [x] `Appeal`: `Appeal`, the appeal of `AccountWarning`, with the `AppealState` open enum (Task 8)
- [ ] `Admin::Account`: `AdminAccount` (Task 27)
- [ ] `Admin::CanonicalEmailBlock`: `AdminCanonicalEmailBlock` (Task 28)
- [ ] `Admin::Cohort` and `CohortData`: `AdminCohort` and its parts (Task 28)
- [ ] `Admin::Dimension` and its data: `AdminDimension` and its parts (Task 28)
- [ ] `Admin::DomainAllow`: `AdminDomainAllow` (Task 28)
- [ ] `Admin::DomainBlock`: `AdminDomainBlock` (Task 28)
- [ ] `Admin::EmailDomainBlock`: `AdminEmailDomainBlock` (Task 28)
- [ ] `Admin::Ip`: `AdminIp` (Task 27)
- [ ] `Admin::IpBlock`: `AdminIpBlock` (Task 28)
- [ ] `Admin::Measure`: `AdminMeasure` (Task 28)
- [ ] `Admin::Report`: `AdminReport` (Task 27)
- [ ] `Admin::Tag` (on the `Tag` page): `AdminTag` (Task 28)
- [ ] `Announcement`: `Announcement` (Task 25)
- [ ] `Announcement::Account`: `AnnouncementAccount` (Task 25)
- [ ] `Announcement::Status`: `AnnouncementStatus` (Task 25)
- [ ] `AnnualReport`: `AnnualReport` (Task 25)
- [ ] `WrappedAnnualReports`: `AnnualReportsResults` (Task 25)
- [x] `Application`: `StatusApplication`, the name and website a status carries (Task 4); the whole entity is `ApplicationInfo`, which `apps/verify_credentials` returns (Task 5)
- [x] `CredentialApplication`: `AppRegistration` (Task 5)
- [x] `AsyncRefresh`: `AsyncRefresh`, with the `AsyncRefreshStatus` open enum; read from the context's `Mastodon-Async-Refresh` header too (Task 9)
- [ ] `Collection`: `Collection` (Task 24)
- [ ] `WrappedCollection` and `Collections`: unwrapped inside `CollectionsApi` (Task 24)
- [ ] `CollectionItem`: `CollectionItem` (Task 24)
- [ ] `WrappedCollectionItem`: unwrapped inside `CollectionsApi` (Task 24)
- [ ] `CollectionWithAccounts`: `CollectionWithAccounts` (Task 24)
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
- [ ] `IdentityProof` (deprecated in 3.5): not planned, identity proofs are gone (Task 33)
- [x] `Instance`: `Instance` and its parts, `configuration.collections`, `wrapstodon` and `configuration.vapid` included (Task 6)
- [x] `InstanceIcon`: `InstanceIcon`, a part of `Instance` (Task 6)
- [x] `List`: `MastodonList`, with the `ListRepliesPolicy` open enum (Task 16)
- [x] `Marker`: `Marker`, held per timeline in `TimelineMarkers` (Task 14)
- [x] `MediaAttachment`: `MediaAttachment`, with `MediaMeta`, `MediaMetaSize` and `MediaFocus` (Task 4)
- [ ] `Notification`: `Notification`, with the `NotificationType` open enum, every attribute but `collection` (Task 8); Task 24 adds `Collection` and ticks this line
- [x] `NotificationFallback`: `NotificationFallback` (Task 8)
- [x] `GroupedNotificationsResults` (on the grouped notifications methods page): `GroupedNotificationsResults`, with `Next` and `Previous` from the `Link` header (Task 8)
- [x] `NotificationGroup` (on the grouped notifications methods page): `NotificationGroup` (Task 8)
- [ ] `NotificationPolicy`: `NotificationPolicy` (Task 23)
- [ ] `NotificationRequest`: `NotificationRequest` (Task 23)
- [x] `Poll`: `Poll` (Task 4)
- [x] `Poll::Option`: `PollOption` (Task 4)
- [ ] `Preferences`: `UserPreferences` (Task 17)
- [x] `PreviewCard`: `PreviewCard` (Task 4)
- [x] `PreviewCardAuthor`: `PreviewCardAuthor` (Task 4)
- [ ] `Trends::Link`: `TrendsLink` (Task 22)
- [x] `PrivacyPolicy`: `PrivacyPolicy` (Task 6)
- [ ] `Profile`: `Profile` (Task 17)
- [x] `Quote`: `Quote` (Task 4)
- [x] `QuoteApproval`: `QuoteApproval` (Task 4)
- [ ] `Reaction`: `AnnouncementReaction` (Task 25)
- [x] `Relationship`: `Relationship` (Task 16)
- [x] `RelationshipSeveranceEvent`: `RelationshipSeveranceEvent`, with the `RelationshipSeveranceEventType` open enum (Task 8)
- [x] `Report`: `Report`, with the `ReportCategory` open enum (Task 8)
- [x] `Role`: `Role`, the role on `CredentialAccount` (Task 5); Task 27's admin entities use the same type
- [x] `Rule`: `InstanceRule`, with `InstanceRuleTranslation` (Task 6)
- [x] `ScheduledStatus`: `ScheduledStatus`, with `ScheduledStatusParams` and `ScheduledStatusParamsPoll` (Task 9)
- [ ] `Search`: `SearchResults` (Task 22)
- [x] `ShallowQuote`: read into `Quote` by `QuoteConverter` (Task 4)
- [ ] `ShallowTag`: `ShallowTag` (Task 24)
- [ ] `Status`: `Status`, every attribute but `tagged_collections` (Task 4); Task 24 adds `TaggedCollections` and ticks this line
- [x] `Status::Mention`: `StatusMention` (Task 4)
- [x] `Status::Tag`: `Tag` (Task 4)
- [x] `StatusEdit`: `StatusEdit`, with `StatusEditPoll` and `StatusEditPollOption` (Task 15)
- [x] `StatusSource`: `StatusSource` (Task 15)
- [ ] `Suggestion`: `AccountSuggestion` (Task 22)
- [x] `Tag`: `Tag`, with `TagHistory` (Task 4)
- [x] `TermsOfService`: `TermsOfService` (Task 6)
- [x] `Token`: `OAuthToken` (Task 5)
- [x] `Translation`: `StatusTranslation` (Task 15)
- [x] `Translation::Poll`, `Translation::Poll::Option` and `Translation::Attachment`: `StatusTranslationPoll`, `StatusTranslationPollOption` and `StatusTranslationAttachment` (Task 15)
- [ ] `V1::Filter`: `LegacyFilter` (Task 19)
- [x] `V1::Instance`: `LegacyInstance` (Task 6)
- [ ] `V1::NotificationPolicy` (deprecated): Task 23 decides
- [ ] `WebPushSubscription`: `WebPushSubscription` (Task 26)

## Part 2: The other servers

Each task records the source of each line (a documentation page or a changelog) when it covers
it, and corrects the path here if the source differs.

### Server detection

- [x] `/.well-known/nodeinfo` and the NodeInfo 2.0 and 2.1 documents: `ServerDetector` (Task 6)
- [x] `/.well-known/host-meta` (RFC 6415, XML or JSON): `ServerDetector`, for split-domain servers (Task 6)
- [x] `/.well-known/webfinger` (RFC 7033): `ServerDetector`, for a handle on a split-domain server (Task 6)

### Post formats

- [x] `configuration.statuses.supported_mime_types` (glitch-soc, GoToSocial and others) and `pleroma.metadata.post_formats` (Akkoma, Pleroma): `ServerInfo.PostFormats` (Task 6)
- [x] `content_type` on posting: `PostStatusParameters.ContentType` (Task 9)
- [x] `content_type` on editing and in the status source: `EditStatusParameters.ContentType` and `StatusSource.ContentType` (Task 15)

### Emoji reactions on posts

- [x] `pleroma:emoji_reaction` notifications (Akkoma, Pleroma), with `emoji` and `emoji_url`, and `emoji_reaction` notifications (Fedibird and other Mastodon forks), whose emoji comes in an `emoji_reaction` object (`name`, `url`, `static_url`, `domain`; Fedibird's `REST::NotificationSerializer`): `NotificationType.PleromaEmojiReaction`, `NotificationType.EmojiReaction`, `Notification.Emoji` and `Notification.EmojiUrl` (which read Fedibird's object when no `emoji` came), and `Notification.EmojiReaction` (`NotificationEmojiReaction`) (Task 8)
- [ ] `pleroma.emoji_reactions` (Akkoma, Pleroma) and `emoji_reactions` (Fedibird and others) on a status: `Status.EmojiReactions` (Task 29)
- [ ] `PUT /api/v1/pleroma/statuses/:id/reactions/:emoji` (Akkoma, Pleroma): `Reactions.ReactAsync` (Task 29)
- [ ] `DELETE /api/v1/pleroma/statuses/:id/reactions/:emoji` (Akkoma, Pleroma): `Reactions.UnreactAsync` (Task 29)
- [ ] `GET /api/v1/pleroma/statuses/:id/reactions` and `…/reactions/:emoji` (Akkoma, Pleroma): `Reactions.GetAsync` (Task 29)
- [ ] Fedibird's emoji-reaction endpoints: `ReactionsApi` (Task 29 records the paths)
- [ ] Iceshrimp.NET's and Sharkey's emoji-reaction endpoints in their Mastodon layers: `ReactionsApi` (Task 29 records the paths)

### Pleroma's chats

- [ ] `GET /api/v2/pleroma/chats`: `Chats.GetAllAsync` (Task 30)
- [ ] `POST /api/v1/pleroma/chats/by-account-id/:id`: `Chats.GetOrCreateAsync` (Task 30)
- [ ] `GET /api/v1/pleroma/chats/:id`: `Chats.GetAsync` (Task 30)
- [ ] `GET /api/v1/pleroma/chats/:id/messages`: `Chats.GetMessagesAsync` (Task 30)
- [ ] `POST /api/v1/pleroma/chats/:id/messages`: `Chats.SendAsync` (Task 30)
- [ ] `DELETE /api/v1/pleroma/chats/:id/messages/:message_id`: `Chats.DeleteMessageAsync` (Task 30)
- [ ] `POST /api/v1/pleroma/chats/:id/read`: `Chats.MarkReadAsync` (Task 30)
- [ ] `Chat` and `ChatMessage` entities: `Chat` and `ChatMessage` (Task 30)
- [ ] `pleroma:chat_mention` notifications: `NotificationType.PleromaChatMention` (Task 30)
- [ ] `pleroma:chat_update` stream events: `ChatUpdateEvent` (Task 30)

### Timelines and posting

- [ ] `GET /api/v1/timelines/bubble` (Akkoma): `Timelines.GetBubbleAsync` (Task 30)
- [ ] `local_only` on posting and on a status (glitch-soc, Hometown): `PostStatusParameters.LocalOnly` and `Status.LocalOnly` (Task 30)
- [ ] The `local` visibility (Akkoma, Pleroma): `StatusVisibility.Local` (Task 30)
- [ ] `expires_in` on posting and `pleroma.expires_at` on a status (Akkoma, Pleroma): `PostStatusParameters.ExpiresIn` and `Status.ExpiresAt` (Task 30)
- [ ] `quote_id` on posting, and the top-level `quote` and `pleroma.quote` on a status (Akkoma, Pleroma): `Statuses.PostAsync` and `Status.Quote` (Task 30)
- [ ] The other fields under `pleroma` and `akkoma` on `Status` and `Account` that a client can use (the plain-text content, the conversation ID, the parent's handle): nullable properties on `Status` and `Account` (Task 30)

### GoToSocial's interaction policies

- [ ] `interaction_policy` on a status and on posting: `Status.InteractionPolicy` and `PostStatusParameters.InteractionPolicy` (Task 30)
- [ ] `GET /api/v1/interaction_policies/defaults`: `InteractionPolicies.GetDefaultsAsync` (Task 30)
- [ ] `PATCH /api/v1/interaction_policies/defaults`: `InteractionPolicies.UpdateDefaultsAsync` (Task 30)
- [ ] `GET /api/v1/interaction_requests`: `InteractionRequests.GetAsync` (Task 30)
- [ ] `GET /api/v1/interaction_requests/:id`: `InteractionRequests.GetAsync(id)` (Task 30)
- [ ] `POST /api/v1/interaction_requests/:id/authorize`: `InteractionRequests.AcceptAsync` (Task 30)
- [ ] `POST /api/v1/interaction_requests/:id/reject`: `InteractionRequests.RejectAsync` (Task 30)
