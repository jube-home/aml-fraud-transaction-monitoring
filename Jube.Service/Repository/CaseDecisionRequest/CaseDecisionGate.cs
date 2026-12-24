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
using Jube.Dto.Options;
using Jube.Process.Abstractions.Models;
using Jube.Service.Exceptions;
using Jube.Service.Exceptions.Repository.Case;
using Jube.Service.Process;
using Jube.Service.Process.Models;
using log4net;
using Newtonsoft.Json;
using BindingRow = Jube.Data.Poco.ProcessBinding;
using RequestRow = Jube.Data.Poco.CaseDecisionRequest;
using RulePoco = Jube.Data.Poco.Case;

namespace Jube.Service.Repository.CaseDecisionRequest
{
    public sealed class CaseDecisionGate(
        DbContext dbContext,
        int tenantRegistryId,
        string userName,
        ILog log,
        ProcessChangeAnnouncer? announcer = null)
    {
        public const int MaximumPayloadCharacters = 65_536;

        private readonly CaseDecisionRequestRepository requests = new(dbContext, userName);

        public static string Phrase(CaseDecisionKind kind)
        {
            return kind switch
            {
                CaseDecisionKind.Close => "Closing this case",
                CaseDecisionKind.StatusMove => "Moving this case to another status",
                CaseDecisionKind.Reopen => "Reopening this case",
                CaseDecisionKind.HoldRelease => "Releasing the held payment",
                CaseDecisionKind.HoldRefuse => "Refusing the held payment",
                CaseDecisionKind.Form => "Submitting this form",
                CaseDecisionKind.Note => "Adding this note",
                _ => "Running this macro"
            };
        }

        public static string Name(CaseDecisionKind kind)
        {
            return kind switch
            {
                CaseDecisionKind.Close => "close",
                CaseDecisionKind.StatusMove => "status-move",
                CaseDecisionKind.Reopen => "reopen",
                CaseDecisionKind.HoldRelease => "hold-release",
                CaseDecisionKind.HoldRefuse => "hold-refuse",
                CaseDecisionKind.Form => "form",
                CaseDecisionKind.Note => "note",
                _ => "macro"
            };
        }

        public static ProcessBindingEntityKind EntityKind(CaseDecisionKind kind)
        {
            return kind switch
            {
                CaseDecisionKind.StatusMove => ProcessBindingEntityKind.Status,
                CaseDecisionKind.Form => ProcessBindingEntityKind.Form,
                CaseDecisionKind.Macro => ProcessBindingEntityKind.Macro,
                CaseDecisionKind.Note => ProcessBindingEntityKind.Action,
                _ => ProcessBindingEntityKind.Workflow
            };
        }

        public async Task<BindingRow?> FindBindingAsync(
            CaseDecisionKind kind, Guid entityGuid, CancellationToken token = default)
        {
            var row = await new ProcessBindingRepository(dbContext, tenantRegistryId, userName)
                .GetByEntityAsync((short)EntityKind(kind), entityGuid, (short)kind, token)
                .ConfigureAwait(false);

            return row is { Enabled: true, ModeId: 2 } ? row : null;
        }

        public async Task<BindingRow?> FindHoldBindingAsync(
            CaseDecisionKind kind, Guid? releaseHookGuid, Guid caseWorkflowGuid, CancellationToken token = default)
        {
            var hookRow = releaseHookGuid is { } guid
                ? await new ProcessBindingRepository(dbContext, tenantRegistryId, userName)
                    .GetByEntityAsync((short)ProcessBindingEntityKind.ReleaseHook, guid, (short)kind, token)
                    .ConfigureAwait(false)
                : null;

            return HoldBinding.Choose(hookRow,
                await FindBindingAsync(kind, caseWorkflowGuid, token).ConfigureAwait(false));
        }

        public async Task<ServiceException> RequestAsync(
            CaseDecisionKind kind, RulePoco existing, object model, BindingRow binding,
            IReadOnlyDictionary<string, object?> extra, CancellationToken token = default)
        {
            var engine = ProcessServiceRegistry.Engine;
            var mapper = ProcessServiceRegistry.TenantMapper;
            var phrase = Phrase(kind);

            if (engine is null || mapper is null)
            {
                return new DecisionGateUnavailableException(
                    $"{phrase} needs the process that decides it, and the process engine is not available. " +
                    "Nothing has been changed. Ask an administrator to restore the engine or remove the binding.");
            }

            var payload = JsonConvert.SerializeObject(model);

            if (payload.Length > MaximumPayloadCharacters)
            {
                return new ConflictException("The request is too large to be decided by a process.");
            }

            var request = await requests.InsertPendingAsync(new RequestRow
            {
                TenantRegistryId = tenantRegistryId,
                CaseId = existing.Id,
                KindId = (short)kind,
                PayloadJson = payload,
                FingerprintJson = CaseDecisionFingerprint.Of(existing),
                Requester = userName,
                ExpiresDate = binding.ExpireAfterHours is { } hours ? DateTime.UtcNow.AddHours(hours) : null
            }, token).ConfigureAwait(false);

            if (request is null)
            {
                return await AlreadyPendingAsync(kind, existing.Id, token).ConfigureAwait(false);
            }

            try
            {
                var started = await new ProcessStarter(dbContext, tenantRegistryId, engine, mapper, announcer)
                    .StartAsync(
                        new StartProcessCommand(binding.DefinitionKey, existing.Id.ToString(),
                            $"decision:{request.Guid:N}",
                            Variables(kind, existing, request, extra, binding.RequiredApprovers),
                            userName, null),
                        token).ConfigureAwait(false);

                await requests.AttachInstanceAsync(request.Id, started.InstanceId, token).ConfigureAwait(false);
                announcer?.AnnounceDecision(tenantRegistryId, existing.Id);

                return new DecisionPendingException(
                    $"{phrase} is waiting for review (request {request.Id}). Nothing has been changed yet.",
                    request.Id, (int)kind);
            }
            catch (OperationCanceledException)
            {
                await requests.TransitionAsync(request.Id, CaseDecisionState.Failed, userName,
                    "The request was abandoned before the process that decides it started.", "start_cancelled",
                    CancellationToken.None).ConfigureAwait(false);

                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                await requests.TransitionAsync(request.Id, CaseDecisionState.Failed, userName,
                    "The process that decides this could not be started.", "start_failed",
                    CancellationToken.None).ConfigureAwait(false);

                if (log.IsWarnEnabled)
                {
                    log.Warn($"CaseDecisionGate: process '{binding.DefinitionKey}' did not start for case " +
                             $"{existing.Id} ({ex.GetType().Name}); the {Name(kind)} was refused.");
                }

                return new DecisionGateUnavailableException(
                    $"{phrase} needs the process that decides it, and that process could not be started. " +
                    "Nothing has been changed. Ask an administrator to check the process.", ex);
            }
        }

        private async Task<ServiceException> AlreadyPendingAsync(
            CaseDecisionKind kind, int caseId, CancellationToken token)
        {
            const short pending = (short)CaseDecisionState.Pending;
            var kindId = (short)kind;

            var existing = await requests.GetLastByCaseIdKindIdStateIdAsync(caseId, kindId, pending, token)
                .ConfigureAwait(false);

            return existing is null
                ? new ConflictException($"{Phrase(kind)} is already waiting for review.")
                : new DecisionPendingException(
                    $"{Phrase(kind)} is already waiting for review (request {existing.Id}). Nothing has been changed.",
                    existing.Id, (int)kind);
        }

        private static Dictionary<string, object?> Variables(
            CaseDecisionKind kind, RulePoco existing, RequestRow request, IReadOnlyDictionary<string, object?> extra,
            int requiredApprovers)
        {
            var variables = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["requestId"] = request.Id,
                ["decision"] = Name(kind),
                ["caseId"] = existing.Id,
                ["caseKeyValue"] = existing.CaseKeyValue,
                ["caseWorkflowGuid"] = existing.CaseWorkflowGuid.ToString(),
                ["requester"] = request.Requester,
                ["requiredApprovers"] = requiredApprovers
            };

            foreach (var (name, value) in extra)
            {
                variables[name] = value is string { Length: > 1000 } text ? text[..1000] : value;
            }

            return variables;
        }
    }
}