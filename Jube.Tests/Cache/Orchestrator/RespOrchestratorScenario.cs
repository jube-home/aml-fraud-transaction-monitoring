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
using System.Linq;
using Jube.Cache.Orchestrator;
using Jube.Cache.Orchestrator.Models;
using Jube.Data.Repository.Models;

namespace Jube.Test.Cache.Orchestrator
{
    public static class RespOrchestratorScenario
    {
        public const string Me = "app1";

        public static readonly DateTime Now = new(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);

        public static RespOrchestratorSettings Settings => new()
        {
            Enabled = true,
            InstanceName = Me,
            EtcdEndpoints = ["etcd1:2379", "etcd2:2379", "etcd3:2379", "etcd4:2379", "etcd5:2379"]
        };

        public static RespNodeEndpoint At(int number)
        {
            return new RespNodeEndpoint($"node{number}", 6379);
        }

        public static string Key(int number)
        {
            return $"id{number}";
        }

        public static RespNodeObservation Primary(int number, long offset = 1000, long generation = 1,
            bool ownsData = true)
        {
            return new RespNodeObservation
            {
                Endpoint = At(number),
                Reachable = true,
                NodeKey = Key(number),
                IsPrimary = true,
                OwnsData = ownsData,
                Generation = generation,
                ReplicationOffset = offset
            };
        }

        public static RespNodeObservation Empty(int number)
        {
            return Primary(number, 0, 0, false);
        }

        public static RespNodeObservation Replica(int number, int of = 1, long offset = 1000, bool linkUp = true)
        {
            return new RespNodeObservation
            {
                Endpoint = At(number),
                Reachable = true,
                NodeKey = Key(number),
                PrimaryNodeKey = Key(of),
                PrimaryLinkUp = linkUp,
                Generation = 1,
                ReplicationOffset = offset
            };
        }

        public static RespNodeObservation Down(int number)
        {
            return new RespNodeObservation { Endpoint = At(number) };
        }

        public static RespTopologyObservation Garnet(params RespNodeObservation[] nodes)
        {
            var table = nodes.Select((node, index) => new RespKnownNode
            {
                NodeKey = node.NodeKey ?? Key(index + 1),
                Endpoint = node.Endpoint,
                IsPrimary = node.IsPrimary,
                OwnsData = node.OwnsData,
                PrimaryNodeKey = node.PrimaryNodeKey,
                Connected = node.Reachable
            }).ToList();

            return Observation(RespOrchestratorTopologyKind.GarnetCluster, [
                .. nodes.Select(node => node.Reachable
                    ? node with
                    {
                        KnownNodes = [.. table.Select(known => known with { IsSelf = known.NodeKey == node.NodeKey })]
                    }
                    : node)
            ]);
        }

        public static RespTopologyObservation Unjoined(params RespNodeObservation[] nodes)
        {
            return Observation(RespOrchestratorTopologyKind.GarnetCluster, [
                .. nodes.Select(node => node with
                {
                    KnownNodes =
                    [
                        new RespKnownNode
                        {
                            NodeKey = node.NodeKey, Endpoint = node.Endpoint, IsSelf = true, IsPrimary = node.IsPrimary,
                            OwnsData = node.OwnsData
                        }
                    ]
                })
            ]);
        }

        public static RespTopologyObservation Redis(params RespNodeObservation[] nodes)
        {
            return Observation(RespOrchestratorTopologyKind.RedisReplication, [
                .. nodes.Select(node => node with
                {
                    NodeKey = node.Reachable ? node.Endpoint.ToString() : null,
                    PrimaryNodeKey = node.PrimaryNodeKey == null
                        ? null
                        : $"node{node.PrimaryNodeKey[2..]}:6379",
                    Generation = null
                })
            ]);
        }

        public static RespTopologyObservation Observation(RespOrchestratorTopologyKind kind,
            params RespNodeObservation[] nodes)
        {
            return new RespTopologyObservation
            {
                ObservedUtc = Now,
                TopologyKind = kind,
                Mode = RespOrchestratorMode.Act,
                Nodes = nodes
            };
        }

