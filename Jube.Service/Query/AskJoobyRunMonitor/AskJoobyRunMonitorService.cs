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
using Jube.AskJooby.Control;
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Health;
using Jube.AskJooby.Health.Models;
using Jube.AskJooby.Settings.Interfaces;
using Jube.Data.Context;
using Jube.Data.Query.GetAskJoobyRunMonitorListQuery;
using Jube.Data.Query.GetAskJoobyRunMonitorTurnFactsQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Query.AskJoobyRunMonitor;
using Jube.Service.AskJoobyConversation;
using Jube.Service.AskJoobyConversation.Models;
using Jube.Service.Query.AskJoobyRunMonitor.Models;
using Jube.Service.Exceptions.Query.AskJoobyRunMonitor;
using Jube.Service.Security;
using log4net;
using Jube.Data.Query.Models;
using Jube.Data.Query.GetAskJoobyRunMonitorListQuery.Models;
using Jube.Data.Query.GetAskJoobyRunMonitorLiveCountQuery;
using Jube.Data.Query.GetAskJoobyRunMonitorToolCallQuery;

namespace Jube.Service.Query.AskJoobyRunMonitor
{
    public sealed class AskJoobyRunMonitorService
    {
        public const int ReadPermission = 89;
        public const int ControlPermission = 90;
        public const int AskCharacters = 200;
        public const int ExcerptCharacters = 200;
        public const int PayloadCharacters = 500;
        public const int DefaultPageSize = 25;
        public const int MaximumPageSize = 100;
        public const int ScanChunk = 100;
        public const int MaximumScan = 1000;

        private static readonly int[] readPermissions = [ReadPermission, ControlPermission];
        private static readonly int[] controlPermissions = [ControlPermission];

        private readonly DbContext dbContext;
        private readonly ILog audit;
        private readonly ILog log;
        private readonly IStringLocalizer strings;
        private readonly PermissionValidation permissionValidation;
        private readonly int tenantRegistryId;
        private readonly IAskJoobySettings? settings;
        private readonly TimeProvider? time;
        private readonly string userName;
        private readonly Dictionary<int, (TurnHealthThresholds Thresholds, TurnHealthLimits Limits)> tenantHealth = [];

        private AskJoobyRunMonitorService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog audit, TimeProvider? time,
            IAskJoobySettings? settings, IStringLocalizer strings)
        {
            this.log = log;
            this.strings = strings;
            this.settings = settings;
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.audit = audit;
            this.time = time;
        }

        public static IReadOnlyList<int> RequiredPermissions => readPermissions;

