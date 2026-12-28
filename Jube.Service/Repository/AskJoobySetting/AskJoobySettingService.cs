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
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Repository.AskJoobySetting;
using Jube.Resources;
using Jube.Service.Exceptions.Repository.AskJoobySetting;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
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

        public static IReadOnlyList<int> WritePermissions => writePermissions;

        internal static IEnumerable<AskJoobySettingDefinition> ListedDefinitions =>
            AskJoobySettingCatalogue.All.Where(d => d.Mode != AskJoobyOverrideMode.EnvironmentOnly);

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

        public async Task<AskJoobySettingListDto> ListAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobySetting", "List", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobySetting.List", readPermissions,
                    AskJoobySettingServiceResources.ReadPermissionDenied);

                return await BuildAsync(token).ConfigureAwait(false);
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

        public async Task<AskJoobySettingViewDto> SetAsync(string key,
            AskJoobySettingChangeDto? request, CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobySetting", "Set", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobySetting.Set", writePermissions,
                    AskJoobySettingServiceResources.WritePermissionDenied);

                var definition = Definition(key);

                var normalised = ValidateForWrite(definition, request?.Value);

                var outcome = await new AskJoobySettingRepository(dbContext, userName).SetAsync(tenantRegistryId,
                    definition.Key,
                    // codeql[cs/constant-condition]
                    normalised, Note(request?.ChangeNote), AskJoobySettingAction.Set, null, request?.ExpectedVersion,
                    token).ConfigureAwait(false);

                return await FinishAsync(definition.Key, outcome, token).ConfigureAwait(false);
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

        public async Task<AskJoobySettingViewDto> ResetAsync(string key,
            AskJoobySettingChangeDto? request, CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobySetting", "Reset", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobySetting.Reset", writePermissions,
                    AskJoobySettingServiceResources.WritePermissionDenied);

                var definition = Definition(key);

                EnsureMayOverride(definition);

                var outcome = await new AskJoobySettingRepository(dbContext, userName).ResetAsync(tenantRegistryId,
                    definition.Key,
                    Note(request?.ChangeNote), request?.ExpectedVersion, token).ConfigureAwait(false);

                return await FinishAsync(definition.Key, outcome, token).ConfigureAwait(false);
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

        public async Task<AskJoobySettingViewDto> RevertAsync(string key,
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
                    throw Invalid("AskJoobySetting.Revert", nameof(request),
                        AskJoobySettingServiceResources.VersionRequired, "VersionRequired");
                }

                var definition = Definition(key);

                var source = await new AskJoobySettingVersionRepository(dbContext)
                                 .GetByTenantRegistryIdKeyVersionAsync(tenantRegistryId, definition.Key,
                                     request.Version, token).ConfigureAwait(false)
                             ?? throw new NotFoundException(strings[AskJoobySettingServiceResources.VersionNotFound]);

                if (source.Value is null)
                {
                    throw Invalid("AskJoobySetting.Revert", nameof(request.Version),
                        AskJoobySettingServiceResources.VersionWasReset,
                        "VersionWasReset");
                }

                var normalised = ValidateForWrite(definition, source.Value);

                var outcome = await new AskJoobySettingRepository(dbContext, userName).SetAsync(tenantRegistryId,
                    definition.Key,
                    normalised, Note(request.ChangeNote), AskJoobySettingAction.Revert, source.Version,
                    request.ExpectedVersion, token).ConfigureAwait(false);

                return await FinishAsync(definition.Key, outcome, token).ConfigureAwait(false);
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

        public async Task<List<AskJoobySettingVersionDto>> VersionsAsync(string key,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobySetting", "Versions", userName, tenantRegistryId, auditLog,
                log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobySetting.Versions", readPermissions,
                    AskJoobySettingServiceResources.ReadPermissionDenied);

                var definition = Definition(key);

                var rows = await new AskJoobySettingVersionRepository(dbContext)
                    .GetByTenantRegistryIdKeyOrderByVersionDescAsync(tenantRegistryId, definition.Key, MaximumHistory,
                        token).ConfigureAwait(false);

                return
                [
                    .. rows.Select(r => new AskJoobySettingVersionDto
                    {
                        Version = r.Version,
                        ActionId = r.ActionId,
                        Value = definition.Secret ? null : r.Value,
                        RevertedFromVersion = r.RevertedFromVersion,
                        ChangeNote = r.ChangeNote,
                        CreatedUser = r.CreatedUser,
                        CreatedDate = r.CreatedDate
                    })
                ];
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
                    AskJoobySettingServiceResources.ChangeNoteMaxLength, "ChangeNoteMaximumLength",
                    MaximumNoteCharacters)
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
            return resolved.EnvironmentValue ?? definition.Default;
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

        private bool MayOverride(AskJoobySettingDefinition definition)
        {
            return definition.Editable && (permissionValidation.Landlord || definition.TenantMayOverride);
        }

        private void EnsureMayOverride(AskJoobySettingDefinition definition)
        {
            if (!definition.Editable)
            {
                throw Invalid("AskJoobySetting.Validate", nameof(AskJoobySettingChangeDto.Value),
                    AskJoobySettingServiceResources.EnvironmentOnly, "EnvironmentOnly");
            }

            if (!MayOverride(definition))
            {
                throw Invalid("AskJoobySetting.Validate", nameof(AskJoobySettingChangeDto.Value),
                    AskJoobySettingServiceResources.LandlordOnly, "LandlordOnly");
            }
        }

        private string ValidateForWrite(AskJoobySettingDefinition definition, string? value)
        {
            EnsureMayOverride(definition);

            var problem = AskJoobySettingValues.Validate(definition, value, out var normalised);

            if (problem != AskJoobySettingProblem.None)
            {
                throw Problem(definition, problem);
            }

            if (definition is not { IsLimit: true, IsNumeric: true })
            {
                return normalised;
            }

            var resolved = AskJoobySettingResolver.Resolve([], environment.Explicit).Get(definition.Key);
            var ceiling = Beneath(resolved, definition);

            if (AskJoobySettingValues.TryNumber(normalised, out var number)
                && AskJoobySettingValues.TryNumber(ceiling, out var limit) && number > limit)
            {
                throw Invalid("AskJoobySetting.Validate", nameof(AskJoobySettingChangeDto.Value),
                    AskJoobySettingServiceResources.TenantMayOnlyTighten, "ValueAboveCeiling", ceiling!,
                    SourceName(resolved));
            }

            return normalised;
        }

        private string SourceName(ResolvedAskJoobySetting resolved)
        {
            return resolved.Source == AskJoobySettingSource.Environment
                ? strings[AskJoobySettingServiceResources.SourceEnvironment]
                : strings[AskJoobySettingServiceResources.SourceDefault];
        }

        private async Task<AskJoobySettingViewDto> FinishAsync(string key,
            AskJoobySettingWriteOutcome outcome, CancellationToken token)
        {
            switch (outcome)
            {
                case AskJoobySettingWriteOutcome.Conflict:
                    throw new ConflictException(strings[AskJoobySettingServiceResources.ChangedBySomeoneElse]);
                case AskJoobySettingWriteOutcome.NothingToReset:
                    throw new NotFoundException(strings[AskJoobySettingServiceResources.NothingToReset]);
                case AskJoobySettingWriteOutcome.Written:
                default:
                    break;
            }

            settings.Invalidate();

            await AnnounceChangeAsync(token).ConfigureAwait(false);

            var list = await BuildAsync(token).ConfigureAwait(false);

            return list.Settings.First(f => f.Key == key);
        }

        private async Task<AskJoobySettingListDto> BuildAsync(CancellationToken token)
        {
            var rows = await new AskJoobySettingRepository(dbContext, userName)
                .GetByTenantRegistryIdAsync(tenantRegistryId, token).ConfigureAwait(false);

            var latest = await new AskJoobySettingVersionRepository(dbContext)
                .GetLastVersionsByTenantRegistryIdAsync(tenantRegistryId, token)
                .ConfigureAwait(false);

            var snapshot = AskJoobySettingResolver.Resolve(
                rows.Select(r => new AskJoobySettingOverride(r.Key, r.Value, r.Version)),
                environment.Explicit);

            var canWrite = permissionValidation.Validate(writePermissions);

            return new AskJoobySettingListDto
            {
                TenantRegistryId = tenantRegistryId,
                CanWrite = canWrite,
                Landlord = permissionValidation.Landlord,
                CacheSeconds = CacheSeconds,
                Settings =
                [
                    .. ListedDefinitions.Select(d =>
                        View(d, snapshot.Get(d.Key), canWrite, latest.GetValueOrDefault(d.Key)))
                ]
            };
        }

        private async Task AnnounceChangeAsync(CancellationToken token)
        {
            try
            {
                await AskJoobySettingInvalidation.AnnounceAsync(serviceChangeBus, userName, tenantRegistryId, token)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        "The other nodes could not be told that an Ask Jooby setting changed. They pick it up when their cache expires.",
                        ex);
                }
            }
        }

        private string Localised(string key, string suffix, string english)
        {
            var found = catalogueStrings[key + suffix];

            return found.ResourceNotFound ? english : found.Value;
        }

        private AskJoobySettingViewDto View(AskJoobySettingDefinition definition,
            ResolvedAskJoobySetting resolved, bool canWrite, int latestVersion)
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
                EnvironmentValue = secret ? null : resolved.EnvironmentValue,
                OverrideModeId = (int)definition.Mode,
                RestartRequired = definition.RestartRequired,
                Secret = secret,
                IsSet = secret && resolved.Source == AskJoobySettingSource.Environment,
                Version = resolved.Source == AskJoobySettingSource.Tenant
                    ? resolved.Version
                    : 0,
                LatestVersion = latestVersion,
                Note = resolved.Note.ToString(),
                Editable = canWrite && MayOverride(definition),
                Ceiling = definition is { IsLimit: true, IsNumeric: true }
                    ? Beneath(resolved, definition)
                    : null
            };
        }
    }
}