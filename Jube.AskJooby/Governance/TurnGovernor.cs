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
using Jube.AskJooby.Observability.Interfaces;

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
            signatures.AddOrUpdate(toolName + "\u0000" + argumentsSignature, 1, (_, count) => count + 1);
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

            if (FindHard() is { } hard)
            {
                ForceStop(hard);

                return new TurnAssessment(TurnLevel.Hard, HardReason);
            }

            return FindSoft() is { } soft
                ? new TurnAssessment(TurnLevel.Soft, soft)
                : TurnAssessment.Normal;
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

            var observation = new DriftObservation(
                ModelCalls,
                snapshot is not null,
                snapshot is null
                    ? string.Empty
                    : string.Join(',', snapshot.Steps.Select(step => (int)step.Status)),
                snapshot is { Reason: { Length: > 0 } },
                plan.Replans,
                Volatile.Read(ref offPlanSpawns),
                Volatile.Read(ref alignedSpawns),
                novelty.Novel,
                novelty.Streak,
                novelty.Outcomes,
                detector.Options.PlanExpected
                && (novelty.Outcomes > detector.Options.PlanDueToolCalls || activity.AgentCalls > 0),
                Volatile.Read(ref driftExempt) == 1);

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

            foreach (var candidate in candidates)
            {
                if (!softClaimed.ContainsKey(candidate))
                {
                    return candidate;
                }
            }

            return null;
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
            var most = 0;

            foreach (var count in signatures.Values)
            {
                if (count > most)
                {
                    most = count;
                }
            }

            return most;
        }
    }
}
