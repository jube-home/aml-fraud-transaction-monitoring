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

using Npgsql;

namespace Jube.Service.Query.ArchiveKeyReindex
{
    public static class ArchiveKeyReindexErrorCodes
    {
        public const string Timeout = "57014";
        public const string Unknown = "XX000";
        public const string UniqueViolation = "23505";

        public static string Of(Exception exception)
        {
            for (var current = exception; current != null; current = current.InnerException)
            {
                switch (current)
                {
                    case PostgresException { SqlState.Length: > 0 } postgres:
                        return postgres.SqlState;
                    case TimeoutException:
                        return Timeout;
                }
            }

            return Unknown;
        }
    }
}
