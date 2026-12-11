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

using System;
using System.Collections.Generic;
using Jube.Data.Repository.Models;
using Jube.Dto.Options;

namespace Jube.Engine.EntityAnalysisModelInvoke.Replay
{
    public static class ReplayDeclarations
    {
        public static IReadOnlyList<ReplayStageDeclaration> Stages { get; } =
        [
            new(InvokeStage.Parse, "Parse", ReplayBehaviour.CarriedOver,
                "The whole archived document is read, not a caller's request: payload fields convert to their current data type or the row is an error, payload keys the model no longer defines and the tags are kept."),
            new(InvokeStage.Idempotency, "Idempotency", ReplayBehaviour.Suppressed,
                "A replay has no request body and never claims invoke idempotency."),
            new(InvokeStage.CheckIntegrityAndUpsert, "CheckIntegrityAndUpsert", ReplayBehaviour.Allowed,
                "The reference date is checked and stored only if not older than the latest stored."),
            new(InvokeStage.Svirfd, "Svirfd", ReplayBehaviour.Recomputed,
                "Local lookups are repeated; the remote lookup is made only on an explicit opt-in and otherwise the archived record is kept."),
            new(InvokeStage.InlineFunctions, "InlineFunctions", ReplayBehaviour.Recomputed,
                "Recomputed with today's lists and dictionaries."),
            new(InvokeStage.InlineScripts, "InlineScripts", ReplayBehaviour.Recomputed,
                "Scripts run again and are told they are reprocessing."),
            new(InvokeStage.Gateway, "Gateway", ReplayBehaviour.Recomputed,
                "Gateway rules are evaluated again with no sampling and live gateway counters are not touched; a row that matches none is left exactly as it was."),
            new(InvokeStage.CacheDbStorage, "CacheDbStorage", ReplayBehaviour.Suppressed,
                "The payload cache already holds the entry and is not written."),
            new(InvokeStage.Sanctions, "Sanctions", ReplayBehaviour.Recomputed,
                "Screened again against today's list; the sanctions cache is not written."),
            new(InvokeStage.TtlCounters, "TtlCounters", ReplayBehaviour.CarriedOver,
                "The archived counter values are kept unchanged and the counter stores are never read; a counter with no archived value is absent."),
            new(InvokeStage.Graph, "Graph", ReplayBehaviour.Recomputed,
                "Evaluated against today's graph snapshot."),
            new(InvokeStage.AbstractionRulesWithSearchKeys, "AbstractionRulesWithSearchKeys",
                ReplayBehaviour.Recomputed,
                "Recomputed from the payload cache as it is now where the cache still covers the rule's window; where it does not, or the value is read from the cache as a stored value, the archived value is carried over and the row is counted as partial history. The payload cache is not written."),
            new(InvokeStage.JoinReadTasks, "JoinReadTasks", ReplayBehaviour.Allowed,
                "Waits for the read stages."),
            new(InvokeStage.AbstractionRulesWithoutSearchKeys, "AbstractionRulesWithoutSearchKeys",
                ReplayBehaviour.Recomputed, "Recomputed from the request."),
            new(InvokeStage.AbstractionCalculations, "AbstractionCalculations", ReplayBehaviour.Recomputed,
                "Recomputed from the abstraction values."),
            new(InvokeStage.ExhaustiveAdaptation, "ExhaustiveAdaptation", ReplayBehaviour.Recomputed,
                "Scored again with today's Exhaustive model."),
            new(InvokeStage.AdvancedAnalyticsAdaptation, "AdvancedAnalyticsAdaptation", ReplayBehaviour.Recomputed,
                "Scored again with today's Advanced Analytics model."),
            new(InvokeStage.HttpAdaptation, "HttpAdaptation", ReplayBehaviour.CarriedOver,
                "No call is made and the archived values are kept unchanged; the endpoint is called only on an explicit opt-in."),
            new(InvokeStage.Activation, "Activation", ReplayBehaviour.Recomputed,
                "Recomputed for rules flagged Enable reprocessing, with no sampling, and carried over for rules that are not: their archived activations and what they contributed are kept, rules deleted or deactivated since keep their archived outcome, and the response elevation, count and prevailing rule are recomputed over both. Cases, holds, notifications, webhooks, the watcher, processes, counters and the elevation limit are untouched."),
            new(InvokeStage.JoinWriteTasks, "JoinWriteTasks", ReplayBehaviour.Allowed,
                "Waits for the write stages."),
            new(InvokeStage.WriteResponse, "WriteResponse", ReplayBehaviour.Recomputed,
                "The response is rebuilt; nothing is written to the write-ahead log or published to AMQP."),
            new(InvokeStage.BuildArchivePayload, "BuildArchivePayload", ReplayBehaviour.Allowed,
                "The archive row is rewritten in place only if it differs, keeping its created date, and the previous row is versioned; a row that matched no Gateway Rule is not written.")
        ];

