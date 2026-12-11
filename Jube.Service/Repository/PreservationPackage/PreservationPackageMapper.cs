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
using Jube.Dto.Repository.PreservationPackage;
using PackageRow = Jube.Data.Poco.PreservationPackage;

namespace Jube.Service.Repository.PreservationPackage
{
    internal static class PreservationPackageMapper
    {
        public static PreservationPackageDto ToDto(PackageRow row)
        {
            return new PreservationPackageDto
            {
                Guid = row.Guid,
                PreservationPackageSourceId = (PreservationPackageSource)row.PreservationPackageSourceId,
                StatusId = (PreservationPackageStatus)row.StatusId,
                FileName = row.FileName,
                SizeBytes = row.SizeBytes,
                ReceivedBytes = row.ReceivedBytes,
                ChunkBytes = row.ChunkBytes,
                ChunkCount = row.ChunkCount,
                ReceivedChunks = row.ReceivedChunks,
                ExpiryDate = DateTime.SpecifyKind(row.ExpiryDate, DateTimeKind.Utc)
            };
        }
    }
}
