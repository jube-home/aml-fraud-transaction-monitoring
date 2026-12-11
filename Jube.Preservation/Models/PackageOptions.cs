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

using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Preservation.Models
{
    [MessagePackObject]
    public class PackageOptions
    {
        [Key(0)] public bool Exhaustive { get; set; }
        [Key(1)] public bool Lists { get; set; }
        [Key(2)] public bool Dictionaries { get; set; }
        [Key(3)] public bool Visualisations { get; set; }
        [Key(4)] public bool Roles { get; set; }
        [Key(5)] public bool AdvancedAnalytics { get; set; }
        [Key(6)] public bool ExhaustiveTrainingDetail { get; set; }
        [Key(7)] public bool DatasetUploadContent { get; set; }
        [Key(8)] public bool ExhaustiveDatasetRows { get; set; }

        public IReadOnlyList<string> Keys()
        {
            var keys = new List<string>();

            Add(Exhaustive, "exhaustive");
            Add(ExhaustiveTrainingDetail, "exhaustiveTrainingDetail");
            Add(ExhaustiveDatasetRows, "exhaustiveDatasetRows");
            Add(DatasetUploadContent, "datasetUploadContent");
            Add(Lists, "lists");
            Add(Dictionaries, "dictionaries");
            Add(Visualisations, "visualisations");
            Add(Roles, "roles");
            Add(AdvancedAnalytics, "advancedAnalytics");

            return keys;

            void Add(bool carried, string key)
            {
                if (carried)
                {
                    keys.Add(key);
                }
            }
        }

        public static PackageOptions From(ExportOptions options)
        {
            return new PackageOptions
            {
                Exhaustive = options.Exhaustive,
                Lists = options.Lists,
                Dictionaries = options.Dictionaries,
                Visualisations = options.Visualisations,
                Roles = options.Roles,
                AdvancedAnalytics = options.AdvancedAnalytics,
                ExhaustiveTrainingDetail = options is { Exhaustive: true, ExhaustiveTrainingDetail: true },
                DatasetUploadContent = options is { Exhaustive: true, DatasetUploadContent: true },
                ExhaustiveDatasetRows = options is { Exhaustive: true, ExhaustiveDatasetRows: true }
            };
        }
    }
}
