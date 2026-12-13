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

using Jube.Service.Agent.Models;
using System.ComponentModel;
using FluentValidation.Results;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.ProcessHook;
using Jube.Dto.Repository.ProcessTrigger;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Resources;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessDefinition;
using Jube.Service.Repository.ProcessHook;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.ProcessTrigger
{
    public sealed class ProcessTriggerService
    {
        public const int MaximumDefinitionKeyCharacters = 64;

        private static readonly int[] viewPermissions = [ProcessDefinitionService.AuthorPermission];

        private static readonly Dictionary<short, string> bindingKinds = new()
        {
            [1] = ProcessTriggerResources.BindingWhenForm,
            [2] = ProcessTriggerResources.BindingWhenMacro,
            [3] = ProcessTriggerResources.BindingWhenStatus,
            [4] = ProcessTriggerResources.BindingWhenWorkflow,
            [5] = ProcessTriggerResources.BindingWhenAction,
            [6] = ProcessTriggerResources.BindingWhenModel
        };

        private readonly DbContext dbContext;
        private readonly ILog auditLog;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizerFactory stringLocalizerFactory;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ProcessTriggerService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizerFactory stringLocalizerFactory, IStringLocalizer strings)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.stringLocalizerFactory = stringLocalizerFactory;
            this.strings = strings;
        }

        public static IReadOnlyList<int> RequiredPermissions => viewPermissions;

        public static Task<ProcessTriggerService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<ProcessTriggerService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(ProcessTriggerResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("ProcessTrigger.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessTriggerResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"ProcessTrigger.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessTriggerResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ProcessTriggerService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation,
                log,
                auditLog, serviceChangeBus, stringLocalizerFactory, strings);
        }

        [Description("Lists what starts a process: the hooks and the bindings that name it, with the event or " +
                     "entity each listens to.")]
        [ServiceOperation("ProcessTriggerListByDefinitionKey", OperationKind.Read, Idempotent = true)]
        public async Task<List<ProcessTriggerDto>> ListAsync(
            [Description("The process definition key.")]
            string? definitionKey,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ProcessTrigger", "List", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("ProcessTrigger.List", viewPermissions);

                var key = definitionKey?.Trim() ?? string.Empty;

                if (key.Length is 0 or > MaximumDefinitionKeyCharacters)
                {
                    throw Invalid("DefinitionKey", ProcessTriggerResources.DefinitionKeyLength, "DefinitionKeyLength",
                        MaximumDefinitionKeyCharacters);
                }

                var found = new List<ProcessTriggerDto>();

                var hooks = await new ProcessHookRepository(dbContext, tenantRegistryId, userName)
                    .GetByDefinitionKeyUnboundOrderByIdAsync(key, token).ConfigureAwait(false);

                found.AddRange(hooks.Select(hook =>
                {
                    var kind = (ProcessEventKind)hook.EventKindId;
                    var eventName = ProcessEventCatalogue.Name(kind);

                    var summary = hook.ModeId == (short)ProcessHookMode.Correlate
                        ? string.Format(strings[ProcessTriggerResources.HookSummaryCorrelate], hook.MessageName,
                            eventName)
                        : string.Format(strings[ProcessTriggerResources.HookSummaryStart], eventName);

                    return new ProcessTriggerDto((int)ProcessTriggerKind.Hook, hook.Id, hook.Name, summary,
                        hook.EventKindId, hook.ModeId, hook.MessageName, hook.ScopeId, hook.Enabled);
                }));

                var bindings = await new ProcessBindingRepository(dbContext, tenantRegistryId, userName)
                    .GetByDefinitionKeyOrderByIdAsync(key, token).ConfigureAwait(false);

                found.AddRange(bindings.Select(binding =>
                {
                    var when = strings[bindingKinds.GetValueOrDefault(binding.EntityKindId,
                        ProcessTriggerResources.BindingWhenOther)].Value;

                    return new ProcessTriggerDto((int)ProcessTriggerKind.Binding, binding.Id,
                        strings[ProcessTriggerResources.BindingName],
                        string.Format(strings[binding.DecisionKindId == 0
                            ? ProcessTriggerResources.BindingSummaryStart
                            : ProcessTriggerResources.BindingSummaryDecide], when), 0, binding.ModeId, null, null,
                        binding.Enabled);
                }));

                op.Rows(found.Count);

                return found;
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
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ProcessTrigger.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Adds a hook that starts a process when a platform event happens, from the process's own " +
                     "page. Use ProcessHookSave for a hook that correlates a message.")]
        [ServiceOperation("ProcessTriggerAddHook", OperationKind.Write)]
        public async Task<ProcessHookDto> AddHookAsync(
            [Description(
                "The trigger: the process definition key, the event kind, an optional scope, the variable mapping and whether it is enabled.")]
            ProcessTriggerRequestDto request,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ProcessTrigger", "AddHook", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                if (!ProcessEventCatalogue.IsDeclared((ProcessEventKind)request.EventKindId))
                {
                    throw Invalid("EventKindId", ProcessTriggerResources.EventKindInvalid, "EventKindInvalid");
                }

                var eventName = ProcessEventCatalogue.Name((ProcessEventKind)request.EventKindId);
                var key = request.DefinitionKey?.Trim() ?? string.Empty;
                var name =
                    $"{(request.ModeId == (int)ProcessHookMode.Correlate ? "Message" : "Start")} {key} on {eventName}";

                var hooks = await ProcessHookService.CreateAsync(dbContext, userName, log, stringLocalizerFactory,
                        serviceChangeBus, auditLog, token)
                    .ConfigureAwait(false);

                return await hooks.SaveAsync(new ProcessHookDto
                {
                    Name = name.Length > ProcessHookService.MaximumNameCharacters
                        ? name[..ProcessHookService.MaximumNameCharacters]
                        : name,
                    EventKind = request.EventKindId,
                    ScopeId = request.ScopeId,
                    Mode = request.ModeId,
                    DefinitionKey = key,
                    MessageName = request.MessageName
                }, token).ConfigureAwait(false);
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
                log.Error($"ProcessTrigger.AddHook: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private void EnsurePermitted(string op, int[] required)
        {
            if (permissionValidation.ActiveUser && permissionValidation.Validate(required))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", required)}]");
            }

            throw new ForbiddenException(strings[ProcessTriggerResources.PermissionDenied], required);
        }

        private DtoValidationException Invalid(string propertyName, string resourceKey, string errorCode,
            params object[] arguments)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"ProcessTrigger: validation failed user={userName} props=[{propertyName}] code={errorCode}");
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