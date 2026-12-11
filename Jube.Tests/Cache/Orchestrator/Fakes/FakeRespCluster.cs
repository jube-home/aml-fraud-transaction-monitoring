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
using System.Threading.Tasks;
using Jube.Cache.Orchestrator.Models;
using Jube.Data.Repository.Models;
using Jube.Test.Cache.Orchestrator.Models;

namespace Jube.Test.Cache.Orchestrator.Fakes
{
    public sealed class FakeRespCluster
    {
        private readonly FakeRespOrchestratorClock clock;

        public FakeRespCluster(RespOrchestratorTopologyKind kind, FakeRespOrchestratorClock clock)
        {
            Kind = kind;
            this.clock = clock;
            Nodes =
            [
                .. Enumerable.Range(1, 3).Select(number =>
                {
                    var endpoint = new RespNodeEndpoint($"node{number}", 6379);

                    return new FakeRespNode
                    {
                        Endpoint = endpoint,
                        Key = Garnet ? $"id{number}" : endpoint.ToString()
                    };
                })
            ];

            foreach (var node in Nodes)
            {
                node.Known.Add(node.Key);
            }
        }

        public RespOrchestratorTopologyKind Kind { get; }
        public bool Garnet => Kind == RespOrchestratorTopologyKind.GarnetCluster;
        public IReadOnlyList<FakeRespNode> Nodes { get; }
        public List<(string Instance, string Command, string Node, long At)> Commands { get; } = [];
        public HashSet<(string Instance, string Node)> Cut { get; } = [];
        public Dictionary<string, TaskCompletionSource> Hung { get; } = new();
        public bool ExternalManager { get; set; }
        public bool PromotionIgnored { get; set; }
        public Action<string, string>? OnCommand { get; set; }
        public int Observations { get; set; }

        public IEnumerable<(string Instance, string Command, string Node, long At)> Issued(string command)
        {
            return Commands.Where(item => item.Command == command);
        }

        public FakeRespNode Node(int number)
        {
            return Nodes[number - 1];
        }

        public FakeRespNode At(RespNodeEndpoint endpoint)
        {
            return Nodes.Single(node => node.Endpoint == endpoint);
        }

        public FakeRespNode? Primary()
        {
            return Nodes.SingleOrDefault(node => node is { Killed: false, Frozen: false, IsPrimary: true }
                                                 && (!Garnet || node.Owns));
        }

        public FakeRespCluster Formed()
        {
            foreach (var node in Nodes)
            {
                node.Known.UnionWith(Nodes.Select(other => other.Key));
                node.Offset = 1000;
                node.Generation = 1;
                node.IsPrimary = node == Nodes[0];
                node.Owns = node == Nodes[0];
                node.PrimaryKey = node == Nodes[0] ? null : Nodes[0].Key;
            }

            return this;
        }

        public RespNodeObservation Observe(string instance, RespNodeEndpoint endpoint)
        {
            Observations++;
            var node = At(endpoint);

            if (node.Killed || node.Frozen || Cut.Contains((instance, node.Endpoint.Host)))
            {
                return new RespNodeObservation { Endpoint = endpoint };
            }

            var followed = Nodes.FirstOrDefault(other => other.Key == node.PrimaryKey);

            return new RespNodeObservation
            {
                Endpoint = endpoint,
                Reachable = true,
                NodeKey = node.Key,
                IsPrimary = node.IsPrimary,
                OwnsData = Owns(node),
                PrimaryNodeKey = node.IsPrimary ? null : node.PrimaryKey,
                Generation = Garnet ? node.Generation : null,
                ReplicationOffset = node.Offset,
                PrimaryLinkUp = node.IsPrimary ? null : followed is { Killed: false },
                PromotionState = node.PromotionState,
                KnownNodes = Garnet
                    ?
                    [
                        .. node.Known.Select(key =>
                        {
                            var known = Nodes.FirstOrDefault(other => other.Key == key);

                            return new RespKnownNode
                            {
                                NodeKey = key,
                                Endpoint = known?.Endpoint,
                                IsSelf = key == node.Key,
                                IsPrimary = known?.IsPrimary ?? false,
                                OwnsData = known != null && Owns(known),
                                PrimaryNodeKey = known?.PrimaryKey,
                                Connected = known is { Killed: false }
                            };
                        })
                    ]
                    : []
            };
        }

        public void Record(string instance, string command, RespNodeEndpoint endpoint)
        {
            Commands.Add((instance, command, endpoint.Host, clock.MonotonicMilliseconds));
            OnCommand?.Invoke(command, endpoint.Host);
        }

        public void Promote(RespNodeEndpoint endpoint)
        {
            var target = At(endpoint);

            if (PromotionIgnored || target.Killed || target.Frozen || target.IsPrimary)
            {
                return;
            }

            var old = Nodes.FirstOrDefault(node => node.Key == target.PrimaryKey);
            var generation = Nodes.Max(node => node.Generation) + 1;

            target.IsPrimary = true;
            target.PrimaryKey = null;

            if (!Garnet)
            {
                return;
            }

            target.Owns = true;
            target.Generation = generation;

            if (old == null)
            {
                return;
            }

            old.Owns = false;

            foreach (var other in Nodes.Where(node => old.Killed && node != old && node.PrimaryKey == old.Key))
            {
                other.PrimaryKey = target.Key;
            }
        }

        public void Return(FakeRespNode node)
        {
            node.Killed = false;
            node.Frozen = false;

            if (Garnet && Nodes.Any(other => other != node && other.Owns && other.Generation > node.Generation))
            {
                node.Owns = false;
            }
        }

        private bool Owns(FakeRespNode node)
        {
            return Garnet
                ? node is { IsPrimary: true, Owns: true }
                : node.IsPrimary && (node.Owns || Nodes.Any(other => other is { IsPrimary: false, Killed: false }
                                                                     && other.PrimaryKey == node.Key));
        }
    }
}
