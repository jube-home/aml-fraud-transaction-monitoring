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


using System.Security.Claims;

namespace Jube.App.Code
{
    public static class OAuthUserNameResolver
    {
        private static readonly string[] claimTypes =
        [
            "preferred_username",
            ClaimTypes.Upn,
            "upn",
            ClaimTypes.Email,
            "email",
            ClaimTypes.NameIdentifier,
            "sub"
        ];

        public static string Resolve(ClaimsPrincipal principal)
        {
            if (principal == null)
            {
                return null;
            }

            foreach (var claimType in claimTypes)
            {
                var value = principal.FindFirstValue(claimType);

                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }

            return null;
        }
    }
}
