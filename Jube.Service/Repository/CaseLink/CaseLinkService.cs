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
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Repository.CaseLink;
using Jube.Resources;
using Jube.Service.Exceptions.Repository.CaseLink;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.Repository.CaseLink;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.CaseLink
{
    public sealed class CaseLinkService
    {
        public const int CasePermission = 1;
        public const int MaximumReason = CaseLinkRequestDtoValidator.MaxReasonLength;
        private static readonly int[] permissions = [CasePermission];
        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly CaseLinkRequestDtoValidator validator;

        private CaseLinkService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            validator = new CaseLinkRequestDtoValidator(strings);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<CaseLinkService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<CaseLinkService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(CaseLinkResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("CaseLink.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseLinkResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"CaseLink.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseLinkResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new CaseLinkService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation, log,
                auditLog, serviceChangeBus, strings);
        }

        [Description("Lists the cases an analyst has linked to a case as related, with the reason given for " +
                     "each link. Returns an empty list when none are linked. A link is made by a person, " +
                     "unlike a similarity, which the platform computes (use CaseSimilarityGet for that).")]
        [ServiceOperation("CaseLinkListByCaseId", OperationKind.Read, Idempotent = true)]
        public async Task<List<CaseLinkDto>> ListAsync(
            [Description("Numeric identifier of the case whose links are listed.")]
            int caseId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseLink", "List", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("CaseLink.List");
                await EnsureVisibleAsync("CaseLink.List", caseId, token).ConfigureAwait(false);

                var links = await new CaseLinkRepository(dbContext).GetByCaseIdOrderByIdDescAsync(caseId, token)
                    .ConfigureAwait(false);

                var otherIds = links.Select(s => s.CaseIdLow == caseId ? s.CaseIdHigh : s.CaseIdLow).Distinct()
                    .ToList();

                var caseRepository = new CaseRepository(dbContext, userName);

                var visible = await caseRepository.GetVisibleIdsActiveOnlyAsync(otherIds, token)
                    .ConfigureAwait(false);

                var cases = await caseRepository.GetByIdsAsync(visible, token).ConfigureAwait(false);
                var dtos = CaseLinkMapper.ToDto(links, cases, caseId);
                op.Entity(caseId);
                op.Rows(dtos.Count);

                return dtos;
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
                log.Error($"CaseLink.List: unexpected failure caseId={caseId} user={userName}", ex);
                throw;
            }
        }

        [Description("Links two cases as related, with an optional reason. A link joins the pair in both " +
                     "directions and is refused when the pair is already linked, when either case is not " +
                     "visible to the caller, or when both are the same case.")]
        [ServiceOperation("CaseLinkLink", OperationKind.Write)]
        public async Task LinkAsync(
            [Description(
                "The link request: the numeric id of the case being viewed, the numeric id of the other case, and an optional reason of at most 500 characters.")]
            CaseLinkRequestDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseLink", "Link", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("CaseLink.Link");
                await EnsureValidAsync("CaseLink.Link", model, token).ConfigureAwait(false);

                var reason = string.IsNullOrWhiteSpace(model.Reason) ? null : model.Reason.Trim();

                await EnsureVisibleAsync("CaseLink.Link", model.CaseId, token).ConfigureAwait(false);
                await EnsureVisibleAsync("CaseLink.Link", model.OtherCaseId, token).ConfigureAwait(false);

                if (!await new CaseLinkRepository(dbContext)
                        .InsertAsync(model.CaseId, model.OtherCaseId, reason, userName, token).ConfigureAwait(false))
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"CaseLink.Link: already linked caseId={model.CaseId} " +
                                 $"otherCaseId={model.OtherCaseId} user={userName}");
                    }

                    throw new ConflictException(strings[CaseLinkResources.LinkAlreadyExists]);
                }

                await WriteEventsAsync(model.CaseId, model.OtherCaseId, CaseEventRepository.CaseLinkedEventTypeId,
                    reason, token).ConfigureAwait(false);

                op.Entity(model.CaseId);
                op.Subject(model.CaseId);
                op.Created();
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
                log.Error($"CaseLink.Link: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Removes the link between two cases. The cases themselves are untouched and can be linked " +
                     "again; refused when the pair is not linked.")]
        [ServiceOperation("CaseLinkUnlink", OperationKind.Write)]
        public async Task UnlinkAsync(
            [Description("The unlink request: the numeric ids of the two linked cases. The reason is ignored.")]
            CaseLinkRequestDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseLink", "Unlink", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("CaseLink.Unlink");
                await EnsureValidAsync("CaseLink.Unlink", model, token).ConfigureAwait(false);
                await EnsureVisibleAsync("CaseLink.Unlink", model.CaseId, token).ConfigureAwait(false);
                await EnsureVisibleAsync("CaseLink.Unlink", model.OtherCaseId, token).ConfigureAwait(false);

                if (await new CaseLinkRepository(dbContext)
                        .DeleteAsync(model.CaseId, model.OtherCaseId, userName, token).ConfigureAwait(false) == 0)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"CaseLink.Unlink: no link caseId={model.CaseId} " +
                                 $"otherCaseId={model.OtherCaseId} user={userName}");
                    }

                    throw new NotFoundException(strings[CaseLinkResources.LinkNotFound]);
                }

                await WriteEventsAsync(model.CaseId, model.OtherCaseId, CaseEventRepository.CaseUnlinkedEventTypeId,
                    null, token).ConfigureAwait(false);

                op.Entity(model.CaseId);
                op.Subject(model.CaseId);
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
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseLink.Unlink: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.Validate(permissions))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", permissions)}]");
            }

            throw new ForbiddenException(strings[CaseLinkResources.PermissionDenied], permissions);
        }

        private async Task EnsureValidAsync(string op, CaseLinkRequestDto model, CancellationToken token)
        {
            var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

            if (results.IsValid)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: validation failed user={userName} " +
                         $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
            }

            throw new DtoValidationException(results);
        }

        private async Task EnsureVisibleAsync(string op, int caseId, CancellationToken token)
        {
            var visible = await new CaseRepository(dbContext, userName)
                .GetVisibleIdsActiveOnlyAsync([caseId], token).ConfigureAwait(false);

            if (visible.Count != 0)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: caseId={caseId} not found or not visible user={userName}");
            }

            throw new NotFoundException(strings[CaseLinkResources.CaseNotFound]);
        }

        private async Task WriteEventsAsync(int caseId, int otherCaseId, int caseEventTypeId, string? reason,
            CancellationToken token)
        {
            var cases = await new CaseRepository(dbContext, tenantRegistryId)
                .GetByIdsAsync([caseId, otherCaseId], token).ConfigureAwait(false);

            var events = new CaseEventRepository(dbContext, userName);

            foreach (var linked in cases)
            {
                var other = linked.Id == caseId ? otherCaseId : caseId;
                var detail = reason == null ? $"Case {other}" : $"Case {other}: {reason}";

                await events.InsertAsync(new Data.Poco.CaseEvent
                {
                    CaseId = linked.Id,
                    CaseKey = linked.CaseKey,
                    CaseKeyValue = linked.CaseKeyValue,
                    CaseEventTypeId = caseEventTypeId,
                    Before = caseEventTypeId == CaseEventRepository.CaseUnlinkedEventTypeId ? detail : null,
                    After = caseEventTypeId == CaseEventRepository.CaseLinkedEventTypeId ? detail : null
                }, token).ConfigureAwait(false);
            }
        }
    }
}