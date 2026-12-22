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

namespace Jube.Dto.Repository.SanctionEntryImport
{
    [Description(
        "One load of a sanctions list into a source: an uploaded file imported in the background, or a list downloaded by the sanctions loader.")]
    [MessagePackObject]
    public class SanctionEntryImportDto
    {
        [Description("The identity of the import.")]
        [Key(0)]
        public Guid Guid { get; set; }

        [Description("The sanctions source the list was loaded into.")]
        [Key(1)]
        public int SanctionEntrySourceId { get; set; }

        [Description(
            "The status of the import: 1 Pending, an uploaded file waiting to be imported; 2 Running; 3 Succeeded; 4 Failed.")]
        [Key(2)]
        public int StatusId { get; set; }

        [Description("The name of the uploaded file, or empty for a list downloaded by the sanctions loader.")]
        [Key(3)]
        public string? FileName { get; set; }

        [Description("When the import began to be read, in UTC.")]
        [Key(4)]
        public DateTime? StartDate { get; set; }

        [Description("When the import ended, in UTC. Empty until it has.")]
        [Key(5)]
        public DateTime? EndDate { get; set; }

        [Description("How many rows the list held.")]
        [Key(6)]
        public int? TotalRows { get; set; }

        [Description("How many entries were new to the source.")]
        [Key(7)]
        public int? InsertedCount { get; set; }

        [Description("How many entries that had been removed came back.")]
        [Key(8)]
        public int? RevivedCount { get; set; }

        [Description("How many entries were already held unchanged.")]
        [Key(9)]
        public int? UnchangedCount { get; set; }

        [Description(
            "How many entries were removed because the list no longer holds them. Nothing is removed by an import that failed.")]
        [Key(10)]
        public int? RemovedCount { get; set; }

        [Description("How many rows were refused, each recorded with its reason.")]
        [Key(11)]
        public int? RejectedCount { get; set; }

        [Description("A plain reason a failed import failed.")]
        [Key(12)]
        public string? Error { get; set; }

        [Description("The user who uploaded the file, or the sanctions loader.")]
        [Key(13)]
        public string? CreatedUser { get; set; }

        [Description("When the import was asked for, in UTC.")]
        [Key(14)]
        public DateTime? CreatedDate { get; set; }
    }
}