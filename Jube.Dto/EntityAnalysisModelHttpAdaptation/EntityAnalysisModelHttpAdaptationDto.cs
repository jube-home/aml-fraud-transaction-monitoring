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
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.EntityAnalysisModelHttpAdaptation
{
    [FormEndpoint("EntityAnalysisModelAdaptation")]
    [FormApproval(Kind = "EntityAnalysisModelHttpAdaptation")]
    [FormKeys(Id = nameof(Id), Parent = nameof(EntityAnalysisModelId), NaturalKey = nameof(Name))]
    [LockField(nameof(Locked))]
    [FormGroup("Identity", Order = 10)]
    [FormGroup("Endpoint", Order = 20)]
    [FormGroup("Output", Order = 30)]
    [FormGroup("Audit", Order = 90)]
    [MessagePackObject]
    public class EntityAnalysisModelHttpAdaptationDto : IUpdated, IActivatable, ILockable, ITreeChild
    {
        [Description("Identifier of the Model this HTTP Adaptation is registered against. Set from the parent " +
                     "Model context; not user-editable.")]
        [Key(0)]
        public int EntityAnalysisModelId { get; set; }

        [Description(
            "Name of this HTTP Adaptation. Stored as a token, because the engine uses it as a key and rule code can refer to it: " +
            "every character other than a letter, a digit or _ becomes _, so External fraud score is stored as External_fraud_score. " +
            "Unique within the Model (case-insensitive).")]
        [FormField(Group = "Identity", Order = 10, Placeholder = "e.g. External_fraud_score", Token = true)]
        [ListColumn(Order = 10, Title = "Name")]
        [Key(1)]
        public string? Name { get; set; }

        [Description(
            "Optional free-text description of what this Http Adaptation is for, entered by the user and shown to investigators. Returned to Ask Jooby tools. Up to 500 characters.")]
        [FormField(Group = "Identity", Order = 15, Widget = "textarea")]
        [Key(18)]
        public string? Description { get; set; }

        [Description("The remainder of the URL to POST the transaction payload to, appended to the " +
                     "HttpAdaptationUrl environment variable's value (which carries no trailing slash) -- so " +
                     "this value must begin with '/', e.g. '/api/MockHttpAdaptation/BayesianNetworkBootstrapStrength'.")]
        [FormField(Group = "Endpoint", Order = 10,
            Placeholder = "/api/MockHttpAdaptation/BayesianNetworkBootstrapStrength")]
        [ListColumn(Order = 20, Title = "HTTP Endpoint")]
        [Key(2)]
        public string? HttpEndpoint { get; set; }

        [Description("Ascending execution order among the HTTP Adaptations on a Model, to support " +
                     "boosting/model chaining -- a lower Priority Adaptation is recalled first, and its result " +
                     "is available to a later one via the request body. Defaults to 0.")]
        [FormField(Group = "Endpoint", Order = 20, Widget = "number")]
        [NewDefault(0)]
        [Key(3)]
        public double Priority { get; set; }

        [Description("When true, every recall of this HTTP Adaptation is persisted to the Archive Key table for " +
                     "later analysis.")]
        [FormField(Group = "Output", Order = 10, Widget = "switch", Label = "Archive Key")]
        [NewDefault(false)]
        [Key(4)]
        public bool ReportTable { get; set; }

        [Description("Whether the response payload is returned for a recall of this HTTP Adaptation.")]
        [FormField(Group = "Output", Order = 20, Widget = "switch")]
        [NewDefault(false)]
        [Key(5)]
        public bool ResponsePayload { get; set; }

        [Description("Legacy inherited-rule linkage, retained for backward compatibility. Not surfaced on the " +
                     "current page and not populated by it -- see the migration report.")]
        [Key(6)]
        public int InheritedId { get; set; }

        [Description("Globally-addressable identifier for this row, stable across environments and the form "
                     + "in which every other area refers to it. Server-assigned. Read-only.")]
        [Key(7)]
        public Guid Guid { get; set; }

        [Description("When true, this HTTP Adaptation participates in evaluation on transaction invocation.")]
        [FormField(Group = "Identity", Order = 20, Widget = "switch")]
        [NewDefault(false)]
        [Key(8)]
        public bool Active { get; set; }

        [Description("When true, this HTTP Adaptation is locked and cannot be edited or deleted.")]
        [FormField(Group = "Identity", Order = 30, Widget = "switch")]
        [NewDefault(false)]
        [Key(9)]
        public bool Locked { get; set; }

        [Description("Server-assigned row identifier. Read-only.")]
        [FormField(Group = "Audit", Order = 10, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(10)]
        public int Id { get; set; }

        [Description("User who created this HTTP Adaptation. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 20, ReadOnly = true)]
        [Key(11)]
        public string? CreatedUser { get; set; }

        [Description("Timestamp (UTC) this HTTP Adaptation was created. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 30, ReadOnly = true, Widget = "date")]
        [Key(12)]
        public DateTimeOffset? CreatedDate { get; set; }

        [Description("User who last updated this HTTP Adaptation. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 40, ReadOnly = true)]
        [Key(13)]
        public string? UpdatedUser { get; set; }

        [Description("Timestamp (UTC) this HTTP Adaptation was last updated. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 50, ReadOnly = true, Widget = "date")]
        [Key(14)]
        public DateTimeOffset? UpdatedDate { get; set; }

        [Description("Server-assigned optimistic-concurrency version number, incremented on every update. " +
                     "Read-only.")]
        [FormField(Group = "Audit", Order = 60, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(15)]
        public int Version { get; set; }

        [Description("User who deleted this HTTP Adaptation, if soft-deleted. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 70, ReadOnly = true)]
        [Key(16)]
        public string? DeletedUser { get; set; }

        [Description("Timestamp (UTC) this HTTP Adaptation was soft-deleted, if applicable. Server-assigned. " +
                     "Read-only.")]
        [FormField(Group = "Audit", Order = 80, ReadOnly = true, Widget = "date")]
        [Key(17)]
        public DateTimeOffset? DeletedDate { get; set; }

        [Description(
            "The score at or above which this adaptation's score counts as a breach, in monitoring and in ThresholdBreach. Leave empty for 0.5. A change is a new version and applies once approved.")]
        [FormField(Group = "Output", Order = 30, Widget = "number", Label = "Monitoring threshold",
            Placeholder = "0.5")]
        [Key(19)]
        public double? MonitoringThreshold { get; set; }
    }
}