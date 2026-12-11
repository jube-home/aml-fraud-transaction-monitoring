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

    internal static class UserRegistryVersionMapper
    {
        public static UserRegistryVersion ToVersion(UserRegistry source)
        {
            return new UserRegistryVersion
            {
                Id = source.Id,
                RoleRegistryGuid = source.RoleRegistryGuid,
                Email = source.Email,
                Name = source.Name,
                Password = source.Password,
                FailedPasswordCount = source.FailedPasswordCount,
                PasswordCreatedDate = source.PasswordCreatedDate,
                PasswordLockedDate = source.PasswordLockedDate,
                PasswordExpiryDate = source.PasswordExpiryDate,
                LastLoginDate = source.LastLoginDate,
                PasswordLocked = source.PasswordLocked,
                CreatedDate = source.CreatedDate,
                CreatedUser = source.CreatedUser,
                Deleted = source.Deleted,
                DeletedDate = source.DeletedDate,
                DeletedUser = source.DeletedUser,
                Version = source.Version,
                Active = source.Active,
                InheritedId = source.InheritedId,
                Guid = source.Guid
            };
        }
    }
}
