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

namespace Jube.Service.Repository.Preservation
{
    using System.Collections.Concurrent;
    using log4net;

    public sealed record PreservationLimits(
        long MaximumPackageBytes,
        long MaximumDecompressedBytes,
        int MaximumSnapshotsPerTenant,
        int MaximumSnapshotAgeDays,
        string? LegacyPackageSalt = null,
        bool LegacyFixedInitialisationVectorEnabled = true,
        long MaximumExportBytes = 1_073_741_824,
        long MaximumSynchronousBytes = 104_857_600,
        long MaximumSnapshotBytes = 104_857_600,
        int UploadChunkBytes = 8_388_608,
        int MaximumPackagesHeld = 3,
        int MaximumOperationsQueued = 4,
        int PackageRetentionMinutes = 1440,
        int SummaryBudgetSeconds = 10)
    {
        public const long LargestByteLimit = 2_000_000_000;
        public const int SmallestUploadChunkBytes = 1_048_576;
        public const int LargestUploadChunkBytes = 33_554_432;

        private static readonly ConcurrentDictionary<string, bool> clampsReported = new(StringComparer.Ordinal);

        public static PreservationLimits Default { get; } = new(1_073_741_824, 1_073_741_824, 200, 365);

        public TimeSpan PackageRetention => TimeSpan.FromMinutes(PackageRetentionMinutes);

        public TimeSpan SummaryBudget => TimeSpan.FromSeconds(SummaryBudgetSeconds);

        public long SynchronousImportBytes => Math.Min(MaximumPackageBytes, MaximumSynchronousBytes);

        public static PreservationLimits FromEnvironment(DynamicEnvironment.DynamicEnvironment environment)
        {
            return FromSettings(environment.AppSettings);
        }

        internal static PreservationLimits FromSettings(Func<string, string?> setting)
        {
            return new PreservationLimits(
                ReadBytes(setting, "PreservationImportMaxBytes", Default.MaximumPackageBytes, false),
                ReadBytes(setting, "PreservationImportMaxDecompressedBytes", Default.MaximumDecompressedBytes, false),
                ReadCount(setting, "PreservationSnapshotMaxPerTenant", Default.MaximumSnapshotsPerTenant, true),
                ReadCount(setting, "PreservationSnapshotMaxAgeDays", Default.MaximumSnapshotAgeDays, true),
                setting("PreservationSalt"),
                !"False".Equals(setting("JempFileLegacyEncryptionFallback"), StringComparison.OrdinalIgnoreCase),
                ReadBytes(setting, "PreservationExportMaxBytes", Default.MaximumExportBytes, true),
                ReadBytes(setting, "PreservationSynchronousMaxBytes", Default.MaximumSynchronousBytes, false),
                ReadBytes(setting, "PreservationSnapshotMaxBytes", Default.MaximumSnapshotBytes, true),
                (int)Math.Clamp(Read(setting, "PreservationUploadChunkBytes", Default.UploadChunkBytes, false),
                    SmallestUploadChunkBytes, LargestUploadChunkBytes),
                ReadCount(setting, "PreservationPackageMaxHeldPerTenant", Default.MaximumPackagesHeld, false),
                ReadCount(setting, "PreservationOperationMaxQueuedPerTenant", Default.MaximumOperationsQueued, false),
                ReadCount(setting, "PreservationPackageRetentionMinutes", Default.PackageRetentionMinutes, false),
                ReadCount(setting, "PreservationSummaryBudgetSeconds", Default.SummaryBudgetSeconds, false));
        }

        private static long ReadBytes(Func<string, string?> setting, string key, long fallback, bool zeroDisables)
        {
            var value = Read(setting, key, fallback, zeroDisables);

            if (value <= LargestByteLimit)
            {
                return value;
            }

            var log = LogManager.GetLogger(typeof(PreservationLimits));

            if (clampsReported.TryAdd(key, true) && log.IsWarnEnabled)
            {
                log.Warn($"{key} is {value}, larger than one array can hold; {LargestByteLimit} is used instead.");
            }

            return LargestByteLimit;
        }

        private static int ReadCount(Func<string, string?> setting, string key, int fallback, bool zeroDisables)
        {
            return (int)Math.Min(Read(setting, key, fallback, zeroDisables), int.MaxValue);
        }

        private static long Read(Func<string, string?> setting, string key, long fallback, bool zeroDisables)
        {
            return long.TryParse(setting(key), out var value) && (value > 0 || zeroDisables && value == 0)
                ? value
                : fallback;
        }
    }
}