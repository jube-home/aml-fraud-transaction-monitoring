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
using Jube.AskJooby.Agents.Basic;
using Jube.Data.Context;
using Jube.Service.Agent.Models;
using Jube.Service.Charts.Datasource;
using Jube.Service.Charts.Datasource.Template;
using Jube.Service.Charts.Datasource.Template.Models;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Repository.ProcessDefinition;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.EntityApproval;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Observability;
using Jube.Service.Process.Library;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using LinqToDB;
using LinqToDB.Async;
using log4net;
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
        private readonly DefinitionRepositoryBundle repositories;
        private readonly IProcessEngine engine;
        private readonly IProcessDefinitionGuard guard;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly int tenantRegistryId;
        private readonly IProcessTenantMapper tenantMapper;
        private readonly string userName;

        private ProcessDefinitionService(
            DbContext dbContext, string userName, int tenantRegistryId, PermissionValidation permissionValidation,
            ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus, IProcessDefinitionGuard guard,
            IProcessEngine engine, IProcessTenantMapper tenantMapper)
        {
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
            repositories = new DefinitionRepositoryBundle(
                new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName),
                new ProcessDefinitionVersionRepository(dbContext, userName));
        }

        public static IReadOnlyList<int> RequiredPermissions => readPermissions;

        public static Task<ProcessDefinitionService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, IServiceChangeBus serviceChangeBus,
            IProcessDefinitionGuard guard, IProcessEngine engine, IProcessTenantMapper tenantMapper,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, serviceChangeBus, guard, engine, tenantMapper,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<ProcessDefinitionService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, IServiceChangeBus serviceChangeBus,
            IProcessDefinitionGuard guard, IProcessEngine engine, IProcessTenantMapper tenantMapper, ILog auditLog,
            CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException("The request is not authenticated.");
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                throw new NotAuthenticatedException("The request is not authenticated.");
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ProcessDefinitionService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, guard, engine, tenantMapper);
        }

        [Description("Lists the BPMN processes and DMN decision tables in the catalogue with their newest version, its approval state and the version currently approved. Read-only.")]
        [ServiceOperation("ProcessDefinitionList", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessDefinitionDto>> ListAsync(CancellationToken token = default)
        {
            return RunAsync("List", readPermissions, async op =>
            {
                var definitions = await repositories.Definitions.ListAsync(token).ConfigureAwait(false);

                var versions = await repositories.Versions
                    .ListByDefinitionIdsAsync(definitions.Select(d => d.Id).ToList(), token).ConfigureAwait(false);

                var byDefinition = versions.ToLookup(v => v.ProcessDefinitionId);

                op.Rows(definitions.Count);

                return definitions
                    .Select(d => ProcessDefinitionMapper.ToDto(d, byDefinition[d.Id].ToList()))
                    .ToList();
            });
        }

        [Description("Lists every version of one process or decision table with who uploaded, submitted and decided it, its run-as user, required permissions, topics used and deployment state. Read-only.")]
        [ServiceOperation("ProcessDefinitionListVersions", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessDefinitionVersionDto>> ListVersionsAsync(
            int definitionId, CancellationToken token = default)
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

        public Task<ProcessDefinitionVersionDto> GetVersionAsync(int versionId, CancellationToken token = default)
        {
            return RunAsync("GetVersion", readPermissions, async op =>
            {
                var (definition, version) = await RequireVersionAsync(versionId, token).ConfigureAwait(false);

                op.Entity(version.Id);

                return ProcessDefinitionMapper.ToDto(definition, version, true);
            });
        }

        public Task<List<ProcessCaseFormDto>> ListCaseFormsAsync(CancellationToken token = default)
        {
            return RunAsync("ListCaseForms", readPermissions, async op =>
            {
                var rows = await (from f in dbContext.CaseWorkflowForm
                                  join w in dbContext.CaseWorkflow on f.CaseWorkflowId equals w.Id
                                  from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId)
                                      .DefaultIfEmpty()
                                  where (f.Deleted == 0 || f.Deleted == null) && f.Active == 1
                                                                              && (w.Deleted == 0 || w.Deleted == null)
                                                                              && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                                  orderby w.Name, f.Name, f.Id
                                  select new { f.Guid, f.Name, WorkflowName = w.Name, f.Html, f.Sql })
                    .Take(MaximumCaseForms).ToListAsync(token).ConfigureAwait(false);

                op.Rows(rows.Count);

                return rows.Select(r => new ProcessCaseFormDto
                {
                    FormGuid = r.Guid,
                    Name = r.Name ?? string.Empty,
                    WorkflowName = r.WorkflowName ?? string.Empty,
                    Fields = FieldNames(r.Html, r.Sql)
                }).ToList();
            });
        }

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
                    throw new ValidationException("Kind must be 1 for a BPMN process or 2 for a DMN decision table.");
                }

                var kind = (ProcessDefinitionKind)request.Kind;
                var bytes = Encoding.UTF8.GetBytes(request.Content ?? string.Empty);

                var result = guard.Inspect(new ProcessDefinitionSubmission(
                    tenantRegistryId, kind, request.Name ?? string.Empty, bytes));

                if (!result.IsAccepted || result.Definition is null)
                {
                    op.Outcome("refused_by_guard");

                    return new ProcessDefinitionUploadResultDto
                    {
                        Accepted = false,
                        Findings = result.Findings.Select(ToFindingDto).ToList()
                    };
                }

                var guarded = result.Definition;

                var definition = await repositories.Definitions
                    .GetByKeyAsync((byte)request.Kind, guarded.DefinitionKey, token).ConfigureAwait(false)
                                 ?? await repositories.Definitions.InsertAsync(new DefinitionRow
                                 {
                                     DefinitionKey = guarded.DefinitionKey,
                                     KindId = (byte)request.Kind,
                                     Name = guarded.Name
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
                    throw new ConflictException(
                        $"This document is identical to version {duplicate.VersionNumber}, which is already in " +
                        "the catalogue and has not been rejected or retired.");
                }

                var version = await repositories.Versions.InsertAsync(new ProcessDefinitionVersion
                {
                    ProcessDefinitionId = definition.Id,
                    VersionNumber = await repositories.Versions.NextVersionNumberAsync(definition.Id, token)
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
                    Findings = result.Findings.Select(ToFindingDto).ToList()
                };
            });
        }

        public Task<ProcessDefinitionVersionDto> SubmitAsync(
            int versionId, ProcessDefinitionSubmitRequestDto request, CancellationToken token = default)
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

                submitted.Warnings = guard.Inspect(new ProcessDefinitionSubmission(
                        tenantRegistryId, (ProcessDefinitionKind)definition.KindId, definition.Name,
                        Encoding.UTF8.GetBytes(version.Content))).Findings.Where(f => f.IsWarning)
                    .Select(ToFindingDto).ToList();

                return submitted;
            });
        }

        public Task<ProcessDefinitionVersionDto> RetractAsync(int versionId, CancellationToken token = default)
        {
            return RunAsync("Retract", authorPermissions, async op =>
            {
                var (definition, version) = await RequireVersionAsync(versionId, token).ConfigureAwait(false);

                RequireStatus(version, ProcessDefinitionVersionStatus.PendingApproval, "retracted");

                if (!string.Equals(version.SubmittedUser, userName, StringComparison.OrdinalIgnoreCase))
                {
                    throw new ForbiddenException("Only the user who submitted a version can retract it.",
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
                    throw new ConflictException(
                        "The document no longer passes the deployment guard (" +
                        string.Join(", ", inspected.Findings.Select(f => f.Code).Distinct()) +
                        "). Upload a corrected version.");
                }

                var uninstructed = inspected.Findings
                    .Where(f => f.IsWarning && f.Code == "UserTaskNeedsInstruction").ToList();

                var purposeless = inspected.Findings
                    .Where(f => f.IsWarning && f.Code == "ProcessNeedsPurpose").ToList();

                if (purposeless.Count > 0)
                {
                    throw new ValidationException(
                        "A process cannot go live without a purpose statement. " +
                        string.Join("; ", purposeless.Select(f => f.Message)) +
                        " Then upload the corrected document as a new version.");
                }

                if (uninstructed.Count > 0)
                {
                    throw new ValidationException(
                        "A process cannot go live while a person step does not say what to do. Add documentation to: " +
                        string.Join("; ", uninstructed.Select(f => f.Message)) +
                        " Then upload the corrected document as a new version.");
                }

                if (!string.Equals(inspected.Definition.ContentHash, version.ContentHash, StringComparison.Ordinal))
                {
                    throw new ConflictException(
                        "The stored document does not match the hash recorded at upload, so it cannot be " +
                        "approved.");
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
                version.EngineDefinitionId = deployed.Definitions.FirstOrDefault()?.DefinitionId;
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

                if (reason.Length == 0 || reason.Length > MaximumReasonCharacters)
                {
                    throw new ValidationException(
                        $"A rejection needs a reason of up to {MaximumReasonCharacters} characters.");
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

        public Task<ProcessDefinitionDto> RetireAsync(int definitionId, CancellationToken token = default)
        {
            return RunAsync("Retire", approvePermissions, async op =>
            {
                var definition = await RequireDefinitionAsync(definitionId, token).ConfigureAwait(false);

                if (definition.KindId != (byte)ProcessDefinitionKind.Bpmn)
                {
                    throw new ConflictException(
                        "A decision table cannot be suspended in the engine, so it cannot be retired. Approve a " +
                        "replacement version instead.");
                }

                var approved = await repositories.Versions.GetLatestApprovedAsync(definition.Id, token)
                    .ConfigureAwait(false);

                if (approved is null)
                {
                    throw new ConflictException("The definition has no approved version to retire.");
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
            DefinitionRow definition, string? runAsUser, IReadOnlyList<int> permissionIds,
            PermissionValidation? submitter, CancellationToken token)
        {
            if (permissionIds.Count > MaximumRequiredPermissions)
            {
                throw new ValidationException(
                    $"A definition can require at most {MaximumRequiredPermissions} permissions.");
            }

            if (permissionIds.Count > 0)
            {
                var known = await dbContext.PermissionSpecification
                    .Where(w => permissionIds.Contains(w.Id))
                    .Select(s => s.Id)
                    .ToListAsync(token).ConfigureAwait(false);

                var unknown = permissionIds.Except(known).ToList();

                if (unknown.Count > 0)
                {
                    throw new ValidationException(
                        $"These are not permission ids: {string.Join(", ", unknown)}.");
                }
            }

            if (definition.KindId != (byte)ProcessDefinitionKind.Bpmn)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(runAsUser))
            {
                throw new ValidationException(
                    "A process must name the Jube user its service tasks run as.");
            }

            var runAsTenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, runAsUser.Trim(), token)
                .ConfigureAwait(false);

            var runAs = await PermissionValidation.CreateAsync(dbContext, runAsUser.Trim(), log, token)
                .ConfigureAwait(false);

            if (runAsTenant != tenantRegistryId || !runAs.ActiveUser)
            {
                throw new ValidationException(
                    "The run-as user must be an active user in the same tenant as the definition.");
            }

            if (submitter is not null
                && (!submitter.ActiveUser || !runAs.Permissions.All(submitter.Holds)))
            {
                throw new ForbiddenException(
                    "The run-as user holds permissions that the person submitting the process does not hold, so it cannot run as that user.",
                    authorPermissions);
            }
        }

        private async Task<PermissionValidation?> SubmitterAsync(ProcessDefinitionVersion version, CancellationToken token)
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
                throw new ForbiddenException(
                    "The run-as user holds permissions that the person submitting the process does not hold, so it cannot run as that user.",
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
                || await repositories.Versions.GetLatestApprovedAsync(referenced.Id, token).ConfigureAwait(false)
                is null)
            {
                throw new ConflictException(
                    $"It refers to the {(kind == ProcessDefinitionKind.Bpmn ? "process" : "decision")} '{key}', " +
                    "which has no approved version in this tenant's catalogue. Approve that first.");
            }
        }

        private void RequireDifferentPerson(ProcessDefinitionVersion version)
        {
            if (string.Equals(version.CreatedUser, userName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(version.SubmittedUser, userName, StringComparison.OrdinalIgnoreCase))
            {
                throw new ConflictException(
                    "A version cannot be approved or rejected by the person who uploaded or submitted it.");
            }
        }

        private static void RequireStatus(
            ProcessDefinitionVersion version, ProcessDefinitionVersionStatus expected, string action)
        {
            if (version.StatusId != (byte)expected)
            {
                throw new ConflictException(
                    $"Only a version that is {expected.ToString().ToLowerInvariant()} can be {action}; this one " +
                    $"is {((ProcessDefinitionVersionStatus)version.StatusId).ToString().ToLowerInvariant()}.");
            }
        }

        private async Task<DefinitionRow> RequireDefinitionAsync(int definitionId, CancellationToken token)
        {
            return await repositories.Definitions.GetByIdAsync(definitionId, token).ConfigureAwait(false)
                   ?? throw new NotFoundException("The definition does not exist.");
        }

        private async Task<(DefinitionRow Definition, ProcessDefinitionVersion Version)> RequireVersionAsync(
            int versionId, CancellationToken token)
        {
            var version = await repositories.Versions.GetByIdAsync(versionId, token).ConfigureAwait(false)
                          ?? throw new NotFoundException("The version does not exist.");

            var definition = await repositories.Definitions.GetByIdAsync(version.ProcessDefinitionId, token)
                .ConfigureAwait(false) ?? throw new NotFoundException("The version does not exist.");

            return (definition, version);
        }

        private static ProcessGuardFindingDto ToFindingDto(GuardFinding finding)
        {
            return new ProcessGuardFindingDto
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
                return DatasourceTemplate.CompileForm(html,
                        string.IsNullOrWhiteSpace(sql) ? TemplateDialect.Form : TemplateDialect.FormSql)
                    .Fields.Select(f => f.Name).Distinct(StringComparer.Ordinal).ToList();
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
                if (!permissionValidation.ActiveUser || !permissionValidation.Validate(required))
                {
                    throw new ForbiddenException("The permission needed for this is not held.", required);
                }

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
            catch (ValidationException)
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

        private sealed record DefinitionRepositoryBundle(
            ProcessDefinitionRepository Definitions, ProcessDefinitionVersionRepository Versions);
    }
}
