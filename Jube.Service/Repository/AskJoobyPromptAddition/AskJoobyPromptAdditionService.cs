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
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Observability;
using FluentValidation.Results;
using Jube.AskJooby.Prompts;
using Jube.AskJooby.Prompts.Models;
using Jube.AskJooby.Security;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Repository.AskJoobyPromptAddition;
using Jube.Service.Exceptions.Repository.AskJoobyPromptAddition;
using Jube.Service.Repository.AskJoobyPromptAddition.Models;
using Jube.Service.Security;
using LinqToDB;
using LinqToDB.Async;
using log4net;

namespace Jube.Service.Repository.AskJoobyPromptAddition
{
    public sealed class AskJoobyPromptAdditionService
    {
        public const int ReadPermission = 87;
        public const int WritePermission = 88;
        public const int MaximumBodyCharacters = 2000;
        public const int MaximumDescriptionCharacters = 500;
        public const int MaximumNoteCharacters = 500;
        public const int MaximumActive = 50;
        public const int MaximumTotalCharacters = 10000;
        public const int MaximumHistory = 200;

        private static readonly int[] readPermissions = [ReadPermission, WritePermission];
        private static readonly int[] writePermissions = [WritePermission];

        private readonly DbContext dbContext;
        private readonly PermissionValidation permissionValidation;
        private readonly Func<string, Task<string?>> screen;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly ILog log;
        private readonly ILog auditLog;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;

        private AskJoobyPromptAdditionService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, Func<string, Task<string?>> screen, ILog log, ILog auditLog,
            IServiceChangeBus serviceChangeBus, IStringLocalizer strings)
        {
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.screen = screen;
            this.log = log;
        }

        public static IReadOnlyList<int> RequiredPermissions => readPermissions;

