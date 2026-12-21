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

namespace Jube.Dto.Repository.ArchiveKeyStatistics
{
    [Description("One thing found about the Archive Keys, with how much it matters, what it means and what to do.")]
    [MessagePackObject]
    public class ArchiveKeyStatisticsFindingDto
    {
        [Description("A stable code for the finding, for example IndexInvalid.")]
        [Key(0)]
        public string Code { get; set; } = string.Empty;

        [Description("What the finding is about, such as the name of an index; empty when it is about the whole.")]
        [Key(1)]
        public string Subject { get; set; } = string.Empty;

        [Description("A plain sentence for the finding.")]
        [Key(2)]
        public string Message { get; set; } = string.Empty;

        [Description(
            "How much the finding matters: 1 Information, nothing to do; 2 Advisory, worth a look; 3 Action required.")]
        [Key(3)]
        public int SeverityId { get; set; }

        [Description("What the finding means and why it matters, as a plain sentence.")]
        [Key(4)]
        public string Meaning { get; set; } = string.Empty;

        [Description("What to do about it, as a plain sentence; says so when nothing is needed.")]
        [Key(5)]
        public string Action { get; set; } = string.Empty;
    }
}