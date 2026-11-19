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

using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Repository.ProcessHook;
using Jube.Dto.Repository.ProcessTrigger;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Repository.ProcessDefinition;
using Jube.Service.Repository.ProcessHook;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using LinqToDB;
using LinqToDB.Async;
using log4net;

namespace Jube.Service.Repository.ProcessTrigger
{
    public sealed class ProcessTriggerService
    {
        private static readonly int[] viewPermissions = [ProcessDefinitionService.AuthorPermission];

        private static readonly Dictionary<short, string> bindingKinds = new()
        {
            [1] = "a case form is submitted",
            [2] = "a case macro is run",
            [3] = "a case moves into a status",
            [4] = "a case workflow does something",
            [5] = "a note is added with an action",
            [6] = "a model change is sent for approval"
        };

        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ProcessTriggerService(
            DbContext dbContext, string userName, int tenantRegistryId, PermissionValidation permissionValidation,
            ILog log, IServiceChangeBus serviceChangeBus)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.serviceChangeBus = serviceChangeBus;
        }

        public static async Task<ProcessTriggerService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException("The request is not authenticated.");
            }

            var tenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, userName, token)
                .ConfigureAwait(false) ?? throw new NotAuthenticatedException("The request is not authenticated.");

            return new ProcessTriggerService(dbContext, userName, tenant,
                await PermissionValidation.CreateAsync(dbContext, userName, log, token).ConfigureAwait(false), log,
                serviceChangeBus);
        }

        public async Task<List<ProcessTriggerDto>> ListAsync(string definitionKey, CancellationToken token = default)
        {
            if (!permissionValidation.ActiveUser || !permissionValidation.Validate(viewPermissions))
            {
                throw new ForbiddenException("The permission needed for this is not held.", viewPermissions);
            }

            var key = definitionKey?.Trim() ?? string.Empty;

            if (key.Length is 0 or > 64)
            {
                throw new ValidationException("A process key of up to 64 characters is needed.");
            }

            var found = new List<ProcessTriggerDto>();

            var hooks = await dbContext.ProcessHook
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0 && w.DefinitionKey == key
                            && w.BindingId == null)
                .OrderBy(o => o.Id).ToListAsync(token).ConfigureAwait(false);

            foreach (var hook in hooks)
            {
                var kind = (ProcessEventKind)hook.EventKindId;
                var eventName = ProcessEventCatalogue.Name(kind);

                var summary = hook.ModeId == (short)ProcessHookMode.Correlate
                    ? $"Wakes a waiting instance with the message '{hook.MessageName}' when: {eventName}."
                    : $"Starts a new instance when: {eventName}.";

                found.Add(new ProcessTriggerDto("hook", hook.Id, hook.Name, summary, hook.EventKindId, hook.ModeId,
                    hook.MessageName, hook.ScopeId, hook.Enabled));
            }

            var bindings = await dbContext.ProcessBinding
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0 && w.DefinitionKey == key)
                .OrderBy(o => o.Id).ToListAsync(token).ConfigureAwait(false);

            foreach (var binding in bindings)
            {
                var when = bindingKinds.GetValueOrDefault(binding.EntityKindId, "its entity is used");

                found.Add(new ProcessTriggerDto("binding", binding.Id, "Binding", binding.DecisionKindId == 0
                        ? $"Starts a new instance when {when}."
                        : $"Decides what happens when {when}.", 0, binding.ModeId, null, null, binding.Enabled));
            }

            return found;
        }

        public async Task<ProcessHookDto> AddHookAsync(ProcessTriggerRequestDto request, CancellationToken token = default)
        {
            if (!ProcessEventCatalogue.IsDeclared((ProcessEventKind)request.EventKind))
            {
                throw new ValidationException("EventKind is not a declared event.");
            }

            var eventName = ProcessEventCatalogue.Name((ProcessEventKind)request.EventKind);
            var key = request.DefinitionKey?.Trim() ?? string.Empty;
            var name = $"{(request.Mode == (int)ProcessHookMode.Correlate ? "Message" : "Start")} {key} on {eventName}";

            var hooks = await ProcessHookService.CreateAsync(dbContext, userName, log, serviceChangeBus, token)
                .ConfigureAwait(false);

            return await hooks.SaveAsync(new ProcessHookDto
            {
                Name = name.Length > ProcessHookService.MaximumNameCharacters
                    ? name[..ProcessHookService.MaximumNameCharacters]
                    : name,
                EventKind = request.EventKind,
                ScopeId = request.ScopeId,
                Mode = request.Mode,
                DefinitionKey = key,
                MessageName = request.MessageName
            }, token).ConfigureAwait(false);
        }
    }
}
