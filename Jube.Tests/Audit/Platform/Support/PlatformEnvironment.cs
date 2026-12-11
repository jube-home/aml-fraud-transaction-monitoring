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

using System.Collections.Generic;
using Jube.Test.Infrastructure;

namespace Jube.Test.Audit.Platform.Support
{
    public static class PlatformEnvironment
    {
        public const string JwtKey = "ZzTestKey-0123456789-0123456789-01";
        public const string Issuer = "ZzTestIssuer";
        public const string Audience = "ZzTestAudience";
        public const string ApiHmacKey = "ZzTestHmacSecret0123456789";

        public static Jube.DynamicEnvironment.DynamicEnvironment Create(string? connectionString = null,
            IReadOnlyDictionary<string, string>? extra = null)
        {
            var settings = new Dictionary<string, string>
            {
                ["JWTKey"] = JwtKey,
                ["JWTValidIssuer"] = Issuer,
                ["JWTValidAudience"] = Audience,
                ["ApiHmacKey"] = ApiHmacKey,
                ["ApiKeyUserStateCacheSeconds"] = "0"
            };

            if (connectionString != null)
            {
                settings["ConnectionString"] = connectionString;
            }

            if (extra == null)
            {
                return TestDynamicEnvironment.Create(settings);
            }

            foreach (var (key, value) in extra)
            {
                settings[key] = value;
            }

            return TestDynamicEnvironment.Create(settings);
        }
    }
}
