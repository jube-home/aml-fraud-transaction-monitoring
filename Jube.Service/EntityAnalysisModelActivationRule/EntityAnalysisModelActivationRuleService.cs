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

using Jube.Data.Helpers.Exceptions;
using System.ComponentModel;
using FluentValidation;
using Jube.Data.Context;
using Jube.Data.Naming;
using Jube.Data.Repository;
using Jube.Dto.EntityAnalysisModelActivationRule;
using Jube.Dto.Filter;
using Jube.Dto.Query.EntityAnalysisModelInvocationContext;
using Jube.Dto.Repository.ProcessBinding;
using Jube.Dto.RuleExecution;
using Jube.Dto.Validation;
using Jube.Parser;
using Jube.Parser.Dependency.Models;
using Jube.Resources;
using Jube.Service.Agent;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.EntityAnalysisModelActivationRule;
using Jube.Service.Exceptions.EntityApproval;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.Dependency;
using Jube.Validations.EntityAnalysisModelActivationRule;
using Jube.Validations.RuleScript;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.EntityAnalysisModelActivationRule
{
    using ActivationRulePoco = Data.Poco.EntityAnalysisModelActivationRule;
    using Jube.Data.Query.GetApprovedBpmnProcessDefinitionNamesQuery;
    using Jube.Process.Abstractions;
    using Jube.Process.Abstractions.Models;

    public sealed class EntityAnalysisModelActivationRuleService
    {
        private const int MaxListTake = 200;
        private static readonly int[] listPermissions = [17];
        private static readonly int[] readPermissions = [17];
        private static readonly int[] writePermissions = [17];
        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ModelEntityDeleteValidator deleteValidator;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly EntityAnalysisModelActivationRuleRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly EntityAnalysisModelActivationRuleDtoValidator validator;

        private EntityAnalysisModelActivationRuleService(DbContext dbContext, string userName,
            int tenantRegistryId, PermissionValidation permissionValidation, ILog log, ILog auditLog,
            IServiceChangeBus serviceChangeBus, IStringLocalizer strings, IStringLocalizer dependencyStrings)
        {
            this.dbContext = dbContext;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            repository = new EntityAnalysisModelActivationRuleRepository(dbContext, userName);

            validator = new EntityAnalysisModelActivationRuleDtoValidator(repository, strings,
                new RuleScriptParser(dbContext, tenantRegistryId),
                new EntityAnalysisModelResponseElevationRangeRepository(dbContext, userName),
                async (key, cancellation) =>
                    (await new GetApprovedBpmnProcessDefinitionNamesQuery(dbContext, tenantRegistryId)
                        .ExecuteAsync(cancellation).ConfigureAwait(false))
                    .Any(a => string.Equals(a.DefinitionKey, key, StringComparison.Ordinal)),
                async (key, cancellation) =>
                    (await new GetApprovedBpmnProcessDefinitionNamesQuery(dbContext, tenantRegistryId)
                        .ExecuteAsync(cancellation).ConfigureAwait(false))
                    .Where(a => string.Equals(a.DefinitionKey, key, StringComparison.Ordinal))
                    .All(a => ProcessTypeRules.IsOffered(a.ProcessTypeId, ProcessOfferPlace.ActivationRule)));

            deleteValidator = new ModelEntityDeleteValidator(dbContext, tenantRegistryId, userName,
                dependencyStrings);
        }

        public static IReadOnlyList<int> ListPermissions => listPermissions;
        public static IReadOnlyList<int> ReadPermissions => readPermissions;
        public static IReadOnlyList<int> WritePermissions => writePermissions;

        public static Task<EntityAnalysisModelActivationRuleService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<EntityAnalysisModelActivationRuleService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(EntityAnalysisModelActivationRuleResources));
            var dependencyStrings = stringLocalizerFactory.Create(typeof(ModelDependencyResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("EntityAnalysisModelActivationRule.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(
                    strings[EntityAnalysisModelActivationRuleResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"EntityAnalysisModelActivationRule.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(
                    strings[EntityAnalysisModelActivationRuleResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new EntityAnalysisModelActivationRuleService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings, dependencyStrings);
        }

        [Description("Lists every Activation Rule visible to the calling user's tenant. Unbounded -- intended " +
                     "for the administrative page, not for agent tooling (use the bounded list operation " +
                     "instead).")]
        public async Task<List<EntityAnalysisModelActivationRuleDto>> GetAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelActivationRule", "List", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelActivationRule.List: entry user={userName}");
            }

            try
            {
                EnsurePermitted(listPermissions, "EntityAnalysisModelActivationRule.List");

                var dtos = EntityAnalysisModelActivationRuleMapper.ToDto(await repository.GetAsync(token)
                    .ConfigureAwait(false));
                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"EntityAnalysisModelActivationRule.List: {dtos.Count} rows user={userName}");
                }

                return dtos;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");

                if (log.IsDebugEnabled)
                {
                    log.Debug($"EntityAnalysisModelActivationRule.List: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityAnalysisModelActivationRule.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists Activation Rules belonging to the given Model, ordered by Id, scoped to the " +
                     "calling user's tenant.")]
        [ServiceOperation("EntityAnalysisModelActivationRuleGetByEntityAnalysisModelId", OperationKind.Read,
            Idempotent = true)]
        public async Task<List<EntityAnalysisModelActivationRuleDto>> GetByEntityAnalysisModelIdAsync(
            [Description("Numeric identifier of the parent Model.")]
            int entityAnalysisModelId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelActivationRule", "ListByEntityAnalysisModelId",
                userName, tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"EntityAnalysisModelActivationRule.ListByEntityAnalysisModelId: entry entityAnalysisModelId={entityAnalysisModelId} user={userName}");
            }

            try
            {
                EnsurePermitted(readPermissions, "EntityAnalysisModelActivationRule.ListByEntityAnalysisModelId");

                var dtos = EntityAnalysisModelActivationRuleMapper.ToDto(await repository
                    .GetByEntityAnalysisModelIdOrderByIdDescAsync(entityAnalysisModelId, token)
                    .ConfigureAwait(false));
                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug(
                        $"EntityAnalysisModelActivationRule.ListByEntityAnalysisModelId: {dtos.Count} rows entityAnalysisModelId={entityAnalysisModelId} user={userName}");
                }

                return dtos;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");

                if (log.IsDebugEnabled)
                {
                    log.Debug(
                        $"EntityAnalysisModelActivationRule.ListByEntityAnalysisModelId: cancelled entityAnalysisModelId={entityAnalysisModelId} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error(
                    $"EntityAnalysisModelActivationRule.ListByEntityAnalysisModelId: unexpected failure entityAnalysisModelId={entityAnalysisModelId} user={userName}",
                    ex);

                throw;
            }
        }

        [Description(
            "Lists the approved BPMN process definitions of the calling user's tenant, by definition key and " +
            "name, that an Activation Rule can start when it fires.")]
        [ServiceOperation("EntityAnalysisModelActivationRuleProcesses", OperationKind.Read, Idempotent = true)]
        public async Task<List<ProcessBindingProcessDto>> ProcessesAsync(CancellationToken token = default)
        {
            EnsurePermitted(readPermissions, "EntityAnalysisModelActivationRule.Processes");

            var approved = await new GetApprovedBpmnProcessDefinitionNamesQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(token).ConfigureAwait(false);

            return
            [
                .. approved
                    .Where(item => ProcessTypeRules.IsOffered(item.ProcessTypeId, ProcessOfferPlace.ActivationRule))
                    .Select(item => new ProcessBindingProcessDto
                    {
                        DefinitionKey = item.DefinitionKey,
                        Name = string.IsNullOrWhiteSpace(item.Name) ? item.DefinitionKey : item.Name,
                        ProcessTypeId = item.ProcessTypeId
                    })
            ];
        }

        [Description("Returns one Activation Rule by its numeric identifier, scoped to the calling user's " +
                     "tenant. Returns null when the row does not exist or is not visible to the caller.")]
        [ServiceOperation("EntityAnalysisModelActivationRuleGet", OperationKind.Read, Idempotent = true)]
        public async Task<EntityAnalysisModelActivationRuleDto?> GetByIdAsync(
            [Description("Numeric identifier of the Activation Rule.")]
            int id,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelActivationRule", "Get", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelActivationRule.Get: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted(readPermissions, "EntityAnalysisModelActivationRule.Get");
                var activationRule = await repository.GetByIdAsync(id, token).ConfigureAwait(false);

                if (activationRule == null)
                {
                    if (log.IsDebugEnabled)
                    {
                        log.Debug(
                            $"EntityAnalysisModelActivationRule.Get: id={id} not found or not visible to tenant user={userName}");
                    }

                    return null;
                }

                op.Entity(activationRule.Id);

                return EntityAnalysisModelActivationRuleMapper.ToDto(activationRule);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");

                if (log.IsDebugEnabled)
                {
                    log.Debug($"EntityAnalysisModelActivationRule.Get: cancelled id={id} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityAnalysisModelActivationRule.Get: unexpected failure id={id} user={userName}", ex);
                throw;
            }
        }

        [Description("Returns one Activation Rule by its Guid, scoped to the calling user's " +
                     "tenant. Returns null when the row does not exist or is not visible to the caller.")]
        [ServiceOperation("EntityAnalysisModelActivationRuleGetByGuid", OperationKind.Read, Idempotent = true)]
        public async Task<EntityAnalysisModelActivationRuleDto?> GetByGuidAsync(
            [Description("Globally-addressable Guid of the Activation Rule.")]
            Guid guid,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelActivationRule", "GetByGuid", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelActivationRule.GetByGuid: entry guid={guid} user={userName}");
            }

            try
            {
                EnsurePermitted(readPermissions, "EntityAnalysisModelActivationRule.GetByGuid");
                var activationRule = await repository.GetByGuidAsync(guid, token).ConfigureAwait(false);

                if (activationRule == null)
                {
                    if (log.IsDebugEnabled)
                    {
                        log.Debug(
                            $"EntityAnalysisModelActivationRule.GetByGuid: guid={guid} not found or not visible to tenant user={userName}");
                    }

                    return null;
                }

                op.Entity(activationRule.Id);

                return EntityAnalysisModelActivationRuleMapper.ToDto(activationRule);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");

                if (log.IsDebugEnabled)
                {
                    log.Debug($"EntityAnalysisModelActivationRule.GetByGuid: cancelled guid={guid} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error(
                    $"EntityAnalysisModelActivationRule.GetByGuid: unexpected failure guid={guid} user={userName}", ex);

                throw;
            }
        }

        [Description("Lists Activation Rules for the caller's tenant, ordered by id, capped at 'take' rows " +
                     "(max 200). If 'more' is true, call again with 'afterId' set to the last returned Id to " +
                     "continue.")]
        [ServiceOperation("EntityAnalysisModelActivationRuleList", OperationKind.Read, Idempotent = true)]
        public async Task<PagedResult<EntityAnalysisModelActivationRuleDto>> ListAsync(
            [Description("Maximum number of rows to return; clamped to 200.")]
            int take = 50,
            [Description("When set, only rows with an Id greater than this value are returned (keyset paging).")]
            int? afterId = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelActivationRule", "ListPaged", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            var clampedTake = Math.Clamp(take, 1, MaxListTake);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"EntityAnalysisModelActivationRule.ListPaged: entry take={clampedTake} afterId={afterId} user={userName}");
            }

            try
            {
                EnsurePermitted(listPermissions, "EntityAnalysisModelActivationRule.ListPaged");

                var ordered = (await repository.GetAsync(token).ConfigureAwait(false))
                    .OrderBy(o => o.Id)
                    .Where(w => !afterId.HasValue || w.Id > afterId.Value)
                    .ToList();

                var page = ordered.Take(clampedTake).ToList();

                op.Rows(page.Count);

                return new PagedResult<EntityAnalysisModelActivationRuleDto>(
                    EntityAnalysisModelActivationRuleMapper.ToDto(page));
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");

                if (log.IsDebugEnabled)
                {
                    log.Debug($"EntityAnalysisModelActivationRule.ListPaged: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityAnalysisModelActivationRule.ListPaged: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists the fields a query builder JSON filter over Activation Rules may " +
                     "use, with each field's type, the operators allowed for it and what it " +
                     "means. Use them as rule ids in EntityAnalysisModelActivationRuleFilter " +
                     "and EntityAnalysisModelActivationRuleCount.")]
        [ServiceOperation("EntityAnalysisModelActivationRuleFilterFields", OperationKind.Read, Idempotent = true)]
        public async Task<List<FilterFieldDto>> FilterFieldsAsync(
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelActivationRule", "FilterFields", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelActivationRule.FilterFields: entry user={userName}");
            }

            try
            {
                EnsurePermitted(listPermissions, "EntityAnalysisModelActivationRule.FilterFields");
                await Task.CompletedTask.ConfigureAwait(false);
                var result = DtoFilter.Fields<EntityAnalysisModelActivationRuleDto>();
                op.Rows(result.Count);

                return result;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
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
                log.Error($"EntityAnalysisModelActivationRule.FilterFields: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Returns the Activation Rules in the caller's tenant matching query " +
                     "builder JSON (the same format as the rule builder, over the fields from " +
                     "EntityAnalysisModelActivationRuleFilterFields), ordered by id and capped " +
                     "at 'take' rows (max 200). If 'more' is true, call again with 'afterId' " +
                     "set to the last returned Id to continue. Invalid JSON is not an error: " +
                     "Valid is false and Errors gives each problem with its JSON path. " +
                     "Rules whose name starts with Example on the demonstration model are worked " +
                     "examples of the rule language; filter Description for the construct wanted.")]
        [ServiceOperation("EntityAnalysisModelActivationRuleFilter", OperationKind.Read, Idempotent = true)]
        public async Task<FilterResultDto<EntityAnalysisModelActivationRuleDto>> FilterAsync(
            [Description(
                "Query builder JSON selecting the Activation Rules, using the fields from EntityAnalysisModelActivationRuleFilterFields; empty selects all.")]
            string? builderJson = null,
            [Description("Maximum number of rows to return; clamped to 200.")]
            int take = 50,
            [Description("When set, only rows with an Id greater than this value are returned (keyset paging).")]
            int? afterId = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelActivationRule", "Filter", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"EntityAnalysisModelActivationRule.Filter: entry take={take} afterId={afterId} user={userName}");
            }

            try
            {
                EnsurePermitted(listPermissions, "EntityAnalysisModelActivationRule.Filter");

                var rows = EntityAnalysisModelActivationRuleMapper.ToDto(await repository.GetAsync(token)
                    .ConfigureAwait(false));

                var result = DtoFilter.Filter(rows, builderJson, take, afterId, d => d.Id);
                op.Rows(result.Items.Count);

                return result;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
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
                log.Error($"EntityAnalysisModelActivationRule.Filter: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Counts the Activation Rules in the caller's tenant matching query builder " +
                     "JSON (over the fields from EntityAnalysisModelActivationRuleFilterFields; " +
                     "empty counts all), optionally broken down by the values of one field. " +
                     "Invalid JSON is not an error: Valid is false and Errors gives each " +
                     "problem with its JSON path.")]
        [ServiceOperation("EntityAnalysisModelActivationRuleCount", OperationKind.Read, Idempotent = true)]
        public async Task<FilterCountResultDto> CountAsync(
            [Description(
                "Query builder JSON selecting the Activation Rules, using the fields from EntityAnalysisModelActivationRuleFilterFields; empty selects all.")]
            string? builderJson = null,
            [Description(
                "A field from EntityAnalysisModelActivationRuleFilterFields to count the matching rows by, e.g. Active; empty for a single total.")]
            string? groupBy = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelActivationRule", "Count", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelActivationRule.Count: entry groupBy={groupBy} user={userName}");
            }

            try
            {
                EnsurePermitted(listPermissions, "EntityAnalysisModelActivationRule.Count");

                var rows = EntityAnalysisModelActivationRuleMapper.ToDto(await repository.GetAsync(token)
                    .ConfigureAwait(false));

                var result = DtoFilter.Count(rows, builderJson, groupBy);
                op.Rows(result.Count);

                return result;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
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
                log.Error($"EntityAnalysisModelActivationRule.Count: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Registers a new Activation Rule under a Model in the caller's tenant. Not idempotent -- " +
                     "calling twice creates two rows. The rule is not loaded by the engine until a checker " +
                     "approves the version this creates.")]
        [ServiceOperation("EntityAnalysisModelActivationRuleCreate", OperationKind.Write, Idempotent = false)]
        public async Task<EntityAnalysisModelActivationRuleDto> InsertAsync(
            [Description("The Activation Rule to create.")]
            EntityAnalysisModelActivationRuleDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelActivationRule", "Create", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelActivationRule.Create: entry user={userName} name={model?.Name}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                model.Id = 0;
                EnsurePermitted(writePermissions, "EntityAnalysisModelActivationRule.Create");
                EscapeTokens(model);

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"EntityAnalysisModelActivationRule.Create: validation failed user={userName} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                var toInsert = EntityAnalysisModelActivationRuleMapper.ToPoco(model);
                toInsert.EvaluationCounter = 0;
                toInsert.ActivationCounter = 0;
                toInsert.ForcedActivationCounter = 0;
                toInsert.ActivationCounterDate = null;

                var saved = await repository.InsertAsync(toInsert, token).ConfigureAwait(false);

                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Created();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"EntityAnalysisModelActivationRule.Create: created Id={saved.Id} name={saved.Name} " +
                        $"user={userName}");
                }

                return EntityAnalysisModelActivationRuleMapper.ToDto(saved);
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

                if (log.IsDebugEnabled)
                {
                    log.Debug($"EntityAnalysisModelActivationRule.Create: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"EntityAnalysisModelActivationRule.Create: unexpected failure user={userName} " +
                          $"name={model?.Name}", ex);

                throw;
            }
        }

        [Description("Saves one chosen threshold variant of an Activation Rule as a new Shadow rule. The new rule " +
                     "copies the settings of the base rule, takes the tuned coder rule text with the placeholder " +
                     "replaced by the chosen value, is named after the base rule with ' shadow <value>' added and stored as a token, so " +
                     "'Rule shadow 2500.5' is saved as 'Rule_shadow_2500_5', " +
                     "is Active and Shadow (it records what it would have done without changing the response), " +
                     "and is created through the same path as any new Activation Rule, so it goes through " +
                     "approval before it runs. Calling it twice with the same value creates a second rule, so " +
                     "it is not idempotent. Refused when the rule text does not contain the placeholder, when " +
                     "the value is not a plain number, or when the base rule is not found.")]
        [ServiceOperation("EntityAnalysisModelActivationRuleSaveShadowVariant", OperationKind.Write,
            Idempotent = false)]
        public async Task<ShadowVariantResultDto> SaveShadowVariantAsync(
            [Description("The base rule, the tuned rule text, the placeholder in it and the chosen value.")]
            ShadowVariantRequestDto? request,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsurePermitted(writePermissions, "EntityAnalysisModelActivationRule.SaveShadowVariant");

            if (string.IsNullOrEmpty(request.Placeholder) || string.IsNullOrWhiteSpace(request.RuleText)
                                                          || !request.RuleText.Contains(request.Placeholder,
                                                              StringComparison.Ordinal))
            {
                throw new ArgumentException("The rule text must contain the placeholder.");
            }

            if (!decimal.TryParse(request.Value, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out _))
            {
                throw new ArgumentException("The chosen value must be a plain number.");
            }

            var baseRule = await GetByIdAsync(request.BaseRuleId, token).ConfigureAwait(false)
                           ?? throw new NotFoundException("The rule the variant is based on was not found.");

            var suffix = $" shadow {request.Value.Trim()}";
            var baseName = baseRule.Name ?? string.Empty;
            const int limit = 256;

            baseRule.Id = 0;
            baseRule.Guid = Guid.Empty;
            baseRule.Name = (baseName.Length + suffix.Length > limit ? baseName[..(limit - suffix.Length)] : baseName)
                            + suffix;
            baseRule.RuleScriptTypeId = 2;
            baseRule.CoderRuleScript = request.RuleText.Replace(request.Placeholder, request.Value.Trim(),
                StringComparison.Ordinal);
            baseRule.BuilderRuleScript = string.Empty;
            baseRule.Json = string.Empty;
            baseRule.Shadow = true;
            baseRule.Active = true;
            baseRule.Locked = false;
            baseRule.EnableReprocessing = false;

            var saved = await InsertAsync(baseRule, token).ConfigureAwait(false);

            return new ShadowVariantResultDto { Id = saved.Id, Guid = saved.Guid, Name = saved.Name ?? string.Empty };
        }

        [Description("Validates an Activation Rule without saving it, running every check a create (Id 0) or " +
                     "an update (any other Id) would run, and returns each failure. Nothing is stored or " +
                     "changed.")]
        [ServiceOperation("EntityAnalysisModelActivationRuleValidate", OperationKind.Read, Idempotent = true)]
        public async Task<ValidationResultDto> ValidateAsync(
            [Description("The Activation Rule to validate.")]
            EntityAnalysisModelActivationRuleDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelActivationRule", "Validate", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelActivationRule.Validate: entry id={model?.Id} user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted(writePermissions, "EntityAnalysisModelActivationRule.Validate");
                EscapeTokens(model);

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);
                op.Rows(results.Errors.Count);

                return ValidationResultMapper.ToDto(results);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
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
                log.Error($"EntityAnalysisModelActivationRule.Validate: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Parses and compiles the rule text of an Activation Rule against its Entity Analysis Model " +
                     "as the engine would, without saving anything, and returns each error with its line " +
                     "and position in the rule text. Cheaper than a full validation; use it to iterate on " +
                     "rule text.")]
        [ServiceOperation("EntityAnalysisModelActivationRuleParseRule", OperationKind.Read, Idempotent = true)]
        public async Task<ValidationResultDto> ParseRuleAsync(
            [Description(
                "The Activation Rule whose rule text is parsed; only the model id, the rule script type and the " +
                "rule text are read.")]
            EntityAnalysisModelActivationRuleDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelActivationRule", "ParseRule", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelActivationRule.ParseRule: entry id={model?.Id} user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted(writePermissions, "EntityAnalysisModelActivationRule.ParseRule");

                var results = await validator.ValidateAsync(model,
                    o => o.IncludeRuleSets(RuleScriptParser.RuleSetName), token).ConfigureAwait(false);

                op.Rows(results.Errors.Count);

                return ValidationResultMapper.ToDto(results);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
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
                log.Error($"EntityAnalysisModelActivationRule.ParseRule: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Runs an Activation Rule against an invocation context exactly as the engine would compile and " +
                     "call it, without saving the rule or storing anything, and returns the result, any runtime " +
                     "error, how long it took and which names it read, flagging any the context leaves unset. " +
                     "Build the context with the EntityAnalysisModelInvocationContext operations.")]
        [ServiceOperation("EntityAnalysisModelActivationRuleExecute", OperationKind.Read, Idempotent = true)]
        public async Task<RuleExecutionResultDto> ExecuteAsync(
            [Description(
                "The Activation Rule to run; only the model id, the rule script type and the rule text are read.")]
            EntityAnalysisModelActivationRuleDto? model,
            [Description("The invocation context to run it against, built for the same model.")]
            EntityAnalysisModelInvocationContextDto? context,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelActivationRule", "Execute", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelActivationRule.Execute: entry id={model?.Id} user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                ArgumentNullException.ThrowIfNull(context);
                EnsurePermitted(writePermissions, "EntityAnalysisModelActivationRule.Execute");

                var result = await RuleExecutor.ExecuteAsync(dbContext, tenantRegistryId,
                    model.EntityAnalysisModelId, RuleParse.ActivationRule,
                    model.RuleScriptTypeId == 1 ? model.BuilderRuleScript : model.CoderRuleScript,
                    model.RuleScriptTypeId == 1 ? "BuilderRuleScript" : "CoderRuleScript",
                    null, false, context, token).ConfigureAwait(false);

                op.Rows(result.Errors.Count);

                return result;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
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
                log.Error($"EntityAnalysisModelActivationRule.Execute: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Turns query builder JSON (the rule builder's own format: a group with condition AND or OR, " +
                     "an optional not, and rules of id, operator and value) into the rule text the browser's rule " +
                     "builder would produce for an Activation Rule, and checks it parses and compiles against the model. " +
                     "Field ids are completion names from CompletionsGetByEntityAnalysisModelIdParseTypeId with " +
                     "parse type 5. Returns the rule text to save as BuilderRuleScript with the JSON as Json and " +
                     "RuleScriptTypeId 1, or each problem with its JSON path. Nothing is saved.")]
        [ServiceOperation("EntityAnalysisModelActivationRuleBuildRuleFromBuilderJson", OperationKind.Read,
            Idempotent = true)]
        public async Task<BuilderRuleResultDto> BuildRuleFromBuilderJsonAsync(
            [Description("Id of the Entity Analysis Model the rule belongs to.")]
            int entityAnalysisModelId,
            [Description("The query builder JSON, e.g. {\"condition\":\"AND\",\"rules\":[{\"id\":\"Payload.Amount\"," +
                         "\"operator\":\"greater\",\"value\":100}]}.")]
            string? builderJson,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelActivationRule", "BuildRuleFromBuilderJson",
                userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted(writePermissions, "EntityAnalysisModelActivationRule.BuildRuleFromBuilderJson");

                var result = await BuilderRuleComposer.ComposeAsync(dbContext, tenantRegistryId,
                    entityAnalysisModelId, RuleParse.ActivationRule, builderJson, token).ConfigureAwait(false);

                op.Rows(result.Errors.Count);

                return result;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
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

                log.Error(
                    $"EntityAnalysisModelActivationRule.BuildRuleFromBuilderJson: unexpected failure user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Updates an existing Activation Rule in the caller's tenant, identified by its Id. " +
                     "Idempotent -- repeating the same update has no further effect beyond incrementing Version. " +
                     "The engine keeps running the last approved version until a checker approves the new one.")]
        [ServiceOperation("EntityAnalysisModelActivationRuleUpdate", OperationKind.Write, Idempotent = true)]
        public async Task<EntityAnalysisModelActivationRuleDto> UpdateAsync(
            [Description("The Activation Rule to update. Id selects the row; identity/tenant/audit fields are " +
                         "server-owned and ignored.")]
            EntityAnalysisModelActivationRuleDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelActivationRule", "Update", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelActivationRule.Update: entry id={model?.Id} user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted(writePermissions, "EntityAnalysisModelActivationRule.Update");
                EscapeTokens(model);

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"EntityAnalysisModelActivationRule.Update: validation failed id={model.Id} " +
                                 $"user={userName} props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                ActivationRulePoco saved;

                try
                {
                    saved = await repository
                        .UpdateAsync(EntityAnalysisModelActivationRuleMapper.ToPoco(model), token)
                        .ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"EntityAnalysisModelActivationRule.Update: id={model.Id} not found, locked, deleted, or not visible to tenant user={userName}");
                    }

                    throw new NotFoundException("The Activation Rule was not found.", ex);
                }

                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"EntityAnalysisModelActivationRule.Update: Id={saved.Id} version->{saved.Version} user={userName}");
                }

                return EntityAnalysisModelActivationRuleMapper.ToDto(saved);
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
                op.Outcome("notfound");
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

                if (log.IsDebugEnabled)
                {
                    log.Debug($"EntityAnalysisModelActivationRule.Update: cancelled id={model?.Id} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error(
                    $"EntityAnalysisModelActivationRule.Update: unexpected failure id={model?.Id} user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Deletes an Activation Rule in the caller's tenant by its Id. Reversible at the data " +
                     "level, but treat as destructive -- the Activation Rule immediately stops being evaluated " +
                     "on transaction invocation.")]
        [ServiceOperation("EntityAnalysisModelActivationRuleDelete", OperationKind.Delete, Idempotent = true,
            Destructive = true)]
        public async Task DeleteAsync(
            [Description("Numeric identifier of the Activation Rule to delete.")]
            int id,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelActivationRule", "Delete", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelActivationRule.Delete: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted(writePermissions, "EntityAnalysisModelActivationRule.Delete");

                try
                {
                    var existing = await repository.GetByIdAsync(id, token).ConfigureAwait(false);

                    if (existing != null)
                    {
                        var dependents = await deleteValidator
                            .ValidateAsync(
                                new ModelEntityDelete(ModelEntityKind.ActivationRule, id,
                                    existing.EntityAnalysisModelId),
                                token)
                            .ConfigureAwait(false);

                        if (!dependents.IsValid)
                        {
                            throw new DtoValidationException(dependents);
                        }
                    }

                    await repository.DeleteAsync(id, token).ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"EntityAnalysisModelActivationRule.Delete: id={id} not found, locked, already deleted, or not visible to tenant user={userName}");
                    }

                    throw new NotFoundException("The Activation Rule was not found.", ex);
                }

                op.Entity(id);
                op.Deleted();

                if (log.IsInfoEnabled)
                {
                    log.Info($"EntityAnalysisModelActivationRule.Delete: soft-deleted Id={id} user={userName}");
                }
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
                op.Outcome("notfound");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");

                if (log.IsDebugEnabled)
                {
                    log.Debug($"EntityAnalysisModelActivationRule.Delete: cancelled id={id} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"EntityAnalysisModelActivationRule.Delete: unexpected failure id={id} user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Resets the ActivationCounter and EvaluationCounter of an Activation Rule in the caller's " +
                     "tenant to zero. Idempotent, but treat as destructive -- the counter history is not " +
                     "reversible.")]
        [ServiceOperation("EntityAnalysisModelActivationRuleReset", OperationKind.Write, Idempotent = true,
            Destructive = true)]
        public async Task ResetCounterAsync(
            [Description("Numeric identifier of the Activation Rule whose counters are to be reset.")]
            int id,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelActivationRule", "Reset", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelActivationRule.Reset: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted(writePermissions, "EntityAnalysisModelActivationRule.Reset");

                try
                {
                    await repository.ResetCounterAsync(id, token).ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"EntityAnalysisModelActivationRule.Reset: id={id} not found, locked, deleted, or not visible to tenant user={userName}");
                    }

                    throw new NotFoundException("The Activation Rule was not found.", ex);
                }

                op.Entity(id);
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info($"EntityAnalysisModelActivationRule.Reset: counters reset Id={id} user={userName}");
                }
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("notfound");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");

                if (log.IsDebugEnabled)
                {
                    log.Debug($"EntityAnalysisModelActivationRule.Reset: cancelled id={id} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"EntityAnalysisModelActivationRule.Reset: unexpected failure id={id} user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Resubmits a rejected Activation Rule for approval again, unchanged, opening a fresh " +
                     "approval cycle without requiring an edit. Use after a rejection was explained and the " +
                     "maker still wants the same change (including a delete) approved.")]
        [ServiceOperation("EntityAnalysisModelActivationRuleResubmit", OperationKind.Write, Idempotent = false)]
        public async Task<EntityAnalysisModelActivationRuleDto> ResubmitAsync(
            [Description("Numeric identifier of the Activation Rule to resubmit.")]
            int id,
            [Description("Optional note explaining why this is being resubmitted.")]
            string? note = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelActivationRule", "Resubmit", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);
            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelActivationRule.Resubmit: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted(writePermissions, "EntityAnalysisModelActivationRule.Resubmit");

                ActivationRulePoco saved;
                try
                {
                    saved = await repository.ResubmitAsync(id, note, token).ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    throw new NotFoundException("The Activation Rule was not found.", ex);
                }
                catch (InvalidOperationException ex)
                {
                    throw Refused(ex.Message);
                }

                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"EntityAnalysisModelActivationRule.Resubmit: Id={saved.Id} version->{saved.Version} user={userName}");
                }

                return EntityAnalysisModelActivationRuleMapper.ToDto(saved);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("notfound");
                throw;
            }
            catch (ApprovalRefusedException)
            {
                op.Outcome("refused");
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
                log.Error($"EntityAnalysisModelActivationRule.Resubmit: unexpected failure id={id} user={userName}",
                    ex);
                throw;
            }
        }

        [Description("Retracts a rejected Activation Rule, restoring it to its last approved version (including " +
                     "undeleting it, if the rejected change was a delete) without opening a new approval cycle. " +
                     "Use when the maker agrees with the rejection and wants to abandon the change.")]
        [ServiceOperation("EntityAnalysisModelActivationRuleRetract", OperationKind.Write, Idempotent = false)]
        public async Task<EntityAnalysisModelActivationRuleDto> RetractAsync(
            [Description("Numeric identifier of the Activation Rule to retract.")]
            int id,
            [Description("Optional note explaining why this is being retracted.")]
            string? note = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelActivationRule", "Retract", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);
            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelActivationRule.Retract: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted(writePermissions, "EntityAnalysisModelActivationRule.Retract");

                ActivationRulePoco saved;
                try
                {
                    saved = await repository.RetractAsync(id, note, token: token).ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    throw new NotFoundException("The Activation Rule was not found.", ex);
                }
                catch (InvalidOperationException ex)
                {
                    throw Refused(ex.Message);
                }

                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"EntityAnalysisModelActivationRule.Retract: Id={saved.Id} version->{saved.Version} user={userName}");
                }

                return EntityAnalysisModelActivationRuleMapper.ToDto(saved);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("notfound");
                throw;
            }
            catch (ApprovalRefusedException)
            {
                op.Outcome("refused");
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
                log.Error($"EntityAnalysisModelActivationRule.Retract: unexpected failure id={id} user={userName}",
                    ex);
                throw;
            }
        }

        private static ApprovalRefusedException Refused(string message)
        {
            return new ApprovalRefusedException(message, [message]);
        }

        private static void EscapeTokens(EntityAnalysisModelActivationRuleDto model)
        {
            model.Name = TokenName.Escape(model.Name);

            if (model.OverrideKey != null)
            {
                model.OverrideKey = TokenName.Escape(model.OverrideKey);
            }

            if (model.CaseKey != null)
            {
                model.CaseKey = TokenName.Escape(model.CaseKey);
            }

            if (model.ResponseElevationKey != null)
            {
                model.ResponseElevationKey = TokenName.Escape(model.ResponseElevationKey);
            }
        }

        private void EnsurePermitted(int[] specs, string op)
        {
            if (permissionValidation.Validate(specs))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", specs)}]");
            }

            throw new ForbiddenException(strings[EntityAnalysisModelActivationRuleResources.PermissionDenied],
                specs);
        }
    }
}