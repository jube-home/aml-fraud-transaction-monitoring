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

using System.ComponentModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetGraphEdgeEventTimesQuery;
using Jube.Data.Query.GetGraphEdgeWindowQuery;
using Jube.Data.Query.GetGraphExplodeQuery;
using Jube.Data.Query.GetGraphFlowQuery;
using Jube.Data.Query.GetGraphPathsQuery;
using Jube.Data.Query.GetGraphNeighbourhoodQuery;
using Jube.Data.Query.GetGraphNodeCasesQuery;
using Jube.Data.Repository;
using Jube.Dto.Query.Graph;
using Jube.Dto.Options;
using Jube.Graph.Model;
using Jube.Graph.Relevance;
using Jube.Resources;
using Jube.Service.Charts;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Query.Graph;
using Jube.Service.Observability;
using Jube.Service.Query.Graph.Jobs;
using Jube.Service.Query.Graph.Models;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using Microsoft.Extensions.Localization;
using Newtonsoft.Json;

namespace Jube.Service.Query.Graph
{
    internal static class GraphMapper
    {
        public static GraphExplorationDto ToDto(GraphExploration row)
        {
            return new GraphExplorationDto
            {
                Id = row.Id, Name = row.Name, GraphRegistryGuid = row.GraphRegistryGuid, Address = row.Address,
                Pinned = row.Pinned, CreatedDate = Offset(row.CreatedDate),
                UpdatedDate = row.UpdatedDate.HasValue ? Offset(row.UpdatedDate.Value) : null
            };
        }

        public static GraphNodeDto ToDto(GraphNode node, int depth, long? via, bool seed,
            IReadOnlyDictionary<(string, string), GetGraphNodeCasesQueryDto> cases)
        {
            var found = cases.GetValueOrDefault((node.Key, node.Value));

            return new GraphNodeDto
            {
                Id = node.Id,
                Key = node.Key,
                Value = node.Value,
                Hub = node.Hub == 1,
                HubOverrideId = node.HubOverrideId,
                Degree = node.Degree,
                DegreeMoney = node.DegreeMoney,
                DegreeIdentity = node.DegreeIdentity,
                HubNeighbourCount = node.HubNeighbourCount,
                ComponentId = node.ComponentId,
                ComponentSize = node.ComponentSize,
                CommunityId = node.CommunityId,
                CoreNumber = node.CoreNumber,
                PageRank = node.PageRank,
                ClusteringCoefficient = node.ClusteringCoefficient,
                DistanceToConfirmed = node.DistanceToConfirmed,
                ConfirmedWithin1 = node.ConfirmedWithin1,
                ConfirmedWithin2 = node.ConfirmedWithin2,
                ConfirmedWithin3 = node.ConfirmedWithin3,
                PropagationScore = node.PropagationScore,
                HubScore = node.HubScore,
                AuthorityScore = node.AuthorityScore,
                DistanceToNotConfirmed = node.DistanceToNotConfirmed,
                ComputedDate = node.ComputedDate.HasValue ? Offset(node.ComputedDate.Value) : null,
                FirstSeen = Offset(node.FirstSeen),
                LastSeen = Offset(node.LastSeen),
                Depth = depth,
                ViaNodeId = via,
                Seed = seed,
                Cases = found == null
                    ? new GraphNodeCasesDto()
                    : new GraphNodeCasesDto
                    {
                        Open = found.Open, Closed = found.Closed, Confirmed = found.Confirmed,
                        LatestCaseId = found.LatestCaseId, LatestOpenCaseId = found.LatestOpenCaseId
                    }
            };
        }

        public static GraphEdgeDefinitionDto ToDto(GraphRegistryEdge definition, GraphResolvedRegistry registry)
        {
            return new GraphEdgeDefinitionDto
            {
                Guid = definition.Guid, Name = definition.Name, KindId = definition.KindId ?? 1,
                Restricted = definition.Restricted == 1,
                Visible = definition.Restricted != 1 || registry.Granted,
                IconName = definition.IconName,
                FromNodeKey = definition.FromNodeKey ?? definition.FromKey,
                ToNodeKey = definition.ToNodeKey ?? definition.ToKey,
                FromNodeIcon = definition.FromNodeIcon,
                ToNodeIcon = definition.ToNodeIcon
            };
        }

        public static GraphEdgeDto ToDto(GraphEdge edge, string? definitionName, GetGraphEdgeWindowQueryDto? window)
        {
            return new GraphEdgeDto
            {
                Id = edge.Id,
                DefinitionGuid = edge.GraphRegistryEdgeGuid,
                DefinitionName = definitionName,
                KindId = edge.KindId,
                FromNodeId = edge.FromNodeId,
                ToNodeId = edge.ToNodeId,
                Count = edge.Count,
                AmountSum = edge.AmountSum,
                WindowCount = window?.WindowCount ?? 0,
                WindowAmount = window?.WindowAmount ?? 0,
                FirstSeen = Offset(edge.FirstSeen),
                LastSeen = Offset(edge.LastSeen),
                WindowFirst = window?.WindowFirst.HasValue == true ? Offset(window.WindowFirst.Value) : null,
                WindowLast = window?.WindowLast.HasValue == true ? Offset(window.WindowLast.Value) : null,
                Weight = edge.Weight,
                Specificity = edge.Specificity,
                Restricted = edge.Restricted == 1,
                ArchiveIds = ParseLongs(window?.ArchiveIds).ToList()
            };
        }

        public static IEnumerable<long> ParseLongs(string? list)
        {
            if (string.IsNullOrWhiteSpace(list))
            {
                yield break;
            }

            foreach (var part in list.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (long.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
                {
                    yield return id;
                }
            }
        }

        public static DateTimeOffset Offset(DateTime value)
        {
            return new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc));
        }
    }
}
