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
using Jube.Dto.Options;
using Jube.Dto.Repository.Preservation;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.PreservationOperation
{
    [Description("A request to preview, import or export a package as a background job.")]
    [MessagePackObject]
    public class PreservationOperationRequestDto
    {
        [Description("What to do: preview an import, import, or export.")]
        [Key(0)]
        public PreservationOperationKind PreservationOperationKindId { get; set; }

        [Description("The uploaded package to preview or import.")]
        [Key(1)]
        public Guid? PackageGuid { get; set; }

        [Description("The password of the package. Used to derive its key and never stored.")]
        [Key(2)]
        public string? Password { get; set; }

        [Description("Skip, rather than refuse the package for, process definitions that fail validation.")]
        [Key(3)]
        public bool SkipInvalidProcessDefinitions { get; set; }

        [Description("What an export carries. Its password is not read.")]
        [Key(4)]
        public PreservationImportExportOptionsDto? Export { get; set; }
    }
}