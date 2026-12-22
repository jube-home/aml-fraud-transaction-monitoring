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
using Jube.Dto.Forms;
using Jube.Dto.Options;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.RespOrchestratorStatus
{
    [GridEndpoint("RespOrchestratorStatus", Title = "RESP orchestrator status", DefaultSort = "createdDate")]
    [GridFilter(Param = "roleId", Label = "Role",
        Choices = ["1=Primary", "2=Replica", "3=Unassigned", "4=Unreachable"])]
    [GridSearch(Label = "Instance, cluster, node contains")]
    [MessagePackObject]
    public sealed record RespOrchestratorStatusDto(
        [property: Key(0)]
        [property: Description("Server assigned identifier of the row.")]
        [property: ListColumn(Hidden = true)]
        int Id,
        [property: Key(1)]
        [property: Description("UTC. When the node was sampled.")]
        [property: ListColumn(Order = 10, Title = "Created Date")]
        [property: GridTimeRange]
        DateTime CreatedDate,
        [property: Key(2)]
        [property: Description("Host name of the leader instance that took the sample.")]
        [property: ListColumn(Order = 20)]
        string Instance,
        [property: Key(3)]
        [property: Description("The orchestrator cluster name that scopes the keys in etcd.")]
        [property: ListColumn(Order = 30)]
        string ClusterName,
        [property: Key(4)]
        [property: Description("The leadership term of the instance that took the sample.")]
        [property: ListColumn(Order = 40, Format = GridFormat.Integer)]
        long? Term,
        [property: Key(5)]
        [property: Description("Host and port of the store node.")]
        [property: ListColumn(Order = 50)]
        string NodeEndpoint,
        [property: Key(6)]
        [property:
            Description("The identity of the node: its cluster node id on a Garnet cluster, otherwise its endpoint.")]
        [property: ListColumn(Order = 60)]
        string NodeKey,
        [property: Key(7)]
        [property:
            Description(
                "Enumeration (RespOrchestratorNodeRole): 1 Primary, 2 Replica, 3 Unassigned, 4 Unreachable. The role of the node.")]
        [property: ListColumn(Hidden = true)]
        int RoleId,
        [property: Key(8)]
        [property: Description("Name of RoleId: Primary, Replica, Unassigned, Unreachable.")]
        [property: ListColumn(Order = 70, Title = "Role")]
        string RoleName,
        [property: Key(9)]
        [property: Description("True when the node answered.")]
        [property: ListColumn(Order = 80)]
        bool? Reachable,
        [property: Key(10)]
        [property:
            Description("The configuration epoch of the node on a Garnet cluster. Empty where the store has none.")]
        [property: ListColumn(Order = 90, Format = GridFormat.Integer)]
        long? Generation,
        [property: Key(11)]
        [property: Description("The replication offset of the node.")]
        [property: ListColumn(Order = 100, Format = GridFormat.Integer)]
        long? ReplicationOffset,
        [property: Key(12)]
        [property:
            Description(
                "How far the node is behind the primary, primary offset less its own. Empty for the primary and for a node that cannot be measured.")]
        [property: ListColumn(Order = 110, Title = "Lag", Unit = "B", Format = GridFormat.Integer)]
        long? LagBytes,
        [property: Key(13)]
        [property:
            Description(
                "For a replica, true when it reports its link to the primary as up. Empty for a node that is not a replica.")]
        [property: ListColumn(Order = 120)]
        bool? PrimaryLinkUp);
}