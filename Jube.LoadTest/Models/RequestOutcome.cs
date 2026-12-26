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

namespace Jube.LoadTest.Models
{
    public readonly record struct RequestOutcome(string Label, int StatusCode)
    {
        public static readonly RequestOutcome Ok = new("ok", 200);
        public static readonly RequestOutcome Duplicate = new("duplicate", 409);
        public static readonly RequestOutcome Timeout = new("timeout", 0);
        public static readonly RequestOutcome Refused = new("refused", 0);
        public static readonly RequestOutcome Reset = new("reset", 0);
        public static readonly RequestOutcome Other = new("other", 0);

        public bool IsSuccess => Label is "ok" or "duplicate";

        public static RequestOutcome Http(int statusCode)
        {
            return new RequestOutcome("http_" + statusCode.ToString(CultureInfo.InvariantCulture), statusCode);
        }
    }
}