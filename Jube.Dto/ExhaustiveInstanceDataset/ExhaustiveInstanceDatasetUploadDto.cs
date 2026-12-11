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

namespace Jube.Dto.ExhaustiveInstanceDataset
{
    [MessagePackObject]
    public class ExhaustiveInstanceDatasetUploadDto
    {
        [Description("Server-assigned identifier of the upload, used to follow it. Read-only.")]
        [Key(0)]
        public Guid Guid { get; set; }

        [Description("Csv or Json: the store the dataset is read into. Read-only.")]
        [Key(1)]
        public string? Kind { get; set; }

        [Description("Display name the dataset is given. Once the upload has succeeded this is the name it took.")]
        [Key(2)]
        public string? Name { get; set; }

        [Description("File name of a CSV upload, or the source label of a JSON upload. Read-only.")]
        [Key(3)]
        public string? Source { get; set; }

        [Description("Number of bytes received. Read-only.")]
        [Key(4)]
        public long SizeBytes { get; set; }

        [Description("1 Pending, stored and waiting to be read; 2 Running; 3 Succeeded, the dataset exists and " +
                     "awaits its mapping; 4 Rejected, the content failed validation and nothing was stored; " +
                     "5 Failed, the reading could not be completed. 3, 4 and 5 are final.")]
        [Key(5)]
        public byte StatusId { get; set; }

        [Description("For a succeeded upload, the identifier of the dataset, which together with Kind identifies it.")]
        [Key(6)]
        public int? DatasetId { get; set; }

        [Description("For a rejected upload, what was wrong with the content.")]
        [Key(7)]
        public List<ExhaustiveInstanceDatasetUploadErrorDto> Errors { get; set; } = [];

        [Description("For a rejected upload, the warnings raised before it was rejected.")]
        [Key(8)]
        public List<string> Warnings { get; set; } = [];

        [Description("For a failed upload, a sentence saying why.")]
        [Key(9)]
        public string? ErrorMessage { get; set; }

        [Description("When the upload was received. Read-only.")]
        [Key(10)]
        public DateTimeOffset? CreatedDate { get; set; }

        [Description("When a node began reading the upload. Read-only.")]
        [Key(11)]
        public DateTimeOffset? StartDate { get; set; }

        [Description("When the reading ended, whatever the outcome. Read-only.")]
        [Key(12)]
        public DateTimeOffset? EndDate { get; set; }
    }
}
