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
    [Description("What an import did beyond replacing the configuration: the process definitions it left out " +
                 "because they failed validation. Empty when everything in the package was imported.")]
    [MessagePackObject]
    public class PreservationImportResultDto
    {
        [Description("The process definitions skipped because they failed validation, with the finding codes.")]
        [Key(0)]
        public List<PreservationSkippedProcessDefinitionDto> SkippedProcessDefinitions { get; set; } = [];

        [Description("Warnings about what the import restored, for example Exhaustive instances that were queued " +
                     "or still training when the package was made.")]
        [Key(1)]
        public List<PreservationImportWarningDto> Warnings { get; set; } = [];
    }
}
