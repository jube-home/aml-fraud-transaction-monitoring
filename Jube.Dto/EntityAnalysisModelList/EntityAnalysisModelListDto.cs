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
using Jube.Dto.EntityAnalysisModelListValue;
using Jube.Dto.Forms;
using Jube.Dto.Interfaces;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.EntityAnalysisModelList
{
    [FormEndpoint("EntityAnalysisModelList")]
    [FormApproval]
    [FormValues(typeof(EntityAnalysisModelListValueDto), nameof(EntityAnalysisModelListValueDto.ListValue))]
    [FormKeys(Id = nameof(Id), Parent = nameof(EntityAnalysisModelGuid), NaturalKey = nameof(Name))]
    [LockField(nameof(Locked))]
    [FormGroup("Identity", Order = 10)]
    [FormGroup("Audit", Order = 90)]
    [MessagePackObject]
    public class EntityAnalysisModelListDto : IUpdated, IActivatable, ILockable, ITreeChild
    {
        [Description("Guid of the Model this List is registered against. Set from the parent Model context; " +
                     "not user-editable.")]
        [Key(0)]
        public Guid EntityAnalysisModelGuid { get; set; }

        [Description("Name of this List. Stored as a token, because the engine uses it as a key and rule code can refer to it: " +
                     "every character other than a letter, a digit or _ becomes _, so Blocked merchants is stored as Blocked_merchants. " +
                     "Unique within the Model (case-insensitive). Referenced as an " +
                     "operator in Builder and Coder rules on the Model.")]
        [FormField(Group = "Identity", Order = 10, Placeholder = "e.g. Blocked_merchants", Token = true)]
        [ListColumn(Order = 10, Title = "Name")]
        [Key(1)]
        public string? Name { get; set; }

        [Description("Optional free-text description of what this List is for, entered by the user and shown to investigators. Returned to Ask Jooby tools. Up to 500 characters.")]
        [FormField(Group = "Identity", Order = 15, Widget = "textarea")]
        [Key(13)]
        public string? Description { get; set; }

        [Description("Globally-addressable identifier for this row, stable across environments and the form "
                     + "in which every other area refers to it. Server-assigned. Read-only.")]
        [Key(2)]
        public Guid Guid { get; set; }

        [Description("When true, this List is available for reference by rules.")]
        [FormField(Group = "Identity", Order = 20, Widget = "switch")]
        [NewDefault(false)]
        [ListColumn(Order = 20, Title = "Active")]
        [Key(3)]
        public bool Active { get; set; }

        [Description("When true, this List registration is locked and cannot be edited or deleted.")]
        [FormField(Group = "Identity", Order = 30, Widget = "switch")]
        [NewDefault(false)]
        [Key(4)]
        public bool Locked { get; set; }

        [Description("Server-assigned row identifier. Read-only.")]
        [FormField(Group = "Audit", Order = 10, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(5)]
        public int Id { get; set; }

        [Description("User who created this List. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 20, ReadOnly = true)]
        [Key(6)]
        public string? CreatedUser { get; set; }

        [Description("Timestamp (UTC) this List was created. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 30, ReadOnly = true, Widget = "date")]
        [Key(7)]
        public DateTimeOffset? CreatedDate { get; set; }

        [Description("User who last updated this List. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 40, ReadOnly = true)]
        [Key(8)]
        public string? UpdatedUser { get; set; }

        [Description("Timestamp (UTC) this List was last updated. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 50, ReadOnly = true, Widget = "date")]
        [Key(9)]
        public DateTimeOffset? UpdatedDate { get; set; }

        [Description("Server-assigned optimistic-concurrency version number, incremented on every update. " +
                     "Read-only.")]
        [FormField(Group = "Audit", Order = 60, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(10)]
        public int Version { get; set; }

        [Description("User who deleted this List, if soft-deleted. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 70, ReadOnly = true)]
        [Key(11)]
        public string? DeletedUser { get; set; }

        [Description("Timestamp (UTC) this List was soft-deleted, if applicable. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 80, ReadOnly = true, Widget = "date")]
        [Key(12)]
        public DateTimeOffset? DeletedDate { get; set; }
    }
}