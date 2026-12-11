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

using Jube.Data.Helpers;
using Jube.Process.Abstractions.Models;
using System.ComponentModel;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Repository.CaseNote;
using Jube.Dto.Validation;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.Extensions;
using Jube.Resources;
using Jube.Service.Process;
using Jube.Service.Agent;
using Jube.Data.Query.MarkCaseRiskRecheckQuery;
using Jube.Dto.Options;
using Jube.Service.Agent.Models;
using Jube.Service.CaseDispatch;
using Jube.Service.CaseDispatch.Models;
using Jube.Service.Exceptions.Repository.CaseNote;
using Jube.Service.Observability;
using Jube.Service.Repository.CaseDecisionRequest;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using LinqToDB;
using Jube.Validations.Repository.CaseNote;
using log4net;
using Microsoft.Extensions.Localization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using EngineJsonSerializationHelper = Jube.Engine.Helpers.JsonSerializationHelper;
using RulePoco = Jube.Data.Poco.CaseNote;
using RuleRepository = Jube.Data.Repository.CaseNoteRepository;

namespace Jube.Service.Repository.CaseNote
{
    using EntryPayload = EntityAnalysisModelInstanceEntryPayload;

    public sealed class CaseNoteService
    {
        private static readonly int[] permissions = [1];
        private readonly ILog auditLog;
        private readonly CaseDispatcher dispatcher;
        private readonly DbContext dbContext;
        private readonly CaseRepository caseRepository;
        private readonly CaseWorkflowActionRepository caseWorkflowActionRepository;
        private readonly CaseWorkflowStatusRepository caseWorkflowStatusRepository;
        private readonly EngineJsonSerializationHelper jsonSerializationHelper;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly RuleRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly CaseNoteDtoValidator validator;

        private CaseNoteService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            EngineJsonSerializationHelper jsonSerializationHelper)
        {
            this.dbContext = dbContext;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.jsonSerializationHelper = jsonSerializationHelper;
            repository = new RuleRepository(dbContext, userName);
            dispatcher = new CaseDispatcher(dbContext, userName, tenantRegistryId, dynamicEnvironment, log);
            caseRepository = new CaseRepository(dbContext, userName);
            caseWorkflowActionRepository = new CaseWorkflowActionRepository(dbContext, userName);
            caseWorkflowStatusRepository = new CaseWorkflowStatusRepository(dbContext, userName);
            validator = new CaseNoteDtoValidator(strings);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<CaseNoteService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            EngineJsonSerializationHelper jsonSerializationHelper, CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus, dynamicEnvironment,
                jsonSerializationHelper, LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<CaseNoteService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            EngineJsonSerializationHelper jsonSerializationHelper, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(CaseNoteResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("CaseNote.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseNoteResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"CaseNote.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseNoteResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new CaseNoteService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation, log,
                auditLog, serviceChangeBus, strings, dynamicEnvironment, jsonSerializationHelper);
        }

        [Description("Adds a note to a case, filed against a CaseWorkflowAction; dispatches that action's " +
                     "notification and/or HTTP endpoint, if either is enabled. Notes are append-only -- there is " +
                     "no update or delete. A note written through this tool by an agent is flagged as written by " +
                     "AskJooby, though still authored by the calling user.")]
        [ServiceOperation("CaseNoteInsert", OperationKind.Write, Idempotent = false)]
        public Task<CaseNoteDto> InsertAsync(CaseNoteDto? model, CancellationToken token = default)
        {
            return InsertCoreAsync(model, true, token);
        }

        internal Task<CaseNoteDto> ApplyDecidedAsync(CaseNoteDto model, CancellationToken token = default)
        {
            return InsertCoreAsync(model, false, token);
        }

        private async Task<CaseNoteDto> InsertCoreAsync(CaseNoteDto? model, bool gated, CancellationToken token)
        {
            using var op = OperationScope.Start("CaseNote", "Insert", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"CaseNote.Insert: entry user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("CaseNote.Insert");

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"CaseNote.Insert: validation failed user={userName} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                var existingCase = await caseRepository.GetByIdActiveOnlyAsync(model.CaseId, token)
                    .ConfigureAwait(false);

                if (existingCase is null)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"CaseNote.Insert: caseId={model.CaseId} not found or not visible user={userName}");
                    }

                    throw new NotFoundException(strings[CaseNoteResources.CaseNotFound]);
                }

