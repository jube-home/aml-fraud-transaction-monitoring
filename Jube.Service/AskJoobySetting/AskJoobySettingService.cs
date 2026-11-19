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

using Jube.AskJooby.Settings;
using Jube.AskJooby.Settings.Interfaces;
using Jube.AskJooby.Settings.Models;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.AskJoobySetting;
using Jube.Resources;
using Jube.Service.Exceptions.AskJoobySetting;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.AskJoobySetting
{
    public sealed class AskJoobySettingService
    {
        public const int ReadPermission = 87;
        public const int WritePermission = 88;
        public const int CacheSeconds = 30;
        public const int MaximumNoteCharacters = 500;
        public const int MaximumHistory = 200;

        private static readonly int[] readPermissions = [ReadPermission, WritePermission];
        private static readonly int[] writePermissions = [WritePermission];

        private readonly DbContext dbContext;
        private readonly IAskJoobySettingEnvironment environment;
        private readonly PermissionValidation permissionValidation;
        private readonly IAskJoobySettings settings;
        private readonly ILog log;
        private readonly IServiceChangeBus? serviceChangeBus;
        private readonly IStringLocalizer? strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private AskJoobySettingService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, IAskJoobySettingEnvironment environment,
            IAskJoobySettings settings, IStringLocalizer? strings, IServiceChangeBus? serviceChangeBus, ILog log)
        {
            this.log = log;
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

        public static async Task<AskJoobySettingService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IAskJoobySettingEnvironment environment, IAskJoobySettings settings, IStringLocalizer? strings = null,
            IServiceChangeBus? serviceChangeBus = null, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException("The request is not authenticated.");
            }

            var tenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, userName, token)
                .ConfigureAwait(false) ?? throw new NotAuthenticatedException("The request is not authenticated.");

            return new AskJoobySettingService(dbContext, userName, tenant,
                await PermissionValidation.CreateAsync(dbContext, userName, log, token).ConfigureAwait(false),
                environment, settings, strings, serviceChangeBus, log);
        }

        public async Task<AskJoobySettingListDto> ListAsync(int? requestedTenant, CancellationToken token = default)
        {
            RequireRead();

            var scope = await ScopeAsync(requestedTenant, token).ConfigureAwait(false);

            return await BuildAsync(scope, token).ConfigureAwait(false);
        }

        public async Task<AskJoobySettingViewDto> SetAsync(string key, int? requestedTenant,
            AskJoobySettingChangeDto? request, CancellationToken token = default)
        {
            RequireWrite();

            var definition = Definition(key);
            var scope = await ScopeAsync(requestedTenant, token).ConfigureAwait(false);

            var normalised = await ValidateForWriteAsync(definition, scope, request?.Value, token)
                .ConfigureAwait(false);

            var outcome = await new AskJoobySettingRepository(dbContext, userName).SetAsync(scope, definition.Key,
                normalised, Note(request?.ChangeNote), AskJoobySettingAction.Set, null, request?.ExpectedVersion,
                token).ConfigureAwait(false);

            return await FinishAsync(definition.Key, scope, outcome, token).ConfigureAwait(false);
        }

        public async Task<AskJoobySettingViewDto> ResetAsync(string key, int? requestedTenant,
            AskJoobySettingChangeDto? request, CancellationToken token = default)
        {
            RequireWrite();

            var definition = Definition(key);
            var scope = await ScopeAsync(requestedTenant, token).ConfigureAwait(false);

            EnsureMayOverride(definition, scope);

            var outcome = await new AskJoobySettingRepository(dbContext, userName).ResetAsync(scope, definition.Key,
                Note(request?.ChangeNote), request?.ExpectedVersion, token).ConfigureAwait(false);

            return await FinishAsync(definition.Key, scope, outcome, token).ConfigureAwait(false);
        }

        public async Task<AskJoobySettingViewDto> RevertAsync(string key, int? requestedTenant,
            AskJoobySettingRevertDto? request, CancellationToken token = default)
        {
            RequireWrite();

            if (request is null)
            {
                throw new ValidationException("A version to revert to is required.");
            }

            var definition = Definition(key);
            var scope = await ScopeAsync(requestedTenant, token).ConfigureAwait(false);

            var source = await new AskJoobySettingVersionRepository(dbContext)
                .GetAsync(scope, definition.Key, request.Version, token).ConfigureAwait(false)
                ?? throw new NotFoundException("That version does not exist.");

            if (source.Value is null)
            {
                throw new ValidationException("That version was a reset to the default. Reset the setting instead.");
            }

            var normalised = await ValidateForWriteAsync(definition, scope, source.Value, token)
                .ConfigureAwait(false);

            var outcome = await new AskJoobySettingRepository(dbContext, userName).SetAsync(scope, definition.Key,
                normalised, Note(request.ChangeNote), AskJoobySettingAction.Revert, source.Version,
                request.ExpectedVersion, token).ConfigureAwait(false);

            return await FinishAsync(definition.Key, scope, outcome, token).ConfigureAwait(false);
        }

        public async Task<List<AskJoobySettingVersionDto>> VersionsAsync(string key, int? requestedTenant,
            CancellationToken token = default)
        {
            RequireRead();

            var definition = Definition(key);
            var scope = await ScopeAsync(requestedTenant, token).ConfigureAwait(false);

            var rows = await new AskJoobySettingVersionRepository(dbContext)
                .ListAsync(scope, definition.Key, MaximumHistory, token).ConfigureAwait(false);

            return [.. rows.Select(r => new AskJoobySettingVersionDto
            {
                Version = r.Version,
                Action = ((AskJoobySettingAction)r.ActionId).ToString(),
                Value = definition.Secret ? null : r.Value,
                RevertedFromVersion = r.RevertedFromVersion,
                ChangeNote = r.ChangeNote,
                CreatedUser = r.CreatedUser,
                CreatedDate = r.CreatedDate
            })];
        }

        private static string Note(string? note)
        {
            var trimmed = note?.Trim() ?? string.Empty;

            return trimmed.Length > MaximumNoteCharacters
                ? throw new ValidationException($"The note can be at most {MaximumNoteCharacters} characters.")
                : trimmed;
        }

        private static AskJoobySettingDefinition Definition(string key)
        {
            return AskJoobySettingCatalogue.TryGet(key, out var definition)
                ? definition
                : throw new NotFoundException("That setting does not exist.");
        }

        private static string Problem(AskJoobySettingDefinition definition, AskJoobySettingProblem problem)
        {
            return problem switch
            {
                AskJoobySettingProblem.NotAWholeNumber => "The value must be a whole number.",
                AskJoobySettingProblem.NotANumber => "The value must be a number with a full stop as the decimal point.",
                AskJoobySettingProblem.NotTrueOrFalse => "The value must be True or False.",
                AskJoobySettingProblem.BelowMinimum => $"The value must be at least {definition.Min}. Zero does not mean unlimited.",
                AskJoobySettingProblem.AboveMaximum => $"The value must be at most {definition.Max}, which is the ceiling nobody can pass.",
                _ => "The value is not acceptable."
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

        private void RequireRead()
        {
            if (!permissionValidation.ActiveUser || !permissionValidation.Validate(readPermissions))
            {
                throw new ForbiddenException("The permission needed to see Ask Jooby settings is not held.",
                    readPermissions);
            }
        }

        private void RequireWrite()
        {
            if (!permissionValidation.ActiveUser || !permissionValidation.Validate(writePermissions))
            {
                throw new ForbiddenException("The permission needed to change Ask Jooby settings is not held.",
                    writePermissions);
            }
        }

        private async Task<int?> ScopeAsync(int? requested, CancellationToken token)
        {
            if (!permissionValidation.Landlord)
            {
                return requested is null || requested == tenantRegistryId
                    ? tenantRegistryId
                    : throw new NotFoundException("That tenant does not exist.");
            }

            if (requested is null)
            {
                return null;
            }

            var exists = await dbContext.TenantRegistry.AnyAsync(a => a.Id == requested.Value, token)
                .ConfigureAwait(false);

            return exists ? requested : throw new NotFoundException("That tenant does not exist.");
        }

        private static void EnsureMayOverride(AskJoobySettingDefinition definition, int? scope)
        {
            if (definition.Secret || definition.Mode == AskJoobyOverrideMode.EnvironmentOnly)
            {
                throw new ValidationException("That setting can only be changed in the environment, and takes effect when the service restarts.");
            }

            if (scope is not null && !definition.TenantMayOverride)
            {
                throw new ValidationException("That setting can only be changed for every tenant by a landlord.");
            }
        }

        private async Task<string> ValidateForWriteAsync(AskJoobySettingDefinition definition, int? scope,
            string? value, CancellationToken token)
        {
            EnsureMayOverride(definition, scope);

            var problem = AskJoobySettingValues.Validate(definition, value, out var normalised);

            if (problem != AskJoobySettingProblem.None)
            {
                throw new ValidationException(Problem(definition, problem));
            }

            if (scope is not null && definition.IsLimit && definition.IsNumeric)
            {
                var globalRow = await new AskJoobySettingRepository(dbContext, userName)
                    .GetAsync(null, definition.Key, token).ConfigureAwait(false);

                var resolved = AskJoobySettingResolver.Resolve(
                    globalRow is null
                        ? []
                        : [new AskJoobySettingOverride(null, globalRow.Key, globalRow.Value, globalRow.Version)],
                    environment.Explicit).Get(definition.Key);

                var ceiling = Beneath(resolved, definition);

                if (AskJoobySettingValues.TryNumber(normalised, out var number)
                    && AskJoobySettingValues.TryNumber(ceiling, out var limit) && number > limit)
                {
                    throw new ValidationException(
                        $"A tenant may only tighten this limit. The value cannot be above {ceiling}, which comes from the {SourceName(resolved)}.");
                }
            }

            return normalised;
        }

        private static string SourceName(ResolvedAskJoobySetting resolved)
        {
            return resolved.Source switch
            {
                AskJoobySettingSource.Global => "global override",
                AskJoobySettingSource.Environment => "environment",
                _ => "built in default"
            };
        }

        private async Task<AskJoobySettingViewDto> FinishAsync(string key, int? scope,
            AskJoobySettingWriteOutcome outcome, CancellationToken token)
        {
            switch (outcome)
            {
                case AskJoobySettingWriteOutcome.Conflict:
                    throw new ConflictException("The setting was changed by someone else. Reload it and try again.");
                case AskJoobySettingWriteOutcome.NothingToReset:
                    throw new NotFoundException("There is no override to reset at this scope.");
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
                ? await repository.ListForScopeAsync(null, token).ConfigureAwait(false)
                : await repository.ListForTenantAsync(scope.Value, token).ConfigureAwait(false);

            var latest = await new AskJoobySettingVersionRepository(dbContext).LatestVersionsAsync(scope, token)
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
            if (serviceChangeBus is null)
            {
                return;
            }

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
            if (strings is null)
            {
                return english;
            }

            var found = strings[key + suffix];

            return found.ResourceNotFound ? english : found.Value;
        }

        private AskJoobySettingViewDto View(AskJoobySettingDefinition definition,
            ResolvedAskJoobySetting resolved, int? scope, bool canWrite, int latestVersion)
        {
            var secret = definition.Secret;

            return new AskJoobySettingViewDto
            {
                Key = definition.Key,
                Category = definition.Category.ToString(),
                Label = Localised(definition.Key, AskJoobySettingResources.LabelSuffix, definition.Label),
                Description = Localised(definition.Key, AskJoobySettingResources.DescriptionSuffix,
                    definition.Description),
                Type = definition.Type.ToString(),
                Unit = definition.Unit,
                Min = definition.Min?.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Max = definition.Max?.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Default = secret ? null : definition.Default,
                EffectiveValue = secret ? null : resolved.Value,
                Source = resolved.Source.ToString(),
                TenantValue = secret ? null : resolved.TenantValue,
                GlobalValue = secret ? null : resolved.GlobalValue,
                EnvironmentValue = secret ? null : resolved.EnvironmentValue,
                OverrideMode = definition.Mode.ToString(),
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
