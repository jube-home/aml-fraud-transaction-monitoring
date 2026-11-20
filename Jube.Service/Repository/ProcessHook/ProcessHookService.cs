/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.ComponentModel;
using System.Text.RegularExpressions;
using Jube.Data.Context;
using LinqToDB;
using LinqToDB.Async;
using Jube.Service.Agent.Models;
using Jube.Data.Repository;
using Jube.Dto.Repository.ProcessHook;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Observability;
using Jube.Service.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.ProcessHook;
using log4net;
using HookRow = Jube.Data.Poco.ProcessHook;

namespace Jube.Service.Repository.ProcessHook
{
    public sealed class ProcessHookService
    {
        public const int AdministerPermission = 85;
        public const int MaximumNameCharacters = ProcessHookDtoValidator.MaximumNameCharacters;

        private static readonly int[] administerPermissions = [AdministerPermission];
        private static readonly Regex variableName = new("^[A-Za-z][A-Za-z0-9_]{0,63}$", RegexOptions.Compiled);

        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly ProcessHookRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ProcessHookService(
            DbContext dbContext, string userName, int tenantRegistryId, PermissionValidation permissionValidation,
            ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            repository = new ProcessHookRepository(dbContext, tenantRegistryId, userName);
        }

        public static IReadOnlyList<int> RequiredPermissions => administerPermissions;

