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
using Jube.Dto.Repository.TenantRegistry;

namespace Jube.Service.Process
{
    public static class ProcessTaskEmailSettings
    {
        private static readonly IReadOnlyDictionary<TenantRegistryProcessTaskEmailLanguage, string> cultures =
            new Dictionary<TenantRegistryProcessTaskEmailLanguage, string>
            {
                [TenantRegistryProcessTaskEmailLanguage.English] = "en",
                [TenantRegistryProcessTaskEmailLanguage.Polish] = "pl",
                [TenantRegistryProcessTaskEmailLanguage.Arabic] = "ar",
                [TenantRegistryProcessTaskEmailLanguage.Georgian] = "ka",
                [TenantRegistryProcessTaskEmailLanguage.Indonesian] = "id",
                [TenantRegistryProcessTaskEmailLanguage.Swedish] = "sv",
                [TenantRegistryProcessTaskEmailLanguage.Urdu] = "ur",
                [TenantRegistryProcessTaskEmailLanguage.Hindi] = "hi",
                [TenantRegistryProcessTaskEmailLanguage.French] = "fr",
                [TenantRegistryProcessTaskEmailLanguage.Spanish] = "es"
            };

        public static bool IsEnabled(byte? tenantModeId, bool installationDefault)
        {
            return (TenantRegistryProcessTaskEmailMode)(tenantModeId ?? 0) switch
            {
                TenantRegistryProcessTaskEmailMode.On => true,
                TenantRegistryProcessTaskEmailMode.Off => false,
                _ => installationDefault
            };
        }

        public static CultureInfo Culture(byte? tenantLanguageId, string? installationDefault)
        {
            if (cultures.TryGetValue((TenantRegistryProcessTaskEmailLanguage)(tenantLanguageId ?? 0), out var code))
            {
                return CultureInfo.GetCultureInfo(code);
            }

            var fallback = installationDefault?.Trim().ToLowerInvariant();

            return cultures.Values.Contains(fallback ?? string.Empty)
                ? CultureInfo.GetCultureInfo(fallback!)
                : CultureInfo.GetCultureInfo("en");
        }
    }
}