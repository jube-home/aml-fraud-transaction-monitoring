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

using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using Jube.Cache.Orchestrator.Models;

namespace Jube.Cache.Orchestrator.Topology
{
    public sealed class RedisPrimaryEndpointResolver(
        IReadOnlyList<RespNodeEndpoint> configuredEndpoints,
        TimeSpan timeout)
    {
        private readonly ConcurrentDictionary<string, IPAddress[]> addresses = new(StringComparer.OrdinalIgnoreCase);

        public async Task<RespNodeEndpoint> ResolveAsync(RespNodeEndpoint reported, CancellationToken token)
        {
            if (reported == null)
            {
                return null;
            }

            var named = configuredEndpoints.FirstOrDefault(configured => configured.Port == reported.Port
                                                                         && string.Equals(configured.Host,
                                                                             reported.Host,
                                                                             StringComparison.OrdinalIgnoreCase));

            if (named != null)
            {
                return named;
            }

            var reportedAddresses = await AddressesAsync(reported.Host, token).ConfigureAwait(false);

            foreach (var configured in configuredEndpoints.Where(configured => configured.Port == reported.Port))
            {
                var configuredAddresses = await AddressesAsync(configured.Host, token).ConfigureAwait(false);

                if (configuredAddresses.Intersect(reportedAddresses).Any())
                {
                    return configured;
                }
            }

            return reported;
        }

        private async Task<IPAddress[]> AddressesAsync(string host, CancellationToken token)
        {
            if (IPAddress.TryParse(host, out var address))
            {
                return [address];
            }

            try
            {
                var resolved = await Dns.GetHostAddressesAsync(host, token).WaitAsync(timeout, token)
                    .ConfigureAwait(false);
                addresses[host] = resolved;

                return resolved;
            }
            catch (Exception ex) when (ex is SocketException or TimeoutException or ArgumentException)
            {
                return addresses.GetValueOrDefault(host) ?? [];
            }
        }
    }
}