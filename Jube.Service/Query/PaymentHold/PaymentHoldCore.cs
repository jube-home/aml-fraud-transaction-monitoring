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

using Jube.Case;
using Jube.Case.Outbound;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetModelHoldTransactionsQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models.Hold;
using Jube.Dto.Hold;
using Jube.Dto.Options;
using Jube.Resources;
using Jube.Service.Exceptions.Query.CaseHold;
using Jube.Service.Query.CaseHold.Models;
using Jube.Service.Query.PaymentHold.Models;
using log4net;
using Microsoft.Extensions.Localization;
using CaseRow = Jube.Data.Poco.Case;

namespace Jube.Service.Query.PaymentHold
{
    internal sealed class PaymentHoldCore
    {
        private const string Area = "PaymentHold";
        private static readonly TimeSpan hookTimeout = TimeSpan.FromSeconds(15);
        private readonly ArchiveRepository archiveRepository;
        private readonly DbContext dbContext;
        private readonly CaseWorkflowDispatchRepository dispatchRepository;
        private readonly DynamicEnvironment.DynamicEnvironment dynamicEnvironment;
        private readonly GuardedHttpEndpoint guardedHttp;
        private readonly EntityAnalysisModelReleaseHookRepository hookRepository;
        private readonly ILog log;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        public PaymentHoldCore(DbContext dbContext, string userName, int tenantRegistryId, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, DynamicEnvironment.DynamicEnvironment dynamicEnvironment)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.log = log;
            strings = stringLocalizerFactory.Create(typeof(CaseHoldResources));
            this.dynamicEnvironment = dynamicEnvironment;
            guardedHttp = GuardedHttpEndpoint.For(dynamicEnvironment);
            archiveRepository = new ArchiveRepository(dbContext);
            dispatchRepository = new CaseWorkflowDispatchRepository(dbContext, tenantRegistryId, userName);
            hookRepository = new EntityAnalysisModelReleaseHookRepository(dbContext, tenantRegistryId);
        }

        public async Task<List<EntityAnalysisModelReleaseHook>> HooksAsync(int entityAnalysisModelId,
            CancellationToken token)
        {
            var approved = await hookRepository.GetApprovedByEntityAnalysisModelIdOrderByIdAsync(
                entityAnalysisModelId, token).ConfigureAwait(false);

            return [.. approved.Where(w => w.Active == 1)];
        }

        public async Task<PaymentHoldOutcome> DecideAsync(PaymentHoldCommand command, CancellationToken token)
        {
            var owned = await new GetModelHoldTransactionsQuery(dbContext).ExecuteAsync(command.EntityAnalysisModelId,
                    tenantRegistryId, null, null, null, null, command.EntityAnalysisModelInstanceEntryGuid,
                    token: token)
                .ConfigureAwait(false);

            if (owned.Count == 0)
            {
                return new PaymentHoldOutcome(new HoldUpdate(null, null), null, null);
            }

            HoldLegFailure? failure = null;
            int? httpStatus = null;

            var update = await archiveRepository.UpdateHoldAsync(command.EntityAnalysisModelInstanceEntryGuid,
                async hold =>
                {
                    if (hold.StateId != (int)ResponseHoldState.Held)
                    {
                        throw new HoldStateException(strings[CaseHoldResources.NotHeld]);
                    }

                    var now = DateTime.UtcNow;
                    var url = command.Release ? command.Hook?.ReleaseUrl : command.Hook?.RefuseUrl;
                    var leg = !string.IsNullOrWhiteSpace(url)
                        ? await CallAsync(command, hold, token).ConfigureAwait(false)
                        : null;

                    if (leg != null)
                    {
                        hold.Legs.Add(leg.Leg);
                        httpStatus = leg.Leg.HttpStatus;

                        if (leg.Failure != null)
                        {
                            failure = leg.Failure;

                            return hold;
                        }
                    }

                    hold.StateId = (int)(command.Release ? ResponseHoldState.Released : ResponseHoldState.Refused);
                    hold.Decision = new ResponseHoldDecision
                    {
                        Actor = command.Actor,
                        Date = now,
                        Reason = command.Reason.Trim(),
                        ReleaseHookId = command.Hook?.Id,
                        ReleaseHookName = command.Hook?.Name,
                        HttpStatus = httpStatus,
                        OriginId = (int)command.Origin,
                        RequestId = command.RequestId,
                        Approvers = command.Approvers,
                        CaseId = command.Case?.Id
                    };

                    return hold;
                }, token).ConfigureAwait(false);

            if (failure == null && update.Archive != null && update.Hold != null)
            {
                update = await NotifyAsync(command, update).ConfigureAwait(false);
            }

            return new PaymentHoldOutcome(update, failure, httpStatus);
        }

