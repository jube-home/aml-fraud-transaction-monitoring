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
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetErasureSubjectBlockersQuery;
using Jube.Data.Query.GetSubjectArchiveExportQuery;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.Erasure;
using Jube.Service.Exceptions.Repository.Erasure;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;

namespace Jube.Service.Repository.Erasure
{
    public sealed class ErasureService
    {
        public const int RequestPermission = 78;
        public const int ApprovePermission = 79;
        public const int MaximumReason = 1000;
        public const int MaximumKeyName = 200;
        public const int MaximumKeyValue = 500;
        public const int ExportLimit = 10000;
        public const int ExportByteBudget = 64 * 1024 * 1024;

        private static readonly int[] requestPermissions = [RequestPermission];
        private static readonly int[] approvePermissions = [ApprovePermission];
        private static readonly int[] viewPermissions = [RequestPermission, ApprovePermission];

        private readonly DbContext dbContext;
        private readonly string userName;
        private readonly int tenantRegistryId;
        private readonly int retentionMinimumDays;
        private readonly PermissionValidation permissionValidation;
        private readonly ILog log;
        private readonly ILog auditLog;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;

        private ErasureService(DbContext dbContext, string userName, int tenantRegistryId, int retentionMinimumDays,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.strings = strings;
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.retentionMinimumDays = retentionMinimumDays;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
        }

        public static IReadOnlyList<int> RequiredPermissions => viewPermissions;

        public static IReadOnlyList<int> RequestPermissions => requestPermissions;

        public static IReadOnlyList<int> ApprovePermissions => approvePermissions;

