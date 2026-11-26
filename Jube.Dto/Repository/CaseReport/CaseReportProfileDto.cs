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
using System.Collections.Generic;
using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.CaseReport
{
    [Description("A report profile to import: template, schemas and code lists.")]
    [MessagePackObject]
    public class CaseReportProfileDto
    {
        [Description("The profile name, at most 100 characters. Required.")]
        [Key(0)]
        public string Name { get; set; } = string.Empty;

        [Description("Version; ignored on import.")]
        [Key(1)]
        public int Version { get; set; }

        [Description("A description, at most 500 characters.")]
        [Key(2)]
        public string? Description { get; set; }

        [Description("The report template with its jr: directives. Required.")]
        [Key(3)]
        public string TemplateXml { get; set; } = string.Empty;

        [Description("File name to the XSD text the FIU issued. At least one is required.")]
        [Key(4)]
        public Dictionary<string, string> SchemaDocuments { get; set; } = [];

        [Description("Code list name to its value mappings.")]
        [Key(5)]
        public Dictionary<string, Dictionary<string, string>> CodeLists { get; set; } = [];

        [Description("Who imported it.")]
        [Key(6)]
        public string CreatedUser { get; set; } = string.Empty;

        [Description("When.")]
        [Key(7)]
        public DateTimeOffset CreatedDate { get; set; }
    }
}