        public static RespOrchestratorState State(int primary = 1)
        {
            return new RespOrchestratorState
            {
                TopologyKindId = RespOrchestratorTopologyKind.GarnetCluster,
                Formed = true,
                PrimaryNodeKey = Key(primary),
                PrimaryEndpoint = At(primary).ToString(),
                PrimaryGeneration = 1
            };
        }

        public static RespOrchestratorState RedisState(int primary = 1)
        {
            return State(primary) with
            {
                TopologyKindId = RespOrchestratorTopologyKind.RedisReplication,
                PrimaryNodeKey = At(primary).ToString(),
                PrimaryGeneration = 0
            };
        }

        public static RespOrchestratorSnapshot Snapshot(RespOrchestratorState? state, int live = 3,
            int unreachable = 0, int? roster = null,
            RespOrchestratorEvidence evidence = RespOrchestratorEvidence.Hard)
        {
            var observers = Enumerable.Range(1, live).ToDictionary(number => $"app{number}", number =>
                new RespObserverReport
                {
                    PrimaryNodeKey = state?.PrimaryNodeKey,
                    PrimaryReachable = number > unreachable,
                    EvidenceId = number > unreachable ? null : evidence,
                    ReportedUtc = Now
                });

            var members = Enumerable.Range(1, roster ?? live).ToDictionary(number => $"app{number}", _ => Now);

            return new RespOrchestratorSnapshot
            {
                Leader = new RespLeaderRecord { Instance = Me, Term = 7, AcquiredUtc = Now.AddMinutes(-10) },
                State = state == null ? null : state with { Roster = members },
                StateModRevision = state == null ? 0 : 11,
                Observers = observers
            };
        }

        public static RespLocalWindows Unreachable(int milliseconds = 5000)
        {
            return new RespLocalWindows { PrimaryUnreachableFor = TimeSpan.FromMilliseconds(milliseconds) };
        }

        public static RespLocalWindows Seen(int milliseconds, int unreachableMilliseconds = 5000)
        {
            return Unreachable(unreachableMilliseconds) with
            {
                IntentSeenFor = TimeSpan.FromMilliseconds(milliseconds)
            };
        }

        public static RespOrchestratorSnapshot FollowedSnapshot(RespOrchestratorState state, int followed,
            int live = 3, int unreachable = 3, int? roster = null)
        {
            var snapshot = Snapshot(state, live, 0, roster);
            var observers = snapshot.Observers.ToDictionary(pair => pair.Key, pair => pair.Value with
            {
                FollowedNodeKey = Key(followed),
                FollowedReachable = int.Parse(pair.Key[3..]) > unreachable,
                FollowedEvidenceId = int.Parse(pair.Key[3..]) > unreachable ? null : RespOrchestratorEvidence.Silent
            });

            return snapshot with { Observers = observers };
        }

        public static RespQuorumEvaluation Evaluate(RespTopologyObservation observation,
            RespOrchestratorSnapshot snapshot, bool isLeader = true, RespOrchestratorSettings? settings = null,
            int healthyMembers = 5, TimeSpan? sinceEtcd = null)
        {
            return RespOrchestratorQuorumEvaluator.Evaluate(new RespQuorumInputs
            {
                Observation = observation,
                Snapshot = snapshot,
                IsLeader = isLeader,
                SinceLastEtcdSuccess = sinceEtcd ?? TimeSpan.FromMilliseconds(100),
                EtcdMembersHealthy = healthyMembers
            }, settings ?? Settings, Now);
        }

        public static RespPlannedAction Plan(RespTopologyObservation observation, RespOrchestratorSnapshot snapshot,
            RespLocalWindows? windows = null, bool isLeader = true, RespOrchestratorSettings? settings = null,
            TimeSpan? sinceEtcd = null)
        {
            settings ??= Settings;
            var quorum = Evaluate(observation, snapshot, isLeader, settings, sinceEtcd: sinceEtcd);

            return RespOrchestratorPlanner.Plan(observation, snapshot, quorum, windows ?? new RespLocalWindows(),
                isLeader, settings);
        }
    }
}