        public static Task<ErasureService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            int retentionMinimumDays,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus, retentionMinimumDays,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<ErasureService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            int retentionMinimumDays, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(ErasureResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("Erasure.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[ErasureResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"Erasure.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[ErasureResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ErasureService(dbContext, userName, resolvedTenantRegistryId.Value, retentionMinimumDays,
                permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        [Description("Lists the erasure requests of the caller's tenant with their state, the subject and who " +
                     "asked.")]
        [ServiceOperation("ErasureList", OperationKind.Read, Idempotent = true)]
        public async Task<List<ErasureRequestDto>> ListAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("Erasure", "List", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("Erasure.List", viewPermissions);

                var rows = await new ErasureRequestRepository(dbContext, tenantRegistryId)
                    .GetOrderByIdDescAsync(200, token)
                    .ConfigureAwait(false);

                op.Rows(rows.Count);

                return ErasureMapper.ToDto(rows);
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
                log.Error($"Erasure.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Counts what an erasure of one subject would meet, without erasing or recording anything, " +
                     "and says whether it would be refused: under legal hold, an open case, inside the " +
                     "retention minimum, or nothing found. Use it before ErasureRequest.")]
        [ServiceOperation("ErasurePreview", OperationKind.Read, Idempotent = true)]
        public async Task<ErasurePreviewDto> PreviewAsync(
            [Description("The subject: the archive key name and the key value.")]
            ErasureSubjectDto? model,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(model);

            using var op = OperationScope.Start("Erasure", "Preview", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("Erasure.Preview", requestPermissions);

                var (name, value) = Subject("Erasure.Preview", model.KeyName, model.KeyValue);
                var blockers = await BlockersAsync(name, value, token).ConfigureAwait(false);

                return new ErasurePreviewDto
                {
                    ArchiveRows = (int)blockers.ArchiveRows, RefusalReasonId = (int?)blockers.Refusal()
                };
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
                log.Error($"Erasure.Preview: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Asks for the archived data of one subject to be erased, with the reason (for example a " +
                     "data subject request reference). Nothing is erased until a second person approves it, " +
                     "which is a human act no tool performs.")]
        [ServiceOperation("ErasureRequest", OperationKind.Write)]
        public async Task<ErasureRequestDto> RequestAsync(
            [Description("The request: archive key name, key value and the reason.")]
            ErasureRequestCreateDto? model,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(model);

            using var op = OperationScope.Start("Erasure", "Request", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("Erasure.Request", requestPermissions);

                var (name, value) = Subject("Erasure.Request", model.KeyName, model.KeyValue);
                var reason = model.Reason?.Trim();

                if (string.IsNullOrEmpty(reason))
                {
                    throw Invalid("Erasure.Request", nameof(ErasureRequestCreateDto.Reason),
                        ErasureResources.ReasonRequired, "ReasonNotEmpty");
                }

                if (reason.Length > MaximumReason)
                {
                    throw Invalid("Erasure.Request", nameof(ErasureRequestCreateDto.Reason),
                        ErasureResources.ReasonMaxLength, "ReasonMaximumLength", MaximumReason);
                }

                var repository = new ErasureRequestRepository(dbContext, tenantRegistryId);

                if (await repository.CountByKeyNameKeyValueOpenOnlyAsync(name, value, token)
                        .ConfigureAwait(false) > 0)
                {
                    throw new ConflictException(strings[ErasureResources.RequestAlreadyOpen]);
                }

                var blockers = await BlockersAsync(name, value, token).ConfigureAwait(false);
                var refusal = blockers.Refusal();

                var created = await repository.InsertAsync(new ErasureRequest
                {
                    TenantRegistryId = tenantRegistryId, KeyName = name, KeyValue = value, Reason = reason,
                    StateId = (short)(refusal is null ? ErasureState.Pending : ErasureState.Refused),
                    RefusalReasonId = refusal is null ? null : (short)refusal.Value,
                    ArchiveRowsFound = (int)blockers.ArchiveRows, RequestedUser = userName
                }, token).ConfigureAwait(false);

                op.Entity(created.Id);
                op.Created();

                return ErasureMapper.ToDto(created);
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
                log.Error($"Erasure.Request: unexpected failure user={userName}", ex);
                throw;
            }
        }

        public Task<ErasureRequestDto> ApproveAsync(ErasureDecisionDto? model, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(model);

            return DecideAsync("Approve", model.Guid, approvePermissions, ErasureState.Approved, model.Note, false,
                token);
        }

        public Task<ErasureRequestDto> RejectAsync(ErasureDecisionDto? model, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(model);

            return DecideAsync("Reject", model.Guid, approvePermissions, ErasureState.Rejected, model.Note, true,
                token);
        }

        [Description("Withdraws the caller's own pending erasure request before it is decided.")]
        [ServiceOperation("ErasureRetract", OperationKind.Write)]
        public Task<ErasureRequestDto> RetractAsync(
            [Description("Guid of the pending request, from ErasureList.")]
            Guid guid,
            CancellationToken token = default)
        {
            return DecideAsync("Retract", guid, requestPermissions, ErasureState.Retracted, null, false, token);
        }

        private async Task<ErasureRequestDto> DecideAsync(string operation, Guid guid, int[] required,
            ErasureState to, string? noteText, bool noteRequired, CancellationToken token)
        {
            using var op = OperationScope.Start("Erasure", operation, userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted($"Erasure.{operation}", required);

                var note = string.IsNullOrWhiteSpace(noteText) ? null : noteText.Trim();

                if (noteRequired && note is null)
                {
                    throw Invalid($"Erasure.{operation}", nameof(ErasureDecisionDto.Note),
                        ErasureResources.NoteRequired,
                        "NoteNotEmpty");
                }

                if (note is { Length: > MaximumReason })
                {
                    throw Invalid($"Erasure.{operation}", nameof(ErasureDecisionDto.Note),
                        ErasureResources.NoteMaxLength,
                        "NoteMaximumLength", MaximumReason);
                }

                var request = await RequireAsync(guid, token).ConfigureAwait(false);
                var own = string.Equals(request.RequestedUser, userName, StringComparison.OrdinalIgnoreCase);

                if (request.StateId != (short)ErasureState.Pending)
                {
                    throw new ConflictException(strings[ErasureResources.RequestNotPending]);
                }

                if (to == ErasureState.Retracted ? !own : own)
                {
                    throw new ConflictException(strings[to == ErasureState.Retracted
                        ? ErasureResources.RetractByAnotherUser
                        : ErasureResources.DecideOwnRequest]);
                }

                if (await new ErasureRequestRepository(dbContext, tenantRegistryId)
                        .DecideAsync(request.Id, ErasureState.Pending, to, userName, note, token)
                        .ConfigureAwait(false) == 0)
                {
                    throw new ConflictException(strings[ErasureResources.RequestNotPending]);
                }

                op.Entity(request.Id);
                op.Updated();

                return ErasureMapper.ToDto(await RequireAsync(guid, token).ConfigureAwait(false));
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
                log.Error($"Erasure.{operation}: unexpected failure user={userName}", ex);
                throw;
            }
        }

        public async Task<ErasureSubjectExportDto> ExportAsync(ErasureSubjectDto? model,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(model);

            using var op = OperationScope.Start("Erasure", "Export", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("Erasure.Export", requestPermissions);

                var (name, value) = Subject("Erasure.Export", model.KeyName, model.KeyValue);
                var rows = await new GetSubjectArchiveExportQuery(dbContext)
                    .ExecuteAsync(tenantRegistryId, name, value, ExportLimit + 1, token).ConfigureAwait(false);

                var transactions = new List<ErasureSubjectExportTransactionDto>();
                long bytes = 0;
                var truncated = rows.Count > ExportLimit;

                foreach (var row in rows.Take(ExportLimit))
                {
                    var json = row.Json ?? string.Empty;
                    bytes += json.Length;

                    if (bytes > ExportByteBudget)
                    {
                        truncated = true;

                        break;
                    }

                    transactions.Add(new ErasureSubjectExportTransactionDto
                    {
                        EntryGuid = row.EntryGuid, ModelId = row.ModelId, ReferenceDate = row.ReferenceDate,
                        CreatedDate = row.CreatedDate, Json = json
                    });
                }

                op.Rows(transactions.Count);

                return new ErasureSubjectExportDto
                {
                    KeyName = name, KeyValue = value, GeneratedDate = DateTime.UtcNow, GeneratedUser = userName,
                    Truncated = truncated, Transactions = transactions
                };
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
                log.Error($"Erasure.Export: unexpected failure user={userName}", ex);
                throw;
            }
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

            throw new ForbiddenException(strings[ErasureResources.PermissionDenied], required);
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

        private (string Name, string Value) Subject(string op, string? keyName, string? keyValue)
        {
            var name = keyName?.Trim();
            var value = keyValue?.Trim();

            if (string.IsNullOrEmpty(name))
            {
                throw Invalid(op, nameof(ErasureSubjectDto.KeyName), ErasureResources.KeyNameRequired,
                    "KeyNameNotEmpty");
            }

            if (name.Length > MaximumKeyName)
            {
                throw Invalid(op, nameof(ErasureSubjectDto.KeyName), ErasureResources.KeyNameMaxLength,
                    "KeyNameMaximumLength", MaximumKeyName);
            }

            if (string.IsNullOrEmpty(value))
            {
                throw Invalid(op, nameof(ErasureSubjectDto.KeyValue), ErasureResources.KeyValueRequired,
                    "KeyValueNotEmpty");
            }

            if (value.Length > MaximumKeyValue)
            {
                throw Invalid(op, nameof(ErasureSubjectDto.KeyValue), ErasureResources.KeyValueMaxLength,
                    "KeyValueMaximumLength", MaximumKeyValue);
            }

            return (name, value);
        }

        private Task<GetErasureSubjectBlockersQueryDto> BlockersAsync(string name, string value,
            CancellationToken token)
        {
            return new GetErasureSubjectBlockersQuery(dbContext).ExecuteAsync(tenantRegistryId, name, value,
                retentionMinimumDays, DateTime.UtcNow, token);
        }

        private async Task<ErasureRequest> RequireAsync(Guid guid, CancellationToken token)
        {
            var request = await new ErasureRequestRepository(dbContext, tenantRegistryId).GetByGuidAsync(guid, token)
                .ConfigureAwait(false);

            return request ?? throw new NotFoundException(strings[ErasureResources.RequestNotFound]);
        }
    }
}