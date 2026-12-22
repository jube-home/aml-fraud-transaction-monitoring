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

using System.ComponentModel;
using FluentValidation.Results;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Options;
using Jube.Dto.Repository.FirstResponderThreshold;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Repository.FirstResponderThreshold;
using Jube.Service.Observability;
using Jube.Service.Query.FirstResponder;
using Jube.Service.Query.FirstResponder.Models;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.Repository.FirstResponderThreshold;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.FirstResponderThreshold
{
    public sealed class FirstResponderThresholdService
    {
        public const int MaximumHistory = 200;
        private const int MaximumKeyLength = 200;

        private static readonly int[] permissions = [];
        private readonly ILog auditLog;
        private readonly IStringLocalizer catalogue;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private FirstResponderThresholdService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings, IStringLocalizer catalogue)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.catalogue = catalogue;
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static bool RequiresLandlord => true;

        public static Task<FirstResponderThresholdService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<FirstResponderThresholdService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(FirstResponderThresholdResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("FirstResponderThreshold.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[FirstResponderThresholdResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"FirstResponderThreshold.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[FirstResponderThresholdResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new FirstResponderThresholdService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings,
                stringLocalizerFactory.Create(typeof(FirstResponderCatalogueResources)));
        }

        [Description("Lists the threshold of every first responder check: its default in the code, any override a " +
                     "landlord has set, the threshold in force now and whether the check is evaluated or switched " +
                     "off. Thresholds apply to the whole installation, to report runs and the health endpoint alike.")]
        [ServiceOperation("FirstResponderThresholdList", OperationKind.Read, Idempotent = true)]
        public async Task<FirstResponderThresholdListDto> ListAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("FirstResponderThreshold", "List", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("FirstResponderThreshold.List");

                var list = await BuildAsync(token).ConfigureAwait(false);

                op.Rows(list.Thresholds.Count);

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
                log.Error($"FirstResponderThreshold.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists the history of changes to the threshold of one first responder check, newest first: " +
                     "each set, reset and revert, with the threshold it left, who made it, when and the note given.")]
        [ServiceOperation("FirstResponderThresholdVersions", OperationKind.Read, Idempotent = true)]
        public async Task<List<FirstResponderThresholdVersionDto>> VersionsAsync(
            [Description("The key of the check, such as Runtime.CpuShare, as FirstResponderThresholdList gives it.")]
            string key,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("FirstResponderThreshold", "Versions", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("FirstResponderThreshold.Versions");

                var rows = await new FirstResponderThresholdVersionRepository(dbContext)
                    .GetByKeyOrderByVersionDescAsync(KnownOrStored(key), MaximumHistory, token)
                    .ConfigureAwait(false);

                if (rows.Count == 0 && !FirstResponderCatalogue.TryGet(key, out _))
                {
                    throw new NotFoundException(strings[FirstResponderThresholdResources.CheckNotFound]);
                }

                op.Rows(rows.Count);

                return [.. rows.Select(FirstResponderThresholdMapper.ToDto)];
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
                log.Error($"FirstResponderThreshold.Versions: unexpected failure key={key} user={userName}", ex);
                throw;
            }
        }

        [Description("Sets the threshold of one first responder check in place of its default, or switches the check " +
                     "off so it is never evaluated, for the whole installation. Propose a change only when a check " +
                     "keeps matching for a reason the landlord has accepted, and always give a note saying why. " +
                     "Returns the check as it now stands.")]
        [ServiceOperation("FirstResponderThresholdSet", OperationKind.Write)]
        public async Task<FirstResponderThresholdViewDto> SetAsync(
            [Description("The key of the check, such as Runtime.CpuShare, as FirstResponderThresholdList gives it.")]
            string key,
            [Description(
                "The threshold to use, in the unit of the check, at least 0 and at most 100 for a percent; whether the check stays evaluated; the reason for the change; and the version the change was based on.")]
            FirstResponderThresholdChangeDto? request,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("FirstResponderThreshold", "Set", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("FirstResponderThreshold.Set");

                var check = Check(key);

                request ??= new FirstResponderThresholdChangeDto { Active = true };

                Validate(check, request);

                var outcome = await new FirstResponderThresholdRepository(dbContext, userName).SetAsync(check.Key,
                    request.OverrideValue, request.Active, Note(request.ChangeNote),
                    FirstResponderThresholdAction.Set, null, request.ExpectedVersion, token).ConfigureAwait(false);

                return await FinishAsync(check.Key, outcome, token).ConfigureAwait(false);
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
                log.Error($"FirstResponderThreshold.Set: unexpected failure key={key} user={userName}", ex);
                throw;
            }
        }

        [Description("Resets one first responder check to the threshold in the code and switches it back on, " +
                     "removing the override. Always give a note saying why. Returns the check as it now stands.")]
        [ServiceOperation("FirstResponderThresholdReset", OperationKind.Write)]
        public async Task<FirstResponderThresholdViewDto> ResetAsync(
            [Description("The key of the check, such as Runtime.CpuShare, as FirstResponderThresholdList gives it.")]
            string key,
            [Description(
                "The reason for the reset and the version it was based on. The threshold and whether the check is evaluated are ignored.")]
            FirstResponderThresholdChangeDto? request,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("FirstResponderThreshold", "Reset", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("FirstResponderThreshold.Reset");

                var stored = KnownOrStored(key);

                var outcome = await new FirstResponderThresholdRepository(dbContext, userName).ResetAsync(stored,
                    Note(request?.ChangeNote), request?.ExpectedVersion, token).ConfigureAwait(false);

                return await FinishAsync(stored, outcome, token).ConfigureAwait(false);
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
                log.Error($"FirstResponderThreshold.Reset: unexpected failure key={key} user={userName}", ex);
                throw;
            }
        }

        [Description("Restores the threshold, and whether the check is evaluated, that an earlier version of one " +
                     "first responder check set. Always give a note saying why. Returns the check as it now stands.")]
        [ServiceOperation("FirstResponderThresholdRevert", OperationKind.Write)]
        public async Task<FirstResponderThresholdViewDto> RevertAsync(
            [Description("The key of the check, such as Runtime.CpuShare, as FirstResponderThresholdList gives it.")]
            string key,
            [Description(
                "The version to restore, as FirstResponderThresholdVersions gives it; the reason; and the version the revert was based on.")]
            FirstResponderThresholdRevertDto? request,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("FirstResponderThreshold", "Revert", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("FirstResponderThreshold.Revert");

                if (request is null)
                {
                    throw Invalid("FirstResponderThreshold.Revert", nameof(request),
                        FirstResponderThresholdResources.VersionRequired, "VersionRequired");
                }

                var check = Check(key);

                var source = await new FirstResponderThresholdVersionRepository(dbContext)
                                 .GetByKeyVersionAsync(check.Key, request.Version, token).ConfigureAwait(false)
                             ?? throw new NotFoundException(strings[FirstResponderThresholdResources.VersionNotFound]);

                if (source.ActionId == (short)FirstResponderThresholdAction.Reset)
                {
                    throw Invalid("FirstResponderThreshold.Revert", nameof(request.Version),
                        FirstResponderThresholdResources.VersionWasReset, "VersionWasReset");
                }

                var restored = new FirstResponderThresholdChangeDto
                {
                    OverrideValue = source.OverrideValue,
                    Active = source.Active == 1,
                    ChangeNote = request.ChangeNote,
                    ExpectedVersion = request.ExpectedVersion
                };

                Validate(check, restored);

                var outcome = await new FirstResponderThresholdRepository(dbContext, userName).SetAsync(check.Key,
                        restored.OverrideValue, restored.Active, Note(request.ChangeNote),
                        FirstResponderThresholdAction.Revert, source.Version, request.ExpectedVersion, token)
                    .ConfigureAwait(false);

                return await FinishAsync(check.Key, outcome, token).ConfigureAwait(false);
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
                log.Error($"FirstResponderThreshold.Revert: unexpected failure key={key} user={userName}", ex);
                throw;
            }
        }

        private FirstResponderCheck Check(string key)
        {
            return FirstResponderCatalogue.TryGet(key, out var check)
                ? check
                : throw new NotFoundException(strings[FirstResponderThresholdResources.CheckNotFound]);
        }

        private string KnownOrStored(string key)
        {
            if (FirstResponderCatalogue.TryGet(key, out var check))
            {
                return check.Key;
            }

            return !string.IsNullOrWhiteSpace(key) && key.Length <= MaximumKeyLength
                ? key
                : throw new NotFoundException(strings[FirstResponderThresholdResources.CheckNotFound]);
        }

        private void Validate(FirstResponderCheck check, FirstResponderThresholdChangeDto request)
        {
            var result = new FirstResponderThresholdChangeDtoValidator(strings,
                FirstResponderThresholdMapper.MaximumFor(check),
                FirstResponderThresholdMapper.ValueEditable(check)).Validate(request);

            if (result.IsValid)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"FirstResponderThreshold.Validate: validation failed user={userName} " +
                         $"codes=[{string.Join(",", result.Errors.Select(s => s.ErrorCode))}]");
            }

            throw new DtoValidationException(result);
        }

        private string Note(string? note)
        {
            var trimmed = note?.Trim() ?? string.Empty;

            return trimmed.Length > FirstResponderThresholdChangeDtoValidator.MaximumNoteCharacters
                ? throw Invalid("FirstResponderThreshold.Note", nameof(FirstResponderThresholdChangeDto.ChangeNote),
                    FirstResponderThresholdResources.ChangeNoteMaxLength, "ChangeNoteMaximumLength",
                    FirstResponderThresholdChangeDtoValidator.MaximumNoteCharacters)
                : trimmed;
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

        private async Task<FirstResponderThresholdViewDto> FinishAsync(string key,
            FirstResponderThresholdWriteOutcome outcome, CancellationToken token)
        {
            switch (outcome)
            {
                case FirstResponderThresholdWriteOutcome.Conflict:
                    throw new ConflictException(strings[FirstResponderThresholdResources.ChangedBySomeoneElse]);
                case FirstResponderThresholdWriteOutcome.NothingToReset:
                    throw new NotFoundException(strings[FirstResponderThresholdResources.NothingToReset]);
                case FirstResponderThresholdWriteOutcome.Written:
                default:
                    break;
            }

            var list = await BuildAsync(token).ConfigureAwait(false);

            return list.Thresholds.FirstOrDefault(f => f.Key == key)
                   ?? new FirstResponderThresholdViewDto { Key = key, Title = key, Orphaned = true };
        }

        private async Task<FirstResponderThresholdListDto> BuildAsync(CancellationToken token)
        {
            var rows = await new FirstResponderThresholdRepository(dbContext, userName).GetAsync(token)
                .ConfigureAwait(false);

            var latest = await new FirstResponderThresholdVersionRepository(dbContext).GetLastVersionsAsync(token)
                .ConfigureAwait(false);

            var byKey = rows.ToDictionary(k => k.Key, StringComparer.Ordinal);

            var thresholds = FirstResponderCatalogue.All
                .Select(check => FirstResponderThresholdMapper.ToDto(check, byKey.GetValueOrDefault(check.Key),
                    latest.GetValueOrDefault(check.Key), catalogue))
                .ToList();

            thresholds.AddRange(rows.Where(w => !FirstResponderCatalogue.TryGet(w.Key, out _))
                .OrderBy(o => o.Key, StringComparer.Ordinal)
                .Select(row => FirstResponderThresholdMapper.ToOrphanDto(row, latest.GetValueOrDefault(row.Key))));

            return new FirstResponderThresholdListDto
            {
                OverrideCount = rows.Count,
                MutedCount = thresholds.Count(c => !c.Active),
                Thresholds = thresholds
            };
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.Landlord)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied (landlord only) user={userName}");
            }

            throw new ForbiddenException(strings[FirstResponderThresholdResources.PermissionDenied], permissions);
        }
    }
}