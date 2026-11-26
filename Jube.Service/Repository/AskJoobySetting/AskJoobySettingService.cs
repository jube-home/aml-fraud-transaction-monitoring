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

using Jube.Service.Observability;
using FluentValidation.Results;
using Jube.AskJooby.Settings;
using Jube.AskJooby.Settings.Interfaces;
using Jube.AskJooby.Settings.Models;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Repository.AskJoobySetting;
using Jube.Resources;
using Jube.Service.Exceptions.Repository.AskJoobySetting;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.AskJoobySetting
{
    public sealed class AskJoobySettingService
    {
        public const int ReadPermission = 87;
        public const int WritePermission = 88;
        public const int CacheSeconds = 30;
        public const int MaximumNoteCharacters = 500;
        public const int MaximumHistory = 200;
        private const string LabelSuffix = ".Label";
        private const string DescriptionSuffix = ".Description";

        private static readonly int[] readPermissions = [ReadPermission, WritePermission];
        private static readonly int[] writePermissions = [WritePermission];

        private readonly DbContext dbContext;
        private readonly IAskJoobySettingEnvironment environment;
        private readonly PermissionValidation permissionValidation;
        private readonly IAskJoobySettings settings;
        private readonly ILog log;
        private readonly ILog auditLog;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer catalogueStrings;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private AskJoobySettingService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, IAskJoobySettingEnvironment environment,
            IAskJoobySettings settings, IStringLocalizer catalogueStrings, IStringLocalizer strings,
            IServiceChangeBus serviceChangeBus, ILog log, ILog auditLog)
        {
            this.log = log;
            this.auditLog = auditLog;
            this.catalogueStrings = catalogueStrings;
            this.strings = strings;
            this.serviceChangeBus = serviceChangeBus;
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.environment = environment;
            this.settings = settings;
        }

        public static IReadOnlyList<int> RequiredPermissions => readPermissions;

        public static Task<AskJoobySettingService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IAskJoobySettingEnvironment environment, IAskJoobySettings settings,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, environment, settings, stringLocalizerFactory,
                serviceChangeBus, LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<AskJoobySettingService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IAskJoobySettingEnvironment environment, IAskJoobySettings settings,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(AskJoobySettingServiceResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("AskJoobySetting.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[AskJoobySettingServiceResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobySetting.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[AskJoobySettingServiceResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new AskJoobySettingService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, environment, settings,
                stringLocalizerFactory.Create(typeof(AskJoobySettingResources)), strings, serviceChangeBus, log,
                auditLog);
        }

        public async Task<AskJoobySettingListDto> ListAsync(int? requestedTenant, CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobySetting", "List", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobySetting.List", readPermissions,
                    AskJoobySettingServiceResources.ReadPermissionDenied);

                var scope = await ScopeAsync(requestedTenant, token).ConfigureAwait(false);

                return await BuildAsync(scope, token).ConfigureAwait(false);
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
                log.Error($"AskJoobySetting.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        public async Task<AskJoobySettingViewDto> SetAsync(string key, int? requestedTenant,
            AskJoobySettingChangeDto? request, CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobySetting", "Set", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobySetting.Set", writePermissions,
                    AskJoobySettingServiceResources.WritePermissionDenied);

                var definition = Definition(key);
                var scope = await ScopeAsync(requestedTenant, token).ConfigureAwait(false);

                var normalised = await ValidateForWriteAsync(definition, scope, request?.Value, token)
                    .ConfigureAwait(false);

                var outcome = await new AskJoobySettingRepository(dbContext, userName).SetAsync(scope, definition.Key,
                    normalised, Note(request?.ChangeNote), AskJoobySettingAction.Set, null, request?.ExpectedVersion,
                    token).ConfigureAwait(false);

                return await FinishAsync(definition.Key, scope, outcome, token).ConfigureAwait(false);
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
                log.Error($"AskJoobySetting.Set: unexpected failure key={key} user={userName}", ex);
                throw;
            }
        }

        public async Task<AskJoobySettingViewDto> ResetAsync(string key, int? requestedTenant,
            AskJoobySettingChangeDto? request, CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobySetting", "Reset", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobySetting.Reset", writePermissions,
                    AskJoobySettingServiceResources.WritePermissionDenied);

                var definition = Definition(key);
                var scope = await ScopeAsync(requestedTenant, token).ConfigureAwait(false);

                EnsureMayOverride(definition, scope);

                var outcome = await new AskJoobySettingRepository(dbContext, userName).ResetAsync(scope, definition.Key,
                    Note(request?.ChangeNote), request?.ExpectedVersion, token).ConfigureAwait(false);

                return await FinishAsync(definition.Key, scope, outcome, token).ConfigureAwait(false);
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
                log.Error($"AskJoobySetting.Reset: unexpected failure key={key} user={userName}", ex);
                throw;
            }
        }

        public async Task<AskJoobySettingViewDto> RevertAsync(string key, int? requestedTenant,
            AskJoobySettingRevertDto? request, CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobySetting", "Revert", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobySetting.Revert", writePermissions,
                    AskJoobySettingServiceResources.WritePermissionDenied);

                if (request is null)
                {
                    throw Invalid("AskJoobySetting.Revert", nameof(request), AskJoobySettingServiceResources.VersionRequired, "VersionRequired");
                }

                var definition = Definition(key);
                var scope = await ScopeAsync(requestedTenant, token).ConfigureAwait(false);

                var source = await new AskJoobySettingVersionRepository(dbContext)
                    .GetByTenantRegistryIdKeyVersionAsync(scope, definition.Key, request.Version, token).ConfigureAwait(false)
                    ?? throw new NotFoundException(strings[AskJoobySettingServiceResources.VersionNotFound]);

                if (source.Value is null)
                {
                    throw Invalid("AskJoobySetting.Revert", nameof(request.Version), AskJoobySettingServiceResources.VersionWasReset,
                        "VersionWasReset");
                }

                var normalised = await ValidateForWriteAsync(definition, scope, source.Value, token)
                    .ConfigureAwait(false);

                var outcome = await new AskJoobySettingRepository(dbContext, userName).SetAsync(scope, definition.Key,
                    normalised, Note(request.ChangeNote), AskJoobySettingAction.Revert, source.Version,
                    request.ExpectedVersion, token).ConfigureAwait(false);

                return await FinishAsync(definition.Key, scope, outcome, token).ConfigureAwait(false);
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
                log.Error($"AskJoobySetting.Revert: unexpected failure key={key} user={userName}", ex);
                throw;
            }
        }

        public async Task<List<AskJoobySettingVersionDto>> VersionsAsync(string key, int? requestedTenant,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobySetting", "Versions", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobySetting.Versions", readPermissions,
                    AskJoobySettingServiceResources.ReadPermissionDenied);

                var definition = Definition(key);
                var scope = await ScopeAsync(requestedTenant, token).ConfigureAwait(false);

                var rows = await new AskJoobySettingVersionRepository(dbContext)
                    .GetByTenantRegistryIdKeyOrderByVersionDescAsync(scope, definition.Key, MaximumHistory, token).ConfigureAwait(false);

                return [.. rows.Select(r => new AskJoobySettingVersionDto
                {
                    Version = r.Version,
                    ActionId = r.ActionId,
                    Value = definition.Secret ? null : r.Value,
                    RevertedFromVersion = r.RevertedFromVersion,
                    ChangeNote = r.ChangeNote,
                    CreatedUser = r.CreatedUser,
                    CreatedDate = r.CreatedDate
                })];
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
                log.Error($"AskJoobySetting.Versions: unexpected failure key={key} user={userName}", ex);
                throw;
            }
        }

        private string Note(string? note)
        {
            var trimmed = note?.Trim() ?? string.Empty;

            return trimmed.Length > MaximumNoteCharacters
                ? throw Invalid("AskJoobySetting.Note", nameof(AskJoobySettingChangeDto.ChangeNote),
                    AskJoobySettingServiceResources.ChangeNoteMaxLength, "ChangeNoteMaximumLength", MaximumNoteCharacters)
                : trimmed;
        }

        private AskJoobySettingDefinition Definition(string key)
        {
            return AskJoobySettingCatalogue.TryGet(key, out var definition)
                ? definition
                : throw new NotFoundException(strings[AskJoobySettingServiceResources.SettingNotFound]);
        }

        private DtoValidationException Problem(AskJoobySettingDefinition definition, AskJoobySettingProblem problem)
        {
            const string op = "AskJoobySetting.Validate";
            const string property = nameof(AskJoobySettingChangeDto.Value);

            return problem switch
            {
                AskJoobySettingProblem.NotAWholeNumber => Invalid(op, property,
                    AskJoobySettingServiceResources.ValueNotAWholeNumber, "ValueNotAWholeNumber"),
                AskJoobySettingProblem.NotANumber => Invalid(op, property,
                    AskJoobySettingServiceResources.ValueNotANumber, "ValueNotANumber"),
                AskJoobySettingProblem.NotTrueOrFalse => Invalid(op, property,
                    AskJoobySettingServiceResources.ValueNotTrueOrFalse, "ValueNotTrueOrFalse"),
                AskJoobySettingProblem.BelowMinimum => Invalid(op, property,
                    AskJoobySettingServiceResources.ValueBelowMinimum, "ValueBelowMinimum", definition.Min!),
                AskJoobySettingProblem.AboveMaximum => Invalid(op, property,
                    AskJoobySettingServiceResources.ValueAboveMaximum, "ValueAboveMaximum", definition.Max!),
                _ => Invalid(op, property, AskJoobySettingServiceResources.ValueInvalid, "ValueInvalid")
            };
        }

        private static string? Beneath(ResolvedAskJoobySetting resolved, AskJoobySettingDefinition definition)
        {
            var global = definition.Editable
                         && resolved.GlobalValue is not null
                         && AskJoobySettingValues.Validate(definition, resolved.GlobalValue, out var normalised)
                         == AskJoobySettingProblem.None
                ? normalised
                : null;

            return global ?? resolved.EnvironmentValue ?? definition.Default;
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

        private async Task<int?> ScopeAsync(int? requested, CancellationToken token)
        {
            if (!permissionValidation.Landlord)
            {
                return requested is null || requested == tenantRegistryId
                    ? tenantRegistryId
                    : throw new NotFoundException(strings[AskJoobySettingServiceResources.TenantNotFound]);
            }

            if (requested is null)
            {
                return null;
            }

            var exists = await new TenantRegistryRepository(dbContext, userName)
                .GetByIdAsync(requested.Value, token).ConfigureAwait(false) is not null;

            return exists ? requested : throw new NotFoundException(strings[AskJoobySettingServiceResources.TenantNotFound]);
        }

        private void EnsureMayOverride(AskJoobySettingDefinition definition, int? scope)
        {
            if (definition.Secret || definition.Mode == AskJoobyOverrideMode.EnvironmentOnly)
            {
                throw Invalid("AskJoobySetting.Validate", nameof(AskJoobySettingChangeDto.Value),
                    AskJoobySettingServiceResources.EnvironmentOnly, "EnvironmentOnly");
            }

            if (scope is not null && !definition.TenantMayOverride)
            {
                throw Invalid("AskJoobySetting.Validate", nameof(AskJoobySettingChangeDto.Value),
                    AskJoobySettingServiceResources.LandlordOnly, "LandlordOnly");
            }
        }

        private async Task<string> ValidateForWriteAsync(AskJoobySettingDefinition definition, int? scope,
            string? value, CancellationToken token)
        {
            EnsureMayOverride(definition, scope);

            var problem = AskJoobySettingValues.Validate(definition, value, out var normalised);

            if (problem != AskJoobySettingProblem.None)
            {
                throw Problem(definition, problem);
            }

            if (scope is not null && definition.IsLimit && definition.IsNumeric)
            {
                var globalRow = await new AskJoobySettingRepository(dbContext, userName)
                    .GetByTenantRegistryIdKeyAsync(null, definition.Key, token).ConfigureAwait(false);

                var resolved = AskJoobySettingResolver.Resolve(
                    globalRow is null
                        ? []
                        : [new AskJoobySettingOverride(null, globalRow.Key, globalRow.Value, globalRow.Version)],
                    environment.Explicit).Get(definition.Key);

                var ceiling = Beneath(resolved, definition);

                if (AskJoobySettingValues.TryNumber(normalised, out var number)
                    && AskJoobySettingValues.TryNumber(ceiling, out var limit) && number > limit)
                {
                    throw Invalid("AskJoobySetting.Validate", nameof(AskJoobySettingChangeDto.Value),
                        AskJoobySettingServiceResources.TenantMayOnlyTighten, "ValueAboveCeiling", ceiling!,
                        SourceName(resolved));
                }
            }

            return normalised;
        }

        private string SourceName(ResolvedAskJoobySetting resolved)
        {
            return resolved.Source switch
            {
                AskJoobySettingSource.Global => strings[AskJoobySettingServiceResources.SourceGlobal],
                AskJoobySettingSource.Environment => strings[AskJoobySettingServiceResources.SourceEnvironment],
                _ => strings[AskJoobySettingServiceResources.SourceDefault]
            };
        }

        private async Task<AskJoobySettingViewDto> FinishAsync(string key, int? scope,
            AskJoobySettingWriteOutcome outcome, CancellationToken token)
        {
            switch (outcome)
            {
                case AskJoobySettingWriteOutcome.Conflict:
                    throw new ConflictException(strings[AskJoobySettingServiceResources.ChangedBySomeoneElse]);
                case AskJoobySettingWriteOutcome.NothingToReset:
                    throw new NotFoundException(strings[AskJoobySettingServiceResources.NothingToReset]);
            }

            settings.Invalidate();

            await AnnounceChangeAsync(scope, token).ConfigureAwait(false);

            var list = await BuildAsync(scope, token).ConfigureAwait(false);

            return list.Settings.First(f => f.Key == key);
        }

        private async Task<AskJoobySettingListDto> BuildAsync(int? scope, CancellationToken token)
        {
            var repository = new AskJoobySettingRepository(dbContext, userName);

            var rows = scope is null
                ? await repository.GetByTenantRegistryIdAsync(null, token).ConfigureAwait(false)
                : await repository.GetByTenantRegistryIdOrPlatformAsync(scope.Value, token).ConfigureAwait(false);

            var latest = await new AskJoobySettingVersionRepository(dbContext).GetLastVersionsByTenantRegistryIdAsync(scope, token)
                .ConfigureAwait(false);

            var snapshot = AskJoobySettingResolver.Resolve(
                rows.Select(r => new AskJoobySettingOverride(r.TenantRegistryId, r.Key, r.Value, r.Version)),
                environment.Explicit);

            var canWrite = permissionValidation.Validate(writePermissions);

            return new AskJoobySettingListDto
            {
                Scope = scope is null ? "Global" : "Tenant",
                TenantRegistryId = scope,
                CanWrite = canWrite,
                Landlord = permissionValidation.Landlord,
                CacheSeconds = CacheSeconds,
                Settings = [.. AskJoobySettingCatalogue.All.Select(d =>
                    View(d, snapshot.Get(d.Key), scope, canWrite, latest.GetValueOrDefault(d.Key)))]
            };
        }

        private async Task AnnounceChangeAsync(int? scope, CancellationToken token)
        {
            try
            {
                await AskJoobySettingInvalidation.AnnounceAsync(serviceChangeBus, userName, scope, token)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("The other nodes could not be told that an Ask Jooby setting changed. They pick it up when their cache expires.", ex);
                }
            }
        }

        private string Localised(string key, string suffix, string english)
        {
            var found = catalogueStrings[key + suffix];

            return found.ResourceNotFound ? english : found.Value;
        }

        private AskJoobySettingViewDto View(AskJoobySettingDefinition definition,
            ResolvedAskJoobySetting resolved, int? scope, bool canWrite, int latestVersion)
        {
            var secret = definition.Secret;

            return new AskJoobySettingViewDto
            {
                Key = definition.Key,
                CategoryId = (int)definition.Category,
                Label = Localised(definition.Key, LabelSuffix, definition.Label),
                Description = Localised(definition.Key, DescriptionSuffix,
                    definition.Description),
                TypeId = (int)definition.Type,
                Unit = definition.Unit,
                Min = definition.Min?.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Max = definition.Max?.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Default = secret ? null : definition.Default,
                EffectiveValue = secret ? null : resolved.Value,
                Source = resolved.Source.ToString(),
                TenantValue = secret ? null : resolved.TenantValue,
                GlobalValue = secret ? null : resolved.GlobalValue,
                EnvironmentValue = secret ? null : resolved.EnvironmentValue,
                OverrideModeId = (int)definition.Mode,
                RestartRequired = definition.RestartRequired,
                Secret = secret,
                IsSet = secret && resolved.Source == AskJoobySettingSource.Environment,
                Version = resolved.Source is AskJoobySettingSource.Tenant or AskJoobySettingSource.Global
                    ? resolved.Version
                    : 0,
                LatestVersion = latestVersion,
                Note = resolved.Note.ToString(),
                Editable = canWrite && definition.Editable && (scope is null || definition.TenantMayOverride),
                Ceiling = scope is not null && definition.IsLimit && definition.IsNumeric
                    ? Beneath(resolved, definition)
                    : null
            };
        }
    }
}
