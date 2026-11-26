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
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Observability.Interfaces;
using Jube.AskJooby.Resume;
using Jube.AskJooby.Resume.Models;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using log4net;

namespace Jube.Service.AskJoobyConversation
{
    internal static class AskJoobyResumeStore
    {
        private const int MaximumChain = 8;

        public static async Task<bool> SaveAsync(DbContext dbContext, ILog log, int rootRunId,
            ITurnActivityLedger ledger, int digestCharacters, CancellationToken token)
        {
            try
            {
                var plan = ledger.PlanOf(null).Current;
                var digest = await AskJoobyResumeDigest.BuildAsync(dbContext, rootRunId, digestCharacters, token)
                    .ConfigureAwait(false);

                if (plan is null && string.IsNullOrWhiteSpace(digest))
                {
                    return false;
                }

                await new AskJoobyRunRepository(dbContext)
                    .UpdateResumeStateAsync(rootRunId, plan is null ? string.Empty : ResumePlanJson.Serialize(plan),
                        digest, token)
                    .ConfigureAwait(false);

                return true;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Warn($"AskJoobyConversation: could not store the resume state runId={rootRunId}", ex);

                return false;
            }
        }

        public static async Task RecordResumeAsync(DbContext dbContext, ILog log, int tenantRegistryId,
            int rootRunId, ResumeContext resume, bool viaPhrase, string? userName, CancellationToken token)
        {
            try
            {
                await new AskJoobyRunRepository(dbContext).UpdateResumeFromAsync(rootRunId, resume.PriorRunId, token)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Warn($"AskJoobyConversation: could not link the resumed turn runId={rootRunId}", ex);
            }

            await AskJoobyServiceTurnEvent.RecordAsync(dbContext, log, tenantRegistryId, rootRunId,
                AskJoobyTurnEventKind.Resume, JsonSerializer.Serialize(new
                {
                    fromRunId = resume.PriorRunId,
                    stopReason = resume.StopReason,
                    planSteps = resume.Plan?.Steps.Count ?? 0,
                    digestCharacters = resume.Digest.Length,
                    viaPhrase
                }), userName, token).ConfigureAwait(false);
        }

        public static async Task<ResumeContext?> LoadAsync(DbContext dbContext, int tenantRegistryId,
            int conversationId, int? resumeFromRunId, string text, CancellationToken token)
        {
            var repository = new AskJoobyRunRepository(dbContext);

            var source = resumeFromRunId is { } explicitId
                ? await repository.GetRootByIdAsync(explicitId, tenantRegistryId, token).ConfigureAwait(false)
                : ContinuationPhrase.IsContinuation(text)
                    ? await repository.GetLastRootByAskJoobyConversationIdAsync(conversationId, tenantRegistryId, token)
                        .ConfigureAwait(false)
                    : null;

            if (source is null
                || source.AskJoobyConversationId != conversationId
                || source.StopReasonId is null
                || source.StopReasonId == (byte)TurnStopReason.Completed
                || (string.IsNullOrWhiteSpace(source.ResumeDigest) && string.IsNullOrWhiteSpace(source.ResumePlanJson))
                || await repository.ExistsByResumeFromRunIdAsync(source.Id, token).ConfigureAwait(false))
            {
                return null;
            }

            var ask = source.Task ?? string.Empty;
            var cursor = source;

            for (var hop = 0; hop < MaximumChain && cursor.ResumeFromRunId is { } earlier; hop++)
            {
                cursor = await repository.GetRootByIdAsync(earlier, tenantRegistryId, token).ConfigureAwait(false);

                if (cursor is null)
                {
                    break;
                }

                ask = cursor.Task ?? ask;
            }

            return new ResumeContext(source.Id, ask,
                Enum.IsDefined(typeof(TurnStopReason), (int)source.StopReasonId.Value)
                    ? ((TurnStopReason)source.StopReasonId.Value).ToString()
                    : "an earlier stop",
                ResumePlanJson.Deserialize(source.ResumePlanJson), source.ResumeDigest ?? string.Empty);
        }
    }
}
