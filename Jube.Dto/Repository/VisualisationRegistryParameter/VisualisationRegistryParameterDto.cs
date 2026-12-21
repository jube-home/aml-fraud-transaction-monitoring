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
using Jube.Dto.Interfaces;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.VisualisationRegistryParameter
{
    [FormEndpoint("VisualisationRegistryParameter")]
    [FormKeys(Id = nameof(Id), Parent = nameof(VisualisationRegistryId), NaturalKey = nameof(Name))]
    [LockField(nameof(Locked))]
    [FormGroup("Identity", Order = 10)]
    [FormGroup("Value", Order = 20)]
    [FormGroup("Audit", Order = 90)]
    [MessagePackObject]
    public class VisualisationRegistryParameterDto : IUpdated, IActivatable, ILockable
    {
        [Description("Identifier of the Visualisation Registry this Parameter belongs to. Set from the parent " +
                     "Visualisation Registry context; not user-editable.")]
        [Key(0)]
        public int VisualisationRegistryId { get; set; }

        [Description("Display name of the Parameter, used as the named SQL parameter when running the report. " +
                     "Unique within the Visualisation Registry (case-insensitive).")]
        [FormField(Group = "Identity", Order = 10)]
        [ListColumn(Order = 10, Title = "Name")]
        [Key(1)]
        public string? Name { get; set; }

        [Description(
            "Optional free-text description of what this Visualisation Registry Parameter is for, entered by the user and shown to investigators. Returned to Ask Jooby tools. Up to 500 characters.")]
        [FormField(Group = "Identity", Order = 15, Widget = "textarea")]
        [Key(16)]
        public string? Description { get; set; }

        [Description("When true, the Parameter is available for collection and use in datasource SQL.")]
        [FormField(Group = "Identity", Order = 20, Widget = "switch")]
        [ListColumn(Order = 20, Title = "Active")]
        [Key(2)]
        public bool Active { get; set; }

        [Description("When true, the Parameter is locked to read-only and cannot be edited or deleted.")]
        [FormField(Group = "Identity", Order = 30, Widget = "switch")]
        [Key(3)]
        public bool Locked { get; set; }

        [Description("The data type governing the control used to collect this Parameter and the type its " +
                     "Default value is interpreted as: 1 = String, 2 = Integer, 3 = Float, 4 = Date, " +
                     "5 = Boolean.")]
        [FormField(Group = "Value", Order = 10, Widget = "select")]
        [NewDefault(1)]
        [ListColumn(Order = 30, Title = "Data Type")]
        [Options(typeof(FieldDataType), FieldDataType.String, FieldDataType.Integer, FieldDataType.Float,
            FieldDataType.Date, FieldDataType.Boolean)]
        [Key(4)]
        public int DataTypeId { get; set; }

        [Description("The default value offered by the collection control, and the value used to parameterise the " +
                     "report when the Visualisation is embedded in a Case, where there is no control to collect " +
                     "it. For a Date data type, this is an offset expressed as a number of days. Optional for the " +
                     "String data type, where an empty default runs as an empty string; required for every other " +
                     "data type.")]
        [FormField(Group = "Value", Order = 20, Widget = "typed:dataTypeId")]
        [RequiredWhen(nameof(DataTypeId), 1, Op = ConditionOp.NotEquals)]
        [Key(5)]
        public string? DefaultValue { get; set; }

        [Description("When true, the Parameter must be supplied before the report can be run.")]
        [FormField(Group = "Value", Order = 30, Widget = "switch")]
        [ListColumn(Order = 40, Title = "Required")]
        [Key(6)]
        public bool Required { get; set; }

        [Description("Server-assigned globally-unique identifier of this Parameter, referenced by Visualisation " +
                     "Registry Parameter Roles. Read-only.")]
        [Key(7)]
        public Guid Guid { get; set; }

        [Description("Server-assigned identifier. Read-only; required when updating an existing Parameter.")]
        [Key(8)]
        public int Id { get; set; }

        [Description("Server-assigned user who created this Parameter. Read-only.")]
        [FormField(Group = "Audit", Order = 10, ReadOnly = true)]
        [Key(9)]
        public string? CreatedUser { get; set; }

        [Description("Server-assigned timestamp (UTC) this Parameter was created. Read-only.")]
        [FormField(Group = "Audit", Order = 20, ReadOnly = true, Widget = "date")]
        [Key(10)]
        public DateTimeOffset? CreatedDate { get; set; }

        [Description("Server-assigned user who last updated this Parameter. Read-only.")]
        [FormField(Group = "Audit", Order = 30, ReadOnly = true)]
        [Key(11)]
        public string? UpdatedUser { get; set; }

        [Description("Server-assigned timestamp (UTC) this Parameter was last updated. Read-only.")]
        [FormField(Group = "Audit", Order = 40, ReadOnly = true, Widget = "date")]
        [Key(12)]
        public DateTimeOffset? UpdatedDate { get; set; }

        [Description("Server-assigned optimistic-concurrency version number, incremented on every update. " +
                     "Read-only.")]
        [FormField(Group = "Audit", Order = 50, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(13)]
        public int Version { get; set; }

        [Description("Server-assigned user who soft-deleted this Parameter, if any. Read-only.")]
        [Key(14)]
        public string? DeletedUser { get; set; }

        [Description("Server-assigned timestamp (UTC) this Parameter was soft-deleted, if any. Read-only.")]
        [Key(15)]
        public DateTimeOffset? DeletedDate { get; set; }
    }
}