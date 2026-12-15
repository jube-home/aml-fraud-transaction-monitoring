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

namespace Jube.Service.Repository.AskJoobyAnalyticsInstance.Models
{
    [FormEndpoint("AskJoobyAnalyticsInstance")]
    [FormKeys(Id = nameof(Id), NaturalKey = nameof(Name))]
    [FormGroup("Identity", Order = 10)]
    [FormGroup("Allocation", Order = 20)]
    [FormGroup("Output", Order = 30)]
    [FormGroup("Audit", Order = 90)]
    [MessagePackObject]
    public class AskJoobyAnalyticsInstanceDto : IUpdated, IActivatable, IGuidIdentified
    {
        [Description("Human readable name of this analytics instance. Must be unique among the live instances " +
                     "of the tenant, ignoring letter case.")]
        [FormField(Group = "Identity", Order = 10)]
        [ListColumn(Order = 10, Title = "Name")]
        [Key(0)]
        public string? Name { get; set; }

        [Description(
            "Optional free-text description of what this Ask Jooby Analytics Instance is for, entered by the user and shown to investigators. Returned to Ask Jooby tools. Up to 500 characters.")]
        [FormField(Group = "Identity", Order = 15, Widget = "textarea")]
        [Key(14)]
        public string? Description { get; set; }

        [Description("Identifier of the Model this instance is allocated to, or null when it is not allocated. " +
                     "Only the allocate and deallocate operations change it; it is ignored on create and update.")]
        [FormField(Group = "Allocation", Order = 10, ReadOnly = true)]
        [Key(1)]
        public int? EntityAnalysisModelId { get; set; }

        [Description("Whether the live pipeline returns the analytics output in the response payload. Changing it " +
                     "needs the Promote Model permission.")]
        [FormField(Group = "Output", Order = 10, Widget = "switch")]
        [NewDefault(false)]
        [Key(2)]
        public bool ResponsePayload { get; set; }

        [Description("Whether every live scoring is written to the Archive Key table. Changing it needs the " +
                     "Promote Model permission.")]
        [FormField(Group = "Output", Order = 20, Widget = "switch")]
        [NewDefault(false)]
        [Key(3)]
        public bool ReportTable { get; set; }

        [Description("Whether the instance is live in the transaction pipeline of the Model it is allocated to. " +
                     "It can only be true while allocated. Changing it needs the Promote Model permission.")]
        [FormField(Group = "Identity", Order = 20, Widget = "switch")]
        [NewDefault(false)]
        [Key(4)]
        public bool Active { get; set; }

        [Description("Server assigned globally unique identifier of the instance. Read only.")]
        [FormField(Group = "Identity", Order = 30, ReadOnly = true)]
        [Key(5)]
        public Guid Guid { get; set; }

        [Description("Server assigned numeric identifier. Read only.")]
        [FormField(Group = "Audit", Order = 10, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(6)]
        public int Id { get; set; }

        [Description("User who created the instance. Server assigned. Read only.")]
        [FormField(Group = "Audit", Order = 20, ReadOnly = true)]
        [Key(7)]
        public string? CreatedUser { get; set; }

        [Description("When the instance was created, in UTC. Server assigned. Read only.")]
        [FormField(Group = "Audit", Order = 30, ReadOnly = true, Widget = "date")]
        [Key(8)]
        public DateTimeOffset? CreatedDate { get; set; }

        [Description("Not stored for this table, so always null. Read only.")]
        [FormField(Group = "Audit", Order = 40, ReadOnly = true)]
        [Key(9)]
        public string? UpdatedUser { get; set; }

        [Description("When the instance was last changed, in UTC, or null if it never was. Server assigned. " +
                     "Read only.")]
        [FormField(Group = "Audit", Order = 50, ReadOnly = true, Widget = "date")]
        [Key(10)]
        public DateTimeOffset? UpdatedDate { get; set; }

        [Description("Change counter, starting at 1 and raised by every change. Read only.")]
        [FormField(Group = "Audit", Order = 60, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(11)]
        public int Version { get; set; }

        [Description("User who deleted the instance, if it was deleted. Server assigned. Read only.")]
        [FormField(Group = "Audit", Order = 70, ReadOnly = true)]
        [Key(12)]
        public string? DeletedUser { get; set; }

        [Description("When the instance was deleted, in UTC, if it was. Server assigned. Read only.")]
        [FormField(Group = "Audit", Order = 80, ReadOnly = true, Widget = "date")]
        [Key(13)]
        public DateTimeOffset? DeletedDate { get; set; }

        [Description(
            "The score at or above which this instance's score counts as a breach, in monitoring and in ThresholdBreach. Leave empty for 0.5. A change is a new version and applies once approved. Applies to every trained model of the instance.")]
        [FormField(Group = "Output", Order = 30, Widget = "number", Label = "Monitoring threshold",
            Placeholder = "0.5")]
        [Key(15)]
        public double? MonitoringThreshold { get; set; }
    }
}