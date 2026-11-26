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

using System;
using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.CaseReport
{
    [Description("One version of a report.")]
    [MessagePackObject]
    public class CaseReportVersionDto
    {
        [Description("The version number.")]
        [Key(0)]
        public int Version { get; set; }

        [Description("The earlier version this corrects.")]
        [Key(1)]
        public int? SupersedesVersion { get; set; }

        [Description("SHA-256 of the generated XML.")]
        [Key(2)]
        public string? PayloadSha256 { get; set; }

        [Description("True once XML has been generated for it.")]
        [Key(3)]
        public bool HasXml { get; set; }

        [Description("Who made the version.")]
        [Key(4)]
        public string CreatedUser { get; set; } = string.Empty;

        [Description("When.")]
        [Key(5)]
        public DateTimeOffset CreatedDate { get; set; }
    }
}
