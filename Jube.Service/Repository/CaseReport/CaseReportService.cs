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

using Jube.Service.Agent.Models;
using System.ComponentModel;
using FluentValidation.Results;
using Jube.Resources;
using Microsoft.Extensions.Localization;
using Jube.Service.Exceptions.Repository.CaseReport;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.CaseReport;
using Jube.Service.RegulatoryReport;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using Jube.Data.Query.AppendCaseReportVersionQuery;
using Jube.Data.Query.GetUserNamesByTenantRegistryIdAndPermissionSpecificationIdQuery;
using UserNotificationPoco = Jube.Data.Poco.UserNotification;

namespace Jube.Service.Repository.CaseReport
{
    public sealed class CaseReportService
    {
        public const int FilePermission = 75;
        public const int ApprovePermission = 76;
        public const int ViewPermission = 77;
        public const int MaximumNote = 1000;
        public const int MaximumReference = 200;
        public const int MaximumMessage = 2000;
        public const int MaximumFieldPath = 500;
        public const int MaximumReportCode = 50;
        public const string HoldReason = "Regulatory report filed";

        private static readonly int[] viewPermissions = [FilePermission, ApprovePermission, ViewPermission];
        private static readonly int[] filePermissions = [FilePermission];
        private static readonly int[] approvePermissions = [ApprovePermission];
        private static readonly int[] downloadPermissions = [FilePermission, ApprovePermission];

        private readonly DbContext dbContext;
        private readonly string userName;
        private readonly int tenantRegistryId;
        private readonly PermissionValidation permissionValidation;
        private readonly ILog log;
        private readonly ILog auditLog;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;

        private CaseReportService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.strings = strings;
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
        }

        public static IReadOnlyList<int> RequiredPermissions => viewPermissions;

        public static IReadOnlyList<int> FilePermissions => filePermissions;

        public static IReadOnlyList<int> ApprovePermissions => approvePermissions;

        public static IReadOnlyList<int> DownloadPermissions => downloadPermissions;

        public static Task<CaseReportService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<CaseReportService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(CaseReportResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("CaseReport.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseReportResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"CaseReport.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseReportResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new CaseReportService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation, log,
                auditLog, serviceChangeBus, strings);
        }

        public static async Task<bool> HoldsAnyAsync(DbContext dbContext, string userName, ILog log,
            CancellationToken token = default)
        {
            var validation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return validation.Validate(viewPermissions);
        }

