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

using System;
using System.Collections.Generic;
using Svirfd.Store;

namespace Svirfd.AddressType
{
    /// <summary>
    /// What the operator lists covering an address say, in the terms the scorer wants. The same reading as the privacy block's:
    /// the community VPN aggregate counts only when no relay or Tor list already explains the address, and Tor itself carries no weight.
    /// </summary>
    public readonly record struct ListSignals(
        bool Cloud,
        bool Operator,
        bool Community,
        string? CloudProvider,
        string? OperatorProvider)
    {
        public static ListSignals Of(IEnumerable<ListEntry> hits)
        {
            ListEntry? cloud = null;
            ListEntry? relay = null;
            ListEntry? operatorVpn = null;
            var tor = false;
            var communityVpn = false;
            foreach (var h in hits)
            {
                switch (h.Category)
                {
                    case "cloud":
                        cloud ??= h;
                        break;
                    case "relay":
                        relay ??= h;
                        break;
                    case "tor":
                        tor = true;
                        break;
                    case "vpn":
                        if (h.Provider.StartsWith("community", StringComparison.OrdinalIgnoreCase))
                        {
                            communityVpn = true;
                        }
                        else
                        {
                            operatorVpn ??= h;
                        }

                        break;
                }
            }

            // A community entry beside a relay or Tor listing is set aside, as the privacy block does.
            var community = communityVpn && operatorVpn is null && relay is null && !tor;
            var by = relay ?? operatorVpn;
            return new ListSignals(cloud is not null, by is not null, community, cloud?.Provider, by?.Provider);
        }
    }
}