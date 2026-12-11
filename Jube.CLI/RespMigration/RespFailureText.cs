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

namespace Jube.CLI.RespMigration
{
    using Exceptions;
    using StackExchange.Redis;

    public static class RespFailureText
    {
        public static string Describe(Exception exception)
        {
            return exception switch
            {
                RespKeyChangedException changed => changed.Message,
                RedisServerException server => "the server refused a command: " + Truncate(server.Message),
                _ => exception.GetType().Name
            };
        }

        private static string Truncate(string text)
        {
            var line = text.ReplaceLineEndings(" ");

            return line.Length <= 200 ? line : line[..200];
        }
    }
}
