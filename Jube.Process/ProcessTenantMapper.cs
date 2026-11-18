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

using System.Globalization;
using Jube.Process.Abstractions.Interfaces;

namespace Jube.Process
{
    public sealed class ProcessTenantMapper : IProcessTenantMapper
    {
        private const string Prefix = "jube-";

        public string ToEngineTenantId(int tenantRegistryId)
        {
            if (tenantRegistryId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(tenantRegistryId),
                    "A process can only be tied to a real tenant.");
            }

            return Prefix + tenantRegistryId.ToString(CultureInfo.InvariantCulture);
        }

        public bool TryToTenantRegistryId(string engineTenantId, out int tenantRegistryId)
        {
            tenantRegistryId = 0;

            return engineTenantId.StartsWith(Prefix, StringComparison.Ordinal)
                   && int.TryParse(engineTenantId.AsSpan(Prefix.Length), NumberStyles.None,
                       CultureInfo.InvariantCulture, out tenantRegistryId)
                   && tenantRegistryId > 0;
        }
    }
}
