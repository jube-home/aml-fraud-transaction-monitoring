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

using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Observability;
using System.ComponentModel;
using System.Net;
using Jube.Data.Context;
using Jube.Data.Query.GetTenantSvirfdRemoteLookupsQuery;
using Jube.Data.Repository;
using Jube.Dto.Query.Svirfd;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Query.Svirfd;
using Jube.Service.Security;
using Jube.Svirfd.Interfaces;
using log4net;
using Microsoft.Extensions.Localization;
using Svirfd;

namespace Jube.Service.Query.Svirfd
{
    public sealed class SvirfdService
    {
        private static readonly int[] permissions = [72];
        private readonly ISvirfdLookup lookup;
        private readonly string userName;
        private readonly int tenantRegistryId;
        private readonly PermissionValidation permissionValidation;
        private readonly ILog log;
        private readonly ILog auditLog;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly bool remoteLookupsEnabled;

        private SvirfdService(ISvirfdLookup lookup, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings, bool remoteLookupsEnabled)
        {
            this.remoteLookupsEnabled = remoteLookupsEnabled;
            this.lookup = lookup;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
        }

        public static IReadOnlyList<int> ReadPermissions => permissions;

        public static Task<SvirfdService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            ISvirfdLookup lookup, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, lookup, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<SvirfdService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            ISvirfdLookup lookup, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(SvirfdResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("Svirfd.Create: no authenticated user; refusing.");
                }

                throw new ForbiddenException(strings[SvirfdResources.NotAuthenticated], permissions);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"Svirfd.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new ForbiddenException(strings[SvirfdResources.NotAuthenticated], permissions);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            var tenantRemoteLookupsEnabled = await new GetTenantSvirfdRemoteLookupsQuery(dbContext)
                .ExecuteAsync(userName, token).ConfigureAwait(false);

            return new SvirfdService(lookup, userName, resolvedTenantRegistryId.Value, permissionValidation, log,
                auditLog, serviceChangeBus, strings, tenantRemoteLookupsEnabled);
        }

        [Description(
            "Looks up one IPv4 or IPv6 address for IP intelligence from svirfd.com: geolocation with the evidence and confidence behind any city, ASN and BGP routing with RPKI, VPN, Tor and relay lists, cloud and connection type, address type scores (residential, mobile, hosting and business, each 0 to 1 or null for unknown, describing the network and not the person), observed traceroutes, ping density and a plain-English narrative. Fails when Svirfd is disabled. Credit svirfd.com, and its dataset terms at https://svirfd.com/terms, wherever the result is shown. Read-only.")]
        [ServiceOperation("SvirfdLookup", OperationKind.Read, Idempotent = true)]
        public async Task<SvirfdLookupDto> LookupAsync(
            [Description("The IPv4 or IPv6 address to look up.")]
            string? ip, CancellationToken token = default)
        {
            using var op = OperationScope.Start("Svirfd", "Lookup", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("Svirfd.Lookup");

                if (!lookup.Enabled)
                {
                    throw new NotFoundException(strings[SvirfdResources.Disabled]);
                }

                if (!IPAddress.TryParse(ip, out _))
                {
                    throw new InvalidAddressException(strings[SvirfdResources.NotAnIpAddress]);
                }

                if (!lookup.Ready)
                {
                    throw new IndexLoadingException(strings[SvirfdResources.IndexLoading]);
                }

                if (!remoteLookupsEnabled && lookup.Mode == SvirfdMode.Remote)
                {
                    throw new NotFoundException(strings[SvirfdResources.RemoteLookupsDisabledForTenant]);
                }

                var record = await lookup.LookupFreshAsync(ip, remoteLookupsEnabled, token).ConfigureAwait(false);

                return record is null
                    ? throw new NotFoundException(strings[SvirfdResources.NoRecord])
                    : SvirfdLookupMapper.ToDto(record, lookup);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (InvalidAddressException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (IndexLoadingException)
            {
                op.Outcome("unavailable");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"Svirfd.Lookup: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description(
            "Returns the state of the Svirfd IP intelligence client: whether it is enabled and ready, the mode in use and the credit that must be shown wherever its data is shown. Read-only.")]
        [ServiceOperation("SvirfdStatus", OperationKind.Read, Idempotent = true)]
        public SvirfdStatusDto Status()
        {
            using var op = OperationScope.Start("Svirfd", "Status", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("Svirfd.Status");

                return SvirfdLookupMapper.ToStatus(lookup, remoteLookupsEnabled);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"Svirfd.Status: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.Validate(permissions))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", permissions)}]");
            }

            throw new ForbiddenException(strings[SvirfdResources.PermissionDenied], permissions);
        }
    }
}