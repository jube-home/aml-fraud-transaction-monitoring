/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.ComponentModel;
using System.Text;
using FluentValidation.Results;
using Jube.AskJooby.Agents.Basic;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetProcessCaseFormsQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Repository.ProcessDefinition;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Charts.Datasource.Exceptions;
using Jube.Service.Charts.Datasource.Template;
using Jube.Service.Charts.Datasource.Template.Models;
using Jube.Service.EntityApproval;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Observability;
using Jube.Service.Process.Library;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessDefinition.Models;
using Jube.Service.Security;
using Jube.Service.UploadScan;
using Jube.UploadScan.Interfaces;
using Jube.UploadScan.Models;
using log4net;
using Microsoft.Extensions.Localization;
using DefinitionRow = Jube.Data.Poco.ProcessDefinition;

namespace Jube.Service.Repository.ProcessDefinition
{
    public sealed class ProcessDefinitionService
    {
        public const int AuthorPermission = 81;
        public const int ApprovePermission = EntityApprovalService.AllowApprovalPermission;
        public const int MaximumRequiredPermissions = 10;
        public const int MaximumReasonCharacters = 1000;
        public const int MaximumCaseForms = 500;

        private static readonly int[] authorPermissions = [AuthorPermission];
        private static readonly int[] approvePermissions = [ApprovePermission];
        private static readonly int[] readPermissions = [AuthorPermission, ApprovePermission];
        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly IProcessEngine engine;
        private readonly IProcessDefinitionGuard guard;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly ProcessDefinitionRepositories repositories;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly IProcessTenantMapper tenantMapper;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private UploadScanGuard uploadScanGuard;

