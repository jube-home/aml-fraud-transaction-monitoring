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
        "The Archive Keys status line of one field: whether a record exists for it yet and, if so, how far it has got. A field with no record yet is returned as not flagged, not as an error.")]
    [MessagePackObject]
    public class ArchiveKeyReindexFieldStatusDto
    {
        [Description(
            "True when a record exists for the field. False when the field has not been flagged as an Archive Key, or has not yet been seen by an engine node.")]
        [Key(0)]
        public bool HasRecord { get; set; }

        [Description(
            "The status of the record: 1 Awaiting synchronisation, 2 Pending, 3 Running, 4 Indexed, 5 Failed, 6 Retired; 0 when there is no record.")]
        [Key(1)]
        public int StatusId { get; set; }

        [Description("A plain sentence for the status, including the percentage while it is being built.")]
        [Key(2)]
        public string StatusPhrase { get; set; } = string.Empty;

        [Description("How far the build has got, from 0 to 100.")]
        [Key(3)]
        public double Percent { get; set; }

        [Description(
            "True when the status is Running but no node currently holds the build, so it will be picked up again from where it stopped.")]
        [Key(4)]
        public bool Continuing { get; set; }

        [Description("When the last build completed, in UTC.")]
        [Key(5)]
        public DateTime? CompletedDate { get; set; }

        [Description("How many archived records the last build found carrying a value for the field.")]
        [Key(6)]
        public long WithValue { get; set; }

        [Description("A plain sentence for why a build failed.")]
        [Key(7)]
        public string? ErrorMessage { get; set; }

        [Description("The identity of the record, when there is one.")]
        [Key(8)]
        public Guid? Guid { get; set; }
    }
}