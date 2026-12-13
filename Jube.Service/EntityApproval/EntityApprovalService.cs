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

using Jube.Data.Repository.Models;
using Jube.Process.Abstractions.Models;
using Jube.Service.EntityApproval.Models;

namespace Jube.Service.EntityApproval
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Data.Context;
    using Data.Extensions;
    using Data.Poco;
    using Data.Query;
    using Data.Query.GetEntityApprovalSubjectByEntityIdQuery;
    using Data.Query.GetEntityApprovalSubjectsByKindAndParentQuery;
    using Data.Query.GetEntityApprovalSubjectsByOverrideScopeQuery;
    using Data.Query.GetEntityApprovalSubjectsByKindQuery;
    using Data.Query.GetEntityApprovalSubjectsByModelQuery;
    using Data.Query.GetModelApprovalRequirementsQuery;
    using Data.Query.Models;
    using Data.Repository;
    using Exceptions.EntityApproval;
    using log4net;
    using Npgsql;
    using Parser.Dependency;
    using Reactivity.Interfaces;
    using Security;

    public sealed class EntityApprovalService
    {
        public const int AllowApprovalPermission = 44;
        public const int ViewPendingApprovalsPermission = 45;
        public const short ApprovalDecision = 9;
        private const int MaxNoteLength = 1000;
        private static readonly int[] approvePermissions = [AllowApprovalPermission];
        private static readonly int[] viewPermissions = [ViewPendingApprovalsPermission, AllowApprovalPermission];
        private readonly DbContext dbContext;
        private readonly ApprovalRequirements approvalRequirements;
        private readonly Dictionary<int, ApprovalRequirements> requirementsByModelId = [];
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly EntityApprovalRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly int tenantRegistryId;
        private readonly string userName;

        public static IReadOnlyList<int> ApprovePermissions => approvePermissions;
        public static IReadOnlyList<int> ViewPermissions => viewPermissions;

        public static async Task<EntityApprovalService> CreateAsync(DbContext dbContext, string userName,
            ILog log, ApprovalRequirements approvalRequirements, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new EntityApprovalNotAuthenticatedException("Sign in to act on approvals.");
            }

            var tenantRegistryId = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, userName, token)
                .ConfigureAwait(false);

            if (!tenantRegistryId.HasValue)
            {
                throw new EntityApprovalNotAuthenticatedException("This user does not belong to a tenant.");
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new EntityApprovalService(dbContext, userName, tenantRegistryId.Value, permissionValidation, log,
                approvalRequirements, serviceChangeBus);
        }

        public EntityApprovalService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ApprovalRequirements approvalRequirements,
            IServiceChangeBus serviceChangeBus)
        {
            this.serviceChangeBus = serviceChangeBus;
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.approvalRequirements = approvalRequirements;
            repository = new EntityApprovalRepository(dbContext, tenantRegistryId);
        }

        public Task<EntityApproval> ApproveAsync(EntityApprovalKind kind, int entityId, int version,
            string? note = null, CancellationToken token = default)
        {
            RefuseHoldDecision(kind);

            return PublishedAsync(ApproveCoreAsync(kind, entityId, version, note, false, token));
        }

        internal Task<EntityApproval> ApproveViaProcessAsync(EntityApprovalKind kind, int entityId, int version,
            string? note, CancellationToken token = default)
        {
            RefuseHoldDecision(kind);

            return PublishedAsync(ApproveCoreAsync(kind, entityId, version, note, true, token));
        }

        internal Task<EntityApproval> ApproveHoldDecisionAsync(int entityId, int version, string? note,
            CancellationToken token = default)
        {
            return PublishedAsync(ApproveCoreAsync(EntityApprovalKind.EntityAnalysisModelHoldDecision, entityId,
                version, note, false, token));
        }

        public Task<EntityApproval> RejectAsync(EntityApprovalKind kind, int entityId, int version,
            string? note = null, CancellationToken token = default)
        {
            RefuseHoldDecision(kind);

            return PublishedAsync(RejectCoreAsync(kind, entityId, version, note, false, token));
        }

        internal Task<EntityApproval> RejectViaProcessAsync(EntityApprovalKind kind, int entityId, int version,
            string? note, CancellationToken token = default)
        {
            RefuseHoldDecision(kind);

            return PublishedAsync(RejectCoreAsync(kind, entityId, version, note, true, token));
        }

        internal Task<EntityApproval> RejectHoldDecisionAsync(int entityId, int version, string? note,
            CancellationToken token = default)
        {
            return PublishedAsync(RejectCoreAsync(EntityApprovalKind.EntityAnalysisModelHoldDecision, entityId,
                version, note, false, token));
        }

        public async Task<bool> ApproveWhenNoneRequiredAsync(EntityApprovalKind kind, int entityId,
            CancellationToken token = default)
        {
            var subject = await new GetEntityApprovalSubjectByEntityIdQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(kind, entityId, token).ConfigureAwait(false);

            if (subject is null
                || await RequiredAsync(subject, token).ConfigureAwait(false) != ApprovalRequirements.Minimum)
            {
                return false;
            }

            var rows = await repository.GetRowsByKindAndEntityIdsAsync(kind, [entityId], token)
                .ConfigureAwait(false);

            if (rows.Any(r => r.EntityId == entityId && r.EntityVersion == subject.Version))
            {
                return false;
            }

            try
            {
                await repository.InsertAsync(new EntityApproval
                {
                    EntityApprovalKindId = (int)kind,
                    EntityId = entityId,
                    EntityVersion = subject.Version,
                    StateId = (int)EntityApprovalState.Approved,
                    CreatedUser = subject.MakerUser ?? userName,
                    CreatedDate = DateTime.UtcNow,
                    RequiredApprovals = ApprovalRequirements.Minimum
                }, token).ConfigureAwait(false);
            }
            catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return false;
            }

            if (log.IsInfoEnabled)
            {
                log.Info($"EntityApproval.NoneRequired: kind={kind} id={entityId} version={subject.Version} " +
                         $"maker={subject.MakerUser}");
            }

            Publish(kind, entityId, subject.Version);

            return true;
        }

        private async Task<EntityApproval> PublishedAsync(Task<EntityApproval> decision)
        {
#pragma warning disable VSTHRD003
            var recorded = await decision.ConfigureAwait(false);
#pragma warning restore VSTHRD003

            Publish((EntityApprovalKind)recorded.EntityApprovalKindId!.Value, recorded.EntityId!.Value,
                recorded.EntityVersion!.Value);

            return recorded;
        }

        private void Publish(EntityApprovalKind kind, int entityId, int version)
        {
            EntityApprovalChangePublish.FireAndForget(serviceChangeBus, kind, tenantRegistryId, entityId, version,
                userName, log);
        }

        private async Task RefuseWhenOnlyAProcessMayDecideAsync(
            EntityApprovalSubject subject, bool viaProcess, CancellationToken token)
        {
            if (viaProcess)
            {
                return;
            }

            var guid = (await new EntityAnalysisModelRepository(dbContext, tenantRegistryId)
                .GetByIdAsync(subject.ModelId, token).ConfigureAwait(false))?.Guid ?? Guid.Empty;

            if (guid == Guid.Empty)
            {
                return;
            }

            var binding = await new ProcessBindingRepository(dbContext, tenantRegistryId, userName)
                .GetByEntityAsync((short)ProcessBindingEntityKind.Model, guid, ApprovalDecision, token)
                .ConfigureAwait(false);

            if (binding is { Enabled: true, AllowOutside: false })
            {
                throw Refused("The approvals of this model go through a process.",
                    $"{subject.Name} belongs to a model whose changes are approved by the process " +
                    $"'{binding.DefinitionKey}'. Send the change to that process instead of approving it here.");
            }
        }

        private async Task<EntityApproval> ApproveCoreAsync(EntityApprovalKind kind, int entityId, int version,
            string? note, bool viaProcess, CancellationToken token)
        {
            RequirePermission(approvePermissions);
            RefuseLongNote(note);

            var subject = await LoadCurrentAsync(kind, entityId, version, token).ConfigureAwait(false);

            await RefuseWhenOnlyAProcessMayDecideAsync(subject, viaProcess, token).ConfigureAwait(false);

            RefuseOwnChange(subject, "approve");

            var rows = await repository.GetRowsByKindAndEntityIdsAsync(kind, [entityId], token)
                .ConfigureAwait(false);

            var entityRows = rows.Where(r => r.EntityId == entityId).ToList();

            if (EntityApprovalResolver.IsRejected(entityRows, version))
            {
                throw Refused("This version was rejected.",
                    $"{subject.Name} version {version} was rejected; an edit opens a new approval cycle.");
            }

            if (entityRows.Any(r => r.EntityVersion == version && r.State == EntityApprovalState.Approved
                                                               && string.Equals(r.CreatedUser, userName,
                                                                   StringComparison.OrdinalIgnoreCase)))
            {
                throw Refused("You have already approved this version.",
                    $"{subject.Name} version {version} already carries your approval.");
            }

            if (EntityApprovalResolver.EffectiveVersion(entityRows, version) == version)
            {
                throw Refused("This version is already in effect.", $"{subject.Name} version {version} is approved.");
            }

            await CheckPreflightAsync(kind, subject, token).ConfigureAwait(false);

            var required = await RequiredAsync(subject, token).ConfigureAwait(false);

            var approval = await RecordAsync(kind, entityId, version, EntityApprovalState.Approved, note, required,
                token).ConfigureAwait(false);

            if (log.IsInfoEnabled)
            {
                log.Info($"EntityApproval.Approve: kind={kind} id={entityId} version={version} user={userName}");
            }

            return approval;
        }

        private async Task<EntityApproval> RejectCoreAsync(EntityApprovalKind kind, int entityId, int version,
            string? note, bool viaProcess, CancellationToken token)
        {
            RequirePermission(approvePermissions);
            RefuseLongNote(note);

            var subject = await LoadCurrentAsync(kind, entityId, version, token).ConfigureAwait(false);

            await RefuseWhenOnlyAProcessMayDecideAsync(subject, viaProcess, token).ConfigureAwait(false);

            RefuseOwnChange(subject, "reject");

            var rows = await repository.GetRowsByKindAndEntityIdsAsync(kind, [entityId], token)
                .ConfigureAwait(false);

            var entityRows = rows.Where(r => r.EntityId == entityId).ToList();

            if (EntityApprovalResolver.IsRejected(entityRows, version))
            {
                throw Refused("This version is already rejected.",
                    $"{subject.Name} version {version} was rejected; an edit opens a new approval cycle.");
            }

            if (EntityApprovalResolver.EffectiveVersion(entityRows, version) == version)
            {
                throw Refused("This version is in effect, so it cannot be rejected. The live rule is left alone.",
                    $"{subject.Name} version {version} is approved and live; a rejection would withdraw it.");
            }

            var rejection = await RecordAsync(kind, entityId, version, EntityApprovalState.Rejected, note, null,
                token).ConfigureAwait(false);

            if (log.IsInfoEnabled)
            {
                log.Info($"EntityApproval.Reject: kind={kind} id={entityId} version={version} user={userName}");
            }

            return rejection;
        }

        private async Task<EntityApproval> RecordAsync(EntityApprovalKind kind, int entityId, int version,
            EntityApprovalState state, string? note, int? required, CancellationToken token)
        {
            try
            {
                return await repository.InsertAsync(new EntityApproval
                {
                    EntityApprovalKindId = (int)kind,
                    EntityId = entityId,
                    EntityVersion = version,
                    StateId = (int)state,
                    Note = note,
                    CreatedUser = userName,
                    CreatedDate = DateTime.UtcNow,
                    RequiredApprovals = required
                }, token).ConfigureAwait(false);
            }
            catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                throw Refused("You have already decided this version.",
                    $"{kind} {entityId} version {version} already carries your decision.");
            }
        }

        private static void RefuseLongNote(string? note)
        {
            if (note is { Length: > MaxNoteLength })
            {
                throw Refused("The note is too long.", $"A note can be at most {MaxNoteLength} characters.");
            }
        }

        private static void RefuseHoldDecision(EntityApprovalKind kind)
        {
            if (kind == EntityApprovalKind.EntityAnalysisModelHoldDecision)
            {
                throw Refused("Decide this on the Held payments panel of the model.",
                    "Approving a request to release or refuse a held payment calls the bank at once, so it is " +
                    "approved or rejected only where the payment can be read.");
            }
        }

        private void RefuseOwnChange(EntityApprovalSubject subject, string verb)
        {
            if (!permissionValidation.Landlord &&
                string.Equals(subject.MakerUser, userName, StringComparison.OrdinalIgnoreCase))
            {
                throw Refused($"A maker cannot {verb} their own change.", $"{subject.Name} was changed by you.");
            }
        }

        public async Task<EntityApprovalStatus> StatusAsync(EntityApprovalKind kind, int entityId,
            CancellationToken token = default)
        {
            RequirePermission(viewPermissions);

            var subject = await new GetEntityApprovalSubjectByEntityIdQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(kind, entityId, token).ConfigureAwait(false);

            if (subject is null)
            {
                throw new KeyNotFoundException($"{kind} {entityId} was not found in this tenant.");
            }

            var rows = await repository.GetRowsByKindAndEntityIdsAsync(kind, [entityId], token)
                .ConfigureAwait(false);

            return StatusOf(subject, [.. rows.Where(r => r.EntityId == entityId)],
                await RequiredAsync(subject, token).ConfigureAwait(false));
        }

        public async Task<List<EntityApprovalStatus>> ValueStatusAsync(EntityApprovalKind parentKind, int parentId,
            CancellationToken token = default)
        {
            RequirePermission(viewPermissions);

            var valueKind = ValueKindOf(parentKind);

            var parent = await new GetEntityApprovalSubjectByEntityIdQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(parentKind, parentId, token).ConfigureAwait(false);

            if (parent is null)
            {
                throw new KeyNotFoundException($"{parentKind} {parentId} was not found in this tenant.");
            }

            var subjects = await new GetEntityApprovalSubjectsByKindAndParentQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(valueKind, parentId, token).ConfigureAwait(false);

            var rows = await repository.GetRowsByKindAndEntityIdsAsync(valueKind,
                [.. subjects.Select(s => s.EntityId).Distinct()], token).ConfigureAwait(false);

            var statuses = new List<EntityApprovalStatus>(subjects.Count);

            foreach (var subject in subjects)
            {
                statuses.Add(StatusOf(subject, [.. rows.Where(r => r.EntityId == subject.EntityId)],
                    await RequiredAsync(subject, token).ConfigureAwait(false)));
            }

            return
            [
                .. statuses
                    .OrderByDescending(status => status.Pending)
                    .ThenBy(status => status.Name, StringComparer.OrdinalIgnoreCase)
            ];
        }

        private EntityApprovalStatus StatusOf(EntityApprovalSubject subject, List<EntityApprovalRow> entityRows,
            int required)
        {
            var kind = subject.Kind;
            var entityId = subject.EntityId;

            var pending = EntityApprovalResolver.IsPending(entityRows, subject.Version);
            var rejected = EntityApprovalResolver.IsRejected(entityRows, subject.Version);

            var approvers = entityRows
                .Where(r => r.EntityVersion == subject.Version && r.State == EntityApprovalState.Approved)
                .Select(r => r.CreatedUser ?? string.Empty)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var alreadyApprovedByMe = approvers.Contains(userName, StringComparer.OrdinalIgnoreCase);
            var isMaker = string.Equals(subject.MakerUser, userName, StringComparison.OrdinalIgnoreCase);

            var note = entityRows
                .Where(r => r.EntityVersion == subject.Version)
                .Select(r => r.Note)
                .FirstOrDefault(n => !string.IsNullOrWhiteSpace(n));

            var returnedNote = rejected
                ? entityRows
                    .Where(r => r.EntityVersion == subject.Version - 1)
                    .Select(r => r.ReturnedNote)
                    .FirstOrDefault(n => !string.IsNullOrWhiteSpace(n))
                : null;

            var effective = EntityApprovalResolver.EffectiveVersion(entityRows, subject.Version);

            return new EntityApprovalStatus(
                kind,
                entityId,
                subject.Name,
                subject.Version,
                effective,
                subject.Deleted,
                pending,
                rejected,
                subject.MakerUser,
                approvers.Count,
                effective == subject.Version
                    ? EntityApprovalResolver.RequiredApprovals(entityRows, subject.Version)
                    : required,
                pending && !rejected && (!isMaker || permissionValidation.Landlord) && !alreadyApprovedByMe
                && permissionValidation.Validate(approvePermissions),
                note,
                returnedNote);
        }

        public Task<List<EntityApproval>> HistoryAsync(EntityApprovalKind kind, int entityId,
            CancellationToken token = default)
        {
            RequirePermission(viewPermissions);

            return repository.GetHistoryAsync(kind, entityId, token);
        }

        public async Task<List<EntityApprovalSubject>> PendingForModelAsync(int modelId,
            CancellationToken token = default)
        {
            RequirePermission(viewPermissions);

            var subjects = await new GetEntityApprovalSubjectsByModelQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(modelId, token).ConfigureAwait(false);

            return EntityApprovalPipelineOrder.Order(await PendingOfAsync(subjects, token).ConfigureAwait(false));
        }

        public async Task<List<EntityApprovalSubject>> PendingForKindAsync(EntityApprovalKind kind,
            CancellationToken token = default)
        {
            RequirePermission(viewPermissions);

            var subjects = await new GetEntityApprovalSubjectsByKindQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(kind, token).ConfigureAwait(false);

            return EntityApprovalPipelineOrder.Order(await PendingOfAsync(subjects, token).ConfigureAwait(false));
        }

        public async Task<EntityApprovalChanges> ChangesAsync(EntityApprovalKind kind, int entityId, int version,
            int? against = null, CancellationToken token = default)
        {
            RequirePermission(viewPermissions);

            var subject = await new GetEntityApprovalSubjectByEntityIdQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(kind, entityId, token).ConfigureAwait(false);

            if (subject is null || version < 1 || version > subject.Version)
            {
                throw new KeyNotFoundException($"{kind} {entityId} version {version} was not found in this tenant.");
            }

            if (against >= version)
            {
                throw Refused("The version to compare with must be earlier.",
                    $"Version {against.Value} is not earlier than version {version}.");
            }

            var (current, atVersion) = await EntityApprovalChangeSources.LoadAsync(dbContext, kind, entityId,
                version, token).ConfigureAwait(false);

            var to = version == subject.Version ? current : atVersion;

            if (to is null || EntityApprovalChangeSources.VersionOf(to) != version)
            {
                throw new KeyNotFoundException($"{kind} {entityId} version {version} was not found in this tenant.");
            }

            var fromAtMost = against ?? version - 1;
            var (_, atFrom) = await EntityApprovalChangeSources.LoadAsync(dbContext, kind, entityId, fromAtMost,
                token).ConfigureAwait(false);

            var from = fromAtMost == subject.Version ? current : atFrom;

            if (from is null)
            {
                return new EntityApprovalChanges(EntityApprovalChangeOutcome.Created, null, []);
            }

            var fromVersion = EntityApprovalChangeSources.VersionOf(from);
            var deleted = EntityApprovalChangeSources.IsDeleted(to);
            var wasDeleted = EntityApprovalChangeSources.IsDeleted(from);

            if (deleted && !wasDeleted)
            {
                return new EntityApprovalChanges(EntityApprovalChangeOutcome.Deleted, fromVersion, []);
            }

            return new EntityApprovalChanges(
                wasDeleted && !deleted
                    ? EntityApprovalChangeOutcome.Restored
                    : EntityApprovalChangeOutcome.Changed,
                fromVersion,
                VersionDiff.Compare(from, to, EntityApprovalChangeSources.IgnoredFieldsFor(kind)));
        }

        public async Task<BulkApprovalResult> ApproveValuesAsync(EntityApprovalKind parentKind, int parentId,
            CancellationToken token = default)
        {
            RequirePermission(approvePermissions);

            var valueKind = ValueKindOf(parentKind);

            var children = await new GetEntityApprovalSubjectsByKindAndParentQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(valueKind, parentId, token).ConfigureAwait(false);

            var pending = await PendingOfAsync(children, token).ConfigureAwait(false);

            var approved = new List<EntityApprovalSubject>();
            var refusals = new List<string>();

            await dbContext.InTransactionAsync(async () =>
            {
                approved.Clear();
                refusals.Clear();

                foreach (var value in pending)
                {
                    try
                    {
                        await ApproveCoreAsync(valueKind, value.EntityId, value.Version, null, false, token)
                            .ConfigureAwait(false);

                        approved.Add(value);
                    }
                    catch (ApprovalRefusedException ex)
                    {
                        refusals.Add($"{value.Name}: {string.Join(" ", ex.Reasons)}");
                    }
                }
            }, token).ConfigureAwait(false);

            foreach (var value in approved)
            {
                Publish(valueKind, value.EntityId, value.Version);
            }

            if (log.IsInfoEnabled)
            {
                log.Info($"EntityApproval.ApproveValues: parent={parentKind} id={parentId} approved={approved.Count} " +
                         $"refused={refusals.Count} user={userName}");
            }

            return new BulkApprovalResult(approved.Count, refusals);
        }

        public async Task<BulkApprovalResult> ApproveOverridesAsync(string overrideKey, string? overrideKeyValue,
            CancellationToken token = default)
        {
            RequirePermission(approvePermissions);

            var subjects = await new GetEntityApprovalSubjectsByOverrideScopeQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(overrideKey, overrideKeyValue, token).ConfigureAwait(false);

            var pending = await PendingOfAsync(subjects, token).ConfigureAwait(false);

            var approved = new List<EntityApprovalSubject>();
            var refusals = new List<string>();

            await dbContext.InTransactionAsync(async () =>
            {
                approved.Clear();
                refusals.Clear();

                foreach (var subject in pending)
                {
                    try
                    {
                        await ApproveCoreAsync(subject.Kind, subject.EntityId, subject.Version, null, false, token)
                            .ConfigureAwait(false);

                        approved.Add(subject);
                    }
                    catch (ApprovalRefusedException ex)
                    {
                        refusals.Add($"{subject.Name}: {string.Join(" ", ex.Reasons)}");
                    }
                }
            }, token).ConfigureAwait(false);

            foreach (var subject in approved)
            {
                Publish(subject.Kind, subject.EntityId, subject.Version);
            }

            if (log.IsInfoEnabled)
            {
                log.Info($"EntityApproval.ApproveOverrides: key={overrideKey} value={overrideKeyValue} " +
                         $"approved={approved.Count} refused={refusals.Count} user={userName}");
            }

            return new BulkApprovalResult(approved.Count, refusals);
        }

        private async Task<List<EntityApprovalSubject>> PendingOfAsync(IEnumerable<EntityApprovalSubject> subjects,
            CancellationToken token)
        {
            var pending = new List<EntityApprovalSubject>();

            foreach (var group in subjects.GroupBy(s => s.Kind))
            {
                var ids = group.Select(s => s.EntityId).Distinct().ToList();

                var rows = await repository.GetRowsByKindAndEntityIdsAsync(group.Key, ids, token)
                    .ConfigureAwait(false);

                pending.AddRange(group.Where(subject => EntityApprovalResolver.IsPending(
                    [.. rows.Where(r => r.EntityId == subject.EntityId)], subject.Version)));
            }

            return pending;
        }

        private async Task<int> RequiredAsync(EntityApprovalSubject subject, CancellationToken token)
        {
            if (requirementsByModelId.TryGetValue(subject.ModelId, out var requirements))
            {
                return requirements.For(subject.Kind);
            }

            requirements = await new GetModelApprovalRequirementsQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(subject.ModelId, approvalRequirements, token).ConfigureAwait(false);

            requirementsByModelId[subject.ModelId] = requirements;

            return requirements.For(subject.Kind);
        }

        private void RequirePermission(int[] specifications)
        {
            if (permissionValidation.Validate(specifications))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn(
                    $"EntityApproval: permission denied user={userName} specs=[{string.Join(",", specifications)}]");
            }

            throw new EntityApprovalForbiddenException("Approval requires permission.", specifications);
        }

        private async Task<EntityApprovalSubject> LoadCurrentAsync(EntityApprovalKind kind, int entityId,
            int version, CancellationToken token)
        {
            var subject = await new GetEntityApprovalSubjectByEntityIdQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(kind, entityId, token).ConfigureAwait(false);

            if (subject is null)
            {
                throw new KeyNotFoundException($"{kind} {entityId} was not found in this tenant.");
            }

            if (version != subject.Version)
            {
                throw Refused("This version is no longer current.",
                    $"{subject.Name} is at version {subject.Version}; review that version rather than version {version}.");
            }

            return subject;
        }

        private async Task CheckPreflightAsync(EntityApprovalKind kind, EntityApprovalSubject subject,
            CancellationToken token)
        {
            var graphKind = EntityApprovalGraphKind.Of(kind);

            if (!graphKind.HasValue)
            {
                return;
            }

            var graph = await ModelDependencyGraphBuilder.BuildAsync(dbContext, tenantRegistryId, userName,
                subject.ModelId, log, token).ConfigureAwait(false);

            var candidate = new ModelEntity(graphKind.Value, subject.EntityId, subject.Name, subject.Active, false);

            if (subject.Deleted)
            {
                graph = graph.WithEntity(candidate);
            }
            else
            {
                candidate = graph.Entities.FirstOrDefault(e => e.Kind == graphKind.Value && e.Id == subject.EntityId)
                            ?? candidate;
            }

            var result = ApprovalPreflight.Evaluate(graph, candidate, subject.Deleted);

            if (result.Allowed)
            {
                return;
            }

            var reasons = result.Errors
                .Concat(result.Prerequisites.Select(p =>
                    $"Approve {p.Kind} {p.Name} first: it is not yet approved and {subject.Name} depends on it."))
                .ToList();

            throw new ApprovalRefusedException("The approval would leave the model inconsistent.", reasons);
        }

        private static EntityApprovalKind ValueKindOf(EntityApprovalKind parentKind)
        {
            // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
            return parentKind switch
            {
                EntityApprovalKind.EntityAnalysisModelList => EntityApprovalKind.EntityAnalysisModelListValue,
                EntityApprovalKind.EntityAnalysisModelDictionary => EntityApprovalKind.EntityAnalysisModelDictionaryKvp,
                EntityApprovalKind.EntityAnalysisModel => EntityApprovalKind.AskJoobyAnalyticsInstance,
                _ => throw new ApprovalRefusedException(
                    "Only lists, dictionaries and models have values to approve.", [])
            };
        }

        private static ApprovalRefusedException Refused(string message, string reason)
        {
            return new ApprovalRefusedException(message, [reason]);
        }
    }
}