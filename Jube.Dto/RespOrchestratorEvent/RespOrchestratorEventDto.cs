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

namespace Jube.Dto.RespOrchestratorEvent
{
    [GridEndpoint("RespOrchestratorEvent", Title = "RESP orchestrator event", DefaultSort = "occurredDate")]
    [GridFilter(Param = "eventTypeId", Label = "Event",
        Choices =
        [
            "1=LeadershipAcquired", "2=LeadershipLost", "3=PrimaryAdopted", "4=TopologyFormed", "5=FailoverWithheld",
            "6=FailoverStarted", "7=FailoverCompleted", "8=FailoverTimedOut", "9=OwnershipRestored",
            "10=GenerationHardened", "11=NodeMet", "12=NodeForgotten", "13=ReplicaAttached", "14=ReplicaLagging",
            "15=StalePrimaryDemoted", "16=SplitOwnership", "17=StateForeign", "18=QuorumDegraded", "19=QuorumLost",
            "20=QuorumRestored", "21=RosterShrunk", "22=ExternalManagerDetected", "23=ActionNotConverging",
            "24=DisabledOnInstance", "25=PrimaryRoleLost"
        ])]
    [GridFilter(Param = "partyId", Label = "Quorum party",
        Choices = ["1=Etcd", "2=Observers", "3=StoreWitnesses", "4=Redundancy", "5=Leader"])]
    [GridSearch(Label = "Instance, node, value, detail contains")]
    [MessagePackObject]
    public sealed record RespOrchestratorEventDto(
        [property: Key(0)]
        [property: Description("Server assigned identifier of the row.")]
        [property: ListColumn(Hidden = true)]
        int Id,
        [property: Key(1)]
        [property: Description("UTC. When the event happened.")]
        [property: ListColumn(Order = 10, Title = "Occurred Date")]
        [property: GridTimeRange]
        DateTime OccurredDate,
        [property: Key(2)]
        [property: Description("Host name of the instance that raised the event.")]
        [property: ListColumn(Order = 20)]
        string Instance,
        [property: Key(3)]
        [property: Description("The orchestrator cluster name that scopes the keys in etcd.")]
        [property: ListColumn(Order = 30)]
        string ClusterName,
        [property: Key(4)]
        [property: Description("The leadership term at the time. Empty when the instance saw no leader.")]
        [property: ListColumn(Order = 40, Format = GridFormat.Integer)]
        long? Term,
        [property: Key(5)]
        [property:
            Description(
                "Enumeration (RespOrchestratorEventType): 1 Leadership acquired, 2 Leadership lost, 3 Primary adopted, 4 Topology formed, 5 Failover withheld, 6 Failover started, 7 Failover completed, 8 Failover timed out, 9 Ownership restored, 10 Generation hardened, 11 Node met, 12 Node forgotten, 13 Replica attached, 14 Replica lagging, 15 Stale primary demoted, 16 Split ownership, 17 State foreign, 18 Quorum degraded, 19 Quorum lost, 20 Quorum restored, 21 Roster shrunk, 22 External manager detected, 23 Action not converging, 24 Disabled on instance, 25 Primary role lost. What happened.")]
        [property: ListColumn(Hidden = true)]
        int EventTypeId,
        [property: Key(6)]
        [property:
            Description(
                "Name of EventTypeId: LeadershipAcquired, LeadershipLost, PrimaryAdopted, TopologyFormed, FailoverWithheld, FailoverStarted, FailoverCompleted, FailoverTimedOut, OwnershipRestored, GenerationHardened, NodeMet, NodeForgotten, ReplicaAttached, ReplicaLagging, StalePrimaryDemoted, SplitOwnership, StateForeign, QuorumDegraded, QuorumLost, QuorumRestored, RosterShrunk, ExternalManagerDetected, ActionNotConverging, DisabledOnInstance, PrimaryRoleLost.")]
        [property: ListColumn(Order = 50, Title = "Event Type")]
        string EventTypeName,
        [property: Key(7)]
        [property: Description("Host and port of the store node the event is about. Empty when it is about no node.")]
        [property: ListColumn(Order = 60)]
        string NodeEndpoint,
        [property: Key(8)]
        [property: Description("The identity of that node.")]
        [property: ListColumn(Order = 70)]
        string NodeKey,
        [property: Key(9)]
        [property: Description("The value before the change, such as the previous primary.")]
        [property: ListColumn(Order = 80)]
        string PreviousValue,
        [property: Key(10)]
        [property: Description("The value after the change, such as the new primary.")]
        [property: ListColumn(Order = 90)]
        string NewValue,
        [property: Key(11)]
        [property:
            Description(
                "Enumeration (RespOrchestratorWithheldReason): 1 Observer quorum not met, 2 Observers disagree, 3 Confirm window not elapsed, 4 Cooldown, 5 No candidate, 6 Etcd unavailable, 7 Strict quorum, 8 Candidate not synchronised, 9 Abandoned target unsettled. Why a failover was withheld. Empty for other events.")]
        [property: ListColumn(Hidden = true)]
        int? ReasonId,
        [property: Key(12)]
        [property:
            Description(
                "Name of ReasonId: ObserverQuorumNotMet, ObserversDisagree, ConfirmWindowNotElapsed, Cooldown, NoCandidate, EtcdUnavailable, StrictQuorum, CandidateNotSynchronised, AbandonedTargetUnsettled. Empty when there is none.")]
        [property: ListColumn(Order = 100, Title = "Reason")]
        string? ReasonName,
        [property: Key(13)]
        [property:
            Description(
                "Enumeration (RespOrchestratorQuorumParty): 1 Etcd, 2 Observers, 3 Store witnesses, 4 Redundancy, 5 Leader. The quorum party the event is about. Empty for other events.")]
        [property: ListColumn(Hidden = true)]
        int? PartyId,
        [property: Key(14)]
        [property:
            Description(
                "Name of PartyId: Etcd, Observers, StoreWitnesses, Redundancy, Leader. Empty when there is none.")]
        [property: ListColumn(Order = 110, Title = "Quorum Party")]
        string? PartyName,
        [property: Key(15)]
        [property:
            Description(
                "Enumeration (RespOrchestratorEvidence): 1 Hard (the links of every reachable replica to the primary are down), 2 Silent (the primary does not answer). The kind of evidence that the primary was dead. Empty for other events.")]
        [property: ListColumn(Hidden = true)]
        int? EvidenceId,
        [property: Key(16)]
        [property: Description("Name of EvidenceId: Hard, Silent. Empty when there is none.")]
        [property: ListColumn(Order = 120, Title = "Evidence")]
        string? EvidenceName,
        [property: Key(17)]
        [property: Description("True when the decision was taken on a degraded observer quorum.")]
        [property: ListColumn(Order = 130)]
        bool? DegradedQuorum,
        [property: Key(18)]
        [property: Description("The replication offset of the replica chosen for promotion.")]
        [property: ListColumn(Order = 140, Format = GridFormat.Integer)]
        long? CandidateOffset,
        [property: Key(19)]
        [property: Description("The last replication offset seen on the primary that failed.")]
        [property: ListColumn(Order = 150, Format = GridFormat.Integer)]
        long? LastPrimaryOffset,
        [property: Key(20)]
        [property: Description("The estimated writes lost by the failover, last primary offset less candidate offset.")]
        [property: ListColumn(Order = 160, Title = "Estimated Loss", Unit = "B", Format = GridFormat.Integer)]
        long? EstimatedLossBytes,
        [property: Key(21)]
        [property: Description("Further text about the event.")]
        [property: ListColumn(Order = 170)]
        string Detail);
}