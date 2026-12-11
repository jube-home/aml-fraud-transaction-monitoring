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

using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Cache.Orchestrator.Interfaces;
using Jube.Cache.Orchestrator.Models;
using Jube.Data.Repository.Models;

namespace Jube.Test.Cache.Orchestrator.Fakes
{
    public sealed class FakeRespTopologyAdmin(FakeRespCluster cluster, string instance) : IRespTopologyAdmin
    {
        public RespOrchestratorTopologyKind Kind => cluster.Kind;

        public async Task<RespNodeObservation> ObserveAsync(RespNodeEndpoint endpoint, CancellationToken token)
        {
            if (cluster.Hung.TryGetValue(instance, out var hung))
            {
                await hung.Task.WaitAsync(token);
            }

            return cluster.Observe(instance, endpoint);
        }

        public Task FormAsync(RespNodeEndpoint primary, CancellationToken token)
        {
            cluster.Record(instance, "form", primary);

            if (!cluster.Garnet)
            {
                return Task.CompletedTask;
            }

            cluster.At(primary).Generation = 1;
            cluster.At(primary).Owns = true;

            return Task.CompletedTask;
        }

        public Task PromoteAsync(RespNodeEndpoint candidate, CancellationToken token)
        {
            cluster.Record(instance, cluster.At(candidate).IsPrimary ? "ensure" : "promote", candidate);
            token.ThrowIfCancellationRequested();
            cluster.Promote(candidate);

            return Task.CompletedTask;
        }

        public Task AbortPromotionAsync(RespNodeEndpoint target, CancellationToken token)
        {
            cluster.Record(instance, "abort", target);
            cluster.At(target).PromotionState = RespPromotionState.None;

            return Task.CompletedTask;
        }

        public Task AttachReplicaAsync(RespNodeEndpoint replica, RespNodeEndpoint primary, string primaryNodeKey,
            CancellationToken token)
        {
            cluster.Record(instance, "attach", replica);
            Follow(replica, primaryNodeKey);

            return Task.CompletedTask;
        }

        public Task MeetAsync(RespNodeEndpoint primary, RespNodeEndpoint node, CancellationToken token)
        {
            cluster.Record(instance, "meet", node);
            cluster.At(primary).Known.Add(cluster.At(node).Key);
            cluster.At(node).Known.UnionWith(cluster.At(primary).Known);

            return Task.CompletedTask;
        }

        public Task ForgetAsync(RespNodeEndpoint on, string nodeKey, CancellationToken token)
        {
            cluster.Record(instance, "forget", on);
            cluster.At(on).Known.Remove(nodeKey);

            return Task.CompletedTask;
        }

        public Task RestoreOwnershipAsync(RespNodeEndpoint primary, CancellationToken token)
        {
            cluster.Record(instance, "restore", primary);
            cluster.At(primary).Owns = true;

            return Task.CompletedTask;
        }

        public Task HardenGenerationAsync(RespNodeEndpoint primary, CancellationToken token)
        {
            cluster.Record(instance, "harden", primary);
            cluster.At(primary).Generation = cluster.Nodes.Max(node => node.Generation) + 1;

            return Task.CompletedTask;
        }

        public Task DemoteAsync(RespNodeEndpoint stalePrimary, RespNodeEndpoint primary, CancellationToken token)
        {
            cluster.Record(instance, "demote", stalePrimary);
            Follow(stalePrimary, cluster.At(primary).Key);

            return Task.CompletedTask;
        }

        public Task<bool> DetectExternalManagerAsync(RespNodeEndpoint endpoint, CancellationToken token)
        {
            return Task.FromResult(cluster.ExternalManager);
        }

        public void Dispose()
        {
        }

        private void Follow(RespNodeEndpoint replica, string primaryNodeKey)
        {
            var node = cluster.At(replica);
            node.IsPrimary = false;
            node.Owns = false;
            node.PrimaryKey = primaryNodeKey;
        }
    }
}
