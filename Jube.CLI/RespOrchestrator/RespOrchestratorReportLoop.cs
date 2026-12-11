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

namespace Jube.CLI.RespOrchestrator
{
    using Jube.Cache.Orchestrator;
    using Jube.Cache.Orchestrator.Models;

    public sealed class RespOrchestratorReportLoop(RespOrchestrator orchestrator)
    {
        private const int IntervalMilliseconds = 50;
        private string? reported;

        public async Task RunAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                Report();
                await Task.Delay(IntervalMilliseconds, token).ConfigureAwait(false);
            }
        }

        public void Report()
        {
            foreach (var item in RespOrchestratorEventCapture.DrainAll())
            {
                RespOrchestratorOutput.WriteAt(new DateTimeOffset(item.OccurredDate).ToUnixTimeMilliseconds(),
                    "EVENT",
                    $"type={item.EventTypeId} term={item.Term} node={item.NodeEndpoint} previous={item.PreviousValue} " +
                    $"new={item.NewValue} reason={item.ReasonId} party={item.PartyId} evidence={item.EvidenceId} " +
                    $"degraded={item.DegradedQuorum} loss={item.EstimatedLossBytes} detail={item.Detail}");
            }

            if (orchestrator.CurrentQuorum is not { } quorum)
            {
                return;
            }

            var line = Describe(quorum);

            if (line == reported)
            {
                return;
            }

            reported = line;
            RespOrchestratorOutput.Write("QUORUM", line);
        }

        private static string Describe(RespQuorumEvaluation quorum)
        {
            return $"enabled={quorum.Enabled} kind={quorum.TopologyKindId} mode={quorum.ModeId} " +
                   $"isLeader={quorum.IsLeader} leader={quorum.LeaderInstance} etcd={quorum.EtcdReachable} " +
                   $"etcdQuorum={quorum.EtcdQuorumMet} roster={quorum.ObserverRoster} live={quorum.ObserversLive} " +
                   $"required={quorum.ObserverQuorumRequired} basis={quorum.ObserverQuorumBasisId} " +
                   $"observerQuorum={quorum.ObserverQuorumMet} primary={quorum.PrimaryEndpoint} " +
                   $"primaryReachable={quorum.PrimaryReachable} nodes={quorum.NodesReachable} " +
                   $"attached={quorum.ReplicasAttached} redundancy={quorum.RedundancyId} state={quorum.QuorumStateId}";
        }
    }
}