                var caseWorkflowAction = await caseWorkflowActionRepository
                    .GetByIdActiveOnlyAsync(model.ActionId, token).ConfigureAwait(false);

                if (caseWorkflowAction is null)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"CaseNote.Insert: actionId={model.ActionId} not found user={userName}");
                    }

                    throw new NotFoundException(strings[CaseNoteResources.CaseWorkflowActionNotFound]);
                }

                var caseWorkflowStatus = await caseWorkflowStatusRepository
                    .GetByGuidAsync(existingCase.CaseWorkflowStatusGuid, token).ConfigureAwait(false);

                if (caseWorkflowStatus is null)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"CaseNote.Insert: caseWorkflowStatus for caseId={model.CaseId} not found " +
                                 $"user={userName}");
                    }

                    throw new NotFoundException(strings[CaseNoteResources.CaseWorkflowStatusNotFound]);
                }

                if (caseWorkflowAction.CaseWorkflowId != caseWorkflowStatus.CaseWorkflowId)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"CaseNote.Insert: action {model.ActionId} does not belong to the workflow of " +
                                 $"case {model.CaseId} user={userName}");
                    }

                    throw new NotFoundException(strings[CaseNoteResources.CaseWorkflowActionNotFound]);
                }

                if (gated)
                {
                    var gate = new CaseDecisionGate(dbContext, tenantRegistryId, userName, log,
                        ProcessChangeAnnouncer.For(serviceChangeBus));
                    var binding = await gate.FindBindingAsync(CaseDecisionKind.Note, caseWorkflowAction.Guid, token)
                        .ConfigureAwait(false);

                    if (binding is not null)
                    {
                        throw await gate.RequestAsync(CaseDecisionKind.Note, existingCase, model, binding,
                            new Dictionary<string, object?>
                            {
                                ["actionGuid"] = caseWorkflowAction.Guid.ToString(),
                                ["actionId"] = (long)caseWorkflowAction.Id
                            }, token).ConfigureAwait(false);
                    }
                }

                var poco = CaseNoteMapper.ToPoco(model);
                poco.CaseKey = existingCase.CaseKey;
                poco.CaseKeyValue = existingCase.CaseKeyValue;
                poco.Note = HtmlSanitiser.Sanitise(poco.Note);
                poco.SourceId = (int)(AgentInvocationScope.Active ? CaseNoteSource.AskJooby : CaseNoteSource.User);
                var saved = await repository.InsertAsync(poco, token).ConfigureAwait(false);
                op.Entity(saved.Id);
                op.Subject(saved.CaseId);
                op.Created();

                await ProcessEventEmitter.EmitCaseActivityAsync(dbContext, existingCase.Id,
                    ProcessEventKind.CaseNoteAdded,
                    new Dictionary<string, object>
                    {
                        ["noteId"] = (long)saved.Id,
                        ["actionId"] = (long)caseWorkflowAction.Id,
                        ["actionGuid"] = caseWorkflowAction.Guid.ToString()
                    },
                    userName, token).ConfigureAwait(false);

                if (log.IsInfoEnabled)
                {
                    log.Info($"CaseNote.Insert: created Id={saved.Id} caseId={model.CaseId} user={userName}");
                }

                var actionSource = new DispatchSource(CaseDispatchSourceKind.Action, caseWorkflowAction.Id,
                    caseWorkflowAction.Name ?? string.Empty, caseWorkflowAction.Sql,
                    caseWorkflowAction.EnableNotification == 1, caseWorkflowAction.NotificationTypeId ?? 1,
                    caseWorkflowAction.NotificationDestination, caseWorkflowAction.NotificationSubject,
                    caseWorkflowAction.NotificationBody, caseWorkflowAction.EnableHttpEndpoint == 1,
                    caseWorkflowAction.HttpEndpoint, caseWorkflowAction.HttpEndpointTypeId ?? 1);

                if (actionSource.Wanted && (actionSource.UsesSql || model.Payload is not null))
                {
                    var payload = actionSource.UsesSql
                        ? null
                        : JsonConvert.DeserializeObject<EntryPayload>(existingCase.Json,
                            jsonSerializationHelper.DefaultJsonSerializerSettingsSettings);

                    await dispatcher.DispatchAsync(actionSource,
                        new DispatchCase(existingCase.Id, existingCase.CaseKey, existingCase.CaseKeyValue), null,
                        payload is null
                            ? null
                            : new LegacyRender(text => payload.ReplaceTokens(text),
                                () => PreparePostBodyString(saved, existingCase, caseWorkflowStatus,
                                    caseWorkflowAction, payload)), null, token).ConfigureAwait(false);
                }

                var inserted = CaseNoteMapper.ToDto(saved);
                inserted.Files = [];

                return inserted;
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
            catch (Jube.Service.Exceptions.Repository.Case.DecisionPendingException)
            {
                op.Outcome("pending");
                throw;
            }
            catch (Jube.Service.Exceptions.Repository.Case.DecisionGateUnavailableException)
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
                log.Error($"CaseNote.Insert: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Validates a Case Note without saving it, running every check a create would run, and " +
                     "returns each failure. Nothing is stored or changed.")]
        [ServiceOperation("CaseNoteValidate", OperationKind.Read, Idempotent = true)]
        public async Task<ValidationResultDto> ValidateAsync(
            [Description("The Case Note to validate.")]
            CaseNoteDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseNote", "Validate", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"CaseNote.Validate: entry id={model?.Id} user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("CaseNote.Validate");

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
                log.Error($"CaseNote.Validate: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists case notes for a Case Key/Value pair, newest first -- notes roll up to the key/value " +
                     "combination, not the current Case Id, so they remain visible across the key's full case " +
                     "history.")]
        [ServiceOperation("CaseNoteListByCaseKeyValue", OperationKind.Read, Idempotent = true)]
        public async Task<List<CaseNoteDto>> GetByCaseKeyValueAsync(
            [Description("The case key.")] string key,
            [Description("The case key value.")] string value,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseNote", "GetByCaseKeyValue", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"CaseNote.GetByCaseKeyValue: entry key={key} value={value} user={userName}");
            }

            try
            {
                EnsurePermitted("CaseNote.GetByCaseKeyValue");

                var dtos = CaseNoteMapper.ToDto(
                    await repository.GetByCaseKeyValueAsync(key, value, token).ConfigureAwait(false));

                var files = await CaseNoteAttachmentLoader
                    .LoadAsync(dbContext, userName, key, value, token).ConfigureAwait(false);

                foreach (var dto in dtos)
                {
                    dto.Note = HtmlSanitiser.Sanitise(dto.Note);
                    dto.Files = files.GetValueOrDefault(dto.Id) ?? [];
                }

                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"CaseNote.GetByCaseKeyValue: {dtos.Count} rows key={key} value={value} " +
                              $"user={userName}");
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
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"CaseNote.GetByCaseKeyValue: unexpected failure key={key} value={value} " +
                          $"user={userName}", ex);

                throw;
            }
        }

        [Description("Marks one of the caller's own notes as a finding, or clears the mark. Only the author of a " +
                     "note written by a person can change it; notes written by Jube or AskJooby are read-only. " +
                     "Idempotent.")]
        [ServiceOperation("CaseNoteSetFinding", OperationKind.Write, Idempotent = true)]
        public async Task<CaseNoteDto> SetFindingAsync(CaseNoteFindingRequestDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseNote", "SetFinding", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("CaseNote.SetFinding");

                var existing = await repository.GetByIdAsync(model.Id, token).ConfigureAwait(false);

                var findingCase = existing?.CaseId is null
                    ? null
                    : await caseRepository.GetByIdActiveOnlyAsync(existing.CaseId.Value, token).ConfigureAwait(false);

                if (existing is null || findingCase is null)
                {
                    throw NoteMissing("CaseNote.SetFinding", model.Id);
                }

                EnsureNotLockedByAnother(findingCase, "CaseNote.SetFinding");

                var changed = await repository.SetFindingAsync(model.Id, model.IsFinding, token)
                    .ConfigureAwait(false);

                if (changed == 0)
                {
                    throw NoteMissing("CaseNote.SetFinding", model.Id);
                }

                try
                {
                    await new MarkCaseRiskRecheckQuery(dbContext)
                        .ExecuteAsync([existing.CaseId.GetValueOrDefault()], CaseRiskTrigger.FindingRecorded, token)
                        .ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    log.Error($"CaseNote.SetFinding: the risk of case {existing.CaseId} could not be marked for " +
                              $"recheck user={userName}", ex);
                }

                op.Entity(model.Id);
                op.Subject(existing.CaseId);
                op.Updated();
                existing.IsFinding = model.IsFinding;

                return CaseNoteMapper.ToDto(existing);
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
            catch (CaseLockedException)
            {
                op.Outcome("locked");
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
                log.Error($"CaseNote.SetFinding: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Approves and fixes one Narrative version of a case, or unfixes it. A fixed Narrative is " +
                     "stepped over by the narrative job, so no new version is written while it is fixed, and it is " +
                     "the Narrative the regulatory report uses. Fixing a version replaces any other fixed version " +
                     "of the case. Only a person can do this.")]
        public async Task<CaseNoteDto> FixNarrativeAsync(CaseNoteNarrativeFixRequestDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseNote", "FixNarrative", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("CaseNote.FixNarrative");
                EnsureHuman("CaseNote.FixNarrative");

                var existing = await repository.GetByIdAsync(model.Id, token).ConfigureAwait(false);

                var narrativeCase = existing?.CaseId is null
                    ? null
                    : await caseRepository.GetByIdActiveOnlyAsync(existing.CaseId.Value, token).ConfigureAwait(false);

                if (existing is null || narrativeCase is null || existing.KindId != (int)CaseNoteKind.Narrative)
                {
                    throw NoteMissing("CaseNote.FixNarrative", model.Id);
                }

                EnsureNotLockedByAnother(narrativeCase, "CaseNote.FixNarrative");

                var saved = model.Fixed
                    ? await repository.FixNarrativeAsync(model.Id, token).ConfigureAwait(false)
                    : await repository.UnfixNarrativeAsync(model.Id, token).ConfigureAwait(false);

                if (saved is null)
                {
                    throw NoteMissing("CaseNote.FixNarrative", model.Id);
                }

                if (model.Fixed != existing.FixedDate.HasValue)
                {
                    await WriteNarrativeEventAsync(narrativeCase,
                        model.Fixed
                            ? CaseEventRepository.NarrativeFixedEventTypeId
                            : CaseEventRepository.NarrativeUnfixedEventTypeId, saved, token).ConfigureAwait(false);
                }

                op.Entity(model.Id);
                op.Subject(existing.CaseId);
                op.Updated();

                var dto = CaseNoteMapper.ToDto(saved);
                dto.Files = [];

                return dto;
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
            catch (CaseLockedException)
            {
                op.Outcome("locked");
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
                log.Error($"CaseNote.FixNarrative: unexpected failure user={userName}", ex);
                throw;
            }
        }

        public void AuthoriseNarrativeRefreshAvailability()
        {
            EnsurePermitted("CaseNote.NarrativeRefreshAvailable");
        }

        public async Task<string> AuthoriseNarrativeRefreshAsync(int caseId, bool queueable,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseNote", "RefreshNarrative", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("CaseNote.RefreshNarrative");
                EnsureHuman("CaseNote.RefreshNarrative");

                var refreshCase = await caseRepository.GetByIdActiveOnlyAsync(caseId, token).ConfigureAwait(false);

                if (refreshCase is null)
                {
                    throw NoteMissing("CaseNote.RefreshNarrative", caseId);
                }

                EnsureNotLockedByAnother(refreshCase, "CaseNote.RefreshNarrative");

                if (!queueable)
                {
                    return "unavailable";
                }

                if (await repository.ExistsFixedNarrativeByCaseIdAsync(caseId, token).ConfigureAwait(false))
                {
                    return "fixed";
                }

                await WriteNarrativeEventAsync(refreshCase, CaseEventRepository.NarrativeRefreshRequestedEventTypeId,
                    null, token).ConfigureAwait(false);

                op.Entity(caseId);
                op.Subject(caseId);
                op.Updated();

                return string.Empty;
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
            catch (CaseLockedException)
            {
                op.Outcome("locked");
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
                log.Error($"CaseNote.RefreshNarrative: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private Task<int> WriteNarrativeEventAsync(Data.Poco.Case existingCase, int eventTypeId, RulePoco? note,
            CancellationToken token)
        {
            return dbContext.InsertWithInt32IdentityAsync(new Data.Poco.CaseEvent
            {
                CaseId = existingCase.Id,
                CaseEventTypeId = eventTypeId,
                CaseKey = existingCase.CaseKey,
                CaseKeyValue = existingCase.CaseKeyValue,
                Before = note?.Version.ToString(),
                After = note?.Id.ToString(),
                CreatedUser = userName,
                CreatedDate = DateTime.UtcNow
            }, token: token);
        }

        private void EnsureHuman(string operation)
        {
            if (!AgentInvocationScope.Active)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{operation}: refused, an agent cannot approve a narrative user={userName}");
            }

            throw new ForbiddenException(strings[CaseNoteResources.PermissionDenied], permissions);
        }

        private void EnsureNotLockedByAnother(Data.Poco.Case existingCase, string operation)
        {
            if (!CaseLockCheck.HeldByAnother(existingCase, userName))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{operation}: caseId={existingCase.Id} is locked to another user user={userName}");
            }

            throw new CaseLockedException(strings[CaseNoteResources.CaseLocked]);
        }

        private NotFoundException NoteMissing(string operation, int id)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"{operation}: id={id} not found, not visible or not the caller's own user={userName}");
            }

            return new NotFoundException(strings[CaseNoteResources.NoteNotFound]);
        }

        private string PreparePostBodyString(RulePoco caseNote, Data.Poco.Case existingCase,
            Data.Poco.CaseWorkflowStatus caseWorkflowStatus, Data.Poco.CaseWorkflowAction caseWorkflowAction,
            EntryPayload payload)
        {
            var jObject = JObject.FromObject(caseNote,
                jsonSerializationHelper.ArchiveJsonSerializer);

            jObject["caseWorkflowActionName"] = caseWorkflowAction.Name;

            var caseJObject = JObject.FromObject(existingCase,
                jsonSerializationHelper.ArchiveJsonSerializer);
            caseJObject.Remove("json");
            jObject["case"] = caseJObject;

            caseJObject["caseWorkflowStatus"] = caseWorkflowStatus.Name;

            var payloadJObject = JObject.FromObject(payload,
                jsonSerializationHelper.ArchiveJsonSerializer);

            caseJObject["payload"] = payloadJObject;

            return jObject.ToString();
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.Validate(permissions))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", permissions)}]");
            }

            throw new ForbiddenException(strings[CaseNoteResources.PermissionDenied], permissions);
        }
    }
}