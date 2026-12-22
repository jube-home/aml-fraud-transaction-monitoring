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
    [Description("Options for exporting (or previewing) the calling tenant's configuration into a Jube " +
                 "Export Model Package (.jemp). Every option is on by default; an import removes what the " +
                 "package does not hold.")]
    [MessagePackObject]
    public class PreservationImportExportOptionsDto
    {
        [Description("Password used to encrypt the exported package. Required again to import it.")]
        [Key(0)]
        public string? Password { get; set; }

        [Description("Include Exhaustive Search Instances.")]
        [Key(1)]
        public bool Exhaustive { get; set; } = PreservationExportDefaults.Exhaustive;

        [Description("Include Lists and their values.")]
        [Key(2)]
        public bool Lists { get; set; } = PreservationExportDefaults.Lists;

        [Description("Include Dictionaries and their Key Value Pairs.")]
        [Key(3)]
        public bool Dictionaries { get; set; } = PreservationExportDefaults.Dictionaries;

        [Description("Include Visualisations.")]
        [Key(4)]
        public bool Visualisations { get; set; } = PreservationExportDefaults.Visualisations;

        [Description("Include Roles and their Permissions (not honoured by the peek operation, as legacy).")]
        [Key(5)]
        public bool Roles { get; set; } = PreservationExportDefaults.Roles;

        [Description(
            "Include AskJooby Analytics instances, trained models with their versions and the training history. " +
            "The expiring cache is never included.")]
        [Key(6)]
        public bool AdvancedAnalytics { get; set; } = PreservationExportDefaults.AdvancedAnalytics;

        [Description("Include the bulk training detail of Exhaustive instances: the stored training rows and the " +
                     "per-row predicted against actual results of promoted models. Promotions, trials, trained " +
                     "models, variables, scores and sensitivity are carried whenever Exhaustive is. Needs Exhaustive; " +
                     "on by default.")]
        [Key(7)]
        public bool ExhaustiveTrainingDetail { get; set; } = PreservationExportDefaults.ExhaustiveTrainingDetail;

        [Description("Include the bytes of dataset uploads that are still waiting or being read, so that they are " +
                     "read after import. Needs Exhaustive; on by default.")]
        [Key(8)]
        public bool DatasetUploadContent { get; set; } = PreservationExportDefaults.DatasetUploadContent;

        [Description("Include the rows of the uploaded Exhaustive training datasets. The dataset record, its " +
                     "columns and its mapping are carried with Exhaustive; without the rows a restored dataset " +
                     "has none and an instance that trains on it cannot be retrained until the dataset is " +
                     "uploaded again. Needs Exhaustive; on by default, although the rows can be very large.")]
        [Key(9)]
        public bool ExhaustiveDatasetRows { get; set; } = PreservationExportDefaults.ExhaustiveDatasetRows;
    }
}