        public static async Task<AskJoobyRunMonitorService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, TimeProvider? time = null, ILog? audit = null, CancellationToken token = default,
            IAskJoobySettings? settings = null)
        {
            var strings = stringLocalizerFactory.Create(typeof(AskJoobyRunMonitorResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("AskJoobyRunMonitor.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[AskJoobyRunMonitorResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobyRunMonitor.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[AskJoobyRunMonitorResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new AskJoobyRunMonitorService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation,
                log, audit ?? LogManager.GetLogger("Jube.Audit"), time, settings, strings);
        }

        private async Task<(TurnHealthThresholds? Thresholds, TurnHealthLimits? Limits)> HealthOfAsync(int? tenant,
            CancellationToken token)
        {
            if (settings is null || tenant is null)
            {
                return (null, null);
            }

            if (tenantHealth.TryGetValue(tenant.Value, out var known))
            {
                return known;
            }

            var snapshot = await settings.SnapshotAsync(tenant.Value, token).ConfigureAwait(false);

            var resolved = (TurnHealthThresholdsFactory.From(snapshot),
                new TurnHealthLimits(snapshot.Int32("AskJoobyMaxModelCallsPerTurn"),
                    snapshot.Int32("AskJoobyMaxToolCallsPerTurn"), snapshot.Int32("AskJoobyMaxSearchesPerTurn"),
                    snapshot.Int32("AskJoobyMaxAgentsPerTurn"), snapshot.Int32("AskJoobyMaxSpawnDepth")));

            tenantHealth[tenant.Value] = resolved;

            return resolved;
        }

        public async Task<AskJoobyRunMonitorListDto> ListAsync(AskJoobyRunMonitorFilter? request,
            CancellationToken token = default)
        {
            EnsurePermitted("AskJoobyRunMonitor.List");

            request ??= new AskJoobyRunMonitorFilter();

            var scope = Scope(request.TenantRegistryId);
            var filter = ParseFilter(request, scope, await LiveSinceAsync(token).ConfigureAwait(false));
            var health = ParseHealth(request.HealthFlagId);
            var pageSize = Math.Clamp(request.PageSize ?? DefaultPageSize, 1, MaximumPageSize);
            var postFilter = health != AskJoobyRunHealthFlag.None || request.MinTokens is > 0;
            var take = postFilter ? ScanChunk : pageSize + 1;

            var listQuery = new GetAskJoobyRunMonitorListQuery(dbContext);
            var factsQuery = new GetAskJoobyRunMonitorTurnFactsQuery(dbContext);

            var rows = new List<AskJoobyRunMonitorRowDto>();
            var cursor = filter.AfterId;
            var hasMore = false;
            var scanned = 0;
            int? next = null;

            while (true)
            {
                filter.AfterId = cursor;
                filter.Take = take;

                var roots = await listQuery.ExecuteAsync(filter, token).ConfigureAwait(false);

                if (roots.Count == 0)
                {
                    break;
                }

                var ids = roots.Select(s => s.RootRunId).ToList();
                var facts = await factsQuery.ExecuteAsync(ids, false, token).ConfigureAwait(false);

                var tenantNames = permissionValidation.Landlord
                    ? (await new TenantRegistryRepository(dbContext, userName).GetByIdsIncludingDeletedAsync(
                            roots.Select(s => s.TenantRegistryId).OfType<int>()
                                .Distinct().ToList(), token)
                        .ConfigureAwait(false)).ToDictionary(k => k.Id, v => v.Name)
                    : [];

                var filled = false;

                for (var i = 0; i < roots.Count; i++)
                {
                    var root = roots[i];
                    var rootRun = facts.Runs.First(f => f.Id == root.RootRunId);
                    var (thresholds, limits) = await HealthOfAsync(rootRun.TenantRegistryId, token).ConfigureAwait(false);
                    var turn = AskJoobyRunMonitorTurnBuilder.Assemble(rootRun, facts, filter.LiveSince, thresholds, limits);
                    var row = AskJoobyRunMonitorTurnBuilder.Row(turn, facts, filter.LiveSince, tenantNames, AskCharacters);

                    cursor = root.RootRunId;

                    if (health != AskJoobyRunHealthFlag.None && (turn.Flags & health) == AskJoobyRunHealthFlag.None)
                    {
                        continue;
                    }

                    if (request.MinTokens is > 0 && row.InputTokens + row.OutputTokens < request.MinTokens)
                    {
                        continue;
                    }

                    rows.Add(row);

                    if (rows.Count < pageSize)
                    {
                        continue;
                    }

                    filled = true;
                    hasMore = i < roots.Count - 1 || roots.Count == take;
                    next = root.RootRunId;

                    break;
                }

                scanned += roots.Count;

                if (filled)
                {
                    break;
                }

                if (roots.Count < take)
                {
                    break;
                }

                if (scanned >= MaximumScan)
                {
                    hasMore = true;
                    next = cursor;

                    break;
                }
            }

            var live = await new GetAskJoobyRunMonitorLiveCountQuery(dbContext)
                .ExecuteAsync(scope, filter.LiveSince, token).ConfigureAwait(false);

            return new AskJoobyRunMonitorListDto
            {
                CanControl = permissionValidation.Validate(controlPermissions),
                Landlord = permissionValidation.Landlord,
                LiveCount = live,
                HasMore = hasMore,
                NextAfterId = hasMore ? next : null,
                Rows = rows
            };
        }

        public async Task<AskJoobyRunMonitorDetailDto> GetAsync(int rootRunId, CancellationToken token = default)
        {
            EnsurePermitted("AskJoobyRunMonitor.Get");

            var liveSince = await LiveSinceAsync(token).ConfigureAwait(false);
            var factsQuery = new GetAskJoobyRunMonitorTurnFactsQuery(dbContext);

            await RequireRootAsync(rootRunId, token).ConfigureAwait(false);

            var facts = await factsQuery.ExecuteAsync([rootRunId], true, token).ConfigureAwait(false);
            var root = facts.Runs.First(f => f.Id == rootRunId);
            var (thresholds, limits) = await HealthOfAsync(root.TenantRegistryId, token).ConfigureAwait(false);
            var turn = AskJoobyRunMonitorTurnBuilder.Assemble(root, facts, liveSince, thresholds, limits);

            var canControl = permissionValidation.Validate(controlPermissions);

            var tenantNames = permissionValidation.Landlord && root.TenantRegistryId is { } tenant
                ? (await new TenantRegistryRepository(dbContext, userName)
                    .GetByIdsIncludingDeletedAsync([tenant], token)
                    .ConfigureAwait(false)).ToDictionary(k => k.Id, v => v.Name)
                : [];

            if (canControl)
            {
                AuditFullRead("Get", rootRunId, null);
            }

            return Detail(turn, facts, liveSince, tenantNames, canControl);
        }

        public async Task<AskJoobyRunMonitorToolCallDto> GetToolCallAsync(int rootRunId, int toolCallId,
            CancellationToken token = default)
        {
            EnsurePermitted("AskJoobyRunMonitor.ToolCall");

            if (!permissionValidation.Validate(controlPermissions))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobyRunMonitor.ToolCall: permission denied user={userName} " +
                             $"specs=[{string.Join(",", controlPermissions)}]");
                }

                throw new ForbiddenException(strings[AskJoobyRunMonitorResources.PayloadPermissionDenied],
                    controlPermissions);
            }

            await RequireRootAsync(rootRunId, token).ConfigureAwait(false);

            var factsQuery = new GetAskJoobyRunMonitorTurnFactsQuery(dbContext);
            var facts = await factsQuery.ExecuteAsync([rootRunId], false, token).ConfigureAwait(false);
            var runIds = facts.Runs.Select(s => s.Id).ToHashSet();

            var call = await new GetAskJoobyRunMonitorToolCallQuery(dbContext)
                .ExecuteAsync(toolCallId, token).ConfigureAwait(false);

            if (call is null || !runIds.Contains(call.RunId))
            {
                throw new NotFoundException(strings[AskJoobyRunMonitorResources.ToolCallNotFound]);
            }

            AuditFullRead("ToolCall", rootRunId, toolCallId);

            return ToolCall(call, true);
        }

        private AskJoobyRunMonitorDetailDto Detail(AskJoobyRunMonitorTurn turn, GetAskJoobyRunMonitorTurnFactsQueryDto facts,
            DateTime liveSince, IReadOnlyDictionary<int, string> tenantNames, bool canControl)
        {
            var summary = AskJoobyRunMonitorTurnBuilder.Row(turn, facts, liveSince, tenantNames, AskCharacters);

            var nodes = turn.Runs.OrderBy(o => o.Depth ?? 0).ThenBy(o => o.CreatedDate ?? DateTime.MinValue)
                .ThenBy(o => o.Id)
                .Select(run => Node(run, turn, canControl)).ToList();

            return new AskJoobyRunMonitorDetailDto
            {
                Summary = summary,
                CanControl = canControl,
                PayloadLimit = PayloadCharacters,
                Nodes = nodes,
                ToolCalls = [.. turn.ToolCalls.OrderBy(o => o.CreatedDate ?? DateTime.MinValue).ThenBy(o => o.Id)
                    .Select(s => ToolCall(s, canControl))],
                ModelCalls = [.. turn.ModelCalls.OrderBy(o => o.CreatedDate ?? DateTime.MinValue).ThenBy(o => o.Id)
                    .Select(s => new AskJoobyRunMonitorModelCallDto
                    {
                        Id = s.Id,
                        RunId = s.RunId,
                        InputTokens = s.InputTokens,
                        OutputTokens = s.OutputTokens,
                        CachedInputTokens = s.CachedInputTokens,
                        FinishReason = ((AskJoobyFinishReason)(s.FinishReasonId ?? 0)).ToString(),
                        DurationMs = s.DurationMs,
                        FirstChunkMs = s.FirstChunkMs,
                        CreatedDate = s.CreatedDate
                    })],
                Findings = Findings(turn),
                GuardRejections = [.. turn.GuardRejections.Select(s => new AskJoobyRunMonitorGuardRejectionDto
                {
                    RuleName = s.RuleName, Pipeline = s.PipelineName, CreatedDate = s.CreatedDate
                })],
                Path = turn.Path.Path,
                TurnHealth = AskJoobyTurnHealthMapper.ToDto(turn.TurnHealth,
                    AskJoobyRunMonitorTurnBuilder.Peak(turn.TurnHealth.Level, turn.Root.PeakHealthLevelId),
                    AskJoobyRunMonitorTurnBuilder.Peak(turn.TurnHealth.Effort, turn.Root.PeakHealthEffortId)),
                Events = [.. turn.Events.Select(s => new AskJoobyRunMonitorEventDto
                {
                    Id = s.Id,
                    KindId = s.KindId,
                    Detail = s.DetailJson,
                    CreatedUser = s.CreatedUser,
                    CreatedDate = s.CreatedDate
                })]
            };
        }

        private static List<AskJoobyRunMonitorHealthFindingDto> Findings(AskJoobyRunMonitorTurn turn)
        {
            var findings = turn.Health.Findings.Select(s => new AskJoobyRunMonitorHealthFindingDto
            {
                Flag = s.Flag.ToString(), RunId = s.RunId, Subject = s.Subject, Count = s.Count
            }).ToList();

            if (turn.Path.OffPlan > 0 && turn.Path.Path.Marker is { } marker)
            {
                findings.Add(new AskJoobyRunMonitorHealthFindingDto
                {
                    Flag = nameof(AskJoobyRunHealthFlag.OffPlan),
                    RunId = turn.Path.Path.Items.FirstOrDefault(f => f.Sequence == marker.Sequence)?.RunId,
                    Subject = marker.Subject ?? string.Empty,
                    Count = turn.Path.OffPlan
                });
            }

            if (turn.Flags.HasFlag(AskJoobyRunHealthFlag.WrapUp))
            {
                findings.Add(new AskJoobyRunMonitorHealthFindingDto
                {
                    Flag = nameof(AskJoobyRunHealthFlag.WrapUp), RunId = turn.Root.Id,
                    Subject = turn.Root.StopReasonId is { } stop && Enum.IsDefined(typeof(TurnStopReason), (int)stop)
                        ? ((TurnStopReason)stop).ToString()
                        : string.Empty,
                    Count = 1
                });
            }

            return findings;
        }

        private static AskJoobyRunMonitorNodeDto Node(GetAskJoobyRunMonitorTurnFactsQueryRunDto run, AskJoobyRunMonitorTurn turn,
            bool canControl)
        {
            turn.Path.Alignments.TryGetValue(run.Id, out var alignment);

            var calls = turn.ModelCalls.Where(w => w.RunId == run.Id).ToList();
            var task = canControl ? run.Task : AskJoobyRunMonitorTurnBuilder.Excerpt(run.Task, ExcerptCharacters);
            var result = canControl ? run.Result : AskJoobyRunMonitorTurnBuilder.Excerpt(run.Result, ExcerptCharacters);

            return new AskJoobyRunMonitorNodeDto
            {
                RunId = run.Id,
                ParentRunId = run.ParentRunId,
                Agent = run.AgentType,
                Depth = run.Depth ?? 0,
                StateId = AskJoobyRunPathBuilder.RunStatusId(run.StatusId),
                DurationMs = run.DurationMs,
                CreatedDate = run.CreatedDate,
                InputTokens = calls.Sum(s => (long)(s.InputTokens ?? 0)),
                OutputTokens = calls.Sum(s => (long)(s.OutputTokens ?? 0)),
                CachedInputTokens = calls.Sum(s => (long)(s.CachedInputTokens ?? 0)),
                ToolCalls = turn.ToolCalls.Count(c => c.RunId == run.Id),
                ModelCalls = calls.Count,
                Task = task,
                Result = result,
                Truncated = (run.Task?.Length ?? 0) > (task?.Length ?? 0) || (run.Result?.Length ?? 0) > (result?.Length ?? 0),
                Alignment = alignment?.Alignment ?? AskJoobyRunPathBuilder.AlignmentNone,
                PlanStepNumber = alignment?.PlanStepNumber
            };
        }

        private static AskJoobyRunMonitorToolCallDto ToolCall(AskJoobyRunMonitorTurnToolCallDto call, bool full)
        {
            var arguments = full ? call.Arguments : AskJoobyRunMonitorTurnBuilder.Excerpt(call.Arguments, PayloadCharacters);
            var result = full ? call.Result : AskJoobyRunMonitorTurnBuilder.Excerpt(call.Result, PayloadCharacters);

            return new AskJoobyRunMonitorToolCallDto
            {
                Id = call.Id,
                RunId = call.RunId,
                Tool = call.ToolName,
                StatusId = AskJoobyRunPathBuilder.ToolStatusId(call.StatusId),
                DurationMs = call.DurationMs,
                CreatedDate = call.CreatedDate,
                Arguments = arguments,
                Result = result,
                Truncated = (call.Arguments?.Length ?? 0) > (arguments?.Length ?? 0)
                            || (call.Result?.Length ?? 0) > (result?.Length ?? 0)
            };
        }

        private void AuditFullRead(string operation, int rootRunId, int? toolCallId)
        {
            if (audit.IsInfoEnabled)
            {
                audit.Info($"area=AskJoobyRunMonitor op={operation}Full actor={userName} " +
                           $"tenant={tenantRegistryId} entityId={rootRunId} toolCallId={toolCallId?.ToString(CultureInfo.InvariantCulture) ?? "-"}");
            }
        }

        private async Task RequireRootAsync(int rootRunId, CancellationToken token)
        {
            var scope = permissionValidation.Landlord ? (int?)null : tenantRegistryId;

            var filter = new GetAskJoobyRunMonitorListQueryFilterDto
            {
                TenantRegistryId = scope, AfterId = rootRunId + 1, Take = 1,
                LiveSince = await LiveSinceAsync(token).ConfigureAwait(false)
            };

            var found = await new GetAskJoobyRunMonitorListQuery(dbContext).ExecuteAsync(filter, token)
                .ConfigureAwait(false);

            if (found.Count == 0 || found[0].RootRunId != rootRunId)
            {
                throw new NotFoundException(strings[AskJoobyRunMonitorResources.TurnNotFound]);
            }
        }

        private async Task<DateTime> LiveSinceAsync(CancellationToken token)
        {
            var now = time is null
                ? await new AskJoobyRunRepository(dbContext).GetDatabaseNowAsync(token).ConfigureAwait(false)
                : time.GetUtcNow().UtcDateTime;

            return now.AddSeconds(-TurnLiveness.StaleSeconds);
        }

        private int? Scope(int? requested)
        {
            if (!permissionValidation.Landlord)
            {
                return requested is null || requested == tenantRegistryId
                    ? tenantRegistryId
                    : throw new NotFoundException(strings[AskJoobyRunMonitorResources.TenantNotFound]);
            }

            return requested;
        }

        private GetAskJoobyRunMonitorListQueryFilterDto ParseFilter(AskJoobyRunMonitorFilter request, int? scope,
            DateTime liveSince)
        {
            AskJoobyRunMonitorState? state = null;

            if (request.StateId is { } stateId)
            {
                state = Enum.IsDefined(typeof(AskJoobyRunMonitorState), stateId)
                    ? (AskJoobyRunMonitorState)stateId
                    : throw Invalid("AskJoobyRunMonitor.List", nameof(AskJoobyRunMonitorFilter.StateId),
                        AskJoobyRunMonitorResources.StateInvalid, "StateInvalid");
            }

            byte? stop = null;

            if (request.StopReasonId is { } stopReasonId)
            {
                stop = Enum.IsDefined(typeof(TurnStopReason), stopReasonId)
                    ? (byte)stopReasonId
                    : throw Invalid("AskJoobyRunMonitor.List", nameof(AskJoobyRunMonitorFilter.StopReasonId),
                        AskJoobyRunMonitorResources.StopReasonInvalid, "StopReasonInvalid");
            }

            return new GetAskJoobyRunMonitorListQueryFilterDto
            {
                TenantRegistryId = scope,
                From = request.From,
                To = request.To,
                State = state,
                StopReasonId = stop,
                AgentType = request.Agent?.Trim(),
                User = request.User?.Trim(),
                MinDurationMs = request.MinDurationSeconds is > 0 ? request.MinDurationSeconds * 1000L : null,
                AfterId = request.AfterId,
                LiveSince = liveSince
            };
        }

        private AskJoobyRunHealthFlag ParseHealth(int? healthFlagId)
        {
            if (healthFlagId is not { } id)
            {
                return AskJoobyRunHealthFlag.None;
            }

            return id != (int)AskJoobyRunHealthFlag.None && Enum.IsDefined(typeof(AskJoobyRunHealthFlag), id)
                ? (AskJoobyRunHealthFlag)id
                : throw Invalid("AskJoobyRunMonitor.List", nameof(AskJoobyRunMonitorFilter.HealthFlagId),
                    AskJoobyRunMonitorResources.HealthInvalid, "HealthInvalid");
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

            throw new ForbiddenException(strings[AskJoobyRunMonitorResources.PermissionDenied], readPermissions);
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
