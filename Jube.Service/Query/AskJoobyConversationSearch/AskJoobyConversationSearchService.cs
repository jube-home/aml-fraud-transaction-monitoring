/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Microsoft.Extensions.Localization;
using Jube.Resources;
using FluentValidation.Results;
using System.Globalization;
using Jube.Data.Context;
using Jube.Data.Query.SearchAskJoobyConversationsQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Query.AskJoobyConversationSearch;
using Jube.Service.AskJoobyConversation;
using Jube.Service.AskJoobyRagChunk.Interfaces;
using Jube.Service.Reactivity.Interfaces;
using Microsoft.Extensions.AI;
using Jube.Service.Repository.CaseFile;
using Jube.AskJooby.Settings;
using Jube.AskJooby.Settings.Interfaces;
using Jube.Service.Query.AskJoobyConversationSearch.Models;
using Jube.Service.Exceptions.Query.AskJoobyConversationSearch;
using Jube.Service.Security;
using log4net;
using Jube.Data.Query.SearchAskJoobyConversationsQuery.Models;
using Jube.Data.Helpers;
using Jube.AskJooby.Control;
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Health.Models;
using Jube.Data.Query.GetAskJoobyRunMonitorListQuery.Models;
using Jube.Data.Query.GetAskJoobyRunMonitorLiveCountQuery;
using Jube.Data.Query.GetAskJoobyRunMonitorTurnFactsQuery;
using Jube.Dto.Query.AskJoobyRunMonitor;
using Jube.Service.AskJoobyConversation.Models;
using Jube.Service.Query.AskJoobyRunMonitor;

namespace Jube.Service.Query.AskJoobyConversationSearch
{
    public sealed class AskJoobyConversationSearchService
    {
        public const int ReadPermission = 91;
        public const int ReadTurnsPermission = 89;
        public const int ControlTurnsPermission = 90;
        public const int MaximumTurns = 200;
        public const int DefaultPageSize = 25;
        public const int MaximumPageSize = 100;
        public const int MaximumTextCharacters = 200;
        public const int MaximumUserCharacters = 255;
        public const string AutomatedUser = "AskJooby";

        private static readonly int[] readPermissions = [ReadTurnsPermission, ControlTurnsPermission, ReadPermission];
        private static readonly int[] transcriptPermissions = [ReadPermission];
        private static readonly int[] turnPermissions = [ReadTurnsPermission, ControlTurnsPermission];
        private static readonly int[] controlPermissions = [ControlTurnsPermission];

        private readonly ILog audit;
        private readonly ILog log;
        private readonly IStringLocalizer strings;
        private readonly DbContext dbContext;
        private readonly PermissionValidation permissionValidation;
        private readonly IAskJoobySettings? settings;
        private readonly int tenantRegistryId;
        private readonly TimeProvider? time;
        private readonly string userName;

        private AskJoobyConversationSearchService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog audit, IStringLocalizer strings,
            IAskJoobySettings? settings, TimeProvider? time)
        {
            this.time = time;
            this.settings = settings;
            this.log = log;
            this.strings = strings;
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.audit = audit;
        }

        public static IReadOnlyList<int> RequiredPermissions => readPermissions;

        public static IReadOnlyList<int> TranscriptPermissions => transcriptPermissions;

