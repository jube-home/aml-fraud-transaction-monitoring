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
using Jube.Validations.Repository.SanctionExemption;
using FluentValidation.Results;
using Jube.Resources;
using Microsoft.Extensions.Localization;
using System.Text.Json;
using Jube.Data.Context;
using Jube.Data.Query.GetUserNamesByTenantRegistryIdAndPermissionSpecificationIdQuery;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.SanctionExemption;
using Jube.Engine.Sanctions;
using Jube.Service.Exceptions.Repository.SanctionExemption;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using UserNotificationPoco = Jube.Data.Poco.UserNotification;

namespace Jube.Service.Repository.SanctionExemption
{
    public sealed class SanctionExemptionService
    {
        public const int RequestPermission = 29;
        public const int DecisionPermission = 44;
        public const int MaximumName = SanctionExemptionRequestDtoValidator.MaxNameLength;
        public const int MaximumReason = SanctionExemptionRequestDtoValidator.MaxReasonLength;
        private const int PageSize = 500;

        private static readonly int[] requestPermissions = [RequestPermission];
        private static readonly int[] decisionPermissions = [DecisionPermission];
        private static readonly int[] readPermissions = [RequestPermission, DecisionPermission];

        private readonly DbContext dbContext;
        private readonly string userName;
        private readonly int tenantRegistryId;
        private readonly PermissionValidation permissionValidation;
        private readonly ILog log;
        private readonly ILog auditLog;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly SanctionExemptionRepository repository;
        private readonly IStringLocalizer strings;
        private readonly SanctionExemptionRequestDtoValidator requestValidator;
        private readonly SanctionExemptionDecisionDtoValidator decisionValidator;

        private SanctionExemptionService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.strings = strings;
            requestValidator = new SanctionExemptionRequestDtoValidator(strings);
            decisionValidator = new SanctionExemptionDecisionDtoValidator(strings);
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            repository = new SanctionExemptionRepository(dbContext, tenantRegistryId);
        }

        public static IReadOnlyList<int> RequiredPermissions => readPermissions;
        public static IReadOnlyList<int> RequestPermissions => requestPermissions;
        public static IReadOnlyList<int> DecisionPermissions => decisionPermissions;

