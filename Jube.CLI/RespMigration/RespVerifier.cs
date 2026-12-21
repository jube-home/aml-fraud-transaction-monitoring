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
    using Models;
    using StackExchange.Redis;

    public sealed class RespVerifier(
        RespStore source,
        RespStore target,
        RespMigrationOptions options,
        RespVerifyResult result)
    {
        private readonly RespKeyDigester digester = new(options);

        public async Task RunAsync(TextWriter output, CancellationToken token)
        {
            var progress = new RespProgressReporter(output, options.ProgressSeconds, "Verified");
            var batch = new List<RedisKey>(options.BatchSize);
            long processed = 0;

            await foreach (var key in source.KeysAsync(options.BatchSize).WithCancellation(token)
                               .ConfigureAwait(false))
            {
                batch.Add(key);

                if (batch.Count < options.BatchSize)
                {
                    continue;
                }

                await Task.WhenAll(batch.Select(s => VerifyKeyAsync(s, token))).ConfigureAwait(false);
                processed += batch.Count;
                batch.Clear();

                await progress.TickAsync(processed, Describe()).ConfigureAwait(false);
            }

            if (batch.Count > 0)
            {
                await Task.WhenAll(batch.Select(s => VerifyKeyAsync(s, token))).ConfigureAwait(false);
                batch.Clear();
            }

            await output.WriteLineAsync("RESP verify: every source key read, now looking for keys only on the target.")
                .ConfigureAwait(false);

            var reverse = new RespProgressReporter(output, options.ProgressSeconds, "Checked target");
            long reverseProcessed = 0;

            await foreach (var key in target.KeysAsync(options.BatchSize).WithCancellation(token)
                               .ConfigureAwait(false))
            {
                batch.Add(key);

                if (batch.Count < options.BatchSize)
                {
                    continue;
                }

                await Task.WhenAll(batch.Select(s => ReverseKeyAsync(s, token))).ConfigureAwait(false);
                reverseProcessed += batch.Count;
                batch.Clear();

                await reverse.TickAsync(reverseProcessed, Describe()).ConfigureAwait(false);
            }

            if (batch.Count > 0)
            {
                await Task.WhenAll(batch.Select(s => ReverseKeyAsync(s, token))).ConfigureAwait(false);
            }
        }

        private string Describe()
        {
            return string.Create(CultureInfo.InvariantCulture,
                $"{result.Matched:N0} matched, {result.Expired:N0} expired, {result.MismatchTotal:N0} mismatches");
        }

        private async Task VerifyKeyAsync(RedisKey key, CancellationToken token)
        {
            var name = RespKeyNames.Render(key);

            try
            {
                await VerifyCoreAsync(key, name, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                result.Add(RespMismatchKind.Error, name, RespFailureText.Describe(ex));
            }
        }

        private async Task VerifyCoreAsync(RedisKey key, string name, CancellationToken token)
        {
            var sourceType = await source.Database.KeyTypeAsync(key).ConfigureAwait(false);

            if (sourceType == RedisType.None)
            {
                result.CountExpired();

                return;
            }

            if (!RespKeyDigester.IsSupported(sourceType))
            {
                result.SourceTypes.Add(sourceType.ToString());
                result.Add(RespMismatchKind.Unsupported, name, $"type {sourceType} is not supported by the migration");

                return;
            }

            var sourceDigestTask = digester.DigestAsync(source.Database, key, sourceType, token);
            var sourceTtlTask = source.PttlAsync(key);
            var targetTypeTask = target.Database.KeyTypeAsync(key);
            var targetTtlTask = target.PttlAsync(key);

            await Task.WhenAll(sourceDigestTask, sourceTtlTask, targetTypeTask, targetTtlTask).ConfigureAwait(false);

            var sourceDigest = await sourceDigestTask.ConfigureAwait(false);
            var sourceTtl = await sourceTtlTask.ConfigureAwait(false);
            var targetType = await targetTypeTask.ConfigureAwait(false);
            var targetTtl = await targetTtlTask.ConfigureAwait(false);

            if (sourceDigest == null || sourceTtl == -2)
            {
                result.CountExpired();

                return;
            }

            if (targetType == RedisType.None)
            {
                var again = await source.PttlAsync(key).ConfigureAwait(false);

                if (again == -2 || (again >= 0 && again <= options.TimeToLiveToleranceMilliseconds))
                {
                    result.CountExpired();

                    return;
                }

                result.SourceTypes.Add(sourceType.ToString());
                result.SourceDigest.Add(RespKeyDigester.KeyDigest(key, sourceType, sourceDigest));
                result.Add(RespMismatchKind.Missing, name, $"absent from the target; the source holds a {sourceType}");

                return;
            }

            if (targetType != sourceType)
            {
                result.SourceTypes.Add(sourceType.ToString());
                result.TargetTypes.Add(targetType.ToString());
                result.SourceDigest.Add(RespKeyDigester.KeyDigest(key, sourceType, sourceDigest));
                result.Add(RespMismatchKind.Type, name,
                    $"the source is a {sourceType} and the target is a {targetType}");

                return;
            }

            var targetDigest = await digester.DigestAsync(target.Database, key, targetType, token)
                .ConfigureAwait(false);

            if (targetDigest == null || targetTtl == -2)
            {
                result.CountExpired();

                return;
            }

            result.SourceTypes.Add(sourceType.ToString());
            result.TargetTypes.Add(targetType.ToString());
            result.SourceDigest.Add(RespKeyDigester.KeyDigest(key, sourceType, sourceDigest));
            result.TargetDigest.Add(RespKeyDigester.KeyDigest(key, targetType, targetDigest));

            var clean = true;

            if (!sourceDigest.AsSpan().SequenceEqual(targetDigest))
            {
                clean = false;

                result.Add(RespMismatchKind.Content, name,
                    $"{sourceType} content differs, source digest {Short(sourceDigest)} and target digest {Short(targetDigest)}");
            }

            var timeToLive = TimeToLiveMismatch(sourceTtl, targetTtl);

            if (timeToLive != null)
            {
                clean = false;
                result.Add(RespMismatchKind.TimeToLive, name, timeToLive);
            }

            if (clean)
            {
                result.CountMatched();
            }
        }

        private string? TimeToLiveMismatch(long sourceTtl, long targetTtl)
        {
            switch (sourceTtl)
            {
                case -1 when targetTtl == -1:
                    return null;
                case -1:
                    return $"the source is persistent but the target expires in {targetTtl} ms";
            }

            if (targetTtl == -1)
            {
                return $"the source expires in {sourceTtl} ms but the target has no expiry";
            }

            return Math.Abs(sourceTtl - targetTtl) > options.TimeToLiveToleranceMilliseconds
                ? $"the source expires in {sourceTtl} ms and the target in {targetTtl} ms, which differ by more than the tolerance of {options.TimeToLiveToleranceMilliseconds} ms"
                : null;
        }

        private async Task ReverseKeyAsync(RedisKey key, CancellationToken token)
        {
            var name = RespKeyNames.Render(key);

            try
            {
                if (await source.Database.KeyExistsAsync(key).ConfigureAwait(false))
                {
                    return;
                }

                var type = await target.Database.KeyTypeAsync(key).ConfigureAwait(false);
                var timeToLive = await target.PttlAsync(key).ConfigureAwait(false);

                if (type == RedisType.None || timeToLive == -2
                                           || (timeToLive >= 0 &&
                                               timeToLive <= options.TimeToLiveToleranceMilliseconds))
                {
                    result.CountExpired();

                    return;
                }

                if (!RespKeyDigester.IsSupported(type))
                {
                    result.TargetTypes.Add(type.ToString());
                    result.Add(RespMismatchKind.Extra, name, $"present on the target only, type {type}");

                    return;
                }

                var digest = await digester.DigestAsync(target.Database, key, type, token).ConfigureAwait(false);

                if (digest == null)
                {
                    result.CountExpired();

                    return;
                }

                result.TargetTypes.Add(type.ToString());
                result.TargetDigest.Add(RespKeyDigester.KeyDigest(key, type, digest));
                result.Add(RespMismatchKind.Extra, name, $"present on the target only, type {type}");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                result.Add(RespMismatchKind.Error, name, RespFailureText.Describe(ex));
            }
        }

        private static string Short(byte[] digest)
        {
            return Convert.ToHexString(digest, 0, 6).ToLowerInvariant();
        }
    }
}