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
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.ArchiveKeyReindex
{
    [Description(
        "The Archive Keys summary of one model: how many of its flagged fields are in each status, and the fields themselves.")]
    [MessagePackObject]
    public class ArchiveKeyReindexModelSummaryDto
    {
        [Description("The guid of the model.")]
        [Key(0)]
        public Guid EntityAnalysisModelGuid { get; set; }

        [Description("The name of the model.")]
        [Key(1)]
        public string EntityAnalysisModelName { get; set; } = string.Empty;

        [Description("How many fields of the model have a record, retired ones excluded.")]
        [Key(2)]
        public int Total { get; set; }

        [Description("How many are awaiting synchronisation.")]
        [Key(3)]
        public int AwaitingSynchronisation { get; set; }

        [Description("How many are queued.")]
        [Key(4)]
        public int Pending { get; set; }

        [Description("How many are being built.")]
        [Key(5)]
        public int Running { get; set; }

        [Description("How many are built.")]
        [Key(6)]
        public int Indexed { get; set; }

        [Description("How many failed.")]
        [Key(7)]
        public int Failed { get; set; }

        [Description("How many are no longer flagged.")]
        [Key(8)]
        public int Retired { get; set; }

        [Description(
            "How many are awaiting synchronisation, queued or being built, which is the number a tile shows while anything is in flight.")]
        [Key(9)]
        public int Indexing { get; set; }

        [Description("The records of the model, retired ones included.")]
        [Key(10)]
        public List<ArchiveKeyReindexDto> Fields { get; set; } = [];
    }
}