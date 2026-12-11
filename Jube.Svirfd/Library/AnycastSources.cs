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
using System.Linq;
using Svirfd.Store;

namespace Svirfd
{
    /// <summary>
    /// What is known to be announced from many places at once without measuring anything: the operators whose whole address space is anycast service,
    /// the prefixes of well-known anycast resolvers inside a larger network, and the services in the clouds' own published range lists that are anycast
    /// (AWS CloudFront, Global Accelerator and Route 53; Azure Front Door). A block that matches has no single city. The traceroute test
    /// (<c>ObservedPrefix.Anycast</c>) finds the rest, and the anycast check lane of the traceroute worker feeds it; this is the part that needs no probe.
    /// The same rule lives in svirfd-js (<c>isAnycastSource</c>); fixtures hold the two together.
    /// </summary>
    public static class AnycastSources
    {
        /// <summary>
        /// Origin ASes whose announcements are anycast by design: Cloudflare (13335, 209242), Fastly (54113), Quad9 (19281), the DNS root operators run by ICANN (20144, L),
        /// RIPE NCC (25152, K) and ISC (3557, F), Packet Clearing House (42) and the AS112 project (112), OpenDNS (36692), NS1 (62597) and the CDNs Imperva (19551),
        /// CacheFly (30081), Edgio (15133) and StackPath (20446). Only networks whose every announcement is a service address belong here; one with unicast space too
        /// (Akamai, Google, Amazon) is found by the measured test or by its published ranges instead.
        /// </summary>
        public static readonly IReadOnlySet<long> Asns = new HashSet<long>
        {
            13335, 209242, 54113, 19281, 20144, 25152, 3557, 42, 112, 36692, 62597, 19551, 30081, 15133, 20446
        };

        /// <summary>Exact announced prefixes of anycast services inside networks that are not anycast as a whole: Google Public DNS.</summary>
        public static readonly IReadOnlySet<string> Prefixes = new HashSet<string>(StringComparer.Ordinal)
        {
            "8.8.8.0/24", "8.8.4.0/24", "2001:4860:4860::/48"
        };

        /// <summary>Service names, in the clouds' range lists, of anycast services (AWS <c>service</c>; Azure <c>systemService</c> or the service tag's first word).</summary>
        public static bool IsAnycastService(string? service)
        {
            return service is not null &&
                   (service.Equals("CLOUDFRONT", StringComparison.OrdinalIgnoreCase) ||
                    service.Equals("GLOBALACCELERATOR", StringComparison.OrdinalIgnoreCase) ||
                    service.Equals("ROUTE53", StringComparison.OrdinalIgnoreCase) ||
                    service.StartsWith("AzureFrontDoor", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Whether a block is anycast by what is published about it: its announcing origin or exact prefix, or a cloud range list that names an anycast service.
        /// An iCloud Private Relay range is originated by the same networks and keeps the relay's own treatment.
        /// </summary>
        public static bool IsAnycast(long? originAsn, string? prefix, IEnumerable<ListEntry> hits)
        {
            var list = hits as ListEntry[] ?? [.. hits];
            if (list.Any(h => h.Category == "relay"))
            {
                return false;
            }

            return (originAsn is { } asn && Asns.Contains(asn)) || (prefix is not null && Prefixes.Contains(prefix)) ||
                   list.Any(h => h.Category == "cloud" && IsAnycastService(h.Service));
        }
    }
}