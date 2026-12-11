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

using System.Globalization;
using Jube.Preservation.Exceptions;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.Preservation
{
    internal static class PreservationExportRefusalSentence
    {
        public static string Describe(IStringLocalizer strings, ExportRefusedException refusal)
        {
            var label = OptionLabel(strings, refusal.OptionKey);

            var estimated = Math.Max(1, (refusal.EstimatedBytes + 999_999) / 1_000_000);
            var limit = Math.Max(1, refusal.LimitBytes / 1_000_000);

            var withOption = refusal.Unpacked
                ? PreservationResources.ExportUnpackedTooLarge
                : PreservationResources.ExportTooLarge;
            var withoutOption = refusal.Unpacked
                ? PreservationResources.ExportUnpackedTooLargeNoOption
                : PreservationResources.ExportTooLargeNoOption;

            return label.Length == 0
                ? string.Format(CultureInfo.CurrentUICulture, strings[withoutOption].Value, estimated, limit)
                : string.Format(CultureInfo.CurrentUICulture, strings[withOption].Value, estimated, limit, label);
        }

        public static string OptionLabel(IStringLocalizer strings, string optionKey)
        {
            var name = optionKey switch
            {
                "exhaustiveTrainingDetail" => PreservationResources.ExportOptionExhaustiveTrainingDetail,
                "exhaustiveDatasetRows" => PreservationResources.ExportOptionExhaustiveDatasetRows,
                "datasetUploadContent" => PreservationResources.ExportOptionDatasetUploadContent,
                "exhaustive" => PreservationResources.ExportOptionExhaustive,
                "advancedAnalytics" => PreservationResources.ExportOptionAdvancedAnalytics,
                "visualisations" => PreservationResources.ExportOptionVisualisations,
                "lists" => PreservationResources.ExportOptionLists,
                "dictionaries" => PreservationResources.ExportOptionDictionaries,
                "roles" => PreservationResources.ExportOptionRoles,
                _ => null
            };

            return name is null ? string.Empty : strings[name].Value;
        }
    }
}
