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
using System.Globalization;
using Jube.AskJooby.Control;
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Health.Models;
using Jube.AskJooby.Settings.Interfaces;
using Jube.Data.Context;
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

        private readonly Dictionary<int, (TurnHealthThresholds? Thresholds, TurnHealthLimits? Limits)>
            tenantHealth = [];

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

        public static IReadOnlyList<int> ControlPermissions => controlPermissions;

        public static async Task<AskJoobyRunMonitorService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, TimeProvider? time = null, ILog? audit = null,
            IAskJoobySettings? settings = null, CancellationToken token = default)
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

            return new AskJoobyRunMonitorService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation,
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

            var resolved = await AskJoobyRunMonitorTenantHealth.ResolveAsync(settings, tenant, token)
                .ConfigureAwait(false);

            tenantHealth[tenant.Value] = resolved;

            return resolved;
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

            if (canControl)
            {
                AuditFullRead("Get", rootRunId, null);
            }

            return Detail(turn, facts, liveSince, canControl);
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

        private static AskJoobyRunMonitorDetailDto Detail(AskJoobyRunMonitorTurn turn,
            GetAskJoobyRunMonitorTurnFactsQueryDto facts, DateTime liveSince, bool canControl)
        {
            var summary = AskJoobyRunMonitorTurnBuilder.Row(turn, facts, liveSince, AskCharacters);

            var nodes = turn.Runs.OrderBy(o => o.Depth ?? 0).ThenBy(o => o.CreatedDate ?? DateTime.MinValue)
                .ThenBy(o => o.Id)
                .Select(run => Node(run, turn, canControl)).ToList();

            return new AskJoobyRunMonitorDetailDto
            {
                Summary = summary,
                CanControl = canControl,
                PayloadLimit = PayloadCharacters,
                Nodes = nodes,
                ToolCalls =
                [
                    .. turn.ToolCalls.OrderBy(o => o.CreatedDate ?? DateTime.MinValue).ThenBy(o => o.Id)
                        .Select(s => ToolCall(s, canControl))
                ],
                ModelCalls =
                [
                    .. turn.ModelCalls.OrderBy(o => o.CreatedDate ?? DateTime.MinValue).ThenBy(o => o.Id)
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
                        })
                ],
                Findings = Findings(turn),
                GuardRejections =
                [
                    .. turn.GuardRejections.Select(s => new AskJoobyRunMonitorGuardRejectionDto
                    {
                        RuleName = s.RuleName, Pipeline = s.PipelineName, CreatedDate = s.CreatedDate
                    })
                ],
                Path = turn.Path.Path,
                TurnHealth = AskJoobyTurnHealthMapper.ToDto(turn.TurnHealth,
                    AskJoobyRunMonitorTurnBuilder.Peak(turn.TurnHealth.Level, turn.Root.PeakHealthLevelId),
                    AskJoobyRunMonitorTurnBuilder.Peak(turn.TurnHealth.Effort, turn.Root.PeakHealthEffortId)),
                Events =
                [
                    .. turn.Events.Select(s => new AskJoobyRunMonitorEventDto
                    {
                        Id = s.Id,
                        KindId = s.KindId,
                        Detail = s.DetailJson,
                        CreatedUser = s.CreatedUser,
                        CreatedDate = s.CreatedDate
                    })
                ]
            };
        }

        private static List<AskJoobyRunMonitorHealthFindingDto> Findings(AskJoobyRunMonitorTurn turn)
        {
            var findings = turn.Health.Findings.Select(s => new AskJoobyRunMonitorHealthFindingDto
            {
                Flag = s.Flag.ToString(), RunId = s.RunId, Subject = s.Subject, Count = s.Count
            }).ToList();

            if (turn.Path is { OffPlan: > 0, Path.Marker: { } marker })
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

        private static AskJoobyRunMonitorNodeDto Node(GetAskJoobyRunMonitorTurnFactsQueryRunDto run,
            AskJoobyRunMonitorTurn turn,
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
                Truncated = (run.Task?.Length ?? 0) > (task?.Length ?? 0) ||
                            (run.Result?.Length ?? 0) > (result?.Length ?? 0),
                Alignment = alignment?.Alignment ?? AskJoobyRunPathBuilder.AlignmentNone,
                PlanStepNumber = alignment?.PlanStepNumber
            };
        }

        private static AskJoobyRunMonitorToolCallDto ToolCall(AskJoobyRunMonitorTurnToolCallDto call, bool full)
        {
            var arguments = full
                ? call.Arguments
                : AskJoobyRunMonitorTurnBuilder.Excerpt(call.Arguments, PayloadCharacters);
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
            var root = await new AskJoobyRunRepository(dbContext)
                .GetRootByIdAsync(rootRunId, tenantRegistryId, token).ConfigureAwait(false);

            if (root is null)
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
    }
}