        private async Task<HoldUpdate> NotifyAsync(PaymentHoldCommand command, HoldUpdate decided)
        {
            try
            {
                var hold = decided.Hold!;
                var message = command.Hook == null
                    ? null
                    : HoldNotificationComposer.Compose(command.Hook, command.Release,
                        ValuesOf(command, hold, command.Release ? "release" : "refuse"));

                if (message == null)
                {
                    return decided;
                }

                var leg = await SendAsync(command, message).ConfigureAwait(false);

                var noted = await archiveRepository.UpdateHoldAsync(command.EntityAnalysisModelInstanceEntryGuid,
                    current =>
                    {
                        current.Legs.Add(leg);

                        return Task.FromResult(current);
                    }, CancellationToken.None).ConfigureAwait(false);

                return noted.Archive == null ? decided : noted;
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                log.Error($"{Area}: the message about a decided hold could not be sent or recorded " +
                          $"entry={command.EntityAnalysisModelInstanceEntryGuid} user={userName}", e);

                return decided;
            }
        }

        private async Task<ResponseHoldLeg> SendAsync(PaymentHoldCommand command, HoldNotificationMessage message)
        {
            var sms = message.NotificationTypeId != 1;
            var kind = sms ? ResponseHoldLegKind.ReleaseSms : ResponseHoldLegKind.ReleaseEmail;
            DispatchResult? result = null;
            string? detail;

            if (!string.Equals(dynamicEnvironment.AppSettings("EnableNotification"), "True",
                    StringComparison.OrdinalIgnoreCase))
            {
                detail = strings[CaseHoldResources.NotificationDisabled];
            }
            else if (message.Destination == null)
            {
                detail = strings[CaseHoldResources.NotificationNoDestination];
            }
            else
            {
                result = await new Notification(log, dynamicEnvironment).TrySendAsync(message.NotificationTypeId,
                        message.Destination, message.Subject, message.Body, false, CancellationToken.None)
                    .ConfigureAwait(false);
                detail = result.Ok ? null : strings[CaseHoldResources.NotificationFailed].Value;
            }

            var outcome = result == null
                ? ResponseHoldLegOutcome.Refused
                : result.Ok
                    ? ResponseHoldLegOutcome.Sent
                    : ResponseHoldLegOutcome.Failed;

            await AuditNotificationAsync(command, message, sms, result, detail).ConfigureAwait(false);

            return NewLeg(kind, outcome, message.Destination, result?.Status, detail);
        }

