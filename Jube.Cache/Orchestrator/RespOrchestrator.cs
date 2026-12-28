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

using Jube.Cache.Orchestrator.Etcd;
using Jube.Cache.Orchestrator.Exceptions;
using Jube.Cache.Orchestrator.Interfaces;
using Jube.Cache.Orchestrator.Models;
using Jube.Data.Repository.Models;
using Jube.TaskCancellation;
using log4net;

namespace Jube.Cache.Orchestrator
{
    public sealed class RespOrchestrator(
        Func<RespOrchestratorSettings> settingsProvider,
        Func<RespOrchestratorSettings, IEtcdGateway> gatewayFactory,
        Func<RespOrchestratorSettings, CancellationToken, Task<RespTopologyAdminCreation>> adminFactory,
        Func<CancellationToken, Task> reconfigure,
        IRespOrchestratorClock clock,
        ILog log)
    {
        private const string Prefix = "Cache RESP orchestrator: ";
        private const int MinimumSpacingMilliseconds = 25;
        private const int ConfirmSpacingMilliseconds = 50;
        private const int ReadIntervalMilliseconds = 2000;
        private const int RetryIntervalMilliseconds = 250;
        private const int UnknownRedetectMilliseconds = 2000;
        private const int RedetectMilliseconds = 10000;
        private const int DisabledRedetectMilliseconds = 60000;
        private const int DisabledStepMilliseconds = 1000;
        private const int RepeatMilliseconds = 30000;

        private const int ShutdownCommandTimeouts = 3;

        private readonly SemaphoreSlim readSignal = new(0, 1);
        private readonly Dictionary<string, long> logged = new();
        private readonly Lock logGate = new();
        private readonly SemaphoreSlim wake = new(0, 1);

        // codeql[cs/missed-using-statement]
        private IRespTopologyAdmin admin;
        private string adminFingerprint;
        private RespTopologyAdminCreation creation;
        private long? detectedAt;
        private RespTopologyDetection detection;
        private bool dormant;
        private DateTime detectedUtc;
        private long dirtySince;
        private bool etcdLost;
        private RespOrchestratorExecutor executor;
        private long? externalCheckedAt;
        private bool gated;
        private long? gateStartedAt;
        private long gatePublishMark;
        private RespQuorumWarningHistory history = new();
        private long lastIteration;
        private long? lastProbeStarted;
        private string primaryEntry;
        private long publishedLease;
        private long publishedMark;
        private RespObserverReport published;
        private volatile RespOrchestratorEtcdSession session;
        private string sessionFingerprint;
        private long? term;
        private bool urgent;
        private RespOrchestratorWindowTracker tracker = new(clock);
        private RespQuorumEvaluation warned;
        private volatile RespQuorumEvaluation currentQuorum;
        private volatile IReadOnlyList<RespNodeStatusSample> currentNodeStatus = [];

        public RespQuorumEvaluation CurrentQuorum => currentQuorum;
        public IReadOnlyList<RespNodeStatusSample> CurrentNodeStatus => currentNodeStatus;

        internal RespOrchestratorEtcdSession Session => session;
        internal Task Reconfiguring { get; private set; } = Task.CompletedTask;

        public static IEtcdGateway CreateEtcdGateway(RespOrchestratorSettings settings)
        {
            var timeout = TimeSpan.FromMilliseconds(settings.CommandTimeoutMilliseconds);

            return new EtcdGatewayClient(settings.EtcdEndpoints, settings.EtcdUsername, settings.EtcdPassword,
                timeout, overallTimeout: timeout);
        }

        public Task StartAsync(TaskCoordinator taskCoordinator)
        {
            ArgumentNullException.ThrowIfNull(taskCoordinator);

            return RunAsync(taskCoordinator.CancellationToken);
        }

        public async Task RunAsync(CancellationToken token)
        {
            try
            {
                await Task.WhenAll(ProbeLoopAsync(token), RenewLoopAsync(token), ReadLoopAsync(token),
                    WatchLoopAsync(token)).ConfigureAwait(false);
            }
            finally
            {
                await ShutdownAsync().ConfigureAwait(false);
            }
        }

        internal async Task ShutdownAsync()
        {
            try
            {
                var timeout = TimeSpan.FromMilliseconds(
                    (double)ShutdownCommandTimeouts * settingsProvider().CommandTimeoutMilliseconds);

                using var bounded = new CancellationTokenSource(timeout);

                await LeaveAsync(true, bounded.Token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Failed("shutdown", ex);
            }
            finally
            {
                admin?.Dispose();
                admin = null;
                adminFingerprint = null;
            }
        }

        internal async Task StepAsync(CancellationToken token)
        {
            try
            {
                var settings = settingsProvider();
                var started = clock.MonotonicMilliseconds;

                if (started - lastProbeStarted > (settings.LeaseSeconds - 2) * 1000L)
                {
                    tracker.Interrupted();
                }

                lastProbeStarted = started;

                await EnsureAdminAsync(settings, token).ConfigureAwait(false);

                if (admin != null)
                {
                    if (settings.Enabled
                        && detection.Mode is RespOrchestratorMode.Act or RespOrchestratorMode.ObserveOnly)
                    {
                        await CheckExternalManagerAsync(token).ConfigureAwait(false);
                    }

                    if (settings.Enabled
                        && detection.Mode is RespOrchestratorMode.Act or RespOrchestratorMode.ObserveOnly)
                    {
                        await ParticipateAsync(settings, token).ConfigureAwait(false);
                    }
                    else
                    {
                        await StandAsideAsync(settings, token).ConfigureAwait(false);
                    }
                }

                Interlocked.Exchange(ref lastIteration, clock.MonotonicMilliseconds);
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                Failed("iteration", ex);
            }
        }

        internal async Task RenewStepAsync(CancellationToken token)
        {
            var current = session;

            if (current == null || current.IsClosed)
            {
                return;
            }

            try
            {
                var settings = settingsProvider();
                var window = 2L * settings.ProbeIntervalMilliseconds + settings.ProbeTimeoutMilliseconds
                                                                     + settings.CommandTimeoutMilliseconds;
                var now = clock.MonotonicMilliseconds;
                var iterated = Interlocked.Read(ref lastIteration);
                var dirty = Interlocked.Read(ref dirtySince);
                var alive = iterated > 0 && now - iterated <= window && (dirty == 0 || now - dirty <= window);

                if (await current.RenewAsync(alive, token).ConfigureAwait(false))
                {
                    Release(wake);
                }
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                Failed("lease renewal", ex);
            }
        }

        internal async Task<bool> ReadStepAsync(CancellationToken token)
        {
            var current = session;

            if (current == null || current.IsClosed)
            {
                return false;
            }

            try
            {
                var settings = settingsProvider();
                var before = current.Snapshot.Revision;
                var read = true;

                try
                {
                    await current.ReadAsync(token).ConfigureAwait(false);
                }
                catch (EtcdUnavailableException ex)
                {
                    Failed("read", ex);
                    read = false;
                }

                var now = clock.MonotonicMilliseconds;
                var unhealthy = current.HealthyMembers < settings.EtcdEndpoints.Count;

                if (current.HealthSampledAt == null
                    || now - current.HealthSampledAt >= settings.QuorumSampleSeconds * 1000L
                    || (unhealthy && now - current.HealthSampledAt >= ReadIntervalMilliseconds))
                {
                    await current.SampleHealthAsync(token).ConfigureAwait(false);
                }

                if (!read)
                {
                    return false;
                }

                var snapshot = current.Snapshot;

                if (snapshot.Leader == null && current.Election.HoldsValidLease)
                {
                    await current.CampaignAsync(token).ConfigureAwait(false);
                    Release(readSignal);
                }

                if (current.Election.IsLeader)
                {
                    foreach (var departed in snapshot.Departed.Where(instance =>
                                 !snapshot.Observers.ContainsKey(instance)
                                 && snapshot.State?.Roster.ContainsKey(instance) != true))
                    {
                        await current.ClearDepartedAsync(departed, token).ConfigureAwait(false);
                    }
                }

                if (snapshot.Revision != before)
                {
                    Release(wake);
                }

                return true;
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                Failed("read", ex);

                return false;
            }
        }

        private async Task ProbeLoopAsync(CancellationToken token)
        {
            await Task.Yield();

            while (!token.IsCancellationRequested)
            {
                try
                {
                    var started = clock.MonotonicMilliseconds;
                    urgent = false;
                    await StepAsync(token).ConfigureAwait(false);

                    var settings = settingsProvider();
                    var interval = !settings.Enabled ? DisabledStepMilliseconds :
                        urgent ? ConfirmSpacingMilliseconds : settings.ProbeIntervalMilliseconds;
                    var remaining = Math.Max(MinimumSpacingMilliseconds,
                        interval - (clock.MonotonicMilliseconds - started));

                    await Task.Delay(MinimumSpacingMilliseconds, token).ConfigureAwait(false);
                    await WaitForWakeAsync(TimeSpan.FromMilliseconds(remaining - MinimumSpacingMilliseconds), token)
                        .ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    Failed("probe loop", ex);
                    await Task.Delay(RetryIntervalMilliseconds, token)
                        .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                }
            }
        }

        private async Task WaitForWakeAsync(TimeSpan timeout, CancellationToken token)
        {
            using var either = CancellationTokenSource.CreateLinkedTokenSource(token);

            var woken = wake.WaitAsync(timeout, either.Token);
            var signalled = RespFailureSignal.WaitAsync(timeout, either.Token);

            await Task.WhenAny(woken, signalled).ConfigureAwait(false);
            await either.CancelAsync().ConfigureAwait(false);

            try
            {
                await Task.WhenAll(woken, signalled).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                token.ThrowIfCancellationRequested();
            }

            foreach (var signal in RespFailureSignal.TakeLatest())
            {
                log.Debug($"{Prefix}woken by a connection event for {signal.Endpoint} ({signal.FailureType}).");
            }
        }

        private async Task RenewLoopAsync(CancellationToken token)
        {
            await Task.Yield();

            while (!token.IsCancellationRequested)
            {
                try
                {
                    await RenewStepAsync(token).ConfigureAwait(false);
                    await Task.Delay(RetryIntervalMilliseconds, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    Failed("renewal loop", ex);
                    await Task.Delay(RetryIntervalMilliseconds, token)
                        .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                }
            }
        }

        private async Task ReadLoopAsync(CancellationToken token)
        {
            await Task.Yield();

            while (!token.IsCancellationRequested)
            {
                try
                {
                    var read = await ReadStepAsync(token).ConfigureAwait(false);

                    await readSignal.WaitAsync(read ? ReadIntervalMilliseconds : RetryIntervalMilliseconds, token)
                        .ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    Failed("read loop", ex);
                    await Task.Delay(RetryIntervalMilliseconds, token)
                        .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                }
            }
        }

        private async Task WatchLoopAsync(CancellationToken token)
        {
            await Task.Yield();
            long revision = 0;
            RespOrchestratorEtcdSession watching = null;

            while (!token.IsCancellationRequested)
            {
                try
                {
                    var current = session;

                    if (current is { IsClosed: false } && current.Snapshot.Revision > 0)
                    {
                        revision = ReferenceEquals(watching, current)
                            ? Math.Max(revision, current.Snapshot.Revision)
                            : current.Snapshot.Revision;
                        watching = current;

                        using var linked =
                            CancellationTokenSource.CreateLinkedTokenSource(token, current.Lifetime);

                        await foreach (var item in current.WatchAsync(revision + 1, linked.Token)
                                           .ConfigureAwait(false))
                        {
                            revision = Math.Max(revision, item.Revision);
                            Release(readSignal);
                        }
                    }
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.Debug($"{Prefix}the watch ended ({ex.GetType().Name}) and will be reopened.");
                }

                await Task.Delay(RetryIntervalMilliseconds, token)
                    .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }

        private static void Release(SemaphoreSlim signal)
        {
            try
            {
                if (signal.CurrentCount == 0)
                {
                    signal.Release();
                }
            }
            // codeql[cs/empty-catch-block]
            catch (SemaphoreFullException)
            {
            }
        }

        private async Task EnsureAdminAsync(RespOrchestratorSettings settings, CancellationToken token)
        {
            var fingerprint = string.Join('\n', settings.RespConnectionString, settings.Topology,
                settings.ProbeTimeoutMilliseconds, settings.CommandTimeoutMilliseconds);
            var etcd = string.Join('\n', settings.InstanceName, settings.ClusterName, settings.EtcdUsername,
                settings.EtcdPassword, settings.LeaseSeconds,
                string.Join(',', (settings.EtcdEndpoints ?? []).Order(StringComparer.Ordinal)));

            if (session != null && settings.EtcdEndpoints is not { Count: > 0 })
            {
                etcd = sessionFingerprint;
            }

            if (session != null && etcd != sessionFingerprint)
            {
                await LeaveAsync(false, token).ConfigureAwait(false);
            }

            var changed = fingerprint != adminFingerprint;

            if (changed && admin != null)
            {
                await LeaveAsync(false, token).ConfigureAwait(false);
                admin.Dispose();
                admin = null;
                detectedAt = null;
                tracker = new RespOrchestratorWindowTracker(clock);
                history = new RespQuorumWarningHistory();
                warned = null;
                currentQuorum = null;
                currentNodeStatus = [];
            }

            adminFingerprint = fingerprint;
            sessionFingerprint = etcd;

            var since = clock.MonotonicMilliseconds - detectedAt;
            var due = admin == null ? since == null || changed || since >= UnknownRedetectMilliseconds :
                !settings.Enabled ? since >= DisabledRedetectMilliseconds :
                detection is { Mode: not RespOrchestratorMode.Act } && since >= RedetectInterval();

            if (!due)
            {
                return;
            }

            detectedAt = clock.MonotonicMilliseconds;
            detectedUtc = clock.UtcNow;

            var created = await adminFactory(settings, token).ConfigureAwait(false);

            if (detection == null || detection != created.Detection)
            {
                log.Info($"{Prefix}detected {created.Detection.Kind}, mode {created.Detection.Mode}.");
            }

            admin?.Dispose();
            admin = created.Admin;
            creation = created;
            detection = created.Detection;
            externalCheckedAt = null;
        }

        private int RedetectInterval()
        {
            return detection.Concern == RespTopologyConcern.NoRecognisedNode
                ? UnknownRedetectMilliseconds
                : RedetectMilliseconds;
        }

        private async Task CheckExternalManagerAsync(CancellationToken token)
        {
            var now = clock.MonotonicMilliseconds;

            if (now - externalCheckedAt < RedetectMilliseconds)
            {
                return;
            }

            externalCheckedAt = now;

            var indicated = await Task.WhenAll(creation.ConfiguredEndpoints.Select(async endpoint =>
            {
                try
                {
                    return await admin.DetectExternalManagerAsync(endpoint, token).ConfigureAwait(false);
                }
                catch (Exception) when (!token.IsCancellationRequested)
                {
                    return false;
                }
            })).ConfigureAwait(false);

            if (indicated.Any(found => found))
            {
                detection = new RespTopologyDetection(RespOrchestratorTopologyKind.SentinelManaged,
                    RespOrchestratorMode.Refused, RespTopologyConcern.ExternalManager);
                detectedAt = now;
            }
        }

        private async Task<RespTopologyObservation> ProbeAsync(CancellationToken token)
        {
            var nodes = await Task.WhenAll(creation.ConfiguredEndpoints.Select(async endpoint =>
            {
                try
                {
                    return await admin.ObserveAsync(endpoint, token).ConfigureAwait(false);
                }
                catch (Exception) when (!token.IsCancellationRequested)
                {
                    return new RespNodeObservation { Endpoint = endpoint };
                }
            })).ConfigureAwait(false);

            return new RespTopologyObservation
            {
                ObservedUtc = clock.UtcNow,
                TopologyKind = detection.Kind,
                Mode = detection.Mode,
                Nodes = nodes
            };
        }

        private async Task StandAsideAsync(RespOrchestratorSettings settings, CancellationToken token)
        {
            await LeaveAsync(!settings.Enabled || detection.Mode == RespOrchestratorMode.Refused, token)
                .ConfigureAwait(false);

            if (dormant
                && currentQuorum != null
                && currentQuorum.Enabled == settings.Enabled
                && currentQuorum.ModeId == detection.Mode
                && currentQuorum.CreatedDate >= detectedUtc)
            {
                return;
            }

            dormant = true;

            var observation = await ProbeAsync(token).ConfigureAwait(false);
            var quorum = RespOrchestratorQuorumEvaluator.Evaluate(new RespQuorumInputs
            {
                Observation = observation
            }, settings, clock.UtcNow);

            currentNodeStatus = [];
            currentQuorum = quorum;
            Warn(quorum, settings);

            if (settings.Enabled
                && detection.Concern is RespTopologyConcern.MixedFlavours or RespTopologyConcern.MultipleShards
                    or RespTopologyConcern.NodesCannotReplicate or RespTopologyConcern.NoRecognisedNode
                && Due("concern " + detection.Concern, settings.QuorumWarnRepeatSeconds * 1000L))
            {
                log.Warn($"{Prefix}idle because of {detection.Concern}.");
            }
        }

        private async Task ParticipateAsync(RespOrchestratorSettings settings, CancellationToken token)
        {
            dormant = false;

            var current = session;

            if (current == null)
            {
                current = new RespOrchestratorEtcdSession(gatewayFactory(settings), clock, settings.InstanceName,
                    settings.ClusterName, settings.LeaseSeconds);
                executor = new RespOrchestratorExecutor(current, tracker, clock, log);
                gateStartedAt = clock.MonotonicMilliseconds;
                gated = true;
                gatePublishMark = 0;
                etcdLost = false;
                published = null;
                Interlocked.Exchange(ref lastIteration, clock.MonotonicMilliseconds);
                Interlocked.Exchange(ref dirtySince, 0);
                primaryEntry = null;
                session = current;
                Release(readSignal);
            }

            var observation = await ProbeAsync(token).ConfigureAwait(false);
            var snapshot = current.Snapshot;
            var primaryWasUnreachable = tracker.PrimaryUnreachableFor != null;

            tracker.Observe(observation, snapshot.State);

            if (!primaryWasUnreachable && tracker.PrimaryUnreachableFor != null)
            {
                Release(readSignal);
            }

            await PublishAsync(current, observation, snapshot, settings, token).ConfigureAwait(false);
            LeadershipEvents(current, settings);
            NotifyPrimaryChange(current, token);

            var quorum = RespOrchestratorQuorumEvaluator.Evaluate(new RespQuorumInputs
            {
                Observation = observation,
                Snapshot = snapshot,
                IsLeader = current.Election.IsLeader,
                SinceLastEtcdSuccess = current.SinceLastSuccess,
                EtcdMembersHealthy = current.HealthyMembers,
                LastPrimaryOffset = tracker.LastPrimaryOffset
            }, settings, clock.UtcNow);

            if (etcdLost && quorum.EtcdReachable)
            {
                etcdLost = false;
                gated = true;
                gatePublishMark = 0;
                gateStartedAt = clock.MonotonicMilliseconds;
                published = null;
                Release(wake);

                return;
            }

            if (gated && !GateOpen(current, snapshot, quorum, settings))
            {
                return;
            }

            etcdLost = !quorum.EtcdReachable;

            currentQuorum = quorum;
            currentNodeStatus = RespOrchestratorNodeStatusSampler.Sample(observation, snapshot.State,
                current.Election.Term, settings, clock.UtcNow);
            Warn(quorum, settings);

            var action = RespOrchestratorPlanner.Plan(observation, snapshot, quorum, tracker.Current(),
                quorum.IsLeader, settings);
            tracker.Planned(action);

            var wrote = false;

            try
            {
                if (action.Kind == RespPlannedActionKind.Wait)
                {
                    ReportWait(action, quorum, current, settings);
                }
                else
                {
                    var outcome = await executor
                        .ExecuteAsync(action, observation, snapshot, admin, settings, token).ConfigureAwait(false);
                    wrote = !ReferenceEquals(current.Snapshot, snapshot);
                    urgent = action.Kind == RespPlannedActionKind.Promote && outcome == RespExecutionOutcome.Done;
                }

                var leaderTerm = current.Election.Term;

                if (!wrote
                    && leaderTerm != null
                    && quorum.EtcdReachable
                    && snapshot.Leader?.Term == leaderTerm
                    && snapshot.Observers.ContainsKey(settings.InstanceName)
                    && RespOrchestratorQuorumEvaluator.RosterNeedsWrite(snapshot.State?.Roster,
                        RespOrchestratorQuorumEvaluator.NextRoster(snapshot, settings, clock.UtcNow), settings))
                {
                    await executor.WriteRosterAsync(observation, snapshot, settings, token).ConfigureAwait(false);
                }
            }
            catch (LeadershipLostException ex)
            {
                if (Due("guard " + ex.Message, RepeatMilliseconds))
                {
                    log.Info($"{Prefix}{action.Kind} was not carried out. {ex.Message}");
                }

                Release(readSignal);
            }
            catch (EtcdUnavailableException ex)
            {
                Failed("state write", ex);
                Release(readSignal);
            }

            NotifyPrimaryChange(current, token);
        }

        private bool GateOpen(RespOrchestratorEtcdSession current, RespOrchestratorSnapshot snapshot,
            RespQuorumEvaluation quorum, RespOrchestratorSettings settings)
        {
            var ready = quorum.EtcdReachable
                        && gatePublishMark > 0
                        && current.AppliedRead > gatePublishMark
                        && current.HealthSampledAt != null
                        && snapshot.Observers.ContainsKey(settings.InstanceName);

            if (!ready && clock.MonotonicMilliseconds - gateStartedAt < settings.LeaseSeconds * 1000L)
            {
                return false;
            }

            gated = false;

            return true;
        }

        private async Task PublishAsync(RespOrchestratorEtcdSession current, RespTopologyObservation observation,
            RespOrchestratorSnapshot snapshot, RespOrchestratorSettings settings, CancellationToken token)
        {
            var leaseId = current.Election.LeaseId;

            if (leaseId == null)
            {
                published = null;
                Interlocked.Exchange(ref dirtySince, 0);

                return;
            }

            var confirm = TimeSpan.FromMilliseconds(settings.HardConfirmMilliseconds);
            var report = RespOrchestratorQuorumEvaluator.BuildReport(observation, snapshot.State,
                tracker.PrimaryUnreachableSinceUtc, clock.UtcNow);
            var primaryUnconfirmed = tracker.PrimaryUnreachableFor < confirm;
            var followedUnconfirmed = tracker.FollowedUnreachableFor < confirm;

            if ((primaryUnconfirmed || followedUnconfirmed) && published != null && publishedLease == leaseId)
            {
                return;
            }

            if (!report.PrimaryReachable && !(tracker.PrimaryUnreachableFor >= confirm))
            {
                report = report with { PrimaryReachable = true, EvidenceId = null, UnreachableSinceUtc = null };
            }

            if (report.FollowedNodeKey != null && !report.FollowedReachable
                                               && !(tracker.FollowedUnreachableFor >= confirm))
            {
                report = report with { FollowedReachable = true, FollowedEvidenceId = null };
            }

            var absent = current.AppliedRead > publishedMark && !snapshot.Observers.ContainsKey(settings.InstanceName);

            if (published != null && publishedLease == leaseId && Same(published, report) && !absent)
            {
                return;
            }

            try
            {
                await current.PublishAsync(leaseId.Value, report, token).ConfigureAwait(false);
            }
            catch (EtcdUnavailableException ex)
            {
                published = null;
                Interlocked.CompareExchange(ref dirtySince, clock.MonotonicMilliseconds, 0);
                Failed("publish", ex);

                return;
            }

            published = report;
            publishedLease = leaseId.Value;
            publishedMark = current.ReadsStarted;
            Interlocked.Exchange(ref dirtySince, 0);

            if (gated && gatePublishMark == 0)
            {
                gatePublishMark = Math.Max(1, publishedMark);
            }

            Release(readSignal);
        }

        private static bool Same(RespObserverReport first, RespObserverReport second)
        {
            return first.PrimaryNodeKey == second.PrimaryNodeKey
                   && first.PrimaryReachable == second.PrimaryReachable
                   && first.EvidenceId == second.EvidenceId
                   && first.ReplicaLinksDown == second.ReplicaLinksDown
                   && first.ReplicasReachable == second.ReplicasReachable
                   && first.FollowedNodeKey == second.FollowedNodeKey
                   && first.FollowedReachable == second.FollowedReachable
                   && first.FollowedEvidenceId == second.FollowedEvidenceId
                   && first.ReachableEndpoints.SequenceEqual(second.ReachableEndpoints);
        }

        private void NotifyPrimaryChange(RespOrchestratorEtcdSession current, CancellationToken token)
        {
            if (current.AppliedRead == 0)
            {
                return;
            }

            var state = current.Snapshot.State;
            var entry = RespOrchestratorQuorumEvaluator.HasPrimary(state)
                ? $"{state.PrimaryNodeKey}|{state.PrimaryEndpoint}|{state.FailoverCount}"
                : string.Empty;

            if (primaryEntry == entry)
            {
                return;
            }

            var first = primaryEntry == null;
            primaryEntry = entry;

            if (!first && entry.Length > 0)
            {
                Reconfiguring = ReconfigureAsync(token);
            }
        }

        private async Task ReconfigureAsync(CancellationToken token)
        {
            try
            {
                await reconfigure(token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Warn($"{Prefix}the reconfiguration after a change of primary failed ({ex.GetType().Name}).");
            }
        }

        private void LeadershipEvents(RespOrchestratorEtcdSession current, RespOrchestratorSettings settings)
        {
            var held = current.Election.Term;

            if (held == term)
            {
                return;
            }

            if (term != null)
            {
                Capture(RespOrchestratorEventType.LeadershipLost, term, settings);
                log.Warn($"{Prefix}leadership of term {term} was lost.");
            }

            if (held != null)
            {
                Capture(RespOrchestratorEventType.LeadershipAcquired, held, settings);
                log.Info($"{Prefix}leadership acquired with term {held}.");
            }

            term = held;
        }

        private void Capture(RespOrchestratorEventType eventType, long? eventTerm, RespOrchestratorSettings settings)
        {
            RespOrchestratorEventCapture.Enqueue(new RespOrchestratorEventRecord
            {
                OccurredDate = clock.UtcNow,
                Instance = settings.InstanceName,
                ClusterName = settings.ClusterName,
                Term = eventTerm,
                EventTypeId = eventType
            });
        }

        private void ReportWait(RespPlannedAction action, RespQuorumEvaluation quorum,
            RespOrchestratorEtcdSession current, RespOrchestratorSettings settings)
        {
            if (action.EventTypeId is not { } eventType)
            {
                return;
            }

            RespOrchestratorEventCapture.Enqueue(new RespOrchestratorEventRecord
            {
                OccurredDate = clock.UtcNow,
                Instance = settings.InstanceName,
                ClusterName = settings.ClusterName,
                Term = current.Election.Term,
                EventTypeId = eventType,
                NodeEndpoint = quorum.PrimaryEndpoint,
                ReasonId = action.ReasonId,
                EvidenceId = quorum.EvidenceId,
                DegradedQuorum = quorum.ObserverQuorumBasisId == RespOrchestratorQuorumBasis.Degraded
            });
            tracker.Reported(eventType, action.ReasonId);
            log.Warn($"{Prefix}{eventType} for primary {quorum.PrimaryEndpoint}, reason {action.ReasonId}.");
        }

        private void Warn(RespQuorumEvaluation quorum, RespOrchestratorSettings settings)
        {
            var result = RespOrchestratorQuorumWarnings.Evaluate(warned, quorum, history, settings, clock.UtcNow);
            warned = quorum;
            history = result.History;

            foreach (var warning in result.ThisInstance.Concat(result.LeaderOnly))
            {
                if (warning.IsRecovery)
                {
                    log.Info(warning.Message);
                }
                else
                {
                    log.Warn(warning.Message);
                }

                if (warning.EventTypeId is { } eventType)
                {
                    RespOrchestratorEventCapture.Enqueue(new RespOrchestratorEventRecord
                    {
                        OccurredDate = clock.UtcNow,
                        Instance = settings.InstanceName,
                        ClusterName = settings.ClusterName,
                        Term = quorum.Term,
                        EventTypeId = eventType,
                        PartyId = warning.PartyId,
                        NodeEndpoint = quorum.PrimaryEndpoint,
                        DegradedQuorum = quorum.ObserverQuorumBasisId == RespOrchestratorQuorumBasis.Degraded,
                        Detail = warning.Message
                    });
                }
            }
        }

        private async Task LeaveAsync(bool departed, CancellationToken token)
        {
            var current = session;

            if (current == null)
            {
                return;
            }

            await current.LeaveAsync(departed, token).ConfigureAwait(false);
            LeadershipEvents(current, settingsProvider());
            session = null;
            current.Dispose();
        }

        private bool Due(string key, long everyMilliseconds)
        {
            lock (logGate)
            {
                var now = clock.MonotonicMilliseconds;

                if (logged.TryGetValue(key, out var last) && now - last < everyMilliseconds)
                {
                    return false;
                }

                logged[key] = now;

                return true;
            }
        }

        private void Failed(string operation, Exception exception)
        {
            if (Due(operation + exception.GetType().Name, RepeatMilliseconds))
            {
                log.Warn($"{Prefix}the {operation} failed ({exception.GetType().Name}: {exception.Message}).");
            }
        }
    }
}