        public static Task<AskJoobyPromptAdditionService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            Func<string, Task<string?>>? screen = null, CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), screen, token);
        }

        internal static async Task<AskJoobyPromptAdditionService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            Func<string, Task<string?>>? screen = null, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(AskJoobyPromptAdditionResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("AskJoobyPromptAddition.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[AskJoobyPromptAdditionResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobyPromptAddition.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[AskJoobyPromptAdditionResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new AskJoobyPromptAdditionService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, screen ?? (content => AskJoobyInjectionGuard.FindInToolContentAsync(content)), log,
                auditLog, serviceChangeBus, strings);
        }

        public async Task<AskJoobyPromptAdditionListDto> ListAsync(int? requestedTenant,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobyPromptAddition", "List", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobyPromptAddition.List", readPermissions,
                    AskJoobyPromptAdditionResources.ReadPermissionDenied);

                var tenant = await ScopeAsync(requestedTenant, token).ConfigureAwait(false);

                return await BuildAsync(tenant, token).ConfigureAwait(false);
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
                log.Error($"AskJoobyPromptAddition.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        public async Task<AskJoobyPromptAdditionViewDto> CreateAdditionAsync(int? requestedTenant,
            AskJoobyPromptAdditionChangeDto? request, CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobyPromptAddition", "Create", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobyPromptAddition.Create", writePermissions,
                    AskJoobyPromptAdditionResources.WritePermissionDenied);

                var tenant = await ScopeAsync(requestedTenant, token).ConfigureAwait(false);
                var content = await ValidateContentAsync(tenant, null, request, token).ConfigureAwait(false);

                var (outcome, guid) = await new AskJoobyPromptAdditionRepository(dbContext, tenant, userName).UpsertAsync(null, content.Scope, content.Body, content.Description, content.Active, Note(request?.ChangeNote),
                    AskJoobyPromptAdditionAction.Set, null, null, token).ConfigureAwait(false);

                return await FinishAsync(tenant, guid, outcome, token).ConfigureAwait(false);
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
                log.Error($"AskJoobyPromptAddition.Create: unexpected failure user={userName}", ex);
                throw;
            }
        }

        public async Task<AskJoobyPromptAdditionViewDto> UpdateAsync(Guid guid, int? requestedTenant,
            AskJoobyPromptAdditionChangeDto? request, CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobyPromptAddition", "Update", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobyPromptAddition.Update", writePermissions,
                    AskJoobyPromptAdditionResources.WritePermissionDenied);

                var tenant = await ScopeAsync(requestedTenant, token).ConfigureAwait(false);
                var content = await ValidateContentAsync(tenant, guid, request, token).ConfigureAwait(false);

                var (outcome, _) = await new AskJoobyPromptAdditionRepository(dbContext, tenant, userName).UpsertAsync(guid, content.Scope, content.Body, content.Description, content.Active, Note(request?.ChangeNote),
                    AskJoobyPromptAdditionAction.Set, null, request?.ExpectedVersion, token).ConfigureAwait(false);

                return await FinishAsync(tenant, guid, outcome, token).ConfigureAwait(false);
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
                log.Error($"AskJoobyPromptAddition.Update: unexpected failure guid={guid} user={userName}", ex);
                throw;
            }
        }

        public async Task DeleteAsync(Guid guid, int? requestedTenant, AskJoobyPromptAdditionRemoveDto? request,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobyPromptAddition", "Delete", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobyPromptAddition.Delete", writePermissions,
                    AskJoobyPromptAdditionResources.WritePermissionDenied);

                var tenant = await ScopeAsync(requestedTenant, token).ConfigureAwait(false);

                var outcome = await new AskJoobyPromptAdditionRepository(dbContext, tenant, userName).DeleteAsync(guid,
                    Note(request?.ChangeNote), request?.ExpectedVersion, token).ConfigureAwait(false);

                Throw(outcome);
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
                log.Error($"AskJoobyPromptAddition.Delete: unexpected failure guid={guid} user={userName}", ex);
                throw;
            }
        }

        public async Task<AskJoobyPromptAdditionViewDto> RevertAsync(Guid guid, int? requestedTenant,
            AskJoobyPromptAdditionRevertDto? request, CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobyPromptAddition", "Revert", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobyPromptAddition.Revert", writePermissions,
                    AskJoobyPromptAdditionResources.WritePermissionDenied);

                if (request is null)
                {
                    throw Invalid("AskJoobyPromptAddition.Revert", nameof(request), AskJoobyPromptAdditionResources.VersionRequired,
                        "VersionRequired");
                }

                var tenant = await ScopeAsync(requestedTenant, token).ConfigureAwait(false);

                var source = await new AskJoobyPromptAdditionVersionRepository(dbContext, tenant)
                    .GetByGuidVersionAsync(guid, request.Version, token).ConfigureAwait(false)
                    ?? throw new NotFoundException(strings[AskJoobyPromptAdditionResources.VersionNotFound]);

                if (source.Body is null || (source.ActionId == (short)AskJoobyPromptAdditionAction.Delete))
                {
                    throw Invalid("AskJoobyPromptAddition.Revert", nameof(request.Version),
                        AskJoobyPromptAdditionResources.VersionWasDeletion, "VersionWasDeletion");
                }

                var content = await ValidateContentAsync(tenant, guid, new AskJoobyPromptAdditionChangeDto
                {
                    Scope = source.Scope,
                    Body = source.Body,
                    Description = source.Description,
                    Active = source.Active
                }, token).ConfigureAwait(false);

                var (outcome, _) = await new AskJoobyPromptAdditionRepository(dbContext, tenant, userName).UpsertAsync(guid, content.Scope, content.Body, content.Description, content.Active, Note(request.ChangeNote),
                    AskJoobyPromptAdditionAction.Revert, source.Version, request.ExpectedVersion, token)
                    .ConfigureAwait(false);

                return await FinishAsync(tenant, guid, outcome, token).ConfigureAwait(false);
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
                log.Error($"AskJoobyPromptAddition.Revert: unexpected failure guid={guid} user={userName}", ex);
                throw;
            }
        }

        public async Task<List<AskJoobyPromptAdditionVersionDto>> VersionsAsync(Guid guid, int? requestedTenant,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobyPromptAddition", "Versions", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobyPromptAddition.Versions", readPermissions,
                    AskJoobyPromptAdditionResources.ReadPermissionDenied);

                var tenant = await ScopeAsync(requestedTenant, token).ConfigureAwait(false);

                var rows = await new AskJoobyPromptAdditionVersionRepository(dbContext, tenant)
                    .GetByGuidOrderByVersionDescAsync(guid, MaximumHistory, token).ConfigureAwait(false);

                return rows.Count == 0
                    ? throw new NotFoundException(strings[AskJoobyPromptAdditionResources.AdditionNotFound])
                    : [.. rows.Select(AskJoobyPromptAdditionMapper.ToVersionDto)];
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
                log.Error($"AskJoobyPromptAddition.Versions: unexpected failure guid={guid} user={userName}", ex);
                throw;
            }
        }

        private string Note(string? note)
        {
            var trimmed = note?.Trim() ?? string.Empty;

            return trimmed.Length > MaximumNoteCharacters
                ? throw Invalid("AskJoobyPromptAddition.Note", nameof(AskJoobyPromptAdditionChangeDto.ChangeNote),
                    AskJoobyPromptAdditionResources.ChangeNoteMaxLength, "ChangeNoteMaximumLength", MaximumNoteCharacters)
                : trimmed;
        }

        private void Throw(AskJoobyPromptAdditionWriteOutcome outcome)
        {
            switch (outcome)
            {
                case AskJoobyPromptAdditionWriteOutcome.Conflict:
                    throw new ConflictException(strings[AskJoobyPromptAdditionResources.ChangedBySomeoneElse]);
                case AskJoobyPromptAdditionWriteOutcome.NotFound:
                    throw new NotFoundException(strings[AskJoobyPromptAdditionResources.AdditionNotFound]);
            }
        }

        private void EnsurePermitted(string op, int[] required, string resourceKey)
        {
            if (permissionValidation.ActiveUser && permissionValidation.Validate(required))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", required)}]");
            }

            throw new ForbiddenException(strings[resourceKey], required);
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

        private async Task<int> ScopeAsync(int? requested, CancellationToken token)
        {
            if (!permissionValidation.Landlord)
            {
                return requested is null || requested == tenantRegistryId
                    ? tenantRegistryId
                    : throw new NotFoundException(strings[AskJoobyPromptAdditionResources.TenantNotFound]);
            }

            if (requested is null)
            {
                return tenantRegistryId;
            }

            var exists = await new TenantRegistryRepository(dbContext, userName)
                .GetByIdAsync(requested.Value, token).ConfigureAwait(false) is not null;

            return exists ? requested.Value : throw new NotFoundException(strings[AskJoobyPromptAdditionResources.TenantNotFound]);
        }

        private async Task<AskJoobyPromptAdditionContent> ValidateContentAsync(int tenant, Guid? guid,
            AskJoobyPromptAdditionChangeDto? request, CancellationToken token)
        {
            if (request is null)
            {
                throw Invalid("AskJoobyPromptAddition.Validate", nameof(request), AskJoobyPromptAdditionResources.AdditionRequired,
                    "AdditionRequired");
            }

            var scope = request.Scope?.Trim() ?? string.Empty;

            if (!PromptAdditionScopes.IsKnown(scope))
            {
                throw Invalid("AskJoobyPromptAddition.Validate", nameof(AskJoobyPromptAdditionChangeDto.Scope),
                    AskJoobyPromptAdditionResources.ScopeInvalid, "ScopeInvalid");
            }

            var body = request.Body?.Trim() ?? string.Empty;

            if (body.Length == 0)
            {
                throw Invalid("AskJoobyPromptAddition.Validate", nameof(AskJoobyPromptAdditionChangeDto.Body),
                    AskJoobyPromptAdditionResources.BodyRequired, "BodyNotEmpty");
            }

            if (body.Length > MaximumBodyCharacters)
            {
                throw Invalid("AskJoobyPromptAddition.Validate", nameof(AskJoobyPromptAdditionChangeDto.Body),
                    AskJoobyPromptAdditionResources.BodyMaxLength, "BodyMaximumLength", MaximumBodyCharacters);
            }

            var description = request.Description?.Trim() ?? string.Empty;

            if (description.Length > MaximumDescriptionCharacters)
            {
                throw Invalid("AskJoobyPromptAddition.Validate", nameof(AskJoobyPromptAdditionChangeDto.Description),
                    AskJoobyPromptAdditionResources.DescriptionMaxLength, "DescriptionMaximumLength",
                    MaximumDescriptionCharacters);
            }

            var finding = await screen(body).ConfigureAwait(false);

            if (finding is not null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobyPromptAddition: a prompt addition by user={userName} was refused by screening.");
                }

                throw Invalid("AskJoobyPromptAddition.Validate", nameof(AskJoobyPromptAdditionChangeDto.Body),
                    AskJoobyPromptAdditionResources.BodyRefusedByScreening, "BodyRefusedByScreening");
            }

            if (request.Active)
            {
                await EnsureWithinBudgetAsync(tenant, guid, body, token).ConfigureAwait(false);
            }

            return new AskJoobyPromptAdditionContent(scope, body, description.Length == 0 ? null : description, request.Active);
        }

        private async Task EnsureWithinBudgetAsync(int tenant, Guid? guid, string body, CancellationToken token)
        {
            var others = (await new AskJoobyPromptAdditionRepository(dbContext, tenant, userName)
                    .GetOrderByIdActiveOnlyAsync(token).ConfigureAwait(false))
                .Where(w => guid is null || w.Guid != guid.Value)
                .ToList();

            if (others.Count + 1 > MaximumActive)
            {
                throw Invalid("AskJoobyPromptAddition.Validate", nameof(AskJoobyPromptAdditionChangeDto.Active),
                    AskJoobyPromptAdditionResources.ActiveMaximumCount, "ActiveMaximumCount", MaximumActive);
            }

            if (others.Sum(s => s.Body.Length) + body.Length > MaximumTotalCharacters)
            {
                throw Invalid("AskJoobyPromptAddition.Validate", nameof(AskJoobyPromptAdditionChangeDto.Body),
                    AskJoobyPromptAdditionResources.ActiveMaximumCharacters, "ActiveMaximumCharacters",
                    MaximumTotalCharacters);
            }
        }

        private async Task<AskJoobyPromptAdditionViewDto> FinishAsync(int tenant, Guid guid,
            AskJoobyPromptAdditionWriteOutcome outcome, CancellationToken token)
        {
            Throw(outcome);

            var row = await new AskJoobyPromptAdditionRepository(dbContext, tenant, userName)
                .GetByGuidAsync(guid, token).ConfigureAwait(false)
                ?? throw new NotFoundException(strings[AskJoobyPromptAdditionResources.AdditionNotFound]);

            return AskJoobyPromptAdditionMapper.ToViewDto(row);
        }

        private async Task<AskJoobyPromptAdditionListDto> BuildAsync(int tenant, CancellationToken token)
        {
            var rows = await new AskJoobyPromptAdditionRepository(dbContext, tenant, userName).GetOrderByIdAsync(token)
                .ConfigureAwait(false);

            var active = rows.Where(w => w.Active).ToList();

            var set = new PromptAdditionSet([.. active.Select(a => new AgentPromptAddition(a.Scope, a.Body))]);

            return new AskJoobyPromptAdditionListDto
            {
                TenantRegistryId = tenant,
                CanWrite = permissionValidation.Validate(writePermissions),
                Landlord = permissionValidation.Landlord,
                Hash = set.Hash,
                MaximumBodyCharacters = MaximumBodyCharacters,
                MaximumDescriptionCharacters = MaximumDescriptionCharacters,
                MaximumActive = MaximumActive,
                MaximumTotalCharacters = MaximumTotalCharacters,
                ActiveCharacters = active.Sum(s => s.Body.Length),
                Scopes = [.. PromptAdditionScopes.Known()],
                Additions = [.. rows.Select(AskJoobyPromptAdditionMapper.ToViewDto)]
            };
        }
    }
}
