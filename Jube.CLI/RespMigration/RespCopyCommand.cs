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
    using StackExchange.Redis;

    public static class RespCopyCommand
    {
        private const int MaxFailures = 100;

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
                await output.WriteLineAsync("RESP copy: " + ex.Message).ConfigureAwait(false);

                return 1;
            }
        }

        public static async Task<int> ExecuteAsync(RespStore source, RespStore target, RespMigrationOptions options,
            TextWriter output, CancellationToken token = default)
        {
            try
            {
                options.Validate();

                var targetKeys = await target.KeyCountAsync().ConfigureAwait(false);

                if (targetKeys > 0 && !options.Overwrite)
                {
                    await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture,
                            $"RESP copy: the target database {target.DatabaseNumber} already holds {targetKeys:N0} keys, so nothing was copied. Copy to an empty database, or pass -rov to replace keys that exist on both sides whole. Nothing is ever flushed."))
                        .ConfigureAwait(false);

                    return 1;
                }

                var sourceKeys = await source.KeyCountAsync().ConfigureAwait(false);

                await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture,
                        $"RESP copy: source {source.Endpoint} database {source.DatabaseNumber} holds {sourceKeys:N0} keys; target {target.Endpoint} database {target.DatabaseNumber} holds {targetKeys:N0}. Batch {options.BatchSize}, page {options.PageSize}, overwrite {(options.Overwrite ? "on" : "off")}."))
                    .ConfigureAwait(false);

                var result = new RespCopyResult();
                var mover = new RespKeyMover(source, target, options, result);
                var progress = new RespProgressReporter(output, options.ProgressSeconds, "Copied");

                var aborted = await CopyAllAsync(source, options, mover, result, progress, token)
                    .ConfigureAwait(false);

                await WriteSummaryAsync(output, result, progress, aborted).ConfigureAwait(false);

                var exit = result.Succeeded && !aborted ? 0 : 1;

                if (options.VerifyAfterCopy)
                {
                    await output.WriteLineAsync("RESP copy: verifying the copy.").ConfigureAwait(false);

                    var verified = await RespVerifyCommand.ExecuteAsync(source, target, options, output, token)
                        .ConfigureAwait(false);

                    exit = exit == 0 ? verified : 1;
                }
                else
                {
                    await output.WriteLineAsync(
                            "RESP copy: verification was switched off. Run the verify function before the cut over.")
                        .ConfigureAwait(false);
                }

                await output.WriteLineAsync(exit == 0 ? "RESP COPY OK" : "RESP COPY FAILED").ConfigureAwait(false);

                return exit;
            }
            catch (RespMigrationException ex)
            {
                await output.WriteLineAsync("RESP copy: " + ex.Message).ConfigureAwait(false);

                return 1;
            }
        }

        private static async Task<bool> CopyAllAsync(RespStore source, RespMigrationOptions options,
            RespKeyMover mover, RespCopyResult result, RespProgressReporter progress, CancellationToken token)
        {
            var batch = new List<RedisKey>(options.BatchSize);

            await foreach (var key in source.KeysAsync(options.BatchSize).WithCancellation(token)
                               .ConfigureAwait(false))
            {
                batch.Add(key);

                if (batch.Count < options.BatchSize)
                {
                    continue;
                }

                await CopyBatchAsync(batch, mover, result, token).ConfigureAwait(false);
                batch.Clear();

                await progress.TickAsync(result.Scanned, Describe(result)).ConfigureAwait(false);

                if (result.Failed >= MaxFailures)
                {
                    return true;
                }
            }

            if (batch.Count > 0)
            {
                await CopyBatchAsync(batch, mover, result, token).ConfigureAwait(false);
            }

            return result.Failed >= MaxFailures;
        }

        private static Task CopyBatchAsync(List<RedisKey> batch, RespKeyMover mover, RespCopyResult result,
            CancellationToken token)
        {
            return Task.WhenAll(batch.Select(async key =>
            {
                result.CountScanned();

                try
                {
                    await mover.CopyAsync(key, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    result.AddFailure(RespKeyNames.Render(key), RespFailureText.Describe(ex));
                }
            }).ToList());
        }

        private static string Describe(RespCopyResult result)
        {
            return string.Create(CultureInfo.InvariantCulture,
                $"{result.Copied.Total:N0} copied, {result.Expired:N0} expired, {result.Failed:N0} failed, {result.UnsupportedCount:N0} unsupported");
        }

        private static async Task WriteSummaryAsync(TextWriter output, RespCopyResult result,
            RespProgressReporter progress, bool aborted)
        {
            await output.WriteLineAsync("RESP copy summary").ConfigureAwait(false);
            await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture,
                    $"  Keys read from the source: {result.Scanned:N0} in {progress.Elapsed.TotalSeconds:N1} seconds"))
                .ConfigureAwait(false);
            await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture,
                $"  Copied: {result.Copied.Total:N0} ({result.Copied.Describe()})")).ConfigureAwait(false);
            await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture,
                $"  Of which with a time to live: {result.WithTimeToLive:N0}")).ConfigureAwait(false);
            await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture,
                    $"  Expired before they could be copied, so correctly not created: {result.Expired:N0}"))
                .ConfigureAwait(false);

            if (result.AlreadyPresent > 0)
            {
                await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture,
                        $"  Already on the target and left alone: {result.AlreadyPresent:N0} (the scan returned the key twice, or it was written during the copy; verify compares its content)"))
                    .ConfigureAwait(false);
            }

            foreach (var unsupported in result.Unsupported)
            {
                await output.WriteLineAsync("  UNSUPPORTED key not copied: " + unsupported).ConfigureAwait(false);
            }

            if (result.UnsupportedCount > result.Unsupported.Count)
            {
                await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture,
                        $"  ... and {result.UnsupportedCount - result.Unsupported.Count:N0} more unsupported keys"))
                    .ConfigureAwait(false);
            }

            foreach (var failure in result.Failures.Take(25))
            {
                await output.WriteLineAsync("  FAILED key: " + failure).ConfigureAwait(false);
            }

            if (result.Failed > 25)
            {
                await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture,
                    $"  ... {result.Failed:N0} keys failed in all")).ConfigureAwait(false);
            }

            if (aborted)
            {
                await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture,
                    $"  The copy stopped early after {MaxFailures} failures.")).ConfigureAwait(false);
            }
        }
    }
}