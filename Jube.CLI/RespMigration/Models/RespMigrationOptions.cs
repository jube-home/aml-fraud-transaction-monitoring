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

namespace Jube.CLI.RespMigration.Models
{
    using Exceptions;

    public sealed class RespMigrationOptions
    {
        public string? SourceConnectionString { get; set; }

        public string? TargetConnectionString { get; set; }

        public int BatchSize { get; set; } = 250;

        public int PageSize { get; set; } = 10000;

        public int StringPageBytes { get; set; } = 4 * 1024 * 1024;

        public bool Overwrite { get; set; }

        public bool VerifyAfterCopy { get; set; } = true;

        public int ProgressSeconds { get; set; } = 5;

        public int TimeToLiveToleranceMilliseconds { get; set; } = 3000;

        public int MaxScreenMismatches { get; set; } = 25;

        public string? ReportPath { get; set; }

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(SourceConnectionString))
            {
                throw new RespMigrationException("No source RESP connection string was passed in arguments (-rsc).");
            }

            if (string.IsNullOrWhiteSpace(TargetConnectionString))
            {
                throw new RespMigrationException("No target RESP connection string was passed in arguments (-rtc).");
            }

            if (BatchSize < 1)
            {
                throw new RespMigrationException("The batch size must be at least 1.");
            }

            if (PageSize < 1)
            {
                throw new RespMigrationException("The page size must be at least 1.");
            }

            if (StringPageBytes < 1)
            {
                throw new RespMigrationException("The string page size must be at least 1 byte.");
            }

            if (ProgressSeconds < 1)
            {
                throw new RespMigrationException("The progress interval must be at least 1 second.");
            }

            if (TimeToLiveToleranceMilliseconds < 0)
            {
                throw new RespMigrationException("The time to live tolerance cannot be negative.");
            }

            if (MaxScreenMismatches < 0)
            {
                throw new RespMigrationException("The number of mismatches shown cannot be negative.");
            }
        }
    }
}
