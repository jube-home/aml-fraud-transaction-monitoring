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

namespace Jube.Dto.Query.CaseKeyJournal
{
    [Description("What was analysed.")]
    [MessagePackObject]
    public class JournalAnalyticsMetaDto
    {
        [Key(0)]
        public string Key { get; set; } = string.Empty;
        [Key(1)]
        public string Value { get; set; } = string.Empty;
        [Key(2)]
        public Guid CaseWorkflowGuid { get; set; }
        [Key(3)]
        public int RowCount { get; set; }
        [Key(4)]
        public int Limit { get; set; }
        [Key(5)]
        public bool Truncated { get; set; }
        [Key(6)]
        public DateTimeOffset From { get; set; }
        [Key(7)]
        public DateTimeOffset To { get; set; }

        [Description("True when there are too few transactions for the statistics to be relied on.")]
        [Key(8)]
        public bool LowConfidence { get; set; }

        [Key(9)]
        public List<string> Sections { get; set; } = [];
    }
}
