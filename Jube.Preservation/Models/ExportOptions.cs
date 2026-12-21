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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Preservation.Models
{
    public class ExportOptions
    {
        public string? Password { get; set; }
        public bool Exhaustive { get; set; } = Dto.Repository.Preservation.PreservationExportDefaults.Exhaustive;
        public bool Lists { get; set; } = Dto.Repository.Preservation.PreservationExportDefaults.Lists;
        public bool Dictionaries { get; set; } = Dto.Repository.Preservation.PreservationExportDefaults.Dictionaries;

        public bool Visualisations { get; set; } =
            Dto.Repository.Preservation.PreservationExportDefaults.Visualisations;

        public bool Roles { get; set; } = Dto.Repository.Preservation.PreservationExportDefaults.Roles;

        public bool AdvancedAnalytics { get; set; } =
            Dto.Repository.Preservation.PreservationExportDefaults.AdvancedAnalytics;

        public bool ExhaustiveTrainingDetail { get; set; } =
            Dto.Repository.Preservation.PreservationExportDefaults.ExhaustiveTrainingDetail;

        public bool DatasetUploadContent { get; set; } =
            Dto.Repository.Preservation.PreservationExportDefaults.DatasetUploadContent;

        public bool ExhaustiveDatasetRows { get; set; } =
            Dto.Repository.Preservation.PreservationExportDefaults.ExhaustiveDatasetRows;

        public long MaximumBytes { get; set; }
        public long MaximumDecompressedBytes { get; set; }
        public byte[]? KeyMaterial { get; set; }
        public byte[]? Header { get; set; }
    }
}