        public static Task<ProcessHookService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, serviceChangeBus, LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<ProcessHookService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException("The request is not authenticated.");
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                throw new NotAuthenticatedException("The request is not authenticated.");
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ProcessHookService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation,
                log, auditLog, serviceChangeBus);
        }

        [Description("Lists the platform events a process hook can listen to and the variables each event exposes to the process it starts. Read-only.")]
        [ServiceOperation("ProcessHookListEvents", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessEventDto>> ListEventsAsync(CancellationToken token = default)
        {
            return RunAsync("ListEvents", administerPermissions, _ => Task.FromResult(ProcessEventCatalogue.Kinds
                .Select(kind => new ProcessEventDto
                {
                    Kind = (int)kind,
                    Name = ProcessEventCatalogue.Name(kind),
                    Variables = [.. ProcessEventCatalogue.Variables(kind)]
                }).ToList()));
        }

        [Description("Lists the process hooks: which event starts which process, the variable mapping, whether it is enabled, and its start rate and concurrency caps. Read-only.")]
        [ServiceOperation("ProcessHookList", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessHookDto>> ListAsync(CancellationToken token = default)
        {
            return RunAsync("List", administerPermissions, async op =>
            {
                var rows = await repository.ListAsync(token).ConfigureAwait(false);

                op.Rows(rows.Count);

                return await ToDtosAsync(rows, token).ConfigureAwait(false);
            });
        }

        public Task<ProcessHookDto> GetAsync(int id, CancellationToken token = default)
        {
            return RunAsync("Get", administerPermissions, async op =>
            {
                var row = await RequireAsync(id, token).ConfigureAwait(false);

                op.Entity(row.Id);

                return (await ToDtosAsync([row], token).ConfigureAwait(false))[0];
            });
        }

        public Task<ProcessHookDto> SaveAsync(ProcessHookDto request, CancellationToken token = default)
        {
            return RunAsync("Save", administerPermissions, async op =>
            {
                await ValidateAsync(request, token).ConfigureAwait(false);

                if (request.Id != 0 && (await RequireAsync(request.Id, token).ConfigureAwait(false)).BindingId is not null)
                {
                    throw new ConflictException(
                        "This hook is managed by a process binding on a form, macro or status. Change the binding instead.");
                }

                HookRow row;

                if (request.Id == 0)
                {
                    row = new HookRow();
                    Apply(row, request);
                    row = await repository.InsertAsync(row, token).ConfigureAwait(false);
                    op.Created();
                }
                else
                {
                    row = await RequireAsync(request.Id, token).ConfigureAwait(false);
                    Apply(row, request);
                    await repository.UpdateAsync(row, token).ConfigureAwait(false);
                    op.Updated();
                }

                op.Entity(row.Id);

                return (await ToDtosAsync([row], token).ConfigureAwait(false))[0];
            });
        }

        public Task DeleteAsync(int id, CancellationToken token = default)
        {
            return RunAsync("Delete", administerPermissions, async op =>
            {
                if ((await RequireAsync(id, token).ConfigureAwait(false)).BindingId is not null)
                {
                    throw new ConflictException(
                        "This hook is managed by a process binding on a form, macro or status. Remove the binding instead.");
                }

                await RequireAsync(id, token).ConfigureAwait(false);
                await repository.DeleteAsync(id, token).ConfigureAwait(false);

                op.Entity(id);
                op.Deleted();

                return true;
            });
        }

        private async Task ValidateAsync(ProcessHookDto request, CancellationToken token)
        {
            var name = request.Name?.Trim() ?? string.Empty;

            if (name.Length is 0 || name.Length > MaximumNameCharacters)
            {
                throw new ValidationException($"Name must be 1 to {MaximumNameCharacters} characters.");
            }

            var kind = (ProcessEventKind)request.EventKind;

            if (!ProcessEventCatalogue.IsDeclared(kind))
            {
                throw new ValidationException("EventKind is not a declared event.");
            }

            if (request.Mode is not (1 or 2))
            {
                throw new ValidationException("Mode must be 1 to start or 2 to correlate a message.");
            }

            if (request.Mode == (int)ProcessHookMode.Correlate
                && (string.IsNullOrWhiteSpace(request.MessageName) || request.MessageName.Trim().Length > ProcessHookDtoValidator.MaximumMessageNameCharacters))
            {
                throw new ValidationException($"A correlating hook needs a MessageName of up to {ProcessHookDtoValidator.MaximumMessageNameCharacters} characters.");
            }

            if (request.MaxStartsPerMinute is < 1 or > ProcessHookDtoValidator.MaximumStartsPerMinute)
            {
                throw new ValidationException($"MaxStartsPerMinute must be from 1 to {ProcessHookDtoValidator.MaximumStartsPerMinute}.");
            }

            if (request.MaxConcurrentInstances is < 1 or > ProcessHookDtoValidator.MaximumConcurrentInstances)
            {
                throw new ValidationException($"MaxConcurrentInstances must be from 1 to {ProcessHookDtoValidator.MaximumConcurrentInstances}.");
            }

            if (request.CompletionPolicy is not (0 or 1))
            {
                throw new ValidationException("CompletionPolicy must be 0 (nothing) or 1 (the case may not be closed while it runs).");
            }

            if (request.CompletionPolicy != 0 && request.Mode != (int)ProcessHookMode.Start)
            {
                throw new ValidationException("Only a hook that starts a process can hold a case until it completes.");
            }

            var exposed = ProcessEventCatalogue.Variables(kind);

            foreach (var (target, source) in request.VariableMapping ?? [])
            {
                if (!variableName.IsMatch(target) || target.StartsWith("jube", StringComparison.OrdinalIgnoreCase))
                {
                    throw new ValidationException($"The mapped variable name '{target}' is not allowed.");
                }

                if (!exposed.Contains(source, StringComparer.Ordinal))
                {
                    throw new ValidationException(
                        $"The event does not expose '{source}'. It exposes: {string.Join(", ", exposed)}.");
                }
            }

            var definition = await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                .GetByKeyAsync((byte)ProcessDefinitionKind.Bpmn, request.DefinitionKey?.Trim() ?? string.Empty, token)
                .ConfigureAwait(false);

            if (definition is null)
            {
                throw new ValidationException($"There is no process with the key '{request.DefinitionKey}'.");
            }

            var approved = await new ProcessDefinitionVersionRepository(dbContext, userName)
                .GetLatestApprovedAsync(definition.Id, token).ConfigureAwait(false);

            if (approved is null)
            {
                throw new ConflictException(
                    $"The process '{definition.DefinitionKey}' has no approved version, so a hook cannot name it.");
            }
        }

        private static void Apply(HookRow row, ProcessHookDto request)
        {
            row.Name = request.Name.Trim();
            row.EventKindId = (short)request.EventKind;
            row.ScopeId = request.ScopeId;
            row.ModeId = (short)request.Mode;
            row.DefinitionKey = request.DefinitionKey.Trim();
            row.MessageName = request.Mode == (int)ProcessHookMode.Correlate ? request.MessageName!.Trim() : null;
            row.VariableMappingJson = request.VariableMapping is { Count: > 0 }
                ? Newtonsoft.Json.JsonConvert.SerializeObject(request.VariableMapping)
                : null;
            row.ReEntrant = request.ReEntrant;
            row.Enabled = request.Enabled;
            row.DedupePerBusinessKey = request.DedupePerBusinessKey;
            row.MaxStartsPerMinute = request.MaxStartsPerMinute;
            row.MaxConcurrentInstances = request.MaxConcurrentInstances;
            row.CompletionPolicyId = (short)request.CompletionPolicy;
        }

        private async Task<List<ProcessHookDto>> ToDtosAsync(IReadOnlyCollection<HookRow> rows, CancellationToken token)
        {
            var names = await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                .NamesByKeysAsync(rows.Select(r => r.DefinitionKey).ToList(), token).ConfigureAwait(false);

            return rows.Select(row =>
            {
                var dto = ToDto(row);

                dto.DefinitionName = names.GetValueOrDefault(row.DefinitionKey);

                return dto;
            }).ToList();
        }

        private static ProcessHookDto ToDto(HookRow row)
        {
            return new ProcessHookDto
            {
                Id = row.Id,
                Name = row.Name,
                EventKind = row.EventKindId,
                ScopeId = row.ScopeId,
                Mode = row.ModeId,
                DefinitionKey = row.DefinitionKey,
                MessageName = row.MessageName,
                VariableMapping = ProcessEventVariables.ParseMapping(row.VariableMappingJson)
                    .ToDictionary(pair => pair.Key, pair => pair.Value),
                ReEntrant = row.ReEntrant,
                Enabled = row.Enabled,
                DedupePerBusinessKey = row.DedupePerBusinessKey,
                MaxStartsPerMinute = row.MaxStartsPerMinute,
                MaxConcurrentInstances = row.MaxConcurrentInstances,
                CompletionPolicy = row.CompletionPolicyId,
                ManagedByBinding = row.BindingId is not null
            };
        }

        private async Task<HookRow> RequireAsync(int id, CancellationToken token)
        {
            return await repository.GetByIdAsync(id, token).ConfigureAwait(false)
                   ?? throw new NotFoundException($"There is no process hook {id}.");
        }

        private async Task<T> RunAsync<T>(string operation, int[] required, Func<OperationScope, Task<T>> action)
        {
            using var op = OperationScope.Start("ProcessHook", operation, userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                if (!permissionValidation.ActiveUser || !permissionValidation.Validate(required))
                {
                    throw new ForbiddenException("The permission needed for this is not held.", required);
                }

                return await action(op).ConfigureAwait(false);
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
            catch (ValidationException)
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
                log.Error($"ProcessHook.{operation}: unexpected failure user={userName}", ex);
                throw;
            }
        }
    }
}
