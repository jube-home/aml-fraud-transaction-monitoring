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

namespace Jube.Dto.Repository.PreservationSnapshot
{
    [MessagePackObject]
    public class PreservationSnapshotRequestDto
    {
        [Description("Optional label for the snapshot, for example the reason for the change that follows it.")]
        [Key(0)]
        public string? Name { get; set; }

        [Description("What is taking the snapshot. Defaults to the Preservation page.")]
        [Key(1)]
        public PreservationSnapshotSource SnapshotSourceId { get; set; } = PreservationSnapshotSource.PreservationPage;

        [Description("Include Lists and List Values.")]
        [Key(2)]
        public bool Lists { get; set; } = true;

        [Description("Include Dictionaries and Dictionary Key Value Pairs.")]
        [Key(3)]
        public bool Dictionaries { get; set; } = true;

        [Description("Include Visualisation Registry configuration.")]
        [Key(4)]
        public bool Visualisations { get; set; } = true;

        [Description("Include roles and their permissions. On by default: a rollback removes what the " +
                     "snapshot body does not hold, so omitting roles loses the permission model.")]
        [Key(5)]
        public bool Roles { get; set; } = true;

        [Description("Include AskJooby Analytics instances, trained models and training history. On by " +
                     "default, for the same reason as Roles.")]
        [Key(6)]
        public bool AdvancedAnalytics { get; set; } = true;

        [Description("Include the bulk training detail of Exhaustive instances: the stored training rows and the " +
                     "per-row predicted against actual results of promoted models. On by default, although it is " +
                     "very large and is kept as text; a rollback to a snapshot without it restores the instances " +
                     "and their promotions without that detail.")]
        [Key(7)]
        public bool ExhaustiveTrainingDetail { get; set; } =
            Preservation.PreservationExportDefaults.ExhaustiveTrainingDetail;

        [Description("Include the bytes of dataset uploads that are still waiting or being read. On by default.")]
        [Key(8)]
        public bool DatasetUploadContent { get; set; } = Preservation.PreservationExportDefaults.DatasetUploadContent;

        [Description("Include the rows of the uploaded Exhaustive training datasets. On by default; without them a " +
                     "restored dataset has no rows and cannot be retrained on.")]
        [Key(9)]
        public bool ExhaustiveDatasetRows { get; set; } =
            Preservation.PreservationExportDefaults.ExhaustiveDatasetRows;
    }
}