        public static async Task<AskJoobyConversationSearchService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, ILog? audit = null,
            IAskJoobySettings? settings = null, TimeProvider? time = null, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(AskJoobyConversationSearchResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("AskJoobyConversationSearch.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[AskJoobyConversationSearchResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobyConversationSearch.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[AskJoobyConversationSearchResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new AskJoobyConversationSearchService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, audit ?? LogManager.GetLogger("Jube.Audit"), strings, settings, time);
        }

        public async Task<AskJoobyConversationSearchListDto> ListAsync(AskJoobyConversationSearchFilter? request,
            CancellationToken token = default)
        {
            EnsurePermitted("AskJoobyConversationSearch.List");

            request ??= new AskJoobyConversationSearchFilter();

            var pageSize = Math.Clamp(request.PageSize ?? DefaultPageSize, 1, MaximumPageSize);
            var canTranscript = permissionValidation.Validate(transcriptPermissions);
            var canTurns = permissionValidation.Validate(turnPermissions);
            var filter = ParseFilter(request, canTranscript, canTurns);

            var result = new AskJoobyConversationSearchListDto
            {
                Landlord = permissionValidation.Landlord,
                CanReadTranscript = canTranscript,
                CanReadTurns = canTurns,
                CanControl = permissionValidation.Validate(controlPermissions)
            };

            var liveSince = await LiveSinceAsync(token).ConfigureAwait(false);

            if (canTurns)
            {
                result.LiveCount = await new GetAskJoobyRunMonitorLiveCountQuery(dbContext)
                    .ExecuteAsync(tenantRegistryId, liveSince, token).ConfigureAwait(false);
            }

            if (filter is null)
            {
                return result;
            }

            filter.Take = pageSize + 1;
            filter.WithTurns = canTurns;
            filter.LiveSince = liveSince;

            var found = await new SearchAskJoobyConversationsQuery(dbContext).ExecuteAsync(filter, token)
                .ConfigureAwait(false);

            result.HasMore = found.Count > pageSize;
            result.Rows = [.. found.Take(pageSize).Select(row => Row(row, canTranscript, canTurns))];
            result.NextAfterId = result.HasMore ? result.Rows[^1].Id : null;

            return result;
        }

        public async Task<AskJoobyConversationSearchDetailDto> GetAsync(int conversationId,
            CancellationToken token = default)
        {
            EnsurePermitted("AskJoobyConversationSearch.Get");

            var canTranscript = permissionValidation.Validate(transcriptPermissions);
            var canTurns = permissionValidation.Validate(turnPermissions);
            var liveSince = await LiveSinceAsync(token).ConfigureAwait(false);

            var row = await RequireAsync(conversationId, token, canTurns, liveSince).ConfigureAwait(false);

            var result = new AskJoobyConversationSearchDetailDto
            {
                Summary = Row(row, canTranscript, canTurns),
                CanReadTranscript = canTranscript,
                CanReadTurns = canTurns,
                CanControl = permissionValidation.Validate(controlPermissions)
            };

            if (canTurns)
            {
                result.Turns = await TurnsAsync(conversationId, liveSince, token).ConfigureAwait(false);
            }

            if (!canTranscript)
            {
                return result;
            }

            var entries = await new AskJoobyMessageRepository(dbContext)
                .ListEntriesByConversationAsync(conversationId, token).ConfigureAwait(false);

            var snapshot = settings is null
                ? AskJoobySettingsSnapshot.FromEnvironment(null)
                : await settings.SnapshotAsync(tenantRegistryId, token).ConfigureAwait(false);

            var runStats = await AskJoobyTranscriptEntries.BuildRunStatsAsync(dbContext, conversationId,
                    AskJoobyTranscriptEntries.RootRunIds(entries), snapshot.Flag("EnableAskJoobyCostBanner"),
                    snapshot.Flag("AskJoobyShowPromptCacheShare"), token)
                .ConfigureAwait(false);

            var files = await new AskJoobyFileRepository(dbContext, tenantRegistryId, row.CreatedUser, true)
                .ListByMessageIdsAsync([.. entries.Select(e => e.Id)], token).ConfigureAwait(false);

            AuditRead("Get", row);

            result.Entries = AskJoobyConversationMapper.ToEntryDto(entries, runStats,
                AskJoobyTranscriptEntries.AttachmentsByMessageId(files));

            return result;
        }

        public async Task<AskJoobyConversationSearchTurnDto> GetTurnAsync(int rootRunId,
            CancellationToken token = default)
        {
            EnsurePermitted("AskJoobyConversationSearch.Turn");

            var run = await new AskJoobyRunRepository(dbContext).GetRootByIdAsync(rootRunId, tenantRegistryId, token)
                .ConfigureAwait(false);

            return run?.AskJoobyConversationId is { } conversationId
                ? new AskJoobyConversationSearchTurnDto { RootRunId = rootRunId, ConversationId = conversationId }
                : throw new NotFoundException(strings[AskJoobyConversationSearchResources.TurnNotFound]);
        }

        private async Task<List<AskJoobyRunMonitorRowDto>> TurnsAsync(int conversationId, DateTime liveSince,
            CancellationToken token)
        {
            var rootRunIds = await new AskJoobyRunRepository(dbContext)
                .ListLatestRootIdsByConversationAsync(conversationId, MaximumTurns, token).ConfigureAwait(false);

            if (rootRunIds.Count == 0)
            {
                return [];
            }

            var facts = await new GetAskJoobyRunMonitorTurnFactsQuery(dbContext)
                .ExecuteAsync(rootRunIds, false, token).ConfigureAwait(false);

            var (thresholds, limits) = await AskJoobyRunMonitorTenantHealth
                .ResolveAsync(settings, tenantRegistryId, token).ConfigureAwait(false);

            var rows = new List<AskJoobyRunMonitorRowDto>();

            foreach (var root in facts.Runs.Where(w => w.ParentRunId == null).OrderBy(o => o.Id))
            {
                var turn = AskJoobyRunMonitorTurnBuilder.Assemble(root, facts, liveSince, thresholds, limits);
                var row = AskJoobyRunMonitorTurnBuilder.Row(turn, facts, liveSince,
                    AskJoobyRunMonitorService.AskCharacters);

                row.SettingsChanged = rows.Count > 0 && SettingsChanged(rows[^1], row);
                rows.Add(row);
            }

            return rows;
        }

        private static bool SettingsChanged(AskJoobyRunMonitorRowDto before, AskJoobyRunMonitorRowDto after)
        {
            return before.SettingsStamp is not null && after.SettingsStamp is not null
                                                    && (before.SettingsStamp != after.SettingsStamp
                                                        || (before.PromptAdditionsHash ?? string.Empty) !=
                                                        (after.PromptAdditionsHash ?? string.Empty));
        }

        private async Task<DateTime> LiveSinceAsync(CancellationToken token)
        {
            var now = time is null
                ? await new AskJoobyRunRepository(dbContext).GetDatabaseNowAsync(token).ConfigureAwait(false)
                : time.GetUtcNow().UtcDateTime;

            return now.AddSeconds(-TurnLiveness.StaleSeconds);
        }

        public async Task<(string Markdown, string FileName)> GetTranscriptAsync(int conversationId,
            CancellationToken token = default)
        {
            EnsureTranscript("AskJoobyConversationSearch.Transcript");

            var row = await RequireAsync(conversationId, token).ConfigureAwait(false);
            var conversation = await new AskJoobyConversationRepository(dbContext, tenantRegistryId, row.CreatedUser)
                                   .GetByIdIncludingDeletedAsync(conversationId, token).ConfigureAwait(false)
                               ?? throw new NotFoundException(
                                   strings[AskJoobyConversationSearchResources.ConversationNotFound]);

            var entries = await new AskJoobyMessageRepository(dbContext)
                .ListEntriesByConversationAsync(conversationId, token).ConfigureAwait(false);

            var files = await new AskJoobyFileRepository(dbContext, tenantRegistryId, row.CreatedUser)
                .ListByConversationAsync(conversationId, token).ConfigureAwait(false);

            var compactions = await new AskJoobyCompactionRepository(dbContext, tenantRegistryId, row.CreatedUser)
                .ListByConversationAsync(conversationId, token).ConfigureAwait(false);

            var generated = DateTime.UtcNow;

            AuditRead("Transcript", row);

            return (AskJoobyChatTranscriptMarkdownBuilder.Build(conversation, entries, files, compactions, generated,
                userName), AskJoobyChatTranscriptService.BuildFileName(conversation, generated));
        }

        public async Task<(byte[] Zip, string FileName)> GetAuditAsync(int conversationId,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            IChatClient? analysisChatClient = null,
            IEmbeddingGenerator<string, Embedding<float>>? embeddingGenerator = null,
            IRagReranker? ragReranker = null, CancellationToken token = default)
        {
            EnsureTranscript("AskJoobyConversationSearch.Audit");
            EnsureLandlord("AskJoobyConversationSearch.Audit");

            var row = await RequireAsync(conversationId, token).ConfigureAwait(false);

            var service = await AskJoobyChatAuditService.CreateAsync(dbContext, userName, log,
                    stringLocalizerFactory, serviceChangeBus, audit, analysisChatClient, embeddingGenerator,
                    ragReranker, settingsResolver: settings,
                    ownerTenantRegistryId: tenantRegistryId,
                    conversationOwner: row.CreatedUser, token: token)
                .ConfigureAwait(false);

            AuditRead("Audit", row);

            return await service.GenerateAsync(conversationId, token).ConfigureAwait(false);
        }

        public async Task<(byte[] Content, string ContentType, string Name)> GetFileAsync(int conversationId,
            int fileId, CancellationToken token = default)
        {
            EnsureTranscript("AskJoobyConversationSearch.File");

            var row = await RequireAsync(conversationId, token).ConfigureAwait(false);
            var file = await new AskJoobyFileRepository(dbContext, tenantRegistryId, row.CreatedUser, true)
                .GetByIdAsync(fileId, token).ConfigureAwait(false);

            if (file is null || file.AskJoobyConversationId != conversationId)
            {
                throw new NotFoundException(strings[AskJoobyConversationSearchResources.ConversationNotFound]);
            }

            AuditRead("File", row);

            var content = file.Object ?? [];

            return (content, CaseFileContentSniffer.Sniff(content), file.Name ?? "file");
        }

        private async Task<SearchAskJoobyConversationsQueryDto> RequireAsync(int conversationId,
            CancellationToken token, bool withTurns = false, DateTime liveSince = default)
        {
            var found = await new SearchAskJoobyConversationsQuery(dbContext).ExecuteAsync(
                new SearchAskJoobyConversationsQueryFilterDto
                {
                    TenantRegistryId = tenantRegistryId,
                    ConversationId = conversationId,
                    State = AskJoobyConversationSearchState.Both,
                    WithTurns = withTurns,
                    LiveSince = liveSince,
                    Take = 1
                }, token).ConfigureAwait(false);

            return found.Count == 1
                ? found[0]
                : throw new NotFoundException(strings[AskJoobyConversationSearchResources.ConversationNotFound]);
        }

        internal static AskJoobyConversationSearchRowDto Row(SearchAskJoobyConversationsQueryDto row,
            bool canTranscript = true, bool canTurns = true)
        {
            var origin = (AskJoobyConversationOrigin)(row.OriginId ?? (byte)AskJoobyConversationOrigin.User);
            var automated = Enum.IsDefined(origin) && origin != AskJoobyConversationOrigin.User;

            return new AskJoobyConversationSearchRowDto
            {
                Id = row.Id,
                Guid = row.Guid,
                Title = canTranscript ? row.Title : null,
                CreatedUser = automated ? AutomatedUser : row.CreatedUser,
                RunAsUser = automated ? row.CreatedUser : null,
                Origin = Enum.IsDefined(origin) ? origin.ToString() : nameof(AskJoobyConversationOrigin.User),
                CreatedDate = row.CreatedDate,
                LastActivityDate = row.ActivityDate,
                Deleted = row.IsDeleted,
                DeletedDate = row.DeletedDate,
                DeletedUser = row.DeletedUser,
                Messages = row.Messages,
                Turns = row.Turns,
                Flagged = row.Flagged,
                GuardRejected = row.GuardRejected,
                Excerpt = row.Excerpt,
                CaseId = row.CaseId,
                ProcessInstanceId = row.ProcessInstanceId,
                LiveTurns = canTurns ? row.LiveTurns : 0,
                HealthLevel = canTurns && row.HealthLevelId is { } level && Enum.IsDefined((TurnHealthLevel)level)
                    ? ((TurnHealthLevel)level).ToString()
                    : null,
                HealthEffort = canTurns && row.HealthEffortId is { } effort && Enum.IsDefined((TurnEffortGrade)effort)
                    ? ((TurnEffortGrade)effort).ToString()
                    : null,
                Health = canTurns ? AskJoobyRunMonitorTurnBuilder.Badges((AskJoobyRunHealthFlag)row.HealthFlags) : [],
                InputTokens = canTurns ? row.InputTokens : 0,
                OutputTokens = canTurns ? row.OutputTokens : 0,
                CachedInputTokens = canTurns ? row.CachedInputTokens : 0
            };
        }

        private SearchAskJoobyConversationsQueryFilterDto? ParseFilter(AskJoobyConversationSearchFilter request,
            bool canTranscript, bool canTurns)
        {
            const string op = "AskJoobyConversationSearch.List";

            var text = request.Text?.Trim() ?? string.Empty;

            if (text.Length > 0 && !canTranscript)
            {
                throw Invalid(op, nameof(AskJoobyConversationSearchFilter.Text),
                    AskJoobyConversationSearchResources.TextNotPermitted, "TextNotPermitted");
            }

            var agent = request.Agent?.Trim() ?? string.Empty;

            if (agent.Length > MaximumUserCharacters)
            {
                throw Invalid(op, nameof(AskJoobyConversationSearchFilter.Agent),
                    AskJoobyConversationSearchResources.AgentMaxLength, "AgentMaximumLength");
            }

            var turnFiltered = request.TurnStateId is not null || request.StopReasonId is not null
                                                               || request.HealthFlagId is not null || agent.Length > 0
                                                               || request.HealthLevelId is not null ||
                                                               request.HealthEffortId is not null;

            if (turnFiltered && !canTurns)
            {
                throw Invalid(op, TurnMember(request, agent), AskJoobyConversationSearchResources.TurnsNotPermitted,
                    "TurnsNotPermitted");
            }

            AskJoobyRunMonitorState? turnState = request.TurnStateId is { } turnStateId
                ? Enum.IsDefined(typeof(AskJoobyRunMonitorState), turnStateId)
                    ? (AskJoobyRunMonitorState)turnStateId
                    : throw Invalid(op, nameof(AskJoobyConversationSearchFilter.TurnStateId),
                        AskJoobyConversationSearchResources.TurnStateInvalid, "TurnStateInvalid")
                : null;

            byte? stopReason = request.StopReasonId is { } stopReasonId
                ? Enum.IsDefined(typeof(TurnStopReason), stopReasonId)
                    ? (byte)stopReasonId
                    : throw Invalid(op, nameof(AskJoobyConversationSearchFilter.StopReasonId),
                        AskJoobyConversationSearchResources.StopReasonInvalid, "StopReasonInvalid")
                : null;

            int? healthFlag = request.HealthFlagId is { } healthFlagId
                ? healthFlagId != (int)AskJoobyRunHealthFlag.None
                  && Enum.IsDefined(typeof(AskJoobyRunHealthFlag), healthFlagId)
                    ? healthFlagId
                    : throw Invalid(op, nameof(AskJoobyConversationSearchFilter.HealthFlagId),
                        AskJoobyConversationSearchResources.HealthInvalid, "HealthInvalid")
                : null;

            byte? healthLevel = request.HealthLevelId is { } healthLevelId
                ? Enum.IsDefined((TurnHealthLevel)healthLevelId)
                    ? (byte)healthLevelId
                    : throw Invalid(op, nameof(AskJoobyConversationSearchFilter.HealthLevelId),
                        AskJoobyConversationSearchResources.HealthLevelInvalid, "HealthLevelInvalid")
                : null;

            byte? healthEffort = request.HealthEffortId is { } healthEffortId
                ? Enum.IsDefined((TurnEffortGrade)healthEffortId)
                    ? (byte)healthEffortId
                    : throw Invalid(op, nameof(AskJoobyConversationSearchFilter.HealthEffortId),
                        AskJoobyConversationSearchResources.HealthEffortInvalid, "HealthEffortInvalid")
                : null;

            if (text.Length > MaximumTextCharacters)
            {
                throw Invalid("AskJoobyConversationSearch.List", nameof(AskJoobyConversationSearchFilter.Text),
                    AskJoobyConversationSearchResources.TextMaxLength, "TextMaximumLength",
                    MaximumTextCharacters.ToString(CultureInfo.InvariantCulture));
            }

            var user = request.User?.Trim() ?? string.Empty;

            if (user.Length > MaximumUserCharacters)
            {
                throw Invalid("AskJoobyConversationSearch.List", nameof(AskJoobyConversationSearchFilter.User),
                    AskJoobyConversationSearchResources.UserMaxLength, "UserMaximumLength");
            }

            if (request is { From: { } from, To: { } to } && to < from)
            {
                throw Invalid("AskJoobyConversationSearch.List", nameof(AskJoobyConversationSearchFilter.To),
                    AskJoobyConversationSearchResources.PeriodInvalid, "PeriodInvalid");
            }

            byte? origin = null;

            if (!string.IsNullOrWhiteSpace(request.Origin))
            {
                origin = Enum.TryParse<AskJoobyConversationOrigin>(request.Origin, true, out var parsed)
                         && Enum.IsDefined(parsed)
                    ? (byte)parsed
                    : throw Invalid("AskJoobyConversationSearch.List", nameof(AskJoobyConversationSearchFilter.Origin),
                        AskJoobyConversationSearchResources.OriginInvalid, "OriginInvalid");
            }

            var state = AskJoobyConversationSearchState.Active;

            if (!string.IsNullOrWhiteSpace(request.State))
            {
                state = Enum.TryParse<AskJoobyConversationSearchState>(request.State, true, out var parsed)
                        && Enum.IsDefined(parsed)
                    ? parsed
                    : throw Invalid("AskJoobyConversationSearch.List", nameof(AskJoobyConversationSearchFilter.State),
                        AskJoobyConversationSearchResources.StateInvalid, "StateInvalid");
            }

            var textQuery = AskJoobyConversationSearchText.ToPrefixQuery(text);

            if (text.Length > 0 && textQuery.Length == 0)
            {
                return null;
            }

            return new SearchAskJoobyConversationsQueryFilterDto
            {
                TenantRegistryId = tenantRegistryId,
                TextQuery = textQuery,
                User = user,
                Automated = string.Equals(user, AutomatedUser, StringComparison.OrdinalIgnoreCase),
                OriginId = origin,
                From = request.From,
                To = request.To,
                State = state,
                Flagged = request.Flagged,
                GuardRejected = request.GuardRejected,
                AfterId = request.AfterId is > 0 ? request.AfterId : null,
                TurnState = turnState,
                StopReasonId = stopReason,
                HealthFlag = healthFlag,
                AgentType = agent,
                MinimumHealthLevelId = healthLevel,
                MinimumHealthEffortId = healthEffort
            };
        }

        private static string TurnMember(AskJoobyConversationSearchFilter request, string agent)
        {
            if (request.TurnStateId is not null)
            {
                return nameof(AskJoobyConversationSearchFilter.TurnStateId);
            }

            if (request.StopReasonId is not null)
            {
                return nameof(AskJoobyConversationSearchFilter.StopReasonId);
            }

            if (request.HealthFlagId is not null)
            {
                return nameof(AskJoobyConversationSearchFilter.HealthFlagId);
            }

            if (agent.Length > 0)
            {
                return nameof(AskJoobyConversationSearchFilter.Agent);
            }

            return request.HealthLevelId is not null
                ? nameof(AskJoobyConversationSearchFilter.HealthLevelId)
                : nameof(AskJoobyConversationSearchFilter.HealthEffortId);
        }

        private void AuditRead(string operation, SearchAskJoobyConversationsQueryDto row)
        {
            if (audit.IsInfoEnabled)
            {
                audit.Info($"area=AskJoobyConversationSearch op={operation} actor={userName} " +
                           $"tenant={tenantRegistryId} entityId={row.Id.ToString(CultureInfo.InvariantCulture)} " +
                           $"entityTenant={row.TenantRegistryId?.ToString(CultureInfo.InvariantCulture) ?? "-"} " +
                           $"owner={(row.OriginId > 1 ? AutomatedUser : row.CreatedUser ?? "-")} " +
                           $"runAs={(row.OriginId > 1 ? row.CreatedUser ?? "-" : "-")} deleted={row.IsDeleted}");
            }
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.ActiveUser && permissionValidation.Validate(readPermissions))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", readPermissions)}]");
            }

            throw new ForbiddenException(strings[AskJoobyConversationSearchResources.PermissionDenied],
                readPermissions);
        }

        private void EnsureTranscript(string op)
        {
            if (permissionValidation.ActiveUser && permissionValidation.Validate(transcriptPermissions))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", transcriptPermissions)}]");
            }

            throw new ForbiddenException(strings[AskJoobyConversationSearchResources.PermissionDenied],
                transcriptPermissions);
        }

        private void EnsureLandlord(string op)
        {
            if (permissionValidation.Landlord)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied (landlord only) user={userName}");
            }

            throw new ForbiddenException(strings[AskJoobyConversationSearchResources.PermissionDenied], []);
        }

        private DtoValidationException Invalid(string op, string propertyName, string resourceKey, string errorCode,
            params object[] arguments)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: validation failed user={userName} props=[{propertyName}] code={errorCode}");
            }

            return new DtoValidationException(new ValidationResult(
            [
                new ValidationFailure(propertyName, string.Format(strings[resourceKey], arguments))
                {
                    ErrorCode = errorCode
                }
            ]));
        }
    }
}