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
    [Description("A Preservation background job and, once it has ended, its outcome.")]
    [MessagePackObject]
    public class PreservationOperationDto
    {
        [Description("The identity of the operation.")]
        [Key(0)]
        public Guid Guid { get; set; }

        [Description("Import preview, import or export.")]
        [Key(1)]
        public PreservationOperationKind PreservationOperationKindId { get; set; }

        [Description("Pending, running, succeeded, rejected, failed or cancelled.")]
        [Key(2)]
        public PreservationOperationStatus StatusId { get; set; }

        [Description("The package read, or the package an export produced.")]
        [Key(3)]
        public Guid? PackageGuid { get; set; }

        [Description("The user who started the operation.")]
        [Key(4)]
        public string? CreatedUser { get; set; }

        [Description("When it was started.")]
        [Key(5)]
        public DateTime CreatedDate { get; set; }

        [Description("When a node began it.")]
        [Key(6)]
        public DateTime? StartDate { get; set; }

        [Description("When it ended.")]
        [Key(7)]
        public DateTime? EndDate { get; set; }

        [Description("For a failed operation, why, in plain words.")]
        [Key(8)]
        public string? ErrorMessage { get; set; }

        [Description("For a rejected operation, why.")]
        [Key(9)]
        public PreservationRefusalDto? Refusal { get; set; }

        [Description("The result of a succeeded import preview.")]
        [Key(10)]
        public PreservationImportPreviewDto? Preview { get; set; }

        [Description("The result of a succeeded import.")]
        [Key(11)]
        public PreservationImportResultDto? Import { get; set; }

        [Description("Warnings of a succeeded export.")]
        [Key(12)]
        public List<PreservationImportWarningDto> ExportWarnings { get; set; } = [];

        [Description("True when a running operation has been asked to stop.")]
        [Key(13)]
        public bool CancelRequested { get; set; }
    }
}
