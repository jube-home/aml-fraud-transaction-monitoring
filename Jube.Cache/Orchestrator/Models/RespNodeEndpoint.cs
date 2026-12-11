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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Cache.Orchestrator.Models
{
    public sealed record RespNodeEndpoint(string Host, int Port)
    {
        public static bool TryParse(string value, out RespNodeEndpoint endpoint)
        {
            endpoint = null;

            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var separator = value.LastIndexOf(':');

            if (separator <= 0
                || !int.TryParse(value.AsSpan(separator + 1), NumberStyles.None, CultureInfo.InvariantCulture,
                    out var port)
                || port is < 1 or > 65535)
            {
                return false;
            }

            endpoint = new RespNodeEndpoint(value[..separator], port);

            return true;
        }

        public override string ToString()
        {
            return string.Create(CultureInfo.InvariantCulture, $"{Host}:{Port}");
        }
    }
}
