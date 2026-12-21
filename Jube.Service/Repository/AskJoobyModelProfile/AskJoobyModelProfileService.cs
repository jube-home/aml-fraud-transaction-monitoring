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
using Jube.Cryptography.Interfaces;
using Jube.Data.Context;
using Jube.Data.Helpers.Exceptions;
using Jube.Data.Repository;
using Jube.Dto.Repository.AskJoobyModelProfile;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Concurrency;
using Jube.Service.Exceptions.Repository.AskJoobyModelProfile;
using Jube.Service.Observability;
using Jube.Service.Query.AskJoobyBenchmark;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.Repository.AskJoobyModelProfile;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.AskJoobyModelProfile
{
    public sealed class AskJoobyModelProfileService
    {
        private static readonly int[] permissions = [];
        private readonly ILog auditLog;
        private readonly AskJoobyBenchmarkInstanceRepository instances;
        private readonly IModelProfileKeyStore keys;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly AskJoobyModelProfileRepository profiles;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly AskJoobyModelProfileDtoValidator validator;
        private readonly AskJoobyModelProfileKeyDtoValidator keyValidator;

        private AskJoobyModelProfileService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings, IModelProfileKeyStore keys)
        {
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.keys = keys;
            profiles = new AskJoobyModelProfileRepository(dbContext, userName);
            instances = new AskJoobyBenchmarkInstanceRepository(dbContext);
            validator = new AskJoobyModelProfileDtoValidator(profiles, strings, EndpointRefusalKey);
            keyValidator = new AskJoobyModelProfileKeyDtoValidator(strings);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static bool RequiresLandlord => true;

        public static Task<AskJoobyModelProfileService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            IModelProfileKeyStore keys, CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus, keys,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<AskJoobyModelProfileService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            IModelProfileKeyStore keys, ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(AskJoobyModelProfileResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException(strings[AskJoobyModelProfileResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                throw new NotAuthenticatedException(strings[AskJoobyModelProfileResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new AskJoobyModelProfileService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings, keys);
        }

        [Description("Lists the model profiles: each a candidate model and the endpoint it is served from, with how " +
                     "it is asked to reason, the memory it needs and its prices. Keys are never returned, only " +
                     "whether one is set.")]
        [ServiceOperation("AskJoobyModelProfileList", OperationKind.Read, Idempotent = true)]
        public Task<List<AskJoobyModelProfileDto>> ListAsync(CancellationToken token = default)
        {
            return RunAsync("List", async op =>
            {
                var rows = await profiles.GetAsync(token).ConfigureAwait(false);
                op.Rows(rows.Count);

                return rows.Select(AskJoobyModelProfileMapper.ToDto).ToList();
            });
        }

        [Description("Returns one model profile by its numeric identifier.")]
        [ServiceOperation("AskJoobyModelProfileGet", OperationKind.Read, Idempotent = true)]
        public Task<AskJoobyModelProfileDto> GetAsync(
            [Description("Numeric identifier of the model profile.")]
            int id,
            CancellationToken token = default)
        {
            return RunAsync("Get", async _ =>
                AskJoobyModelProfileMapper.ToDto(await profiles.GetByIdAsync(id, token).ConfigureAwait(false)
                                                 ?? throw NotFound()));
        }

        [Description("Returns one model profile by its guid.")]
        [ServiceOperation("AskJoobyModelProfileGetByGuid", OperationKind.Read, Idempotent = true)]
        public Task<AskJoobyModelProfileDto> GetByGuidAsync(
            [Description("The guid of the model profile.")]
            Guid guid,
            CancellationToken token = default)
        {
            return RunAsync("GetByGuid", async _ =>
                AskJoobyModelProfileMapper.ToDto(await profiles.GetByGuidAsync(guid, token).ConfigureAwait(false)
                                                 ?? throw NotFound()));
        }

        [Description("Checks a model profile without saving it and returns the findings, one per field that is not " +
                     "acceptable. An empty list means it would be accepted.")]
        [ServiceOperation("AskJoobyModelProfileValidate", OperationKind.Read, Idempotent = true)]
        public Task<List<string>> ValidateAsync(
            [Description("The model profile to check. Leave the guid empty for a new profile.")]
            AskJoobyModelProfileDto model,
            CancellationToken token = default)
        {
            return RunAsync("Validate", async _ =>
            {
                var result = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                return result.Errors.Select(e => $"{e.PropertyName}: {e.ErrorMessage}").ToList();
            });
        }

        [Description("Creates a model profile. The key is not part of it: set it afterwards with its own operation " +
                     "in the page. Returns the profile as saved.")]
        [ServiceOperation("AskJoobyModelProfileCreate", OperationKind.Write)]
        public Task<AskJoobyModelProfileDto> CreateAsync(
            [Description(
                "The model profile. Name, endpoint ending at the version segment, and model name are required.")]
            AskJoobyModelProfileDto model,
            CancellationToken token = default)
        {
            return RunAsync("Create", async op =>
            {
                model.Id = 0;
                model.Guid = Guid.Empty;

                await ValidateOrThrowAsync(model, token).ConfigureAwait(false);

                var inserted = await UniqueViolation.GuardAsync(
                        () => profiles.InsertAsync(AskJoobyModelProfileMapper.ToPoco(model), token),
                        r => new DtoValidationException(r), strings[AskJoobyModelProfileResources.NameNotUnique])
                    .ConfigureAwait(false);

                op.Entity(inserted.Id);
                op.Created();

                return AskJoobyModelProfileMapper.ToDto(inserted);
            });
        }

        [Description("Changes a model profile. Runs already requested keep the values they were started with.")]
        [ServiceOperation("AskJoobyModelProfileUpdate", OperationKind.Write, Idempotent = true)]
        public Task<AskJoobyModelProfileDto> UpdateAsync(
            [Description("The model profile with its guid and the new values.")]
            AskJoobyModelProfileDto model,
            CancellationToken token = default)
        {
            return RunAsync("Update", async op =>
            {
                var existing = await profiles.GetByGuidAsync(model.Guid, token).ConfigureAwait(false)
                               ?? throw NotFound();

                await ValidateOrThrowAsync(model, token).ConfigureAwait(false);

                var poco = AskJoobyModelProfileMapper.ToPoco(model);
                poco.Id = existing.Id;

                var updated = await profiles.UpdateAsync(poco, token).ConfigureAwait(false) ?? throw NotFound();

                op.Entity(updated.Id);
                op.Updated();

                return AskJoobyModelProfileMapper.ToDto(updated);
            });
        }

        [Description(
            "Removes a model profile and the key stored for it. Refused while a run of it is pending or running.")]
        [ServiceOperation("AskJoobyModelProfileDelete", OperationKind.Delete, Idempotent = true, Destructive = true)]
        public Task<bool> DeleteAsync(
            [Description("The guid of the model profile.")]
            Guid guid,
            CancellationToken token = default)
        {
            return RunAsync("Delete", async op =>
            {
                var existing = await profiles.GetByGuidAsync(guid, token).ConfigureAwait(false) ?? throw NotFound();

                if (await instances.ExistsPendingOrRunningForProfileAsync(existing.Id, token).ConfigureAwait(false))
                {
                    throw new ConflictException(strings[AskJoobyModelProfileResources.ProfileHasActiveRun]);
                }

                await profiles.DeleteAsync(guid, token).ConfigureAwait(false);

                op.Entity(existing.Id);
                op.Deleted();

                return true;
            });
        }

        public Task<AskJoobyModelProfileDto> SetApiKeyAsync(Guid guid, AskJoobyModelProfileKeyDto model,
            CancellationToken token = default)
        {
            return RunAsync("SetApiKey", async op =>
            {
                var existing = await profiles.GetByGuidAsync(guid, token).ConfigureAwait(false) ?? throw NotFound();

                var result = await keyValidator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!result.IsValid)
                {
                    throw new DtoValidationException(result);
                }

                await profiles.UpdateProtectedApiKeyAsync(existing.Id, keys.Protect(model.ApiKey!, existing.Guid),
                    userName, token).ConfigureAwait(false);

                op.Entity(existing.Id);
                op.Updated();

                return AskJoobyModelProfileMapper.ToDto(await profiles.GetByIdAsync(existing.Id, token)
                    .ConfigureAwait(false) ?? throw NotFound());
            });
        }

        public Task<AskJoobyModelProfileDto> ClearApiKeyAsync(Guid guid, CancellationToken token = default)
        {
            return RunAsync("ClearApiKey", async op =>
            {
                var existing = await profiles.GetByGuidAsync(guid, token).ConfigureAwait(false) ?? throw NotFound();

                await profiles.UpdateProtectedApiKeyAsync(existing.Id, null!, userName, token).ConfigureAwait(false);

                op.Entity(existing.Id);
                op.Updated();

                return AskJoobyModelProfileMapper.ToDto(await profiles.GetByIdAsync(existing.Id, token)
                    .ConfigureAwait(false) ?? throw NotFound());
            });
        }

        private static string? EndpointRefusalKey(string? endpoint)
        {
            return CandidateEndpoint.Check(endpoint) switch
            {
                Query.AskJoobyBenchmark.Models.EndpointRefusal.None => null,
                Query.AskJoobyBenchmark.Models.EndpointRefusal.Scheme => AskJoobyModelProfileResources.EndpointScheme,
                Query.AskJoobyBenchmark.Models.EndpointRefusal.UserInfo => AskJoobyModelProfileResources
                    .EndpointUserInfo,
                Query.AskJoobyBenchmark.Models.EndpointRefusal.Query => AskJoobyModelProfileResources.EndpointQuery,
                Query.AskJoobyBenchmark.Models.EndpointRefusal.Route => AskJoobyModelProfileResources.EndpointRoute,
                _ => AskJoobyModelProfileResources.EndpointNotAbsolute
            };
        }

        private NotFoundException NotFound()
        {
            return new NotFoundException(strings[AskJoobyModelProfileResources.ProfileNotFound]);
        }

        private async Task ValidateOrThrowAsync(AskJoobyModelProfileDto model, CancellationToken token)
        {
            var result = await validator.ValidateAsync(model, token).ConfigureAwait(false);

            if (result.IsValid)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"AskJoobyModelProfile: validation failed user={userName} " +
                         $"props=[{string.Join(",", result.Errors.Select(e => e.PropertyName).Distinct())}]");
            }

            throw new DtoValidationException(result);
        }

        private async Task<T> RunAsync<T>(string operation, Func<OperationScope, Task<T>> body)
        {
            using var op = OperationScope.Start("AskJoobyModelProfile", operation, userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted($"AskJoobyModelProfile.{operation}");

                return await body(op).ConfigureAwait(false);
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
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (ConflictException)
            {
                op.Outcome("conflict");
                throw;
            }
            catch (VersionConflictException)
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
                log.Error($"AskJoobyModelProfile.{operation}: unexpected failure user={userName}", ex);
                throw;
            }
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

            throw new ForbiddenException(strings[AskJoobyModelProfileResources.PermissionDenied], permissions);
        }
    }
}