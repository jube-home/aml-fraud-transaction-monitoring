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

namespace Svirfd
{
    /// <summary>
    /// Which cloud a block's reverse-DNS name belongs to, for a provider that names its customers' addresses under its own domain
    /// (ec2-203-0-113-9.compute-1.amazonaws.com). The domain is the provider's, so it says whose address space the block is, and nothing
    /// about the region or the service. The npm port (svirfd-js/src/cloudHostnames.ts) holds the same table.
    /// </summary>
    public static class CloudHostnames
    {
        private static readonly (string Suffix, string Provider)[] suffixes =
        [
            (".amazonaws.com", "AWS"),
            (".googleusercontent.com", "Google Cloud"),
            (".cloudapp.azure.com", "Microsoft Azure"),
            (".cloudapp.net", "Microsoft Azure"),
            (".oraclecloud.com", "Oracle Cloud"),
            (".members.linode.com", "Linode"),
            (".linodeusercontent.com", "Linode"),
            (".vultrusercontent.com", "Vultr"),
            (".your-server.de", "Hetzner"),
            (".vps.ovh.net", "OVHcloud"),
            (".scw.cloud", "Scaleway"),
            (".contaboserver.net", "Contabo")
        ];

        /// <summary>The provider whose domain the hostname ends in, or null.</summary>
        public static string? ProviderOf(string? hostname)
        {
            if (string.IsNullOrWhiteSpace(hostname))
            {
                return null;
            }

            var h = hostname.Trim().TrimEnd('.');
            foreach (var (suffix, provider) in suffixes)
            {
                if (h.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                {
                    return provider;
                }
            }

            return null;
        }
    }
}