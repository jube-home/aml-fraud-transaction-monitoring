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

using System.Globalization;
using Jube.AskJooby.Control;
using Jube.AskJooby.Control.Interfaces;
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Security;
using Jube.AskJooby.Security.Models;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.AskJoobyRunMonitorListQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.AskJoobyRunMonitor;
using Jube.Service.Exceptions.AskJoobyRunMonitor;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;

namespace Jube.Service.AskJoobyTurnControl
{
    public sealed class AskJoobyTurnControlService
    {
        public const int ControlPermission = 90;
        public const int MaximumSteerCharacters = 2000;
        public const string AdministratorGuidance = "Guidance from an administrator: ";

        private static readonly int[] controlPermissions = [ControlPermission];

        private readonly ILog audit;
        private readonly IServiceChangeBus? bus;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly ILiveTurnRegistry? registry;
        private readonly TimeProvider? time;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private AskJoobyTurnControlService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog audit, ILiveTurnRegistry? registry,
            IServiceChangeBus? bus, TimeProvider? time)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.audit = audit;
            this.registry = registry;
            this.bus = bus;
            this.time = time;
        }

        public static async Task<AskJoobyTurnControlService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, ILiveTurnRegistry? registry = null, IServiceChangeBus? bus = null, TimeProvider? time = null,
            ILog? audit = null, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException("The request is not authenticated.");
            }

            var tenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, userName, token)
                .ConfigureAwait(false) ?? throw new NotAuthenticatedException("The request is not authenticated.");

            return new AskJoobyTurnControlService(dbContext, userName, tenant,
                await PermissionValidation.CreateAsync(dbContext, userName, log, token).ConfigureAwait(false), log,
                audit ?? LogManager.GetLogger("Jube.Audit"), registry, bus, time);
        }

        public async Task<AskJoobyRunMonitorControlResultDto> StopAsync(int rootRunId,
            CancellationToken token = default)
        {
            var run = await RequireRunAsync(rootRunId, token).ConfigureAwait(false);

            RequireControlOrOwner(run);

            var state = await StateAsync(run, token).ConfigureAwait(false);

            if (state != AskJoobyRunMonitorState.Live)
            {
                return Finished(run, state);
            }

            var forced = run.StopRequestedDate is not null;

            await new AskJoobyRunRepository(dbContext).RequestStopAsync(run.Id, userName, token)
                .ConfigureAwait(false);

            await Dispatcher(run).DispatchAsync(run.AskJoobyConversationId!.Value, run.Id,
                AskJoobyTurnCommandKind.Stop, null, token).ConfigureAwait(false);

            AuditControl("Stop", run);

            return new AskJoobyRunMonitorControlResultDto
            {
                RootRunId = run.Id, Outcome = forced ? "Forced" : "Accepted", State = state.ToString()
            };
        }

        public async Task<AskJoobyRunMonitorControlResultDto> SteerAsync(int rootRunId, string? text,
            CancellationToken token = default)
        {
            var run = await RequireRunAsync(rootRunId, token).ConfigureAwait(false);

            RequireControlOrOwner(run);

            var trimmed = (text ?? string.Empty).Trim();

            if (trimmed.Length == 0 || trimmed.Length > MaximumSteerCharacters)
            {
                throw new ValidationException("The guidance must be between 1 and 2000 characters.");
            }

            var state = await StateAsync(run, token).ConfigureAwait(false);

            if (state != AskJoobyRunMonitorState.Live)
            {
                return Finished(run, state);
            }

            var rules = (await new AskJoobyAgentGuardRuleRepository(dbContext).GetAllAsync(token)
                    .ConfigureAwait(false))
                .Where(row => row.RuleId is not null)
                .Select(row => new AgentGuardRuleSetting(row.RuleId!.Value.ToString(), row.Enabled, row.GuidanceText))
                .ToList();

            if (await AskJoobyInjectionGuard.CheckAsync(trimmed, permissionValidation.Landlord, rules)
                    .ConfigureAwait(false) is not null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobyTurnControl: steer refused by the guard user={userName} run={run.Id}");
                }

                throw new ValidationException("That guidance was refused by the Ask Jooby guard.");
            }

            var byOwner = IsOwner(run);
            var wording = byOwner ? trimmed : AdministratorGuidance + trimmed;
            var conversationId = run.AskJoobyConversationId!.Value;

            await new AskJoobyMessageRepository(dbContext).InsertAsync(
                byOwner
                    ? new AskJoobyMessage
                    {
                        AskJoobyConversationId = conversationId, RoleId = (byte)AskJoobyMessageRole.User,
                        Content = trimmed, IsNudge = true
                    }
                    : new AskJoobyMessage
                    {
                        AskJoobyConversationId = conversationId, RoleId = null, Content = wording,
                        EntryTypeId = AskJoobyMessageRepository.EntryTypeStep
                    }, token).ConfigureAwait(false);

            await Dispatcher(run).DispatchAsync(conversationId, run.Id, AskJoobyTurnCommandKind.Steer, wording,
                token).ConfigureAwait(false);

            AuditControl("Steer", run);

            return new AskJoobyRunMonitorControlResultDto
            {
                RootRunId = run.Id, Outcome = "Accepted", State = state.ToString()
            };
        }

        public async Task<AskJoobyRunMonitorControlResultDto> StopConversationAsync(int conversationId,
            CancellationToken token = default)
        {
            if (!permissionValidation.ActiveUser || !permissionValidation.Validate([AskJoobyPermissions.Access]))
            {
                throw new ForbiddenException("The permission needed to use Ask Jooby is not held.",
                    [AskJoobyPermissions.Access]);
            }

            var conversation = await new AskJoobyConversationRepository(dbContext, tenantRegistryId, userName, true)
                .GetByIdAsync(conversationId, token).ConfigureAwait(false)
                ?? throw new NotFoundException("That conversation does not exist.");

            var run = await new AskJoobyRunRepository(dbContext)
                .GetLatestRootByConversationAsync(conversation.Id, tenantRegistryId, token).ConfigureAwait(false);

            var state = run is null ? AskJoobyRunMonitorState.Completed : await StateAsync(run, token).ConfigureAwait(false);

            if (run is not null && state == AskJoobyRunMonitorState.Live)
            {
                return await StopAsync(run.Id, token).ConfigureAwait(false);
            }

            var held = conversation.TurnClaimToken is not null
                         && conversation.TurnClaimDate >= (await Now(token).ConfigureAwait(false))
                         .AddSeconds(-TurnLiveness.StaleSeconds);

            if (!held)
            {
                return new AskJoobyRunMonitorControlResultDto
                {
                    RootRunId = run?.Id ?? 0, Outcome = "AlreadyFinished", State = state.ToString()
                };
            }

            await Dispatcher(conversation.TenantRegistryId ?? tenantRegistryId).DispatchAsync(conversation.Id, null,
                AskJoobyTurnCommandKind.Stop, null, token).ConfigureAwait(false);

            return new AskJoobyRunMonitorControlResultDto
            {
                RootRunId = 0, Outcome = "Accepted", State = AskJoobyRunMonitorState.Live.ToString()
            };
        }

        private AskJoobyTurnCommandDispatcher Dispatcher(AskJoobyRun run)
        {
            return Dispatcher(run.TenantRegistryId ?? tenantRegistryId);
        }

        private AskJoobyTurnCommandDispatcher Dispatcher(int tenant)
        {
            return new AskJoobyTurnCommandDispatcher(dbContext, registry, bus, log, tenant, userName);
        }

        private async Task<AskJoobyRun> RequireRunAsync(int rootRunId, CancellationToken token)
        {
            if (!permissionValidation.ActiveUser)
            {
                throw new ForbiddenException("The permission needed to control Ask Jooby runs is not held.",
                    controlPermissions);
            }

            var scope = permissionValidation.Landlord ? (int?)null : tenantRegistryId;

            var run = await new AskJoobyRunRepository(dbContext).GetRootAsync(rootRunId, scope, token)
                .ConfigureAwait(false);

            if (run?.AskJoobyConversationId is null)
            {
                throw new NotFoundException("That turn does not exist.");
            }

            return run;
        }

        private bool IsOwner(AskJoobyRun run)
        {
            return string.Equals(run.CreatedUser, userName, StringComparison.OrdinalIgnoreCase)
                   && run.TenantRegistryId == tenantRegistryId;
        }

        private void RequireControlOrOwner(AskJoobyRun run)
        {
            if (permissionValidation.Validate(controlPermissions) || IsOwner(run))
            {
                return;
            }

            throw new ForbiddenException("The permission needed to control Ask Jooby runs is not held.",
                controlPermissions);
        }

        private async Task<DateTime> Now(CancellationToken token)
        {
            return time is null
                ? await new AskJoobyRunRepository(dbContext).DatabaseNowAsync(token).ConfigureAwait(false)
                : time.GetUtcNow().UtcDateTime;
        }

        private async Task<AskJoobyRunMonitorState> StateAsync(AskJoobyRun run, CancellationToken token)
        {
            var liveSince = (await Now(token).ConfigureAwait(false)).AddSeconds(-TurnLiveness.StaleSeconds);

            return AskJoobyRunMonitorStates.Of(run.StatusId, run.StopReasonId, run.LastActivityDate ?? run.CreatedDate,
                liveSince);
        }

        private static AskJoobyRunMonitorControlResultDto Finished(AskJoobyRun run, AskJoobyRunMonitorState state)
        {
            return new AskJoobyRunMonitorControlResultDto
            {
                RootRunId = run.Id,
                Outcome = "AlreadyFinished",
                State = state.ToString(),
                StopReason = run.StopReasonId is { } stop && Enum.IsDefined(typeof(TurnStopReason), (int)stop)
                    ? ((TurnStopReason)stop).ToString()
                    : null
            };
        }

        private void AuditControl(string operation, AskJoobyRun run)
        {
            if (audit.IsInfoEnabled)
            {
                audit.Info($"area=AskJoobyRunMonitor op={operation} actor={userName} tenant={run.TenantRegistryId} " +
                           $"entityId={run.Id.ToString(CultureInfo.InvariantCulture)}");
            }
        }
    }
}
