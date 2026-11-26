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

namespace Jube.Data.Repository
{
    using Poco;

    internal static class TenantRegistryVersionMapper
    {
        public static TenantRegistryVersion ToVersion(TenantRegistry source)
        {
            return new TenantRegistryVersion
            {
                Id = source.Id,
                Name = source.Name,
                CreatedDate = source.CreatedDate,
                CreatedUser = source.CreatedUser,
                UpdatedDate = source.UpdatedDate,
                UpdatedUser = source.UpdatedUser,
                DeletedDate = source.DeletedDate,
                DeletedUser = source.DeletedUser,
                Active = source.Active,
                Locked = source.Locked,
                Deleted = source.Deleted,
                Landlord = source.Landlord,
                Version = source.Version,
                HttpAdaptationUrl = source.HttpAdaptationUrl,
                HttpAdaptationTimeoutMilliseconds = source.HttpAdaptationTimeoutMilliseconds,
                HttpAdaptationValidateSsl = source.HttpAdaptationValidateSsl,
                SvirfdRemoteLookupsEnabled = source.SvirfdRemoteLookupsEnabled,
                ProcessTaskEmailModeId = source.ProcessTaskEmailModeId,
                ProcessTaskEmailLanguageId = source.ProcessTaskEmailLanguageId,
                Description = source.Description
            };
        }
    }
}
