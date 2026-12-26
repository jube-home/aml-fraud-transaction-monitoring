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
using System.Security.Cryptography;
using Jube.LoadTest.Models;

namespace Jube.LoadTest
{
    public sealed class PayloadFactory(
        LoadSettings settings,
        string template,
        ZipfianKeyGenerator? keyGenerator,
        Random random)
    {
        private readonly DateTime referenceDate = DateTime.Now.AddYears(-10);
        private string? previousPayload;
        private long simulatedElapsedMs;

        public (string Payload, long AccountId) Next(long txnId)
        {
            var accountId = keyGenerator?.Next() ?? GetSecureRandomInt64(1, settings.KeyPoolSize + 1);
            var ip = $"{random.Next(1, 255)}.{random.Next(0, 255)}.{random.Next(0, 255)}.{random.Next(1, 255)}";

            var deviceIdBytes = new byte[8];
            random.NextBytes(deviceIdBytes);
            var deviceId = Convert.ToHexString(deviceIdBytes);
            var randomProbability = Math.Round(random.NextDouble(), 3);

            simulatedElapsedMs += settings.TimeDriftMs;

            var replacements = new Dictionary<string, string>
            {
                ["[@AccountId@]"] = accountId.ToString(CultureInfo.InvariantCulture),
                ["[@TxnId@]"] = txnId.ToString(CultureInfo.InvariantCulture),
                ["[@TxnDateTime@]"] = referenceDate.AddMilliseconds(simulatedElapsedMs).ToString("o"),
                ["[@IP@]"] = ip,
                ["[@DeviceId@]"] = deviceId,
                ["[@RandomProbability@]"] = randomProbability.ToString("F3", CultureInfo.InvariantCulture)
            };

            var payload = replacements.Aggregate(template,
                (current, kvp) => current.Replace(kvp.Key, kvp.Value, StringComparison.Ordinal));

            if (previousPayload != null && settings.DuplicateRate > 0
                                        && random.NextDouble() < settings.DuplicateRate)
            {
                payload = previousPayload;
            }

            previousPayload = payload;

            return (payload, accountId);
        }

        private static long GetSecureRandomInt64(long fromInclusive, long toExclusive)
        {
            var range = (ulong)(toExclusive - fromInclusive);
            var buffer = new byte[8];
            RandomNumberGenerator.Fill(buffer);
            var offset = BitConverter.ToUInt64(buffer) % range;

            return fromInclusive + (long)offset;
        }
    }
}