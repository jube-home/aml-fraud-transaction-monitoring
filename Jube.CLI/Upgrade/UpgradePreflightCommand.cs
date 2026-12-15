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

namespace Jube.CLI.Upgrade
{
    using Jube.Migrations.Upgrade;
    using Npgsql;

    public static class UpgradePreflightCommand
    {
        private static string? ConnectionString(string?[] args)
        {
            var index = Array.IndexOf(args, "-cs");

            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }

        public const string Function = "-upf";

        public static bool IsUpgradePreflightFunction(string? argument)
        {
            return argument == Function;
        }

        public static async Task<int> ExecuteAsync(string?[] args, TextWriter output, CancellationToken token)
        {
            var connectionString = ConnectionString(args);

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                await output.WriteLineAsync(
                    "Upgrade preflight: No database connection string passed in arguments (-cs).");

                return 2;
            }

            try
            {
                var report = await new UpgradePreflight(new UpgradePreflightProbe(connectionString)).RunAsync(token);

                foreach (var notice in report.Notices)
                {
                    await output.WriteLineAsync($"Notice: {notice}");
                }

                foreach (var refusal in report.Refusals)
                {
                    await output.WriteLineAsync($"Refused: {refusal}");
                }

                await output.WriteLineAsync(report.Refused
                    ? "The upgrade would be refused. Resolve every line marked Refused, then run the preflight again."
                    : "Nothing refuses the upgrade.");

                return report.Refused ? 1 : 0;
            }
            catch (NpgsqlException ex)
            {
                await output.WriteLineAsync($"Upgrade preflight: The database could not be read ({ex.Message}).");

                return 2;
            }
        }
    }
}