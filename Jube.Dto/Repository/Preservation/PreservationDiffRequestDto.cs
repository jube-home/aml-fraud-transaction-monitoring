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

namespace Jube.Dto.Repository.Preservation
{
    [Description("What to compare: the snapshot on each side, where a side left out is the live tenant. At least " +
                 "one side must be a snapshot.")]
    [MessagePackObject]
    public class PreservationDiffRequestDto
    {
        [Description(
            "Identifier of the snapshot on the left, the earlier state. Left out to compare from the live tenant.")]
        [Key(0)]
        public int? LeftSnapshotId { get; set; }

        [Description(
            "Identifier of the snapshot on the right, the later state. Left out to compare to the live tenant.")]
        [Key(1)]
        public int? RightSnapshotId { get; set; }
    }
}