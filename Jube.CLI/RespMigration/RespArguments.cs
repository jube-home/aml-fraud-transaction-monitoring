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
    using System.Globalization;
    using Exceptions;
    using Models;

    public static class RespArguments
    {
        private static readonly HashSet<string> functions =
            ["-rsc", "-rtc", "-rbs", "-rps", "-rtt", "-rpi", "-rrf", "-rov", "-rnv", "-rmc", "-rmv"];

        public static bool IsRespFunction(string? argument)
        {
            return argument != null && functions.Contains(argument);
        }

        public static int Apply(string?[] args, int index, RespMigrationOptions options)
        {
            var function = args[index];

            switch (function)
            {
                case "-rov":
                    options.Overwrite = true;

                    return 0;
                case "-rnv":
                    options.VerifyAfterCopy = false;

                    return 0;
                case "-rmc":
                case "-rmv":
                    return 0;
                case "-rsc":
                    options.SourceConnectionString = Parameter(args, index, "source connection string");

                    return 1;
                case "-rtc":
                    options.TargetConnectionString = Parameter(args, index, "target connection string");

                    return 1;
                case "-rrf":
                    options.ReportPath = Parameter(args, index, "report file");

                    return 1;
                case "-rbs":
                    options.BatchSize = Number(args, index, "batch size");

                    return 1;
                case "-rps":
                    options.PageSize = Number(args, index, "page size");

                    return 1;
                case "-rtt":
                    options.TimeToLiveToleranceMilliseconds = Number(args, index, "time to live tolerance");

                    return 1;
                case "-rpi":
                    options.ProgressSeconds = Number(args, index, "progress interval");

                    return 1;
                default:
                    throw new RespMigrationException($"The function {function} is not a RESP migration function.");
            }
        }

        private static string Parameter(string?[] args, int index, string name)
        {
            var value = index + 1 < args.Length ? args[index + 1] : null;

            return string.IsNullOrEmpty(value)
                ? throw new RespMigrationException($"No {name} passed in arguments after {args[index]}.")
                : value;
        }

        private static int Number(string?[] args, int index, string name)
        {
            var value = Parameter(args, index, name);

            if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
            {
                throw new RespMigrationException(
                    $"The {name} after {args[index]} must be a whole number, not '{value}'.");
            }

            return number;
        }
    }
}
