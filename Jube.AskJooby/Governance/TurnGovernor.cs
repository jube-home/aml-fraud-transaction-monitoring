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

using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using Jube.AskJooby.Delegation.Models;
using Jube.AskJooby.Drift;
using Jube.AskJooby.Drift.Models;
using Jube.AskJooby.Governance.Interfaces;
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Health;
using Jube.AskJooby.Health.Models;
using Jube.AskJooby.Observability.Interfaces;
using Jube.AskJooby.Planning;
using Jube.AskJooby.Planning.Models;

namespace Jube.AskJooby.Governance
{
    public sealed class TurnGovernor(
        TurnGovernorOptions options,
        ITurnActivityLedger activity,
        ITokenBudget? budget,
        TimeProvider clock) : ITurnGovernor
    {
        private readonly long startedAt = clock.GetTimestamp();
        private readonly ConcurrentDictionary<string, int> signatures = new(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<TurnStopReason, byte> softClaimed = new();
        private readonly CancellationTokenSource userStop = new();
        private int hardReason;
        private int modelCalls;
        private int retrievalSteerClaimed;
        private int lastSoftReason;
        private int driftExempt;
        private int alignedSpawns;
        private int offPlanSpawns;
        private TurnEventSink? sink;
        private readonly EvidenceNovelty novelty = new();

        private readonly DriftDetector? detector = options.Drift is { Mode: not DriftMode.Off } drift
            ? new DriftDetector(drift)
            : null;

        private readonly DriftDetector healthDetector =
            new((options.Drift ?? DriftOptions.Default) with { Mode = DriftMode.Observe });

        private readonly TurnHealthTracker health = new();

        public TurnGovernorOptions Options { get; } = options;
        public int ModelCalls => Volatile.Read(ref modelCalls);

        public TurnStopReason? LastSoftReason
        {
            get
            {
                var value = Volatile.Read(ref lastSoftReason);

                return value == 0 ? null : (TurnStopReason)value;
            }
        }

        public CancellationToken UserStopToken => userStop.Token;

        public TurnStopReason? HardReason
        {
            get
            {
                var value = Volatile.Read(ref hardReason);

                return value == 0 ? null : (TurnStopReason)value;
            }
        }

        public TimeSpan? WallClockRemaining
        {
            get
            {
                if (Options.RootWallClockSeconds <= 0)
                {
                    return null;
                }

                var remaining = TimeSpan.FromSeconds(Options.RootWallClockSeconds) - clock.GetElapsedTime(startedAt);

                return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
            }
        }

        public void RecordModelCall()
        {
            Interlocked.Increment(ref modelCalls);
        }

        public void RecordToolSignature(string toolName, string argumentsSignature)
        {
            signatures.AddOrUpdate(toolName + "\0" + argumentsSignature, 1, (_, count) => count + 1);
        }

        public void ForceStop(TurnStopReason reason)
        {
            if (reason == TurnStopReason.UserStopped)
            {
                Interlocked.Exchange(ref hardReason, (int)reason);
                userStop.Cancel();

                return;
            }

            Interlocked.CompareExchange(ref hardReason, (int)reason, 0);
        }

        public TurnAssessment Assess()
        {
            if (HardReason is { } sticky)
            {
                return new TurnAssessment(TurnLevel.Hard, sticky);
            }

            if (FindHard() is not { } hard)
            {
                return FindSoft() is { } soft
                    ? new TurnAssessment(TurnLevel.Soft, soft)
                    : TurnAssessment.Normal;
            }

            ForceStop(hard);

            return new TurnAssessment(TurnLevel.Hard, HardReason);
        }

        public bool TryClaimSoftSteer(out string message)
        {
            var assessment = Assess();

            if (assessment is { Level: TurnLevel.Soft, Reason: { } reason } && softClaimed.TryAdd(reason, 0))
            {
                Volatile.Write(ref lastSoftReason, (int)reason);
                message = TurnGovernorMessages.Steer(reason);

                return true;
            }

            message = string.Empty;

            return false;
        }

        public bool TryClaimRetrievalSteer(bool retrievedAnything, int agentsSpawned)
        {
            return Options.SteerBeforeFirstSpawnWhenRetrieved
                   && retrievedAnything
                   && agentsSpawned == 0
                   && Interlocked.CompareExchange(ref retrievalSteerClaimed, 1, 0) == 0;
        }

        public void AttachSink(TurnEventSink eventSink)
        {
            Volatile.Write(ref sink, eventSink);
        }

        public void ExemptFromDrift()
        {
            Interlocked.Exchange(ref driftExempt, 1);
        }

        public void RecordSpawn(string agentType, SpawnAlignment alignment, bool admitted)
        {
            if (DriftExemptions.IsTrainingAgent(agentType))
            {
                ExemptFromDrift();
            }

            if (!admitted)
            {
                return;
            }

            // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
            switch (alignment)
            {
                case SpawnAlignment.OnPlan:
                    Interlocked.Increment(ref alignedSpawns);

                    break;
                case SpawnAlignment.OffPlan:
                    Interlocked.Increment(ref offPlanSpawns);
                    novelty.NoteOffPlanSpawn();

                    break;
            }
        }

        public void RecordToolOutcome(string toolName, bool spawn, string? resultText, bool failed)
        {
            novelty.Record(spawn, resultText, failed);
            health.NoteTool(toolName);
            health.NoteEvidence(novelty.Novel, novelty.Outcomes,
                (Options.Health ?? TurnHealthThresholds.Default).EvidenceSufficientItems);
        }

        public bool HealthEnabled => (Options.Health ?? TurnHealthThresholds.Default).Enabled;
        public TurnHealthLevel PeakHealthLevel => health.PeakLevel;
        public TurnEffortGrade PeakHealthEffort => health.PeakEffort;

        public void NoteDepth(int depth)
        {
            health.NoteDepth(depth);
        }

        public TurnHealthReport Health()
        {
            var plan = activity.PlanOf(null);
            var snapshot = plan.Current;
            var drift = Options.Drift ?? DriftOptions.Default;

            var verdict = healthDetector.Evaluate(Observe(drift, plan, snapshot));

            var repeated = signatures.Values.Where(count => count > 1).Sum(count => count - 1);
            var loopThreshold = Options.LoopRepeatThreshold > 0 ? Options.LoopRepeatThreshold : 3;

            var input = new TurnHealthInput(
                ModelCalls,
                activity.ToolCalls,
                health.RagSearches,
                activity.AgentCalls,
                health.Depth,
                budget?.Spent ?? 0,
                clock.GetElapsedTime(startedAt).TotalSeconds,
                new TurnHealthLimits(Options.MaxModelCalls, Options.MaxToolCalls, Options.MaxRagSearches,
                    Options.MaxAgentsSpawned, Options.MaxSpawnDepth, budget?.Limit ?? 0,
                    Options.RootWallClockSeconds),
                verdict.Signals,
                MostRepeated() >= loopThreshold ? (int)TurnHealthRunFlag.RetryLoop : 0,
                repeated,
                Math.Max(0, novelty.Outcomes - novelty.Novel),
                snapshot is not null,
                snapshot?.Steps.Count(step => !string.IsNullOrWhiteSpace(step.Specialist)) ?? 0,
                novelty.Novel,
                health.CallsAfterEvidence(novelty.Outcomes),
                HardReason is TurnStopReason.Drift or TurnStopReason.LoopDetected,
                Volatile.Read(ref driftExempt) == 1);

            var report = TurnHealthEvaluator.Evaluate(input, Options.Health);

            health.Observe(report);

            return report;
        }

        public bool TryTakeHealthChange(out TurnHealthReport report)
        {
            report = Health();

            return health.Changed(report);
        }

        public async Task EmitAsync(DriftEventKind kind, string detailJson)
        {
            if (Volatile.Read(ref sink) is not { } current)
            {
                return;
            }

            await current.Record(kind, detailJson).ConfigureAwait(false);
        }

        public async Task<DriftVerdict> EvaluateDriftAsync()
        {
            if (detector is null || HardReason is not null)
            {
                return DriftVerdict.None;
            }

            var plan = activity.PlanOf(null);
            var snapshot = plan.Current;

            var observation = Observe(detector.Options, plan, snapshot);

            var verdict = detector.Evaluate(observation);

            if (verdict.Action == DriftAction.None)
            {
                return verdict;
            }

            var current = Volatile.Read(ref sink);

            if (verdict.Raised)
            {
                await EmitAsync(DriftEventKind.DriftDetected, JsonSerializer.Serialize(new
                {
                    signals = verdict.Signals.Select(s => s.ToString()).ToArray(),
                    action = verdict.Action.ToString(),
                    mode = detector.Options.Mode.ToString(),
                    modelCalls = ModelCalls.ToString(CultureInfo.InvariantCulture),
                    step = snapshot?.Current?.Number
                })).ConfigureAwait(false);
            }

            // ReSharper disable once ConvertIfStatementToSwitchStatement
            if (verdict.Action == DriftAction.Steer)
            {
                await EmitAsync(DriftEventKind.DriftSteer, JsonSerializer.Serialize(new
                {
                    signals = verdict.Signals.Select(s => s.ToString()).ToArray(),
                    window = detector.Options.SteerWindowCalls,
                    modelCalls = ModelCalls.ToString(CultureInfo.InvariantCulture),
                    step = snapshot?.Current?.Number
                })).ConfigureAwait(false);

                current?.Steer(DriftSteerMessage.Build(current.Ask, snapshot));
            }

            if (verdict.Action == DriftAction.Stop)
            {
                ForceStop(TurnStopReason.Drift);
            }

            return verdict;
        }

        private DriftObservation Observe(DriftOptions drift, TurnPlan plan, PlanSnapshot? snapshot)
        {
            return new DriftObservation(
                ModelCalls,
                snapshot is not null,
                snapshot is null
                    ? string.Empty
                    : string.Join(',', snapshot.Steps.Select(step => (int)step.Status)),
                snapshot is { Reason.Length: > 0 },
                plan.Replans,
                Volatile.Read(ref offPlanSpawns),
                Volatile.Read(ref alignedSpawns),
                novelty.Novel,
                novelty.Streak,
                novelty.Outcomes,
                drift.PlanExpected
                && (novelty.Outcomes > drift.PlanDueToolCalls || activity.AgentCalls > 0),
                Volatile.Read(ref driftExempt) == 1);
        }

        private TurnStopReason? FindHard()
        {
            if (budget?.IsExhausted == true)
            {
                return TurnStopReason.Budget;
            }

            if (Options.RootWallClockSeconds > 0
                && clock.GetElapsedTime(startedAt) >= TimeSpan.FromSeconds(Options.RootWallClockSeconds))
            {
                return TurnStopReason.WallClock;
            }

            if (AtOrOver(ModelCalls, Options.MaxModelCalls))
            {
                return TurnStopReason.IterationCap;
            }

            if (AtOrOver(activity.ToolCalls, Options.MaxToolCalls))
            {
                return TurnStopReason.ToolCap;
            }

            if (AtOrOver(activity.AgentCalls, Options.MaxAgentsSpawned))
            {
                return TurnStopReason.SpawnCap;
            }

            if (AtOrOver(activity.HandBacks, Options.MaxHandBacks))
            {
                return TurnStopReason.HandBackCap;
            }

            return Options.LoopRepeatThreshold > 0
                   && softClaimed.ContainsKey(TurnStopReason.LoopDetected)
                   && MostRepeated() > Options.LoopRepeatThreshold
                ? TurnStopReason.LoopDetected
                : null;
        }

        private TurnStopReason? FindSoft()
        {
            var candidates = new List<TurnStopReason>();

            if (Options.RootWallClockSeconds > 0
                && clock.GetElapsedTime(startedAt)
                >= TimeSpan.FromSeconds(Options.RootWallClockSeconds * Options.SoftFraction))
            {
                candidates.Add(TurnStopReason.WallClock);
            }

            if (NearLimit(ModelCalls, Options.MaxModelCalls))
            {
                candidates.Add(TurnStopReason.IterationCap);
            }

            if (NearLimit(activity.ToolCalls, Options.MaxToolCalls))
            {
                candidates.Add(TurnStopReason.ToolCap);
            }

            if (NearLimit(activity.AgentCalls, Options.MaxAgentsSpawned))
            {
                candidates.Add(TurnStopReason.SpawnCap);
            }

            if (NearLimit(activity.HandBacks, Options.MaxHandBacks))
            {
                candidates.Add(TurnStopReason.HandBackCap);
            }

            if (Options.LoopRepeatThreshold > 0 && MostRepeated() >= Options.LoopRepeatThreshold)
            {
                candidates.Add(TurnStopReason.LoopDetected);
            }

            var thresholds = Options.Health ?? TurnHealthThresholds.Default;

            if (thresholds.Enabled
                && health.CallsAfterEvidence(novelty.Outcomes) >= thresholds.HeavyCallsAfterEvidence)
            {
                candidates.Add(TurnStopReason.EvidenceGathered);
            }

            return candidates
                .Where(candidate => !softClaimed.ContainsKey(candidate))
                .Select(candidate => (TurnStopReason?)candidate)
                .FirstOrDefault();
        }

        private bool NearLimit(int used, int limit)
        {
            return limit > 0 && used >= Math.Max(1, (int)Math.Floor(limit * Options.SoftFraction));
        }

        private static bool AtOrOver(int used, int limit)
        {
            return limit > 0 && used >= limit;
        }

        private int MostRepeated()
        {
            return signatures.Values.Aggregate(0, Math.Max);
        }
    }
}