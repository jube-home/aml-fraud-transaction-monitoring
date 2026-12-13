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

using System.Text.Json;
using FluentValidation.Results;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Repository.UserPreference;
using Jube.Resources;
using Jube.Service.Exceptions.Repository.UserPreference;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.UserPreference
{
    public sealed class UserPreferenceService
    {
        public const int MaxJsonLength = 20_000;
        public static readonly IReadOnlyList<string> AllowedKeys = ["collapsedCards", "hotkeySlots", "paletteRecents"];

        private readonly ILog auditLog;
        private readonly ILog log;
        private readonly UserPreferenceRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private UserPreferenceService(DbContext dbContext, string userName, int tenantRegistryId, ILog log,
            ILog auditLog, IServiceChangeBus serviceChangeBus, IStringLocalizer strings)
        {
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            repository = new UserPreferenceRepository(dbContext, userName, tenantRegistryId);
        }

        public static Task<UserPreferenceService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<UserPreferenceService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(UserPreferenceResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("UserPreference.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[UserPreferenceResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is not null)
            {
                return new UserPreferenceService(dbContext, userName, resolvedTenantRegistryId.Value, log, auditLog,
                    serviceChangeBus, strings);
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"UserPreference.Create: user '{userName}' resolves to no tenant; refusing.");
            }

            throw new NotAuthenticatedException(strings[UserPreferenceResources.NotAuthenticated]);
        }

        public async Task<UserPreferenceDto?> GetAsync(string? key, CancellationToken token = default)
        {
            using var op = OperationScope.Start("UserPreference", "Get", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                if (!IsKnown(key))
                {
                    op.Rows(0);

                    return null;
                }

                var dto = UserPreferenceMapper.ToDto(await repository.GetByKeyAsync(key!, token).ConfigureAwait(false));
                // ReSharper disable once ConditionIsAlwaysTrueOrFalse
                op.Rows(dto is null ? 0 : 1);

                return dto;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"UserPreference.Get: unexpected failure key={key} user={userName}", ex);
                throw;
            }
        }

        public async Task<UserPreferenceDto> SaveAsync(string? key, UserPreferenceRequestDto? request,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("UserPreference", "Save", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(request);
                Validate(key, request);

                var saved = UserPreferenceMapper.ToDto(
                    await repository.UpsertAsync(key!, request.Json!, token).ConfigureAwait(false));

                if (log.IsInfoEnabled)
                {
                    log.Info($"UserPreference.Save: saved key={key} user={userName}");
                }

                return saved;
            }
            catch (DtoValidationException)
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
                log.Error($"UserPreference.Save: unexpected failure key={key} user={userName}", ex);
                throw;
            }
        }

        private static bool IsKnown(string? key)
        {
            return key is not null && AllowedKeys.Contains(key, StringComparer.Ordinal);
        }

        private void Validate(string? key, UserPreferenceRequestDto request)
        {
            var failures = new List<ValidationFailure>();

            if (!IsKnown(key))
            {
                failures.Add(new ValidationFailure(nameof(UserPreferenceDto.Key),
                    strings[UserPreferenceResources.KeyNotAllowed]) { ErrorCode = "KeyNotAllowed" });
            }

            if (request.Json is { Length: > MaxJsonLength })
            {
                failures.Add(new ValidationFailure(nameof(UserPreferenceRequestDto.Json),
                    strings[UserPreferenceResources.JsonTooLarge]) { ErrorCode = "JsonTooLarge" });
            }
            else if (request.Json == null || !IsValidJson(request.Json))
            {
                failures.Add(new ValidationFailure(nameof(UserPreferenceRequestDto.Json),
                    strings[UserPreferenceResources.JsonInvalid]) { ErrorCode = "JsonInvalid" });
            }

            if (failures.Count > 0)
            {
                throw new DtoValidationException(new ValidationResult(failures));
            }
        }

        private static bool IsValidJson(string json)
        {
            try
            {
                using var document = JsonDocument.Parse(json);

                return IsStorable(document.RootElement);
            }
            catch (JsonException)
            {
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        private static bool IsStorable(JsonElement element)
        {
            // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
            switch (element.ValueKind)
            {
                case JsonValueKind.String:
                    return element.GetString() is not { } text || !text.Contains('\0');
                case JsonValueKind.Object:
                    // ReSharper disable once ForeachCanBeConvertedToQueryUsingAnotherGetEnumerator, LoopCanBeConvertedToQuery
                    foreach (var property in element.EnumerateObject())
                    {
                        if (property.Name.Contains('\0') || !IsStorable(property.Value))
                        {
                            return false;
                        }
                    }

                    return true;
                case JsonValueKind.Array:
                    // ReSharper disable once ForeachCanBeConvertedToQueryUsingAnotherGetEnumerator, LoopCanBeConvertedToQuery
                    foreach (var item in element.EnumerateArray())
                    {
                        if (!IsStorable(item))
                        {
                            return false;
                        }
                    }

                    return true;
                default:
                    return true;
            }
        }
    }
}
