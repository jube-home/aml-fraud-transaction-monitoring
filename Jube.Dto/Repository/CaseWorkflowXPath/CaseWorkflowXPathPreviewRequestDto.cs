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

namespace Jube.Dto.Repository.CaseWorkflowXPath
{
    [MessagePackObject]
    public class CaseWorkflowXPathPreviewRequestDto
    {
        [Description("Identifier of the Case Workflow whose model is sampled.")]
        [Key(0)]
        public int CaseWorkflowId { get; set; }

        [Description("Guid of the source field, as returned by CaseWorkflowXPathFields.")]
        [Key(1)]
        public Guid? SourceGuid { get; set; }

        [Description("Member id of the source field, as returned by CaseWorkflowXPathFields.")]
        [Key(2)]
        public int SourceMemberId { get; set; }

        [Description("How many of the newest archived transactions to read, from 1 to 50.")]
        [Key(3)]
        public int Limit { get; set; } = 50;

        [Description("As on the extraction: 0 previews the source field, anything else previews Composition.")]
        [Key(4)]
        public int CompositionKindId { get; set; }

        [Description("The composition JSON to preview, in the shape the extraction stores.")]
        [Key(5)]
        public string? Composition { get; set; }
    }
}
