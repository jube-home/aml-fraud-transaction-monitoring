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

using Jube.Dto.Repository.EnvironmentSetting;

namespace Jube.Service.Repository.EnvironmentSetting
{
    internal static class EnvironmentSettingMapper
    {
        internal static EnvironmentSettingDto ToDto(Data.Poco.EnvironmentSetting model)
        {
            return new EnvironmentSettingDto
            {
                Guid = model.Guid,
                Instance = model.Instance,
                Key = model.Key,
                Value = model.Value,
                SourceId = model.SourceId,
                OverrideValue = model.OverrideValue,
                ReportedDate = model.ReportedDate,
                Version = model.Version,
                UpdatedDate = model.UpdatedDate,
                UpdatedUser = model.UpdatedUser
            };
        }

        internal static EnvironmentSettingInstanceDto ToDto(
            Data.Repository.Models.EnvironmentSettingInstanceSummary model)
        {
            return new EnvironmentSettingInstanceDto
            {
                Instance = model.Instance,
                ReportedDate = model.ReportedDate,
                SettingCount = model.SettingCount,
                OverrideCount = model.OverrideCount
            };
        }

        internal static EnvironmentSettingVersionDto ToDto(Data.Poco.EnvironmentSettingVersion model)
        {
            return new EnvironmentSettingVersionDto
            {
                Instance = model.Instance,
                Key = model.Key,
                OverrideValue = model.OverrideValue,
                Version = model.Version,
                ActionId = model.ActionId,
                AllInstances = model.AllInstances != 0,
                CreatedDate = model.CreatedDate,
                CreatedUser = model.CreatedUser
            };
        }
    }
}