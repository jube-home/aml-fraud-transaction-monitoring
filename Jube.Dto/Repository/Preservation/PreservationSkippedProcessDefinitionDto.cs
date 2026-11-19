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
    [Description("A process definition an import left out because it failed validation and the caller chose to skip " +
                 "definitions that fail validation. Nothing of it was imported, not even as a draft.")]
    [MessagePackObject]
    public class PreservationSkippedProcessDefinitionDto
    {
        [Description("The key of the process definition that was skipped.")]
        [Key(0)]
        public string DefinitionKey { get; set; } = string.Empty;

        [Description("The version number whose validation failed.")]
        [Key(1)]
        public int VersionNumber { get; set; }

        [Description("The validation finding codes the definition failed on.")]
        [Key(2)]
        public List<string> Codes { get; set; } = [];
    }
}
