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
using System.Threading;
using System.Threading.Tasks;
using Jube.BackgroundJobs.Interfaces;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Cache.Orchestrator;
using Jube.Cache.Orchestrator.Models;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using log4net;

namespace Jube.Engine.Observability.RespHighAvailability
{
    public sealed class RespOrchestratorRowWriter(
        Func<RespQuorumEvaluation> currentQuorum,
        Func<IReadOnlyList<RespNodeStatusSample>> currentNodeStatus,
        Func<RespOrchestratorSettings> settingsProvider,
        Func<string> connectionString,
        ILog log,
        IBackgroundJobRegistry backgroundJobs,
        Func<List<RespOrchestratorEventRecord>> drainEvents = null,
        Func<DateTime> utcNow = null)
    {
        private const string JobName = "RespOrchestratorRowWriterTask";
        private const int PollMilliseconds = 500;
        private const int MaximumPendingEvents = 20000;
        private const int MinimumStaleSeconds = 10;
        private const int ClusterNameLength = 64;
        private const int TextLength = 255;
        private const int DetailLength = 2048;

        private readonly Func<List<RespOrchestratorEventRecord>> drain =
            drainEvents ?? RespOrchestratorEventCapture.DrainAll;

        private readonly Func<DateTime> now = utcNow ?? (() => DateTime.UtcNow);
        private readonly Queue<RespOrchestratorEventRecord> pending = new();
        private RespQuorumEvaluation writtenQuorum;
        private DateTime quorumWrittenDate;
        private DateTime? statusWrittenDate;

        public async Task StartAsync(CancellationToken token)
        {
            var job = backgroundJobs.Register(JobName);

            try
            {
                while (!token.IsCancellationRequested)
                {
                    await PlatformHoldGate.WaitAsync(JobName, token).ConfigureAwait(false);

                    using (var run = job.Start())
                    {
                        try
                        {
                            var written = await FlushAsync(token).ConfigureAwait(false);

                            if (written == 0)
                            {
                                run.Skipped();
                            }
                            else
                            {
                                run.Items(written);
                            }
                        }
                        catch (Exception ex) when (!token.IsCancellationRequested)
                        {
                            run.Failed(new InvalidOperationException(
                                $"The RESP orchestrator rows could not be written ({ex.GetType().Name}) and will be tried again."));
                        }
                    }

                    await Task.Delay(PollMilliseconds, token).ConfigureAwait(false);
                }
            }
            // codeql[cs/empty-catch-block]
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
        }

        internal async Task<int> FlushAsync(CancellationToken token)
        {
            Collect();

            var settings = settingsProvider();
            var time = now();
            var quorum = currentQuorum();
            var quorumDue = IsQuorumDue(quorum, settings, time);

            if (quorum is not { IsLeader: true })
            {
                statusWrittenDate = null;
            }

            var samples = quorum is { IsLeader: true } ? currentNodeStatus() : [];
            var statusDue = samples.Count > 0 &&
                            (statusWrittenDate == null
                             || Elapsed(statusWrittenDate.Value, time, settings.StatusSampleSeconds));

            if (pending.Count == 0 && !quorumDue && !statusDue)
            {
                return 0;
            }

            await using var dbContext =
                DataConnectionDbContext.GetResilientDbContextDataConnection(connectionString(), log);

            var written = 0;
            var eventRepository = new RespOrchestratorEventRepository(dbContext);

            while (pending.TryPeek(out var record))
            {
                await eventRepository.InsertAsync(Row(record), token).ConfigureAwait(false);
                pending.Dequeue();
                written++;
            }

            if (quorumDue)
            {
                await new RespOrchestratorQuorumRepository(dbContext).InsertAsync(Row(quorum, time), token)
                    .ConfigureAwait(false);
                writtenQuorum = quorum;
                quorumWrittenDate = time;
                written++;
            }

            if (!statusDue)
            {
                return written;
            }

            var statusRepository = new RespOrchestratorStatusRepository(dbContext);

            foreach (var sample in samples)
            {
                await statusRepository.InsertAsync(Row(sample, time), token).ConfigureAwait(false);
                written++;
            }

            statusWrittenDate = time;

            return written;
        }

        private void Collect()
        {
            foreach (var record in drain())
            {
                pending.Enqueue(record);
            }

            var excess = pending.Count - MaximumPendingEvents;

            if (excess <= 0)
            {
                return;
            }

            for (var i = 0; i < excess; i++)
            {
                pending.Dequeue();
            }

            RespOrchestratorEventCapture.AddDroppedCount(excess);
        }

        private bool IsQuorumDue(RespQuorumEvaluation quorum, RespOrchestratorSettings settings, DateTime time)
        {
            if (quorum == null)
            {
                return false;
            }

            // ReSharper disable once ConvertIfStatementToSwitchStatement
            if (!quorum.Enabled && quorum.TopologyKindId is not (RespOrchestratorTopologyKind.GarnetCluster
                    or RespOrchestratorTopologyKind.RedisReplication))
            {
                return false;
            }

            if (quorum.Enabled
                && quorum.ModeId is RespOrchestratorMode.Act or RespOrchestratorMode.ObserveOnly
                && time - quorum.CreatedDate >
                TimeSpan.FromSeconds(Math.Max(MinimumStaleSeconds, settings.QuorumSampleSeconds)))
            {
                return false;
            }

            return writtenQuorum == null
                   || RespOrchestratorQuorumEvaluator.StateChanged(writtenQuorum, quorum)
                   || Elapsed(quorumWrittenDate, time, settings.QuorumSampleSeconds);
        }

        private static bool Elapsed(DateTime since, DateTime time, int seconds)
        {
            return time - since >= TimeSpan.FromSeconds(seconds) || time < since;
        }

        private static string Truncate(string value, int length)
        {
            if (value == null)
            {
                return null;
            }

            var text = value.Replace("\0", string.Empty);

            return text.Length <= length
                ? text
                : text[..(char.IsHighSurrogate(text[length - 1]) ? length - 1 : length)];
        }

        private static RespOrchestratorEvent Row(RespOrchestratorEventRecord record)
        {
            return new RespOrchestratorEvent
            {
                OccurredDate = record.OccurredDate,
                Instance = Truncate(record.Instance, TextLength),
                ClusterName = Truncate(record.ClusterName, ClusterNameLength),
                Term = record.Term,
                EventTypeId = (int)record.EventTypeId,
                NodeEndpoint = Truncate(record.NodeEndpoint, TextLength),
                NodeKey = Truncate(record.NodeKey, TextLength),
                PreviousValue = Truncate(record.PreviousValue, TextLength),
                NewValue = Truncate(record.NewValue, TextLength),
                ReasonId = (int?)record.ReasonId,
                PartyId = (int?)record.PartyId,
                EvidenceId = (int?)record.EvidenceId,
                DegradedQuorum = record.DegradedQuorum,
                CandidateOffset = record.CandidateOffset,
                LastPrimaryOffset = record.LastPrimaryOffset,
                EstimatedLossBytes = record.EstimatedLossBytes,
                Detail = Truncate(record.Detail, DetailLength)
            };
        }

        private static RespOrchestratorQuorum Row(RespQuorumEvaluation quorum, DateTime time)
        {
            return new RespOrchestratorQuorum
            {
                CreatedDate = time,
                Instance = Truncate(quorum.Instance, TextLength),
                ClusterName = Truncate(quorum.ClusterName, ClusterNameLength),
                Enabled = quorum.Enabled,
                TopologyKindId = (int)quorum.TopologyKindId,
                ModeId = (int)quorum.ModeId,
                IsLeader = quorum.IsLeader,
                LeaderInstance = Truncate(quorum.LeaderInstance, TextLength),
                Term = quorum.Term,
                EtcdReachable = quorum.EtcdReachable,
                EtcdMembersConfigured = quorum.EtcdMembersConfigured,
                EtcdMembersHealthy = quorum.EtcdMembersHealthy,
                EtcdQuorumMet = quorum.EtcdQuorumMet,
                ObserverRoster = quorum.ObserverRoster,
                ObserversLive = quorum.ObserversLive,
                ObserverQuorumRequired = quorum.ObserverQuorumRequired,
                ObserverQuorumBasisId = (int)quorum.ObserverQuorumBasisId,
                ObserverQuorumMet = quorum.ObserverQuorumMet,
                ObserversReportingPrimaryUnreachable = quorum.ObserversReportingPrimaryUnreachable,
                PrimaryEndpoint = Truncate(quorum.PrimaryEndpoint, TextLength),
                PrimaryReachable = quorum.PrimaryReachable,
                EvidenceId = (int?)quorum.EvidenceId,
                NodesConfigured = quorum.NodesConfigured,
                NodesReachable = quorum.NodesReachable,
                ReplicasAttached = quorum.ReplicasAttached,
                RedundancyId = (int)quorum.RedundancyId,
                MaximumReplicaLagBytes = quorum.MaximumReplicaLagBytes,
                CandidateEndpoint = Truncate(quorum.CandidateEndpoint, TextLength),
                QuorumStateId = (int)quorum.QuorumStateId
            };
        }

        private static RespOrchestratorStatus Row(RespNodeStatusSample sample, DateTime time)
        {
            return new RespOrchestratorStatus
            {
                CreatedDate = time,
                Instance = Truncate(sample.Instance, TextLength),
                ClusterName = Truncate(sample.ClusterName, ClusterNameLength),
                Term = sample.Term,
                NodeEndpoint = Truncate(sample.NodeEndpoint, TextLength),
                NodeKey = Truncate(sample.NodeKey, TextLength),
                RoleId = (int)sample.RoleId,
                Reachable = sample.Reachable,
                Generation = sample.Generation,
                ReplicationOffset = sample.ReplicationOffset,
                LagBytes = sample.LagBytes,
                PrimaryLinkUp = sample.PrimaryLinkUp
            };
        }
    }
}