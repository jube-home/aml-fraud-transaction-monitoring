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
using System.Text;

namespace Jube.Test.Audit.Platform.Support
{
    public static class UnsignedJwt
    {
        public static string Create(string userName, string issuer, string audience, DateTime expires)
        {
            var header = Base64Url("{\"alg\":\"none\",\"typ\":\"JWT\"}");

            var payload = Base64Url(
                $"{{\"http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name\":\"{userName}\"," +
                $"\"iss\":\"{issuer}\",\"aud\":\"{audience}\",\"exp\":{new DateTimeOffset(expires).ToUnixTimeSeconds()}}}");

            return $"{header}.{payload}.";
        }

        private static string Base64Url(string text)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(text)).TrimEnd('=').Replace('+', '-')
                .Replace('/', '_');
        }
    }
}
