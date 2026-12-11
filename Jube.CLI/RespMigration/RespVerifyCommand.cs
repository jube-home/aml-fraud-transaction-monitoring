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

    public static class RespVerifyCommand
    {
        public static async Task<int> ExecuteAsync(RespMigrationOptions options, TextWriter output,
            CancellationToken token = default)
        {
            try
            {
                options.Validate();

                await using var source = await RespStore.ConnectAsync("source", options.SourceConnectionString!)
                    .ConfigureAwait(false);
                await using var target = await RespStore.ConnectAsync("target", options.TargetConnectionString!)
                    .ConfigureAwait(false);

                await RespStoreGuard.RefuseSameDatabaseAsync(source, target).ConfigureAwait(false);

                return await ExecuteAsync(source, target, options, output, token).ConfigureAwait(false);
            }
            catch (RespMigrationException ex)
            {
                await output.WriteLineAsync("RESP verify: " + ex.Message).ConfigureAwait(false);

                return 1;
            }
        }

        public static async Task<int> ExecuteAsync(RespStore source, RespStore target, RespMigrationOptions options,
            TextWriter output, CancellationToken token = default)
        {
            try
            {
                options.Validate();

                StreamWriter? report = null;

                if (!string.IsNullOrWhiteSpace(options.ReportPath))
                {
                    try
                    {
                        report = new StreamWriter(options.ReportPath, false);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                                   or ArgumentException or NotSupportedException)
                    {
                        throw new RespMigrationException(
                            $"The report file could not be opened for writing ({ex.GetType().Name}).");
                    }
                }

                await using var reportLifetime = report;

                await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture,
                        $"RESP verify: source {source.Endpoint} database {source.DatabaseNumber}, target {target.Endpoint} database {target.DatabaseNumber}. Both sides are only read."))
                    .ConfigureAwait(false);

                var result = new RespVerifyResult(options.MaxScreenMismatches, report);
                var verifier = new RespVerifier(source, target, options, result);
                var started = DateTime.UtcNow;

                await verifier.RunAsync(output, token).ConfigureAwait(false);

                var lines = Summary(result, options, DateTime.UtcNow - started);

                foreach (var line in lines)
                {
                    await output.WriteLineAsync(line).ConfigureAwait(false);
                }

                if (report == null)
                {
                    return result.Passed ? 0 : 1;
                }

                await report.WriteLineAsync("# summary").ConfigureAwait(false);

                foreach (var line in lines)
                {
                    await report.WriteLineAsync("# " + line).ConfigureAwait(false);
                }

                return result.Passed ? 0 : 1;
            }
            catch (RespMigrationException ex)
            {
                await output.WriteLineAsync("RESP verify: " + ex.Message).ConfigureAwait(false);

                return 1;
            }
        }

        private static List<string> Summary(RespVerifyResult result, RespMigrationOptions options, TimeSpan elapsed)
        {
            var lines = new List<string>
            {
                "RESP verify summary",
                string.Create(CultureInfo.InvariantCulture,
                    $"  Source keys: {result.SourceTypes.Total:N0} ({result.SourceTypes.Describe()})"),
                string.Create(CultureInfo.InvariantCulture,
                    $"  Target keys: {result.TargetTypes.Total:N0} ({result.TargetTypes.Describe()})"),
                string.Create(CultureInfo.InvariantCulture, $"  Matched exactly: {result.Matched:N0}"),
                string.Create(CultureInfo.InvariantCulture,
                    $"  Expired on either side while the check ran, which is not a failure and is left out of both digests: {result.Expired:N0}"),
                string.Create(CultureInfo.InvariantCulture,
                    $"  Missing from the target: {result.Of(RespMismatchKind.Missing):N0}"),
                string.Create(CultureInfo.InvariantCulture,
                    $"  Only on the target: {result.Of(RespMismatchKind.Extra):N0}"),
                string.Create(CultureInfo.InvariantCulture,
                    $"  Different type: {result.Of(RespMismatchKind.Type):N0}"),
                string.Create(CultureInfo.InvariantCulture,
                    $"  Different content: {result.Of(RespMismatchKind.Content):N0}"),
                string.Create(CultureInfo.InvariantCulture,
                    $"  Different time to live (tolerance {options.TimeToLiveToleranceMilliseconds} ms): {result.Of(RespMismatchKind.TimeToLive):N0}"),
                string.Create(CultureInfo.InvariantCulture,
                    $"  Unsupported type: {result.Of(RespMismatchKind.Unsupported):N0}"),
                string.Create(CultureInfo.InvariantCulture,
                    $"  Could not be compared: {result.Of(RespMismatchKind.Error):N0}"),
                "  Source keyspace digest: " + result.SourceDigest.FinishHex((byte)'K'),
                "  Target keyspace digest: " + result.TargetDigest.FinishHex((byte)'K'),
                string.Create(CultureInfo.InvariantCulture, $"  Elapsed: {elapsed.TotalSeconds:N1} seconds")
            };

            var listed = result.Listed;

            if (listed.Count > 0)
            {
                lines.Add(string.Create(CultureInfo.InvariantCulture,
                    $"  Mismatches, first {listed.Count:N0} of {result.MismatchTotal:N0}{(string.IsNullOrWhiteSpace(options.ReportPath) ? ", and a report file can hold the whole list (-rrf)" : ", and the report file holds the whole list")}:"));

                lines.AddRange(listed.Select(s => $"    {s.Kind}: {s.Key}: {s.Detail}"));
            }

            lines.Add(result.Passed ? "RESP VERIFY PASS" : "RESP VERIFY FAIL");

            return lines;
        }
    }
}
