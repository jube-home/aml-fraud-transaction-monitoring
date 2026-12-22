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

namespace Jube.Dto.Query.CaseSummary
{
    [Description("The Narrative of a case: the version an analyst approved and fixed when there is one, otherwise " +
                 "the latest version.")]
    [MessagePackObject]
    public class CaseSummaryNarrativeSummaryDto
    {
        [Description("The Narrative text, shortened to 1,200 characters.")]
        [Key(0)]
        public string? Text { get; set; }

        [Description("The revision number of the Narrative shown.")]
        [Key(1)]
        public int Version { get; set; }

        [Description("When this version was written (UTC).")]
        [Key(2)]
        public DateTimeOffset? Date { get; set; }

        [Description("True when an analyst approved and fixed this version.")]
        [Key(3)]
        public bool Fixed { get; set; }

        [Description("Who approved and fixed this version, or null when it is not fixed.")]
        [Key(4)]
        public string? FixedUser { get; set; }

        [Description("Who wrote the Narrative as an integer: 1 User, 2 System, 3 AskJooby.")]
        [Key(5)]
        public int SourceId { get; set; }
    }
}