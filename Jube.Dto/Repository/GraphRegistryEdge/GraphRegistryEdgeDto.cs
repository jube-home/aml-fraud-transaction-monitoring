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
using Jube.Dto.Interfaces;
using Jube.Dto.Options;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.GraphRegistryEdge
{
    [FormEndpoint("GraphRegistryEdge")]
    [FormKeys(Id = nameof(Id), Parent = nameof(GraphRegistryId), NaturalKey = nameof(Name))]
    [LockField(nameof(Locked))]
    [FormGroup("Identity", Order = 10)]
    [FormGroup("Connects", Order = 20)]
    [FormGroup("Icons", Order = 25)]
    [FormGroup("Weight", Order = 30)]
    [FormGroup("Audit", Order = 90)]
    [MessagePackObject]
    public class GraphRegistryEdgeDto : IUpdated, IActivatable, ILockable, ITreeChild
    {
        [Description("Identifier of the parent Graph Registry this edge definition belongs to. Set from the parent " +
                     "context; not user-editable.")]
        [Key(0)]
        public int GraphRegistryId { get; set; }

        [Description("Server-assigned globally-unique identifier; derived edges carry it. Read-only.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Description("Edge type as shown in the legend and the edge filter, such as Shares device or Pays. Unique " +
                     "within the parent registry (case-insensitive).")]
        [FormField(Group = "Identity", Order = 10, Placeholder = "e.g. Shares device")]
        [ListColumn(Order = 10, Title = "Name")]
        [Key(2)]
        public string? Name { get; set; }

        [Description(
            "Optional free-text description of what this Graph Registry Edge is for, entered by the user and shown to investigators. Returned to Ask Jooby tools. Up to 500 characters.")]
        [FormField(Group = "Identity", Order = 15, Widget = "textarea")]
        [Key(28)]
        public string? Description { get; set; }

        [Description("When true, edges of this kind are built and shown.")]
        [FormField(Group = "Identity", Order = 20, Widget = "switch")]
        [ListColumn(Order = 20, Title = "Active")]
        [NewDefault(true)]
        [Key(3)]
        public bool Active { get; set; }

        [Description("When true, this edge definition is locked and cannot be edited or deleted.")]
        [FormField(Group = "Identity", Order = 30, Widget = "switch")]
        [NewDefault(false)]
        [Key(4)]
        public bool Locked { get; set; }

        [Description("Kind of edge: 1 Identity link (undirected: the from key shares the to identifier, such as a " +
                     "device or IP), 2 Money flow (directed: from pays to, carries an amount), 3 Ownership (directed: " +
                     "from owns or directs to), 5 Case (the system In case edge, never configured). Resolution edges " +
                     "are written by the entity resolver and are never configured.")]
        [FormField(Group = "Identity", Order = 40, Widget = "select")]
        [ListColumn(Order = 30, Title = "Kind")]
        [Options(typeof(GraphEdgeKind), GraphEdgeKind.IdentityLink, GraphEdgeKind.MoneyFlow, GraphEdgeKind.Ownership)]
        [NewDefault(1)]
        [Key(5)]
        public int KindId { get; set; }

        [Description("The model whose transactions make this edge. From, To and Amount are fields of this model. " +
                     "Two models feed the same node when their edges name the same node.")]
        [FormField(Group = "Connects", Order = 5, Label = "Model", Widget = "select")]
        [Lookup("/api/GraphRegistryEdge/Models", TextField = "name", ValueField = "guid")]
        [Key(29)]
        public Guid? EntityAnalysisModelGuid { get; set; }

        [Description("Name of the model of this edge. Read-only; empty when the edge is built from every model.")]
        [ListColumn(Order = 5, Title = "Model")]
        [Key(30)]
        public string? EntityAnalysisModelName { get; set; }

        [Description("The field of the model whose value is connected from, usually the account or customer. Every " +
                     "distinct value is a node, named after the field.")]
        [FormField(Group = "Connects", Order = 10, Label = "From", Widget = "select")]
        [ListColumn(Order = 40, Title = "From")]
        [Lookup("/api/GraphRegistryEdge/Fields", TextField = "label", ValueField = "key",
            ParentField = nameof(EntityAnalysisModelGuid))]
        [Key(6)]
        public string? FromKey { get; set; }

        [Description("The field of the model whose value From is connected to, such as a device id, an IP or a " +
                     "beneficiary account.")]
        [FormField(Group = "Connects", Order = 20, Label = "To", Widget = "select")]
        [ListColumn(Order = 50, Title = "To")]
        [Lookup("/api/GraphRegistryEdge/Fields", TextField = "label", ValueField = "key",
            ParentField = nameof(EntityAnalysisModelGuid))]
        [Key(7)]
        public string? ToKey { get; set; }

        [Description("When true, the To value is filed under the same node as From, for example an account paying an " +
                     "account, so that chains connect. A caller that sends neither this nor Join to a node that has " +
                     "another name has From Node Key and To Node Key stored as sent.")]
        [FormField(Group = "Connects", Order = 50, Label = "To is the same kind of thing as From", Widget = "switch")]
        [NewDefault(false)]
        [Key(31)]
        public bool? ToSameAsFrom { get; set; }

        [Description("When true, From or To can be filed under a node this graph already has under another name, for " +
                     "two models that name the same thing differently.")]
        [FormField(Group = "Connects", Order = 60, Label = "Join to a node that has another name", Widget = "switch")]
        [NewDefault(false)]
        [Key(32)]
        public bool? JoinNodes { get; set; }

        [Description(
            "The node of this graph that From values are filed under; leave empty to use the From field name.")]
        [FormField(Group = "Connects", Order = 70, Label = "From is the same as", Widget = "select")]
        [VisibleWhen(nameof(JoinNodes), true)]
        [Lookup("/api/GraphRegistryEdge/Nodes", TextField = "label", ValueField = "key",
            ParentField = nameof(GraphRegistryId), AllowEmpty = true)]
        [Key(8)]
        public string? FromNodeKey { get; set; }

        [Description(
            "The node of this graph that To values are filed under; leave empty to use the To field name. Not " +
            "used when To is the same kind of thing as From.")]
        [FormField(Group = "Connects", Order = 80, Label = "To is the same as", Widget = "select")]
        [VisibleWhen(nameof(JoinNodes), true)]
        [VisibleWhen(nameof(ToSameAsFrom), false)]
        [Lookup("/api/GraphRegistryEdge/Nodes", TextField = "label", ValueField = "key",
            ParentField = nameof(GraphRegistryId), AllowEmpty = true)]
        [Key(9)]
        public string? ToNodeKey { get; set; }

        [Description("Icon drawn on the from node and in the legend for its node type, chosen from the Lucide set. " +
                     "Leave empty to let the graph pick one from the key name. When two edge definitions give the " +
                     "same node type different icons, the first by identifier wins.")]
        [FormField(Group = "Icons", Order = 10, Widget = "select")]
        [Lookup("/api/GraphRegistryEdge/Icons", TextField = "label", ValueField = "name")]
        [Key(26)]
        public string? FromNodeIcon { get; set; }

        [Description("Icon drawn on the to node and in the legend for its node type, chosen from the Lucide set. " +
                     "Leave empty to let the graph pick one from the key name.")]
        [FormField(Group = "Icons", Order = 20, Widget = "select")]
        [Lookup("/api/GraphRegistryEdge/Icons", TextField = "label", ValueField = "name")]
        [Key(27)]
        public string? ToNodeIcon { get; set; }

        [Description("Icon shown on the link itself in the graph and in the legend, chosen from the Lucide set. " +
                     "Leave empty to show the link as a plain line.")]
        [FormField(Group = "Icons", Order = 30, Widget = "select")]
        [Lookup("/api/GraphRegistryEdge/Icons", TextField = "label", ValueField = "name")]
        [Key(25)]
        public string? IconName { get; set; }

        [Description(
            "For money flow, the field of the model holding the amount of the transaction. The field must be " +
            "flagged Archive Key.")]
        [FormField(Group = "Connects", Order = 30, Label = "Amount", Widget = "select")]
        [VisibleWhen(nameof(KindId), 2)]
        [RequiredWhen(nameof(KindId), 2)]
        [Lookup("/api/GraphRegistryEdge/Fields", TextField = "label", ValueField = "key",
            ParentField = nameof(EntityAnalysisModelGuid))]
        [Key(10)]
        public string? AmountKey { get; set; }

        [Description("Money flow below this amount does not make an edge. Zero keeps everything.")]
        [FormField(Group = "Connects", Order = 40, Widget = "number")]
        [VisibleWhen(nameof(KindId), 2)]
        [NewDefault(0)]
        [Key(11)]
        public double MinimumAmount { get; set; }

        [Description(
            "Unit of the value that follows: d days, m months, y years. Send HalfLifeInterval with HalfLifeValue. Half-life of the recency decay on the edge weight: an event this old counts half. 90 days suits money flow, 180 identity links; from 1 to 3650 days. A month counts as 30 days and a year as 365 days.")]
        [FormField(Group = "Weight", Order = 10, Label = "Half-life", Widget = "radio")]
        [Options(typeof(IntervalUnit), IntervalUnit.Day, IntervalUnit.Month, IntervalUnit.Year)]
        [NewDefault("d")]
        [Key(33)]
        public string? HalfLifeInterval { get; set; }

        [Description(
            "How many HalfLifeInterval units. Half-life of the recency decay on the edge weight: an event this old counts half. 90 days suits money flow, 180 identity links; from 1 to 3650 days. A month counts as 30 days and a year as 365 days.")]
        [FormField(Group = "Weight", Order = 11, Label = "Half-life value", Widget = "number", Placeholder = "e.g. 90")]
        [NewDefault(90)]
        [Key(34)]
        public int? HalfLifeValue { get; set; }

        [Description(
            "Calculated by the server from HalfLifeInterval and HalfLifeValue. Read-only: a value sent on update is ignored. " +
            "On insert only, when HalfLifeValue is empty, a value here is converted to the pair.")]
        [Key(12)]
        public int HalfLifeDays { get; set; }

        [Description("Prior strength of this edge kind in weights and risk propagation, 0 to 1: 1 for a hard " +
                     "identifier such as a national id, about 0.7 for payments, 0.4 for a shared device, 0.1 for a " +
                     "shared IP.")]
        [FormField(Group = "Weight", Order = 20, Widget = "number")]
        [NewDefault(1.0)]
        [Key(13)]
        public double KindPrior { get; set; }

        [Description("Distinct from-nodes above which a to-node is a hub (a public IP, a payroll account) that " +
                     "traversal does not pass through unless asked. Leave empty for automatic detection at the 99.9th " +
                     "percentile of the degree distribution, recomputed hourly.")]
        [FormField(Group = "Weight", Order = 30, Widget = "number")]
        [Key(14)]
        public int? HubThreshold { get; set; }

        [Description("When true, the link is hard evidence of the same controller (national id, card, bank account, " +
                     "phone): the two nodes are proposed as one real-world entity, to be confirmed or rejected under " +
                     "Entity resolution on the Graph page. When false it is a soft link (device, IP, address) that " +
                     "stays a weighted edge.")]
        [FormField(Group = "Weight", Order = 40, Widget = "switch")]
        [NewDefault(false)]
        [Key(15)]
        public bool Hard { get; set; }

        [Description("When true, edges of this kind are shown only to roles granted on the registry.")]
        [FormField(Group = "Weight", Order = 50, Widget = "switch")]
        [NewDefault(false)]
        [Key(16)]
        public bool Restricted { get; set; }

        [Description("Server-assigned identifier. Read-only; required when updating an existing row.")]
        [Key(17)]
        public int Id { get; set; }

        [Description("Server-assigned creation timestamp. Read-only.")]
        [FormField(Group = "Audit", Order = 10, ReadOnly = true)]
        [Key(18)]
        public DateTimeOffset? CreatedDate { get; set; }

        [Description("Server-assigned user who created this row. Read-only.")]
        [FormField(Group = "Audit", Order = 20, ReadOnly = true)]
        [Key(19)]
        public string? CreatedUser { get; set; }

        [Description("Server-assigned user who most recently updated this row. Read-only.")]
        [FormField(Group = "Audit", Order = 30, ReadOnly = true)]
        [Key(20)]
        public string? UpdatedUser { get; set; }

        [Description("Server-assigned timestamp of the most recent update. Read-only.")]
        [FormField(Group = "Audit", Order = 40, ReadOnly = true)]
        [Key(21)]
        public DateTimeOffset? UpdatedDate { get; set; }

        [Description("Server-assigned version number, incremented on every update. Read-only.")]
        [FormField(Group = "Audit", Order = 50, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(22)]
        public int Version { get; set; }

        [Description("Server-assigned user who soft-deleted this row, if any. Read-only.")]
        [Key(23)]
        public string? DeletedUser { get; set; }

        [Description("Server-assigned timestamp this row was soft-deleted, if any. Read-only.")]
        [Key(24)]
        public DateTimeOffset? DeletedDate { get; set; }
    }
}