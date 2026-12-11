/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Jube.Data.Query.GetDefaultProvisionStateQuery;
using Jube.Data.Repository.Models;
using Jube.Dto.Options;
using Jube.Dto.Repository.DefaultProvision;
using DefaultProvisionPoco = Jube.Data.Poco.DefaultProvision;

namespace Jube.Service.Repository.DefaultProvision
{
    internal static class DefaultProvisionMapper
    {
        internal static DefaultProvisionStateDto ToState(DefaultArea area, DefaultProvisionPoco? latch,
            GetDefaultProvisionStateQueryDto preview)
        {
            return new DefaultProvisionStateDto
            {
                AreaId = (int)area,
                Provisioned = latch is not null,
                ProvisionedDate = latch?.ProvisionedDate,
                ProvisionedUser = latch?.ProvisionedUser,
                ResetDate = latch?.ResetDate,
                ResetUser = latch?.ResetUser,
                TemplateCount = preview.Templates,
                PristineCount = latch is null ? 0 : preview.Pristine,
                EditedCount = latch is null ? 0 : preview.Edited,
                MissingCount = latch is null ? preview.Templates : preview.Missing
            };
        }

        internal static DefaultProvisionResultDto ToResult(DefaultArea area, DefaultProvisionOutcome outcome)
        {
            return new DefaultProvisionResultDto
            {
                AreaId = (int)area,
                Copied = outcome.Copied,
                Replaced = outcome.Replaced,
                Kept = outcome.Kept.Count,
                Renamed = outcome.Renamed.Count,
                Skipped = outcome.Skipped.Count,
                KeptNames = [.. outcome.Kept],
                RenamedNames = [.. outcome.Renamed],
                SkippedNames = [.. outcome.Skipped]
            };
        }
    }
}
