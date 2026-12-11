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

using Jube.Dto.Options;
using Jube.Dto.Repository.FirstResponderThreshold;
using Jube.Service.Query.FirstResponder;
using Jube.Service.Query.FirstResponder.Models;
using Jube.Validations.Repository.FirstResponderThreshold;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.FirstResponderThreshold
{
    internal static class FirstResponderThresholdMapper
    {
        private const string PercentUnit = "percent";

        internal static double MaximumFor(FirstResponderCheck check)
        {
            return string.Equals(check.Unit, PercentUnit, StringComparison.Ordinal)
                ? FirstResponderThresholdChangeDtoValidator.PercentMaximum
                : FirstResponderThresholdChangeDtoValidator.Maximum;
        }

        internal static bool ValueEditable(FirstResponderCheck check)
        {
            return !FirstResponderSourceChecks.IsFailedKey(check.Key);
        }

        internal static FirstResponderThresholdViewDto ToDto(FirstResponderCheck check,
            Data.Poco.FirstResponderThreshold? row, int latestVersion, IStringLocalizer catalogue)
        {
            var set = new FirstResponderThresholdSet(row is null
                ? []
                : [new FirstResponderThresholdOverride(row.Key, row.OverrideValue, row.Active == 1)]);

            var resolved = set.For(check);

            return new FirstResponderThresholdViewDto
            {
                Key = check.Key,
                FamilyId = (int)check.Family,
                SeverityId = (int)check.Severity,
                Title = FirstResponderCatalogueText.Title(catalogue, check),
                Meaning = FirstResponderCatalogueText.Meaning(catalogue, check),
                Unit = check.Unit,
                ComparisonId = (int)check.Comparison,
                Default = check.DefaultThreshold,
                OverrideValue = row?.OverrideValue,
                EffectiveValue = resolved.Value,
                SourceId = (int)resolved.Source,
                Active = resolved.Active,
                IsSet = row is not null,
                ValueEditable = ValueEditable(check),
                Orphaned = false,
                Min = FirstResponderThresholdChangeDtoValidator.Minimum,
                Max = MaximumFor(check),
                Version = latestVersion,
                UpdatedUser = row?.UpdatedUser,
                UpdatedDate = row?.UpdatedDate
            };
        }

        internal static FirstResponderThresholdViewDto ToOrphanDto(Data.Poco.FirstResponderThreshold row,
            int latestVersion)
        {
            return new FirstResponderThresholdViewDto
            {
                Key = row.Key,
                Title = row.Key,
                OverrideValue = row.OverrideValue,
                SourceId = (int)FirstResponderThresholdSource.Override,
                Active = row.Active == 1,
                IsSet = true,
                ValueEditable = false,
                Orphaned = true,
                Min = FirstResponderThresholdChangeDtoValidator.Minimum,
                Max = FirstResponderThresholdChangeDtoValidator.Maximum,
                Version = latestVersion,
                UpdatedUser = row.UpdatedUser,
                UpdatedDate = row.UpdatedDate
            };
        }

        internal static FirstResponderThresholdVersionDto ToDto(Data.Poco.FirstResponderThresholdVersion row)
        {
            return new FirstResponderThresholdVersionDto
            {
                Version = row.Version,
                ActionId = row.ActionId,
                OverrideValue = row.OverrideValue,
                Active = row.Active == 1,
                RevertedFromVersion = row.RevertedFromVersion,
                ChangeNote = row.ChangeNote,
                CreatedUser = row.CreatedUser,
                CreatedDate = row.CreatedDate
            };
        }
    }
}