        private async Task AuditNotificationAsync(PaymentHoldCommand command, HoldNotificationMessage message,
            bool sms, DispatchResult? result, string? detail)
        {
            try
            {
                await dispatchRepository.InsertAsync(new CaseWorkflowDispatch
                {
                    CaseId = command.Case?.Id,
                    CaseKey = command.Case?.CaseKey,
                    CaseKeyValue = command.Case?.CaseKeyValue,
                    SourceKindId = (byte)CaseDispatchSourceKind.ReleaseHook,
                    SourceId = command.Hook!.Id,
                    SourceName = command.Hook.Name,
                    ChannelId = (byte)(sms ? CaseDispatchChannel.Sms : CaseDispatchChannel.Email),
                    ModeId = (byte)CaseDispatchMode.Payload,
                    Destination = message.Destination,
                    Subject = message.Subject,
                    Body = message.Body,
                    OutcomeId = (byte)(result == null
                        ? CaseDispatchOutcome.Refused
                        : result.Ok
                            ? CaseDispatchOutcome.Sent
                            : CaseDispatchOutcome.Failed),
                    Detail = result?.Error ?? detail,
                    ResponseStatus = result?.Status,
                    CorrelationId = result?.CorrelationId ?? Guid.NewGuid()
                }, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                log.Error($"{Area}: the audit of a hold message could not be written user={userName}", e);
            }
        }

        private static Dictionary<string, string?> ValuesOf(PaymentHoldCommand command, ResponseHold hold,
            string action)
        {
            return new Dictionary<string, string?>(command.Payload, StringComparer.OrdinalIgnoreCase)
            {
                ["Hold.Name"] = hold.RangeName,
                ["Hold.Elevation"] = hold.Elevation.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["Hold.EntryGuid"] = command.EntityAnalysisModelInstanceEntryGuid.ToString(),
                ["Decision.Action"] = action
            };
        }

        private async Task<HoldLegResult> CallAsync(PaymentHoldCommand command, ResponseHold hold,
            CancellationToken token)
        {
            var hook = command.Hook!;
            var release = command.Release;
            var reason = command.Reason;
            var action = release ? "release" : "refuse";
            var kind = release ? ResponseHoldLegKind.ReleaseHook : ResponseHoldLegKind.RefuseHook;
            var post = hook.HttpEndpointTypeId.GetValueOrDefault(1) == (byte)HttpEndpointType.Post;

            var values = ValuesOf(command, hold, action);
            values["Decision.Reason"] = reason.Trim();
            values["Decision.User"] = command.Actor;

            var (url, refusal) = WebhookTarget.Resolve(release ? hook.ReleaseUrl : hook.RefuseUrl,
                template => HookTokens.Replace(template, values, HookTokens.Url));

            if (url == null)
            {
                var detail = string.Format(strings[CaseHoldResources.HookRefused], refusal);

                await AuditAsync(command.Case, hook, post, release ? hook.ReleaseUrl : hook.RefuseUrl, null,
                    CaseDispatchOutcome.Refused, detail, null, Guid.Empty, token).ConfigureAwait(false);

                return new HoldLegResult(NewLeg(kind, ResponseHoldLegOutcome.Refused, null, null, detail),
                    new HoldLegFailure(detail));
            }

            string? headerName = null;
            string? headerValue = null;

            if (!string.IsNullOrEmpty(hook.HeaderName) && !string.IsNullOrEmpty(hook.CredentialVariable))
            {
                headerValue = HookCredentials.ReadSecret(hook.CredentialVariable, tenantRegistryId);

                if (string.IsNullOrEmpty(headerValue))
                {
                    var detail = strings[CaseHoldResources.CredentialMissing];

                    await AuditAsync(command.Case, hook, post, url, null, CaseDispatchOutcome.Refused, detail, null,
                        Guid.Empty, token).ConfigureAwait(false);

                    return new HoldLegResult(
                        NewLeg(kind, ResponseHoldLegOutcome.Refused, new Uri(url).GetLeftPart(UriPartial.Path), null,
                            detail),
                        new HoldLegFailure(detail));
                }

                headerName = hook.HeaderName;
            }

            var body = !post
                ? null
                : !string.IsNullOrWhiteSpace(hook.Body)
                    ? HookTokens.Replace(hook.Body, values, HookTokens.Json)
                    : PaymentHoldHookBody.Default(action, command.EntityAnalysisModelInstanceEntryGuid, command.Case,
                        hold.RangeName, hold.Elevation, reason, command.Actor);

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(hookTimeout);

            var result = post
                ? await guardedHttp.PostAsync(url, body!, log, headerName, headerValue, token: timeout.Token)
                    .ConfigureAwait(false)
                : await guardedHttp.GetAsync(url, log, headerName, headerValue, token: timeout.Token)
                    .ConfigureAwait(false);

            if (result.Refusal != null)
            {
                var detail = string.Format(strings[CaseHoldResources.HookBlockedByPolicy], result.Refusal);

                await AuditAsync(command.Case, hook, post, new Uri(url).GetLeftPart(UriPartial.Path), body,
                        CaseDispatchOutcome.Refused, detail, result.Status, result.CorrelationId, token)
                    .ConfigureAwait(false);

                return new HoldLegResult(NewLeg(kind, ResponseHoldLegOutcome.Refused,
                    new Uri(url).GetLeftPart(UriPartial.Path), result.Status, detail), new HoldLegFailure(detail));
            }

            var released = result is { Ok: true, Status: 200 };
            var failureText = released
                ? null
                : result.Ok
                    ? string.Format(strings[CaseHoldResources.HookStatusNotOk], result.Status)
                    : string.Format(strings[CaseHoldResources.HookFailed], result.Error);

            await AuditAsync(command.Case, hook, post, url, body,
                released ? CaseDispatchOutcome.Sent : CaseDispatchOutcome.Failed, failureText, result.Status,
                result.CorrelationId, token).ConfigureAwait(false);

            return new HoldLegResult(
                NewLeg(kind, released ? ResponseHoldLegOutcome.Sent : ResponseHoldLegOutcome.Failed,
                    new Uri(url).GetLeftPart(UriPartial.Path), result.Status, failureText),
                released ? null : new HoldLegFailure(failureText!));
        }

        private static ResponseHoldLeg NewLeg(ResponseHoldLegKind kind, ResponseHoldLegOutcome outcome,
            string? destination, int? status, string? detail)
        {
            return new ResponseHoldLeg
            {
                KindId = (int)kind,
                OutcomeId = (int)outcome,
                Date = DateTime.UtcNow,
                Destination = destination,
                HttpStatus = status,
                Detail = detail
            };
        }

        private async Task AuditAsync(CaseRow? existingCase, EntityAnalysisModelReleaseHook hook, bool post,
            string? destination, string? body, CaseDispatchOutcome outcome, string? detail, int? status,
            Guid correlationId, CancellationToken token)
        {
            try
            {
                await dispatchRepository.InsertAsync(new CaseWorkflowDispatch
                {
                    CaseId = existingCase?.Id,
                    CaseKey = existingCase?.CaseKey,
                    CaseKeyValue = existingCase?.CaseKeyValue,
                    SourceKindId = (byte)CaseDispatchSourceKind.ReleaseHook,
                    SourceId = hook.Id,
                    SourceName = hook.Name,
                    ChannelId = (byte)(post ? CaseDispatchChannel.HttpPost : CaseDispatchChannel.HttpGet),
                    ModeId = (byte)CaseDispatchMode.Payload,
                    Destination = destination,
                    Body = body,
                    OutcomeId = (byte)outcome,
                    Detail = detail,
                    ResponseStatus = status,
                    CorrelationId = correlationId == Guid.Empty ? Guid.NewGuid() : correlationId
                }, token).ConfigureAwait(false);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"{Area}: the audit of a release hook call could not be written user={userName}", e);
            }
        }
    }
}