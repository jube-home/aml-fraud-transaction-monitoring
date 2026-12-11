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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Cache.Orchestrator;
using Jube.Cache.Orchestrator.Etcd;
using Jube.Cache.Orchestrator.Models;
using Jube.Data.Repository.Models;
using Jube.Test.Cache.Orchestrator.Fakes;
using Jube.Test.Infrastructure;
using Newtonsoft.Json;

namespace Jube.Test.Cache.Orchestrator
{
    public sealed class RespOrchestratorHarness
    {
        public const int Tick = 250;

        private readonly List<RespOrchestratorEventRecord> events = [];

        public RespOrchestratorHarness(
            RespOrchestratorTopologyKind kind = RespOrchestratorTopologyKind.GarnetCluster, bool formed = true)
        {
            Clock = new FakeRespOrchestratorClock();
            Etcd = new FakeEtcdGateway(Clock);
            Cluster = new FakeRespCluster(kind, Clock);

            if (formed)
            {
                Cluster.Formed();
            }

            Keys = new EtcdKeys(ClusterName);
        }

        public string ClusterName { get; } = Guid.NewGuid().ToString("N");
        public FakeRespOrchestratorClock Clock { get; }
        public FakeEtcdGateway Etcd { get; }
        public FakeRespCluster Cluster { get; }
        public EtcdKeys Keys { get; }
        public List<FakeRespOrchestratorInstance> Instances { get; } = [];

        public IReadOnlyList<RespOrchestratorEventRecord> Events
        {
            get
            {
                events.AddRange(RespOrchestratorEventCapture.DrainAll()
                    .Where(record => record.ClusterName == ClusterName));

                return events;
            }
        }

        public RespOrchestratorState? State
        {
            get
            {
                var value = Etcd.Find(Keys.State)?.Value;

                return value == null ? null : JsonConvert.DeserializeObject<RespOrchestratorState>(value);
            }
        }

        public FakeRespOrchestratorInstance Leader =>
            Instances.Single(instance => !instance.Crashed && instance.Orchestrator.Session?.Election.IsLeader == true);

        public IEnumerable<FakeRespOrchestratorInstance> Followers =>
            Instances.Where(instance => !instance.Crashed && instance.Orchestrator.Session?.Election.IsLeader != true);

        public FakeRespOrchestratorInstance Add(string name)
        {
            var instance = new FakeRespOrchestratorInstance
            {
                Name = name,
                Etcd = new FakeEtcdPartition(Etcd, Clock),
                Log = new TestLog(),
                Settings = new RespOrchestratorSettings
                {
                    Enabled = true,
                    InstanceName = name,
                    ClusterName = ClusterName,
                    RespConnectionString = "node1:6379,node2:6379,node3:6379",
                    EtcdEndpoints = ["etcd1:2379", "etcd2:2379", "etcd3:2379"]
                }
            };

            instance.Orchestrator = new RespOrchestrator(() => instance.Settings, _ => instance.Etcd,
                (_, _) => Task.FromResult(Create(name)),
                _ =>
                {
                    instance.Reconfigured++;

                    return Task.CompletedTask;
                }, Clock, instance.Log);

            Instances.RemoveAll(other => other.Name == name);
            Instances.Add(instance);

            return instance;
        }

        public async Task<RespOrchestratorHarness> StartAsync(int count = 3, int milliseconds = 8000)
        {
            for (var number = 1; number <= count; number++)
            {
                Add($"app{number}");
            }

            await RunAsync(milliseconds);

            return this;
        }

        public async Task TickAsync()
        {
            foreach (var instance in Instances.Where(instance => !instance.Crashed).ToList())
            {
                await instance.Orchestrator.RenewStepAsync(CancellationToken.None);
                await instance.Orchestrator.ReadStepAsync(CancellationToken.None);
                await instance.Orchestrator.StepAsync(CancellationToken.None);
            }

            Clock.Advance(Tick);
            Etcd.ExpireLeases();
        }

        public async Task RunAsync(int milliseconds)
        {
            for (var elapsed = 0; elapsed < milliseconds; elapsed += Tick)
            {
                await TickAsync();
            }
        }

        public async Task<long> RunUntilAsync(Func<bool> condition, int limitMilliseconds = 30000)
        {
            var started = Clock.MonotonicMilliseconds;

            while (!condition())
            {
                if (Clock.MonotonicMilliseconds - started > limitMilliseconds)
                {
                    throw new TimeoutException("The condition was not met.");
                }

                await TickAsync();
            }

            return Clock.MonotonicMilliseconds - started;
        }

        private RespTopologyAdminCreation Create(string instance)
        {
            var detection = Cluster.ExternalManager
                ? new RespTopologyDetection(RespOrchestratorTopologyKind.SentinelManaged, RespOrchestratorMode.Refused,
                    RespTopologyConcern.ExternalManager)
                : new RespTopologyDetection(Cluster.Kind, RespOrchestratorMode.Act, RespTopologyConcern.None);

            return new RespTopologyAdminCreation(new FakeRespTopologyAdmin(Cluster, instance), detection,
                [.. Cluster.Nodes.Select(node => node.Endpoint)]);
        }
    }
}
