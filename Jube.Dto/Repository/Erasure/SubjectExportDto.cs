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

namespace Jube.Dto.Repository.Erasure
{
    [Description("Everything archived about one subject. Case and report data is deliberately not included.")]
    [MessagePackObject]
    public class SubjectExportDto
    {
        [Description("The archive key name.")]
        [Key(0)]
        public string KeyName { get; set; } = string.Empty;

        [Description("The key value.")]
        [Key(1)]
        public string KeyValue { get; set; } = string.Empty;

        [Description("UTC. When the export was made.")]
        [Key(2)]
        public DateTime GeneratedDate { get; set; }

        [Description("Who made it.")]
        [Key(3)]
        public string GeneratedUser { get; set; } = string.Empty;

        [Description("True when there were more transactions than the limit and the rest are not included.")]
        [Key(4)]
        public bool Truncated { get; set; }

        [Description("The archived transactions, oldest first.")]
        [Key(5)]
        public List<SubjectExportTransactionDto> Transactions { get; set; } = [];
    }
}