        private ProcessDefinitionService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IProcessDefinitionGuard guard, IProcessEngine engine, IProcessTenantMapper tenantMapper,
            IStringLocalizerFactory stringLocalizerFactory, IStringLocalizer strings)
        {
            uploadScanGuard = UploadScanGuard.Create(stringLocalizerFactory, log);
            this.strings = strings;
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.guard = guard;
            this.engine = engine;
            this.tenantMapper = tenantMapper;
            repositories = new ProcessDefinitionRepositories(
                new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName),
                new ProcessDefinitionVersionRepository(dbContext, userName));
        }

        public static IReadOnlyList<int> RequiredPermissions => readPermissions;

        public static IReadOnlyList<int> AuthorPermissions => authorPermissions;

        public static IReadOnlyList<int> ApprovePermissions => approvePermissions;

        internal ProcessDefinitionService WithUploadScanGate(IUploadScanGate gate,
            IStringLocalizerFactory stringLocalizerFactory)
        {
            uploadScanGuard = UploadScanGuard.Create(stringLocalizerFactory, log, gate);

            return this;
        }

        public static Task<ProcessDefinitionService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            IProcessDefinitionGuard guard, IProcessEngine engine, IProcessTenantMapper tenantMapper,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus, guard, engine,
                tenantMapper,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<ProcessDefinitionService> CreateAsync(DbContext dbContext, string? userName,
            ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            IProcessDefinitionGuard guard, IProcessEngine engine, IProcessTenantMapper tenantMapper, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(ProcessDefinitionResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("ProcessDefinition.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessDefinitionResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"ProcessDefinition.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessDefinitionResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ProcessDefinitionService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog,
                serviceChangeBus, guard, engine, tenantMapper, stringLocalizerFactory, strings);
        }

        [Description(
            "Lists the BPMN processes and DMN decision tables in the catalogue with their type (1 case, 2 approval, 3 Ask Jooby, 4 transaction, or none), newest version, its approval state and the version currently approved. Read-only.")]
        [ServiceOperation("ProcessDefinitionList", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessDefinitionDto>> ListAsync(CancellationToken token = default)
        {
            return RunAsync("List", readPermissions, async op =>
            {
                var definitions = await repositories.Definitions.ListAsync(token).ConfigureAwait(false);

                var versions = await repositories.Versions
                    .ListByDefinitionIdsAsync([.. definitions.Select(d => d.Id)], token).ConfigureAwait(false);

                var byDefinition = versions.ToLookup(v => v.ProcessDefinitionId);

                op.Rows(definitions.Count);

                return definitions
                    .Select(d => ProcessDefinitionMapper.ToDto(d, [.. byDefinition[d.Id]]))
                    .ToList();
            });
        }

        [Description(
            "Lists every version of one process or decision table with who uploaded, submitted and decided it, its run-as user, required permissions, topics used and deployment state. Read-only.")]
        [ServiceOperation("ProcessDefinitionListVersions", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessDefinitionVersionDto>> ListVersionsAsync(
            [Description("Numeric identifier of the process or decision table, from ProcessDefinitionList.")]
            int definitionId,
            CancellationToken token = default)
        {
            return RunAsync("ListVersions", readPermissions, async op =>
            {
                var definition = await RequireDefinitionAsync(definitionId, token).ConfigureAwait(false);

                var versions = await repositories.Versions.ListByDefinitionIdsAsync([definitionId], token)
                    .ConfigureAwait(false);

                op.Rows(versions.Count);

                return versions.Select(v => ProcessDefinitionMapper.ToDto(definition, v, false)).ToList();
            });
        }

        [Description("Returns one version of a process or decision table: its kind, status (draft, pending " +
                     "approval, approved, rejected, deleted or superseded), hash and the document itself.")]
        [ServiceOperation("ProcessDefinitionGetVersion", OperationKind.Read, Idempotent = true)]
        public Task<ProcessDefinitionVersionDto> GetVersionAsync(
            [Description("Numeric identifier of the version, from ProcessDefinitionListVersions.")]
            int versionId,
            CancellationToken token = default)
        {
            return RunAsync("GetVersion", readPermissions, async op =>
            {
                var (definition, version) = await RequireVersionAsync(versionId, token).ConfigureAwait(false);

                op.Entity(version.Id);

                return ProcessDefinitionMapper.ToDto(definition, version, true);
            });
        }

        [Description("Lists the case forms a process can collect from a person, with the case workflow that " +
                     "owns each and the field names a process can map to variables.")]
        [ServiceOperation("ProcessDefinitionListCaseForms", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessDefinitionCaseFormDto>> ListCaseFormsAsync(CancellationToken token = default)
        {
            return RunAsync("ListCaseForms", readPermissions, async op =>
            {
                var rows = await new GetProcessCaseFormsQuery(dbContext, tenantRegistryId)
                    .ExecuteAsync(MaximumCaseForms, token).ConfigureAwait(false);

                op.Rows(rows.Count);

                return rows.Select(r => new ProcessDefinitionCaseFormDto
                {
                    FormGuid = r.Guid,
                    Name = r.Name ?? string.Empty,
                    WorkflowName = r.WorkflowName ?? string.Empty,
                    Fields = FieldNames(VersionOneTemplateReader.Effective(r.Html, r.TemplateDialectId), r.Sql)
                }).ToList();
            });
        }

        [Description("Returns the element templates (JSON) the process designer offers for service tasks and " +
                     "events, which say what each Jube step needs configured.")]
        [ServiceOperation("ProcessDefinitionGetElementTemplates", OperationKind.Read, Idempotent = true)]
        public Task<string> GetElementTemplatesAsync(CancellationToken token = default)
        {
            return RunAsync("ElementTemplates", readPermissions, _ => Task.FromResult(ProcessElementTemplates.Build(
                AgentDefinitions.Available(permissionValidation.Validate, permissionValidation.Landlord)
                    .Where(agent => !agent.Value.IsInternal)
                    .OrderBy(agent => agent.Key, StringComparer.Ordinal)
                    .Select(agent => (agent.Key, agent.Value.DisplayName ?? agent.Key)))));
        }

        public Task<ProcessDefinitionUploadResultDto> UploadAsync(
            ProcessDefinitionUploadRequestDto request, CancellationToken token = default)
        {
            return RunAsync("Upload", authorPermissions, async op =>
            {
                if (request.Kind is not (1 or 2))
                {
                    throw Invalid("Kind", ProcessDefinitionResources.KindInvalid, "KindInvalid");
                }

                var kind = (ProcessDefinitionKind)request.Kind;
                var bytes = Encoding.UTF8.GetBytes(request.Content ?? string.Empty);

                var refusal = await uploadScanGuard.InspectAsync(
                    new UploadScanSubject(UploadScanSource.ProcessDefinition, tenantRegistryId, userName,
                        kind == ProcessDefinitionKind.Bpmn ? ".bpmn" : ".dmn"), bytes, token).ConfigureAwait(false);

                if (refusal is not null)
                {
                    throw new DtoValidationException(new ValidationResult(
                        [new ValidationFailure("Content", refusal.Message) { ErrorCode = refusal.Code }]));
                }

                var result = guard.Inspect(new ProcessDefinitionSubmission(
                    tenantRegistryId, kind, request.Name ?? string.Empty, bytes));

                if (!result.IsAccepted || result.Definition is null)
                {
                    op.Outcome("refused_by_guard");

                    return new ProcessDefinitionUploadResultDto
                    {
                        Accepted = false,
                        Findings = [.. result.Findings.Select(ToFindingDto)]
                    };
                }

                var guarded = result.Definition;

                var stored = await repositories.Definitions
                    .GetByKeyAsync((byte)request.Kind, guarded.DefinitionKey, token).ConfigureAwait(false);

                var typing = ProcessDefinitionTypeRule.Decide(kind, stored is null, stored?.ProcessTypeId,
                    request.ProcessTypeId);

                if (typing.Problem is { } problem)
                {
                    throw Invalid("ProcessTypeId", problem, problem);
                }

                var refusals = ProcessDefinitionTypeRule.Findings(typing.ProcessTypeId, guarded.Topics,
                    request.Content ?? string.Empty, strings);

                if (refusals.Count > 0)
                {
                    op.Outcome("refused_by_type");

                    return new ProcessDefinitionUploadResultDto
                    {
                        Accepted = false,
                        Findings = refusals
                    };
                }

                var definition = stored
                                 ?? await repositories.Definitions.InsertAsync(new DefinitionRow
                                 {
                                     DefinitionKey = guarded.DefinitionKey,
                                     KindId = (byte)request.Kind,
                                     Name = guarded.Name,
                                     ProcessTypeId = (short?)typing.ProcessTypeId
                                 }, token).ConfigureAwait(false);

                var existing = await repositories.Versions.ListByDefinitionIdsAsync([definition.Id], token)
                    .ConfigureAwait(false);

                var duplicate = existing.FirstOrDefault(v =>
                    v.ContentHash == guarded.ContentHash
                    && v.StatusId is (byte)ProcessDefinitionVersionStatus.Draft
                        or (byte)ProcessDefinitionVersionStatus.PendingApproval
                        or (byte)ProcessDefinitionVersionStatus.Approved);

                if (duplicate is not null)
                {
                    throw new ConflictException(string.Format(strings[ProcessDefinitionResources.DuplicateVersion],
                        duplicate.VersionNumber));
                }

                if (definition.ProcessTypeId is null && typing.ProcessTypeId is { } chosen)
                {
                    await repositories.Definitions
                        .UpdateProcessTypeIdWhereNullAsync(definition.Id, (short)chosen, token).ConfigureAwait(false);

                    definition.ProcessTypeId = (short)chosen;
                }

                var version = await repositories.Versions.InsertAsync(new ProcessDefinitionVersion
                {
                    ProcessDefinitionId = definition.Id,
                    VersionNumber = await repositories.Versions
                        .GetNextVersionNumberByProcessDefinitionIdAsync(definition.Id, token)
                        .ConfigureAwait(false),
                    StatusId = (byte)ProcessDefinitionVersionStatus.Draft,
                    Content = Encoding.UTF8.GetString(guarded.Content),
                    ContentHash = guarded.ContentHash,
                    GuardVersion = guarded.GuardVersion,
                    HistoryTimeToLiveDays = guarded.HistoryTimeToLiveDays,
                    TopicsJson = ProcessDefinitionMapper.ToJson(guarded.Topics),
                    CalledKeysJson = ProcessDefinitionMapper.ToJson(guarded.CalledDefinitionKeys),
                    DecisionKeysJson = ProcessDefinitionMapper.ToJson(guarded.DecisionKeys)
                }, token).ConfigureAwait(false);

                op.Entity(version.Id);
                op.Created();

                return new ProcessDefinitionUploadResultDto
                {
                    Accepted = true,
                    Version = ProcessDefinitionMapper.ToDto(definition, version, false),
                    Findings = [.. result.Findings.Select(ToFindingDto)]
                };
            });
        }

        [Description("Submits a draft version of a process or decision table for approval, naming the Jube " +
                     "user its service tasks will run as and the permissions needed to start it. Approval is a " +
                     "human act no tool performs; the engine does not run the version until it is approved.")]
        [ServiceOperation("ProcessDefinitionSubmit", OperationKind.Write)]
        public Task<ProcessDefinitionVersionDto> SubmitAsync(
            [Description("Numeric identifier of the draft version.")]
            int versionId,
            [Description(
                "The submission: the user the process's service tasks run as (required for a process) and the permission ids a user must hold to start it.")]
            ProcessDefinitionSubmitRequestDto request, CancellationToken token = default)
        {
            return RunAsync("Submit", authorPermissions, async op =>
            {
                var (definition, version) = await RequireVersionAsync(versionId, token).ConfigureAwait(false);

                RequireStatus(version, ProcessDefinitionVersionStatus.Draft, "submitted for approval");

                var permissionIds = (request.RequiredPermissions ?? []).Distinct().Order().ToList();

                await ValidateAuthorityAsync(definition, request.RunAsUser, permissionIds, permissionValidation,
                        token)
                    .ConfigureAwait(false);

                version.RunAsUser = definition.KindId == (byte)ProcessDefinitionKind.Bpmn
                    ? request.RunAsUser!.Trim()
                    : null;

                version.RequiredPermissionsJson = ProcessDefinitionMapper.ToJson(permissionIds);
                version.StatusId = (byte)ProcessDefinitionVersionStatus.PendingApproval;
                version.SubmittedUser = userName;
                version.SubmittedDate = DateTime.UtcNow;

                await repositories.Versions.UpdateAsync(version, token).ConfigureAwait(false);

                op.Entity(version.Id);
                op.Updated();

                var submitted = ProcessDefinitionMapper.ToDto(definition, version, false);

                submitted.Warnings =
                [
                    .. guard.Inspect(new ProcessDefinitionSubmission(
                            tenantRegistryId, (ProcessDefinitionKind)definition.KindId, definition.Name,
                            Encoding.UTF8.GetBytes(version.Content))).Findings.Where(f => f.IsWarning)
                        .Select(ToFindingDto)
                ];

                return submitted;
            });
        }

        [Description("Withdraws a version pending approval back to draft, so it can be edited and submitted " +
                     "again.")]
        [ServiceOperation("ProcessDefinitionRetract", OperationKind.Write)]
        public Task<ProcessDefinitionVersionDto> RetractAsync(
            [Description("Numeric identifier of the version pending approval.")]
            int versionId,
            CancellationToken token = default)
        {
            return RunAsync("Retract", authorPermissions, async op =>
            {
                var (definition, version) = await RequireVersionAsync(versionId, token).ConfigureAwait(false);

                RequireStatus(version, ProcessDefinitionVersionStatus.PendingApproval, "retracted");

                if (!string.Equals(version.SubmittedUser, userName, StringComparison.OrdinalIgnoreCase))
                {
                    throw new ForbiddenException(strings[ProcessDefinitionResources.RetractOwnOnly],
                        authorPermissions);
                }

                version.StatusId = (byte)ProcessDefinitionVersionStatus.Draft;
                version.SubmittedUser = null;
                version.SubmittedDate = null;

                await repositories.Versions.UpdateAsync(version, token).ConfigureAwait(false);

                op.Entity(version.Id);
                op.Updated();

                return ProcessDefinitionMapper.ToDto(definition, version, false);
            });
        }

        public Task<ProcessDefinitionVersionDto> ApproveAsync(int versionId, CancellationToken token = default)
        {
            return RunAsync("Approve", approvePermissions, async op =>
            {
                var (definition, version) = await RequireVersionAsync(versionId, token).ConfigureAwait(false);

                RequireStatus(version, ProcessDefinitionVersionStatus.PendingApproval, "approved");
                RequireDifferentPerson(version);

                var kind = (ProcessDefinitionKind)definition.KindId;

                var inspected = guard.Inspect(new ProcessDefinitionSubmission(
                    tenantRegistryId, kind, definition.Name, Encoding.UTF8.GetBytes(version.Content)));

                if (!inspected.IsAccepted || inspected.Definition is null)
                {
                    throw new ConflictException(string.Format(strings[ProcessDefinitionResources.GuardNoLongerPasses],
                        string.Join(", ", inspected.Findings.Select(f => f.Code).Distinct())));
                }

                var uninstructed = inspected.Findings
                    .Where(f => f is { IsWarning: true, Code: "UserTaskNeedsInstruction" }).ToList();

                var purposeless = inspected.Findings
                    .Where(f => f is { IsWarning: true, Code: "ProcessNeedsPurpose" }).ToList();

                if (purposeless.Count > 0)
                {
                    throw Invalid("Content", ProcessDefinitionResources.PurposeMissing, "PurposeMissing",
                        string.Join("; ", purposeless.Select(f => f.Message)));
                }

                if (uninstructed.Count > 0)
                {
                    throw Invalid("Content", ProcessDefinitionResources.InstructionMissing, "InstructionMissing",
                        string.Join("; ", uninstructed.Select(f => f.Message)));
                }

                if (!string.Equals(inspected.Definition.ContentHash, version.ContentHash, StringComparison.Ordinal))
                {
                    throw new ConflictException(strings[ProcessDefinitionResources.HashMismatch]);
                }

                foreach (var key in inspected.Definition.CalledDefinitionKeys)
                {
                    await RequireApprovedAsync(ProcessDefinitionKind.Bpmn, key, token).ConfigureAwait(false);
                }

                foreach (var key in inspected.Definition.DecisionKeys)
                {
                    await RequireApprovedAsync(ProcessDefinitionKind.Dmn, key, token).ConfigureAwait(false);
                }

                await ValidateAuthorityAsync(definition, version.RunAsUser,
                        ProcessDefinitionMapper.ToDto(definition, version, false).RequiredPermissions,
                        await SubmitterAsync(version, token).ConfigureAwait(false), token)
                    .ConfigureAwait(false);

                var deployed = await engine.DeployAsync(inspected.Definition, token).ConfigureAwait(false);

                version.StatusId = (byte)ProcessDefinitionVersionStatus.Approved;
                version.DecidedUser = userName;
                version.DecidedDate = DateTime.UtcNow;
                version.DeploymentId = deployed.DeploymentId;
                version.EngineDefinitionId =
                    deployed.Definitions.Count > 0 ? deployed.Definitions[0].DefinitionId : null;
                version.DeployedDate = DateTime.UtcNow;

                await repositories.Versions.UpdateAsync(version, token).ConfigureAwait(false);

                await repositories.Versions.MarkApprovedVersionsAsync(
                    definition.Id, version.Id, ProcessDefinitionVersionStatus.Superseded, token).ConfigureAwait(false);

                op.Entity(version.Id);
                op.Updated();

                return ProcessDefinitionMapper.ToDto(definition, version, false);
            });
        }

        public Task<ProcessDefinitionVersionDto> RejectAsync(
            int versionId, ProcessDefinitionDecisionRequestDto request, CancellationToken token = default)
        {
            return RunAsync("Reject", approvePermissions, async op =>
            {
                var (definition, version) = await RequireVersionAsync(versionId, token).ConfigureAwait(false);

                RequireStatus(version, ProcessDefinitionVersionStatus.PendingApproval, "rejected");
                RequireDifferentPerson(version);

                var reason = request.Reason?.Trim() ?? string.Empty;

                if (reason.Length is 0 or > MaximumReasonCharacters)
                {
                    throw Invalid("Reason", ProcessDefinitionResources.RejectReasonRequired, "ReasonLength",
                        MaximumReasonCharacters);
                }

                version.StatusId = (byte)ProcessDefinitionVersionStatus.Rejected;
                version.DecidedUser = userName;
                version.DecidedDate = DateTime.UtcNow;
                version.DecisionReason = reason;

                await repositories.Versions.UpdateAsync(version, token).ConfigureAwait(false);

                op.Entity(version.Id);
                op.Updated();

                return ProcessDefinitionMapper.ToDto(definition, version, false);
            });
        }

        [Description("Retires a whole BPMN process definition: its approved versions are marked retired and " +
                     "the engine suspends the definition, so no new instance of it starts. Instances already " +
                     "running are not cancelled. A decision table cannot be retired this way, and retiring " +
                     "cannot be undone from here.")]
        [ServiceOperation("ProcessDefinitionRetire", OperationKind.Write, Destructive = true)]
        public Task<ProcessDefinitionDto> RetireAsync(
            [Description("Numeric identifier of the definition (not of a version), from ProcessDefinitionList.")]
            int definitionId,
            CancellationToken token = default)
        {
            return RunAsync("Retire", approvePermissions, async op =>
            {
                var definition = await RequireDefinitionAsync(definitionId, token).ConfigureAwait(false);

                if (definition.KindId != (byte)ProcessDefinitionKind.Bpmn)
                {
                    throw new ConflictException(strings[ProcessDefinitionResources.DecisionTableNotDeletable]);
                }

                var approved = await repositories.Versions
                    .GetLastApprovedByProcessDefinitionIdAsync(definition.Id, token)
                    .ConfigureAwait(false);

                if (approved is null)
                {
                    throw new ConflictException(strings[ProcessDefinitionResources.NoApprovedVersionToDelete]);
                }

                await engine.SuspendDefinitionAsync(tenantMapper.ToEngineTenantId(tenantRegistryId),
                    definition.DefinitionKey, token).ConfigureAwait(false);

                await repositories.Versions.MarkApprovedVersionsAsync(
                    definition.Id, 0, ProcessDefinitionVersionStatus.Retired, token).ConfigureAwait(false);

                var versions = await repositories.Versions.ListByDefinitionIdsAsync([definition.Id], token)
                    .ConfigureAwait(false);

                op.Entity(definition.Id);
                op.Updated();

                return ProcessDefinitionMapper.ToDto(definition, versions);
            });
        }

        private async Task ValidateAuthorityAsync(
            DefinitionRow definition, string? runAsUser, List<int> permissionIds,
            PermissionValidation? submitter, CancellationToken token)
        {
            switch (permissionIds.Count)
            {
                case > MaximumRequiredPermissions:
                    throw Invalid(nameof(ProcessDefinitionSubmitRequestDto.RequiredPermissions),
                        ProcessDefinitionResources.RequiredPermissionsMaxCount, "RequiredPermissionsMaximumCount",
                        MaximumRequiredPermissions);
                case > 0:
                {
                    var known = (await new PermissionSpecificationRepository(dbContext).GetAsync(token)
                            .ConfigureAwait(false))
                        .Select(s => s.Id).Where(permissionIds.Contains).ToList();

                    var unknown = permissionIds.Except(known).ToList();

                    if (unknown.Count > 0)
                    {
                        throw Invalid(nameof(ProcessDefinitionSubmitRequestDto.RequiredPermissions),
                            ProcessDefinitionResources.RequiredPermissionsUnknown, "RequiredPermissionsUnknown",
                            string.Join(", ", unknown));
                    }

                    break;
                }
            }

            if (definition.KindId != (byte)ProcessDefinitionKind.Bpmn)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(runAsUser))
            {
                throw Invalid("RunAsUser", ProcessDefinitionResources.RunAsUserRequired, "RunAsUserNotEmpty");
            }

            var runAsTenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, runAsUser.Trim(), token)
                .ConfigureAwait(false);

            var runAs = await PermissionValidation.CreateAsync(dbContext, runAsUser.Trim(), log, token)
                .ConfigureAwait(false);

            if (runAsTenant != tenantRegistryId || !runAs.ActiveUser)
            {
                throw Invalid("RunAsUser", ProcessDefinitionResources.RunAsUserInvalid, "RunAsUserInvalid");
            }

            if (submitter is not null
                && (!submitter.ActiveUser || !runAs.Permissions.All(submitter.Holds)))
            {
                throw new ForbiddenException(strings[ProcessDefinitionResources.RunAsUserExceedsSubmitter],
                    authorPermissions);
            }
        }

        private async Task<PermissionValidation?> SubmitterAsync(ProcessDefinitionVersion version,
            CancellationToken token)
        {
            if (version.DecisionReason is not null
                && string.Equals(version.SubmittedUser, ProcessLibraryInstaller.Installer, StringComparison.Ordinal)
                && version.DecisionReason.StartsWith(ProcessLibraryInstaller.InstalledReasonPrefix,
                    StringComparison.Ordinal))
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(version.SubmittedUser))
            {
                throw new ForbiddenException(strings[ProcessDefinitionResources.RunAsUserExceedsSubmitter],
                    authorPermissions);
            }

            return await PermissionValidation.CreateAsync(dbContext, version.SubmittedUser, log, token)
                .ConfigureAwait(false);
        }

        private async Task RequireApprovedAsync(ProcessDefinitionKind kind, string key, CancellationToken token)
        {
            var referenced = await repositories.Definitions.GetByKeyAsync((byte)kind, key, token)
                .ConfigureAwait(false);

            if (referenced is null
                || await repositories.Versions.GetLastApprovedByProcessDefinitionIdAsync(referenced.Id, token)
                        .ConfigureAwait(false)
                    is null)
            {
                throw new ConflictException(string.Format(strings[ProcessDefinitionResources.ReferenceNotApproved],
                    kind == ProcessDefinitionKind.Bpmn ? "process" : "decision", key));
            }
        }

        private void RequireDifferentPerson(ProcessDefinitionVersion version)
        {
            if (string.Equals(version.CreatedUser, userName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(version.SubmittedUser, userName, StringComparison.OrdinalIgnoreCase))
            {
                throw new ConflictException(strings[ProcessDefinitionResources.DecideOwnVersion]);
            }
        }

        private void RequireStatus(
            ProcessDefinitionVersion version, ProcessDefinitionVersionStatus expected, string action)
        {
            if (version.StatusId != (byte)expected)
            {
                throw new ConflictException(string.Format(strings[ProcessDefinitionResources.StatusNotExpected],
                    expected.ToString().ToLowerInvariant(), action,
                    ((ProcessDefinitionVersionStatus)version.StatusId).ToString().ToLowerInvariant()));
            }
        }

        private async Task<DefinitionRow> RequireDefinitionAsync(int definitionId, CancellationToken token)
        {
            return await repositories.Definitions.GetByIdAsync(definitionId, token).ConfigureAwait(false)
                   ?? throw new NotFoundException(strings[ProcessDefinitionResources.DefinitionNotFound]);
        }

        private async Task<(DefinitionRow Definition, ProcessDefinitionVersion Version)> RequireVersionAsync(
            int versionId, CancellationToken token)
        {
            var version = await repositories.Versions.GetByIdAsync(versionId, token).ConfigureAwait(false)
                          ?? throw new NotFoundException(strings[ProcessDefinitionResources.VersionNotFound]);

            var definition = await repositories.Definitions.GetByIdAsync(version.ProcessDefinitionId, token)
                                 .ConfigureAwait(false) ??
                             throw new NotFoundException(strings[ProcessDefinitionResources.VersionNotFound]);

            return (definition, version);
        }

        private static ProcessDefinitionGuardFindingDto ToFindingDto(GuardFinding finding)
        {
            return new ProcessDefinitionGuardFindingDto
            {
                Code = finding.Code,
                Message = finding.Message,
                Line = finding.Line,
                Column = finding.Column,
                IsWarning = finding.IsWarning
            };
        }

        private static List<string> FieldNames(string? html, string? sql)
        {
            try
            {
                return
                [
                    .. DatasourceTemplate.CompileForm(html,
                            string.IsNullOrWhiteSpace(sql) ? TemplateDialect.Form : TemplateDialect.FormSql)
                        .Fields.Select(f => f.Name).Distinct(StringComparer.Ordinal)
                ];
            }
            catch (DatasourceChartException)
            {
                return [];
            }
        }

        private async Task<T> RunAsync<T>(string operation, int[] required, Func<OperationScope, Task<T>> action)
        {
            using var op = OperationScope.Start("ProcessDefinition", operation, userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted($"ProcessDefinition.{operation}", required);

                return await action(op).ConfigureAwait(false);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (ConflictException)
            {
                op.Outcome("conflict");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ProcessDefinition.{operation}: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private void EnsurePermitted(string op, int[] required)
        {
            if (permissionValidation.ActiveUser && permissionValidation.Validate(required))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", required)}]");
            }

            throw new ForbiddenException(strings[ProcessDefinitionResources.PermissionDenied], required);
        }

        private DtoValidationException Invalid(string propertyName, string resourceKey, string errorCode,
            params object[] arguments)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn(
                    $"ProcessDefinition: validation failed user={userName} props=[{propertyName}] code={errorCode}");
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