        public static IReadOnlyList<ReplayEffectDeclaration> Effects { get; } =
        [
            new(ReplayEffect.HttpAdaptationCall, "HttpAdaptationCall", ReplayBehaviour.Suppressed,
                ReplayOptIn.CallHttpAdaptations,
                "The POST to an HTTP Adaptation endpoint and its shared circuit breaker and retry state."),
            new(ReplayEffect.AmqpPublish, "AmqpPublish", ReplayBehaviour.Suppressed, ReplayOptIn.None,
                "The publish of the response to the jubeOutbound exchange."),
            new(ReplayEffect.SvirfdRemoteLookup, "SvirfdRemoteLookup", ReplayBehaviour.Suppressed,
                ReplayOptIn.RemoteSvirfd, "The lookup made against the remote Svirfd engine."),
            new(ReplayEffect.SanctionsCacheWrite, "SanctionsCacheWrite", ReplayBehaviour.Suppressed,
                ReplayOptIn.None, "The write of a sanctions match to the sanctions cache."),
            new(ReplayEffect.ResponseElevationLimit, "ResponseElevationLimit", ReplayBehaviour.Suppressed,
                ReplayOptIn.None,
                "The live response elevation limit queue, read by the suppression check and appended to by an elevated transaction."),
            new(ReplayEffect.BillingJournal, "BillingJournal", ReplayBehaviour.Suppressed, ReplayOptIn.None,
                "The billing journal and response elevation count."),
            new(ReplayEffect.ModelCounters, "ModelCounters", ReplayBehaviour.Suppressed, ReplayOptIn.None,
                "The model invoke, response elevation, truncation and response time counters."),
            new(ReplayEffect.GatewayCounters, "GatewayCounters", ReplayBehaviour.Suppressed, ReplayOptIn.None,
                "The model and rule gateway evaluation and activation counters and dates."),
            new(ReplayEffect.ActivationCounters, "ActivationCounters", ReplayBehaviour.Suppressed,
                ReplayOptIn.None, "The Activation Rule evaluation, activation and forced activation counters."),
            new(ReplayEffect.PerformanceAccumulators, "PerformanceAccumulators", ReplayBehaviour.Suppressed,
                ReplayOptIn.None, "The model stage, pipeline and task performance accumulators."),
            new(ReplayEffect.PayloadCacheWrite, "PayloadCacheWrite", ReplayBehaviour.Suppressed, ReplayOptIn.None,
                "The payload cache, latest and journal writes."),
            new(ReplayEffect.RespMessageQueue, "RespMessageQueue", ReplayBehaviour.Suppressed, ReplayOptIn.None,
                "The write-ahead log entry."),
            new(ReplayEffect.CaseCreation, "CaseCreation", ReplayBehaviour.Suppressed, ReplayOptIn.None,
                "The creation of a case."),
            new(ReplayEffect.ResponseElevationRangeActions, "ResponseElevationRangeActions",
                ReplayBehaviour.Suppressed, ReplayOptIn.None,
                "The payment hold, notification and webhook of a Response Elevation Range; the range is still named."),
            new(ReplayEffect.ActivationWatcher, "ActivationWatcher", ReplayBehaviour.Suppressed, ReplayOptIn.None,
                "The send to the Activation Watcher."),
            new(ReplayEffect.ProcessQueue, "ProcessQueue", ReplayBehaviour.Suppressed, ReplayOptIn.None,
                "The queueing of a process."),
            new(ReplayEffect.TtlCounterIncrement, "TtlCounterIncrement", ReplayBehaviour.Suppressed,
                ReplayOptIn.None, "The increment of a TTL Counter.")
        ];

        private static readonly ReplayOptIn[] requiredOptIns = BuildRequiredOptIns();

        public static ReplayOptIn RequiredOptIn(ReplayEffect effect)
        {
            return requiredOptIns[(int)effect];
        }

        private static ReplayOptIn[] BuildRequiredOptIns()
        {
            var table = new ReplayOptIn[Enum.GetValues<ReplayEffect>().Length + 1];

            foreach (var declaration in Effects)
            {
                table[(int)declaration.Effect] = declaration.OptIn;
            }

            return table;
        }
    }
}