        private void EnsurePermitted(string op, int[] required)
        {
            if (permissionValidation.Validate(required))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", required)}]");
            }

            throw new ForbiddenException(strings[CaseReportResources.PermissionDenied], required);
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

        private async Task EnsureVisibleAsync(int caseId, CancellationToken token)
        {
            var visible = await new CaseRepository(dbContext, userName)
                .GetVisibleIdsActiveOnlyAsync([caseId], token).ConfigureAwait(false);

            if (visible.Count == 0)
            {
                throw new NotFoundException(strings[CaseReportResources.CaseNotFound]);
            }
        }

        private async Task<Data.Poco.CaseReport> RequireAsync(Guid guid, CancellationToken token)
        {
            var report = await new CaseReportRepository(dbContext, tenantRegistryId).GetByGuidAsync(guid, token)
                .ConfigureAwait(false);

            if (report is null)
            {
                throw new NotFoundException(strings[CaseReportResources.ReportNotFound]);
            }

            await EnsureVisibleAsync(report.CaseId, token).ConfigureAwait(false);

            return report;
        }

        [Description("Lists the regulatory reports (such as a suspicious activity report) started on a case, " +
                     "each with its state, profile, version and FIU reference once submitted. Returns an empty " +
                     "list when none was started.")]
        [ServiceOperation("CaseReportListByCaseId", OperationKind.Read, Idempotent = true)]
        public async Task<List<CaseReportDto>> ListAsync(
            [Description("Numeric identifier of the case.")]
            int caseId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseReport", "List", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("CaseReport.List", viewPermissions);

                await EnsureVisibleAsync(caseId, token).ConfigureAwait(false);

                var reports = await new CaseReportRepository(dbContext, tenantRegistryId)
                    .GetByCaseIdOrderByIdDescAsync(caseId, token)
                    .ConfigureAwait(false);

                var list = new List<CaseReportDto>();

                foreach (var report in reports)
                {
                    list.Add(await ToDtoAsync(report, token).ConfigureAwait(false));
                }

                return list;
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
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseReport.List: unexpected failure caseId={caseId} user={userName}", ex);
                throw;
            }
        }

        [Description("Lists the regulatory reports waiting for an approver's decision across the caller's " +
                     "cases. Approval itself is a human act and no tool performs it.")]
        [ServiceOperation("CaseReportListAwaitingApproval", OperationKind.Read, Idempotent = true)]
        public async Task<List<CaseReportDto>> ListAwaitingApprovalAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseReport", "ListAwaitingApproval", userName, tenantRegistryId,
                auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("CaseReport.ListAwaitingApproval", approvePermissions);

                var reports = await new CaseReportRepository(dbContext, tenantRegistryId)
                    .GetPendingApprovalOrderByIdAsync(200,
                        token).ConfigureAwait(false);

                var visible = (await new CaseRepository(dbContext, userName)
                    .GetVisibleIdsActiveOnlyAsync([.. reports.Select(r => r.CaseId).Distinct()], token)
                    .ConfigureAwait(false)).ToHashSet();

                var list = new List<CaseReportDto>();

                foreach (var report in reports.Where(r => visible.Contains(r.CaseId)))
                {
                    list.Add(await ToDtoAsync(report, token).ConfigureAwait(false));
                }

                return list;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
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
                log.Error($"CaseReport.ListAwaitingApproval: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Returns one regulatory report with its state, the fields entered, the validation issues " +
                     "found and its history of versions, approvals and FIU feedback.")]
        [ServiceOperation("CaseReportGet", OperationKind.Read, Idempotent = true)]
        public async Task<CaseReportDto> GetAsync(
            [Description("Guid of the report, from CaseReportListByCaseId.")]
            Guid guid,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseReport", "Get", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("CaseReport.Get", viewPermissions);

                return await ToDtoAsync(await RequireAsync(guid, token).ConfigureAwait(false), token)
                    .ConfigureAwait(false);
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
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseReport.Get: unexpected failure guid={guid} user={userName}", ex);
                throw;
            }
        }

        [Description("Starts a new regulatory report on a case from an imported report profile, in the Draft " +
                     "state. List the profiles with CaseReportProfileList first; fill the fields with " +
                     "CaseReportSave. Calling it again starts another report.")]
        [ServiceOperation("CaseReportStart", OperationKind.Write)]
        public async Task<CaseReportDto> StartAsync(
            [Description(
                "The start request: the numeric case id, the profile name and the FIU report type code (at most 50 characters).")]
            CaseReportStartDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseReport", "Start", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("CaseReport.Start", filePermissions);

                if (model.CaseId <= 0)
                {
                    throw Invalid("CaseReport.Start", nameof(CaseReportStartDto.CaseId),
                        CaseReportResources.CaseIdRequired, "CaseIdGreaterThan");
                }

                if (string.IsNullOrWhiteSpace(model.ProfileName))
                {
                    throw Invalid("CaseReport.Start", nameof(CaseReportStartDto.ProfileName),
                        CaseReportResources.ProfileNameRequired, "ProfileNameNotEmpty");
                }

                if (string.IsNullOrWhiteSpace(model.ReportCode))
                {
                    throw Invalid("CaseReport.Start", nameof(CaseReportStartDto.ReportCode),
                        CaseReportResources.ReportCodeRequired, "ReportCodeNotEmpty");
                }

                if (model.ReportCode.Length > MaximumReportCode)
                {
                    throw Invalid("CaseReport.Start", nameof(CaseReportStartDto.ReportCode),
                        CaseReportResources.ReportCodeMaxLength, "ReportCodeMaximumLength", MaximumReportCode);
                }

                await EnsureVisibleAsync(model.CaseId, token).ConfigureAwait(false);

                var profile = await new CaseReportProfileRepository(dbContext, tenantRegistryId)
                    .GetLastByNameAsync(model.ProfileName.Trim(), token).ConfigureAwait(false);

                if (profile is null)
                {
                    throw new NotFoundException(strings[CaseReportResources.ProfileNotFound]);
                }

                var theCase = await new CaseRepository(dbContext, tenantRegistryId)
                                  .GetByIdAsync(model.CaseId, token).ConfigureAwait(false)
                              ?? throw new NotFoundException(strings[CaseReportResources.CaseNotFound]);

                var report = new Data.Poco.CaseReport
                {
                    Guid = Guid.NewGuid(),
                    TenantRegistryId = tenantRegistryId,
                    CaseId = model.CaseId,
                    CaseKey = theCase.CaseKey,
                    CaseKeyValue = theCase.CaseKeyValue,
                    ProfileName = profile.Name,
                    ProfileVersion = profile.Version,
                    ReportCode = model.ReportCode.Trim(),
                    StateId = (short)CaseReportState.Draft,
                    CurrentVersion = 1,
                    CreatedUser = userName
                };

                await new CaseReportRepository(dbContext, tenantRegistryId).InsertAsync(report, token)
                    .ConfigureAwait(false);

                await new CaseReportVersionRepository(dbContext).InsertAsync(new CaseReportVersion
                {
                    CaseReportId = report.Id, Version = 1, DataJson = new JsonObject { ["fields"] = new JsonObject() }
                        .ToJsonString(),
                    CreatedUser = userName
                }, token).ConfigureAwait(false);

                op.Entity(model.CaseId);
                op.Subject(model.CaseId);
                op.Created();

                return await ToDtoAsync(report, token).ConfigureAwait(false);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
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
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseReport.Start: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Saves the fields an analyst entered for the current version of a Draft report, replacing " +
                     "the fields saved before. Nothing is checked against the profile until CaseReportBuildXml " +
                     "runs.")]
        [ServiceOperation("CaseReportSave", OperationKind.Write)]
        public async Task<CaseReportDto> SaveAsync(
            [Description(
                "The fields: the guid of the report and a JSON object of the field values, at most 200000 characters.")]
            CaseReportSaveDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseReport", "Save", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("CaseReport.Save", filePermissions);

                if (!CaseReportDataAssembler.TryParseFields(model.FieldsJson, out var fields))
                {
                    throw Invalid("CaseReport.Save", nameof(CaseReportSaveDto.FieldsJson),
                        CaseReportResources.FieldsJsonInvalid, "FieldsJsonInvalid",
                        CaseReportDataAssembler.MaximumFieldsCharacters);
                }

                var report = await RequireAsync(model.Guid, token).ConfigureAwait(false);
                var versions = new CaseReportVersionRepository(dbContext);
                var current = await versions.GetByCaseReportIdVersionAsync(report.Id, report.CurrentVersion, token)
                    .ConfigureAwait(false);
                var data = new JsonObject { ["fields"] = fields }.ToJsonString();

                switch (report.StateId)
                {
                    case (short)CaseReportState.Draft when current.Xml is null
                                                           && string.Equals(current.CreatedUser, userName,
                                                               StringComparison.OrdinalIgnoreCase):
                        if (await versions.UpdateDataAsync(current.Id, data, token).ConfigureAwait(false) == 0)
                        {
                            throw new ConflictException(strings[CaseReportResources.ReportChangedByAnotherUser]);
                        }

                        break;
                    case (short)CaseReportState.Draft or (short)CaseReportState.Validated:
                        if (!await new AppendCaseReportVersionQuery(dbContext, tenantRegistryId, userName)
                                .ExecuteAsync(report, data, token).ConfigureAwait(false))
                        {
                            throw new ConflictException(strings[CaseReportResources.ReportChangedByAnotherUser]);
                        }

                        break;
                    default:
                        throw new ConflictException(strings[CaseReportResources.ReportNotEditable]);
                }

                op.Entity(report.CaseId);
                op.Subject(report.CaseId);
                op.Updated();

                return await ToDtoAsync(await RequireAsync(model.Guid, token).ConfigureAwait(false), token)
                    .ConfigureAwait(false);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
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
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseReport.Save: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Checks a Draft report against its profile's schemas and builds the FIU XML from the " +
                     "case, the narrative and the fields saved. Records the issues found on the version and, " +
                     "when there are none, moves the report to Validated. Only the user who saved the version " +
                     "may run it, and a version is built once. Unlike the Validate tools of the configuration " +
                     "areas it records its outcome.")]
        [ServiceOperation("CaseReportBuildXml", OperationKind.Write)]
        public async Task<CaseReportDto> ValidateAsync(
            [Description("Guid of the report, which must be in the Draft state.")]
            Guid guid,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseReport", "Validate", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("CaseReport.Validate", filePermissions);

                var report = await RequireAsync(guid, token).ConfigureAwait(false);

                if (report.StateId != (short)CaseReportState.Draft)
                {
                    throw new ConflictException(strings[CaseReportResources.ReportNotDraft]);
                }

                var versions = new CaseReportVersionRepository(dbContext);
                var current = await versions.GetByCaseReportIdVersionAsync(report.Id, report.CurrentVersion, token)
                    .ConfigureAwait(false);

                if (current.Xml is not null)
                {
                    throw new ConflictException(strings[CaseReportResources.VersionAlreadyValidated]);
                }

                if (!string.Equals(current.CreatedUser, userName, StringComparison.OrdinalIgnoreCase))
                {
                    throw new ConflictException(strings[CaseReportResources.ValidateByAnotherUser]);
                }

                var profileRow = await new CaseReportProfileRepository(dbContext, tenantRegistryId)
                    .GetByNameVersionAsync(report.ProfileName, report.ProfileVersion, token)
                    .ConfigureAwait(false);

                var profile = ToProfile(profileRow);
                var theCase = await new CaseRepository(dbContext, tenantRegistryId)
                                  .GetByIdAsync(report.CaseId, token).ConfigureAwait(false)
                              ?? throw new NotFoundException(strings[CaseReportResources.CaseNotFound]);

                var workflow = (await new CaseWorkflowRepository(dbContext, tenantRegistryId)
                    .GetByGuidAsync(theCase.CaseWorkflowGuid, token).ConfigureAwait(false))?.Name;

                var narrative = (await new CaseNoteRepository(dbContext, userName)
                    .GetNarrativeForReportByCaseIdAsync(report.CaseId, token).ConfigureAwait(false))?.Note;

                var fields = FieldsOf(current.DataJson);
                var data = CaseReportDataAssembler.Assemble(report, theCase, workflow, narrative, fields, userName,
                    DateTime.UtcNow);

                var result = ReportBuilder.Build(profile, data);
                var issuesJson = JsonSerializer.Serialize(result.Issues.Select(CaseReportMapper.ToDto));
                await versions.RecordValidationAsync(current.Id, data.ToJsonString(), issuesJson,
                    result.Succeeded ? result.Xml : null, result.Sha256,
                    token).ConfigureAwait(false);

                if (result.Succeeded && await new CaseReportRepository(dbContext, tenantRegistryId).MoveAsync(report.Id,
                            (short)CaseReportState.Draft, (short)CaseReportState.Validated, userName, token)
                        .ConfigureAwait(false) == 0)
                {
                    throw new ConflictException(strings[CaseReportResources.ReportChangedByAnotherUser]);
                }

                op.Entity(report.CaseId);
                op.Subject(report.CaseId);
                op.Updated();

                return await ToDtoAsync(await RequireAsync(guid, token).ConfigureAwait(false), token)
                    .ConfigureAwait(false);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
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
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseReport.Validate: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Sends a Validated report for approval, moving it to Pending approval. The approver " +
                     "decides it by hand; no tool approves or rejects a report.")]
        [ServiceOperation("CaseReportRequestApproval", OperationKind.Write)]
        public Task<CaseReportDto> RequestApprovalAsync(
            [Description("Guid of the report, which must be Validated.")]
            Guid guid,
            CancellationToken token = default)
        {
            return StepAsync("RequestApproval", guid, filePermissions, async report =>
            {
                var latest = await new CaseReportVersionRepository(dbContext)
                    .GetByCaseReportIdVersionAsync(report.Id, report.CurrentVersion, token).ConfigureAwait(false);

                if (!string.Equals(latest.CreatedUser, userName, StringComparison.OrdinalIgnoreCase))
                {
                    throw new ConflictException(strings[CaseReportResources.RequestApprovalByAnotherUser]);
                }

                await MoveOrConflictAsync(report, CaseReportState.Validated, CaseReportState.PendingApproval, token)
                    .ConfigureAwait(false);

                await NotifyAsync(approvePermissions[0], report, NotificationKind.CaseReportAwaitingApproval,
                    $"case-report-approval:{report.Guid:N}:{report.CurrentVersion}", null, token).ConfigureAwait(false);
            }, token);
        }

        public Task<CaseReportDto> ApproveAsync(CaseReportDecisionDto? model, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(model);

            return StepAsync("Approve", model.Guid, approvePermissions, report =>
                DecideAsync(report, CaseReportDecision.Approved, CaseReportState.Approved, model.Note, token), token);
        }

        public Task<CaseReportDto> RejectAsync(CaseReportDecisionDto? model, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(model);

            if (string.IsNullOrWhiteSpace(model.Note))
            {
                throw Invalid("CaseReport.Reject", nameof(CaseReportDecisionDto.Note), CaseReportResources.NoteRequired,
                    "NoteNotEmpty");
            }

            return StepAsync("Reject", model.Guid, approvePermissions, report =>
                DecideAsync(report, CaseReportDecision.Rejected, CaseReportState.Draft, model.Note, token), token);
        }

        [Description("Withdraws a report that has not been submitted, so that it is not filed. The report " +
                     "stays on the case marked Withdrawn.")]
        [ServiceOperation("CaseReportWithdraw", OperationKind.Write)]
        public Task<CaseReportDto> WithdrawAsync(
            [Description("Guid of the report.")] Guid guid,
            CancellationToken token = default)
        {
            return StepAsync("Withdraw", guid, viewPermissions, async report =>
            {
                var allowed = string.Equals(report.CreatedUser, userName, StringComparison.OrdinalIgnoreCase)
                              || permissionValidation.Validate(approvePermissions);

                if (!allowed || report.StateId > (short)CaseReportState.PendingApproval)
                {
                    throw new ConflictException(strings[CaseReportResources.ReportNotWithdrawable]);
                }

                await MoveOrConflictAsync(report, (CaseReportState)report.StateId, CaseReportState.Withdrawn, token)
                    .ConfigureAwait(false);
            }, token);
        }

        [Description("Starts the next version of a report the FIU rejected, copying the fields of the version " +
                     "rejected into a new Draft so they can be corrected and sent again.")]
        [ServiceOperation("CaseReportNewVersion", OperationKind.Write)]
        public Task<CaseReportDto> NewVersionAsync(
            [Description("Guid of the report, which must be in the Rejected by the FIU state.")]
            Guid guid,
            CancellationToken token = default)
        {
            return StepAsync("NewVersion", guid, filePermissions, async report =>
            {
                if (report.StateId != (short)CaseReportState.Rejected)
                {
                    throw new ConflictException(strings[CaseReportResources.ReportNotRejectedByFiu]);
                }

                var current = await new CaseReportVersionRepository(dbContext)
                    .GetByCaseReportIdVersionAsync(report.Id, report.CurrentVersion, token).ConfigureAwait(false);

                if (!await new AppendCaseReportVersionQuery(dbContext, tenantRegistryId, userName)
                        .ExecuteAsync(report, new JsonObject { ["fields"] = FieldsOf(current.DataJson) }.ToJsonString(),
                            token).ConfigureAwait(false))
                {
                    throw new ConflictException(strings[CaseReportResources.ReportChangedByAnotherUser]);
                }
            }, token);
        }

        [Description("Records that an approved report was filed with the FIU, with the reference the FIU gave, " +
                     "and places the case under legal hold. It does not file anything itself; the filing is " +
                     "done outside the platform.")]
        [ServiceOperation("CaseReportRecordSubmission", OperationKind.Write)]
        public Task<CaseReportDto> RecordSubmissionAsync(
            [Description(
                "The submission: the guid of the approved report and the FIU reference, at most 200 characters.")]
            CaseReportSubmissionDto? model,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(model);

            if (string.IsNullOrWhiteSpace(model.FiuReference))
            {
                throw Invalid("CaseReport.RecordSubmission", nameof(CaseReportSubmissionDto.FiuReference),
                    CaseReportResources.FiuReferenceRequired, "FiuReferenceNotEmpty");
            }

            if (model.FiuReference.Length > MaximumReference)
            {
                throw Invalid("CaseReport.RecordSubmission", nameof(CaseReportSubmissionDto.FiuReference),
                    CaseReportResources.FiuReferenceMaxLength, "FiuReferenceMaximumLength", MaximumReference);
            }

            return StepAsync("RecordSubmission", model.Guid, filePermissions, async report =>
            {
                if (await new CaseReportRepository(dbContext, tenantRegistryId).SubmitAsync(report.Id,
                        model.FiuReference.Trim(),
                        userName, token).ConfigureAwait(false) == 0)
                {
                    throw new ConflictException(strings[CaseReportResources.ReportNotApproved]);
                }

                await new CaseRepository(dbContext, userName).UpdateLegalHoldAsync(report.CaseId, HoldReason, token)
                    .ConfigureAwait(false);
            }, token);
        }

        [Description("Records what the FIU said about a submitted report: acknowledged, rejected or asking for " +
                     "information, with the message and the field it pointed at. Each call adds one entry to " +
                     "the report's feedback.")]
        [ServiceOperation("CaseReportRecordFeedback", OperationKind.Write)]
        public Task<CaseReportDto> RecordFeedbackAsync(
            [Description(
                "The feedback: the guid of the report, the kind (1 Acknowledged, 2 Rejected, 3 Information requested), the FIU message (at most 2000 characters), the field path it pointed at (at most 500) and when it was received in UTC (now when empty).")]
            CaseReportFeedbackRequestDto? model,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(model);

            if (!Enum.IsDefined((CaseReportFeedbackKind)model.KindId))
            {
                throw Invalid("CaseReport.RecordFeedback", nameof(CaseReportFeedbackRequestDto.KindId),
                    CaseReportResources.KindIdInvalid, "KindIdInvalid");
            }

            if (model.Message is { Length: > MaximumMessage })
            {
                throw Invalid("CaseReport.RecordFeedback", nameof(CaseReportFeedbackRequestDto.Message),
                    CaseReportResources.MessageMaxLength, "MessageMaximumLength", MaximumMessage);
            }

            if (model.FieldPath is { Length: > MaximumFieldPath })
            {
                throw Invalid("CaseReport.RecordFeedback", nameof(CaseReportFeedbackRequestDto.FieldPath),
                    CaseReportResources.FieldPathMaxLength, "FieldPathMaximumLength", MaximumFieldPath);
            }

            return StepAsync("RecordFeedback", model.Guid, filePermissions, async report =>
            {
                if (report.StateId is not ((short)CaseReportState.Submitted or (short)CaseReportState.Acknowledged))
                {
                    throw new ConflictException(strings[CaseReportResources.ReportNotSubmitted]);
                }

                var feedbackCount = (await new CaseReportFeedbackRepository(dbContext)
                    .GetByCaseReportIdOrderByIdDescAsync(report.Id, token).ConfigureAwait(false)).Count;

                await new CaseReportFeedbackRepository(dbContext).InsertAsync(new CaseReportFeedback
                {
                    CaseReportId = report.Id,
                    ReportVersion = report.CurrentVersion,
                    KindId = (short)model.KindId,
                    Message = string.IsNullOrWhiteSpace(model.Message) ? null : model.Message.Trim(),
                    FieldPath = string.IsNullOrWhiteSpace(model.FieldPath) ? null : model.FieldPath.Trim(),
                    ReceivedDate = BoundedReceived(model.ReceivedDate),
                    RecordedUser = userName
                }, token).ConfigureAwait(false);

                var kind = (CaseReportFeedbackKind)model.KindId;

                switch (kind)
                {
                    case CaseReportFeedbackKind.Acknowledged:
                        await MoveOrConflictAsync(report, (CaseReportState)report.StateId,
                            CaseReportState.Acknowledged, token).ConfigureAwait(false);

                        break;
                    case CaseReportFeedbackKind.Rejected:
                        await MoveOrConflictAsync(report, (CaseReportState)report.StateId, CaseReportState.Rejected,
                            token).ConfigureAwait(false);

                        break;
                    case CaseReportFeedbackKind.InformationRequested:
                    default:
                        break;
                }

                await NotifyUserAsync(report.CreatedUser, report, NotificationKind.CaseReportFeedback,
                    $"case-report-feedback:{report.Guid:N}:{report.CurrentVersion}:{model.KindId}:{feedbackCount}",
                    (int)kind, token).ConfigureAwait(false);
            }, token);
        }

        private DateTime BoundedReceived(DateTime? received)
        {
            var now = DateTime.UtcNow;

            if (received is null)
            {
                return now;
            }

            var value = received.Value.ToUniversalTime();

            if (value < now.AddYears(-10) || value > now.AddDays(1))
            {
                throw Invalid("CaseReport.RecordFeedback", nameof(CaseReportFeedbackRequestDto.ReceivedDate),
                    CaseReportResources.ReceivedDateOutOfRange, "ReceivedDateOutOfRange");
            }

            return value;
        }

        public async Task<(byte[] Bytes, string Name, string Sha256)> DownloadAsync(Guid guid,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseReport", "Download", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("CaseReport.Download", downloadPermissions);

                var report = await RequireAsync(guid, token).ConfigureAwait(false);

                if (report.StateId is < (short)CaseReportState.Approved or (short)CaseReportState.Withdrawn)
                {
                    throw new ConflictException(strings[CaseReportResources.ReportNotDownloadable]);
                }

                var version = await new CaseReportVersionRepository(dbContext)
                    .GetByCaseReportIdVersionAsync(report.Id, report.CurrentVersion, token).ConfigureAwait(false);

                if (version.Xml is null)
                {
                    throw new NotFoundException(strings[CaseReportResources.ReportFileNotFound]);
                }

                var bytes = Encoding.UTF8.GetBytes(version.Xml);
                var actual = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

                if (!string.Equals(actual, version.PayloadSha256, StringComparison.Ordinal))
                {
                    log.Error(
                        $"CaseReport.Download: the stored report {report.Guid} does not match its recorded hash.");

                    throw new InvalidOperationException(strings[CaseReportResources.ReportIntegrityCheckFailed]);
                }

                op.Entity(report.CaseId);

                return (bytes, $"report-{report.Guid:N}-v{report.CurrentVersion}.xml", actual);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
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
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseReport.Download: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private async Task<CaseReportDto> StepAsync(string operation, Guid guid, int[] required,
            Func<Data.Poco.CaseReport, Task> action, CancellationToken token)
        {
            using var op = OperationScope.Start("CaseReport", operation, userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted($"CaseReport.{operation}", required);

                var report = await RequireAsync(guid, token).ConfigureAwait(false);
                await action(report).ConfigureAwait(false);

                op.Entity(report.CaseId);
                op.Subject(report.CaseId);
                op.Updated();

                return await ToDtoAsync(await RequireAsync(guid, token).ConfigureAwait(false), token)
                    .ConfigureAwait(false);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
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
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseReport.{operation}: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private async Task MoveOrConflictAsync(Data.Poco.CaseReport report, CaseReportState from, CaseReportState to,
            CancellationToken token)
        {
            if (report.StateId != (short)from
                || await new CaseReportRepository(dbContext, tenantRegistryId)
                    .MoveAsync(report.Id, (short)from, (short)to, userName, token)
                    .ConfigureAwait(false) == 0)
            {
                throw new ConflictException(strings[CaseReportResources.ReportStateInvalid]);
            }
        }

        private async Task DecideAsync(Data.Poco.CaseReport report, CaseReportDecision decision, CaseReportState to,
            string? noteText, CancellationToken token)
        {
            var note = string.IsNullOrWhiteSpace(noteText) ? null : noteText.Trim();

            if (note is { Length: > MaximumNote })
            {
                throw Invalid("CaseReport.Decide", nameof(CaseReportDecisionDto.Note),
                    CaseReportResources.NoteMaxLength,
                    "NoteMaximumLength", MaximumNote);
            }

            var version = await new CaseReportVersionRepository(dbContext)
                .GetByCaseReportIdVersionAsync(report.Id, report.CurrentVersion, token).ConfigureAwait(false);

            if (string.Equals(report.CreatedUser, userName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(version.CreatedUser, userName, StringComparison.OrdinalIgnoreCase))
            {
                throw new ConflictException(strings[CaseReportResources.DecideOwnReport]);
            }

            await MoveOrConflictAsync(report, CaseReportState.PendingApproval, to, token).ConfigureAwait(false);

            await new CaseReportApprovalRepository(dbContext).InsertAsync(new CaseReportApproval
            {
                CaseReportId = report.Id, ReportVersion = report.CurrentVersion, DecisionId = (short)decision,
                Note = note, CreatedUser = userName
            }, token).ConfigureAwait(false);

            await NotifyUserAsync(version.CreatedUser, report, NotificationKind.CaseReportDecided,
                $"case-report-decided:{report.Guid:N}:{report.CurrentVersion}:{(int)decision}", (int)decision,
                token).ConfigureAwait(false);
        }

        private async Task NotifyAsync(int permission, Data.Poco.CaseReport report, NotificationKind kind,
            string dedupe, int? detailId, CancellationToken token)
        {
            foreach (var user in (await new GetUserNamesByTenantRegistryIdAndPermissionSpecificationIdQuery(dbContext)
                         .ExecuteAsync(tenantRegistryId, permission, token).ConfigureAwait(false))
                     .Where(name => !string.Equals(name, userName, StringComparison.OrdinalIgnoreCase)))
            {
                await NotifyUserAsync(user, report, kind, dedupe, detailId, token).ConfigureAwait(false);
            }
        }

        private Task<bool> NotifyUserAsync(string recipient, Data.Poco.CaseReport report, NotificationKind kind,
            string dedupe, int? detailId, CancellationToken token)
        {
            return new UserNotificationRepository(dbContext).InsertIfNewAsync(new UserNotificationPoco
            {
                Guid = Guid.NewGuid(),
                TenantRegistryId = tenantRegistryId,
                RecipientUser = recipient,
                KindId = (short)kind,
                PriorityId = (short)NotificationPriority.Normal,
                CaseId = report.CaseId,
                ArgumentsJson = JsonSerializer.Serialize(new { caseId = report.CaseId, detailId }),
                DedupeKey = $"{dedupe}:{recipient}",
                CreatedDate = DateTime.UtcNow
            }, token);
        }

        private async Task<CaseReportDto> ToDtoAsync(Data.Poco.CaseReport report, CancellationToken token)
        {
            var versions = await new CaseReportVersionRepository(dbContext)
                .GetByCaseReportIdOrderByVersionDescAsync(report.Id, token)
                .ConfigureAwait(false);

            var current = versions.FirstOrDefault(v => v.Version == report.CurrentVersion);

            var approvals = await new CaseReportApprovalRepository(dbContext)
                .GetByCaseReportIdOrderByIdDescAsync(report.Id, token)
                .ConfigureAwait(false);

            var feedback = await new CaseReportFeedbackRepository(dbContext)
                .GetByCaseReportIdOrderByIdDescAsync(report.Id, token)
                .ConfigureAwait(false);

            var issues = new List<CaseReportIssueDto>();

            if (string.IsNullOrEmpty(current?.IssuesJson))
            {
                return Map();
            }

            try
            {
                issues = JsonSerializer.Deserialize<List<CaseReportIssueDto>>(current.IssuesJson) ?? [];
            }
            catch (JsonException ex)
            {
                log.Error(
                    $"CaseReport.Get: stored issues of report id={report.Id} version={report.CurrentVersion} " +
                    $"could not be read user={userName}", ex);
            }

            return Map();

            CaseReportDto Map()
            {
                return CaseReportMapper.ToDto(report, versions, approvals, feedback,
                    FieldsOf(current?.DataJson).ToJsonString(), issues);
            }
        }

        private static JsonObject FieldsOf(string? dataJson)
        {
            if (string.IsNullOrWhiteSpace(dataJson))
            {
                return [];
            }

            return (JsonNode.Parse(dataJson) as JsonObject)?["fields"] as JsonObject is { } fields
                ? (JsonObject)fields.DeepClone()
                : [];
        }

        public static ReportProfile ToProfile(CaseReportProfile row)
        {
            var schemas = JsonSerializer.Deserialize<Dictionary<string, string>>(row.SchemaDocumentsJson) ?? [];

            var lists = (JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(
                row.CodeListsJson) ?? []).ToDictionary(k => k.Key, IReadOnlyDictionary<string, string> (v) => v.Value);

            return new ReportProfile(row.Name, row.TemplateXml, schemas, lists, row.Description);
        }
    }
}