        public static Task<SanctionExemptionService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<SanctionExemptionService> CreateAsync(DbContext dbContext, string? userName,
            ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(SanctionExemptionResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("SanctionExemption.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[SanctionExemptionResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"SanctionExemption.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[SanctionExemptionResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new SanctionExemptionService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log,
                auditLog, serviceChangeBus, strings);
        }

        [Description("Lists the sanction exemptions (a screened name judged not to match a list entry), " +
                     "optionally only those in one state.")]
        [ServiceOperation("SanctionExemptionList", OperationKind.Read, Idempotent = true)]
        public async Task<List<SanctionExemptionDto>> ListAsync(
            [Description("Optional state to filter by: 1 Pending, 2 Approved, 3 Rejected, 4 Retracted. Omit for all.")]
            short? stateId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("SanctionExemption", "List", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("SanctionExemption.List", readPermissions);

                var dtos = SanctionExemptionMapper.ToDto(await repository
                    .GetByStateIdOrderByIdDescAsync(stateId, PageSize, token).ConfigureAwait(false));

                op.Rows(dtos.Count);

                return dtos;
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
                log.Error($"SanctionExemption.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Requests that one sanction list entry be treated as not matching one screened name. It " +
                     "takes effect only when a second person approves it, and an exemption may be given an " +
                     "expiry.")]
        [ServiceOperation("SanctionExemptionRequest", OperationKind.Write)]
        public async Task<SanctionExemptionDto> RequestAsync(
            [Description(
                "The request: the screened name, the numeric sanction list id, the entry reference, the reason (at most 1000 characters) and an optional future expiry in UTC.")]
            SanctionExemptionRequestDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("SanctionExemption", "Request", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("SanctionExemption.Request", requestPermissions);

                var results = await requestValidator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"SanctionExemption.Request: validation failed user={userName} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                var name = model.ScreenedName?.Trim();
                var reference = model.SanctionEntryReference?.Trim();
                var reason = model.Reason?.Trim();

                var nameKey = SanctionExemptionSet.NameKey(name!);

                if (nameKey.Length == 0)
                {
                    throw Invalid("SanctionExemption.Request", nameof(SanctionExemptionRequestDto.ScreenedName),
                        SanctionExemptionResources.ScreenedNameNothingToMatch, "ScreenedNameNothingToMatch");
                }

                if (await new SanctionEntrySourceRepository(dbContext)
                        .GetByIdAsync(model.SanctionEntrySourceId, token).ConfigureAwait(false) is null)
                {
                    throw Invalid("SanctionExemption.Request",
                        nameof(SanctionExemptionRequestDto.SanctionEntrySourceId),
                        SanctionExemptionResources.SanctionEntrySourceIdInvalid, "SanctionEntrySourceIdInvalid");
                }

                var inserted = await repository.InsertAsync(new Jube.Data.Poco.SanctionExemption
                {
                    Guid = Guid.NewGuid(),
                    TenantRegistryId = tenantRegistryId,
                    ScreenedName = name!,
                    NameKey = nameKey,
                    SanctionEntrySourceId = model.SanctionEntrySourceId,
                    SanctionEntryReference = reference!,
                    Reason = reason!,
                    ExpiryDate = model.ExpiryDate?.UtcDateTime,
                    StateId = SanctionExemptionRepository.Pending,
                    RequestedUser = userName,
                    RequestedDate = DateTime.UtcNow
                }, token).ConfigureAwait(false);

                if (inserted == null)
                {
                    throw new ConflictException(strings[SanctionExemptionResources.ExemptionAlreadyExists]);
                }

                await NotifyApproversAsync(inserted, token).ConfigureAwait(false);

                op.Entity(inserted.Id);
                op.Created();

                return SanctionExemptionMapper.ToDto(inserted);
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
                log.Error($"SanctionExemption.Request: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private async Task NotifyApproversAsync(Jube.Data.Poco.SanctionExemption exemption, CancellationToken token)
        {
            var notifications = new UserNotificationRepository(dbContext);

            // ReSharper disable once ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
            foreach (var approver in await new GetUserNamesByTenantRegistryIdAndPermissionSpecificationIdQuery(
                             dbContext)
                         .ExecuteAsync(tenantRegistryId, DecisionPermission, token).ConfigureAwait(false))
            {
                if (string.Equals(approver, userName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                await notifications.InsertIfNewAsync(new UserNotificationPoco
                {
                    Guid = Guid.NewGuid(),
                    TenantRegistryId = tenantRegistryId,
                    RecipientUser = approver,
                    KindId = (short)NotificationKind.SanctionExemptionAwaitingApproval,
                    PriorityId = (short)NotificationPriority.Normal,
                    ArgumentsJson = JsonSerializer.Serialize(new
                    {
                        user = userName,
                        name = exemption.ScreenedName,
                        id = exemption.Id
                    }),
                    ActorUser = userName,
                    DedupeKey = $"sanction-exemption:{exemption.Guid:N}:{approver}",
                    CreatedDate = DateTime.UtcNow
                }, token).ConfigureAwait(false);
            }
        }

        public Task DecideAsync(SanctionExemptionDecisionDto? model, bool approve, CancellationToken token = default)
        {
            return DecideCoreAsync(model, approve, token);
        }

        private async Task DecideCoreAsync(SanctionExemptionDecisionDto? model, bool approve,
            CancellationToken token)
        {
            using var op = OperationScope.Start("SanctionExemption", approve ? "Approve" : "Reject", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted(approve ? "SanctionExemption.Approve" : "SanctionExemption.Reject",
                    decisionPermissions);

                var results = await decisionValidator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"SanctionExemption.Decide: validation failed user={userName} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                var existing = await repository.GetByIdAsync(model.Id, token).ConfigureAwait(false)
                               ?? throw new NotFoundException(strings[SanctionExemptionResources.ExemptionNotFound]);

                if (existing.StateId != SanctionExemptionRepository.Pending)
                {
                    throw new ConflictException(strings[SanctionExemptionResources.ExemptionAlreadyDecided]);
                }

                if (string.Equals(existing.RequestedUser, userName, StringComparison.OrdinalIgnoreCase))
                {
                    throw new ForbiddenException(strings[SanctionExemptionResources.DecideOwnRequestDenied],
                        decisionPermissions);
                }

                var decided = await repository.DecideAsync(existing.Id,
                    SanctionExemptionRepository.Pending,
                    approve ? SanctionExemptionRepository.Approved : SanctionExemptionRepository.Rejected, userName,
                    model.Note?.Trim(), token).ConfigureAwait(false);

                if (decided == 0)
                {
                    throw new ConflictException(strings[SanctionExemptionResources.ExemptionAlreadyDecided]);
                }

                op.Entity(existing.Id);
                op.Updated();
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
                log.Error($"SanctionExemption.Decide: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Withdraws the caller's own pending exemption request before it is decided.")]
        [ServiceOperation("SanctionExemptionRetract", OperationKind.Write)]
        public async Task RetractAsync(
            [Description("Numeric identifier of the exemption request.")]
            int id,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("SanctionExemption", "Retract", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("SanctionExemption.Retract", readPermissions);

                var existing = await repository.GetByIdAsync(id, token).ConfigureAwait(false)
                               ?? throw new NotFoundException(strings[SanctionExemptionResources.ExemptionNotFound]);

                var mayRetract = string.Equals(existing.RequestedUser, userName, StringComparison.OrdinalIgnoreCase)
                                 || permissionValidation.Holds(DecisionPermission);

                if (!mayRetract)
                {
                    throw new ForbiddenException(strings[SanctionExemptionResources.RetractDenied],
                        decisionPermissions);
                }

                var retracted = await repository.RetractAsync(id, SanctionExemptionRepository.Pending, userName, token)
                    .ConfigureAwait(false);

                if (retracted == 0)
                {
                    retracted = await repository.RetractAsync(id, SanctionExemptionRepository.Approved, userName,
                        token).ConfigureAwait(false);
                }

                if (retracted == 0)
                {
                    throw new ConflictException(strings[SanctionExemptionResources.ExemptionNotPendingOrApproved]);
                }

                op.Entity(id);
                op.Updated();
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
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"SanctionExemption.Retract: unexpected failure id={id} user={userName}", ex);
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

            throw new ForbiddenException(strings[SanctionExemptionResources.PermissionDenied], required);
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