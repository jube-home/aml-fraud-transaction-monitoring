/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Service.Process.Models
{
    public sealed class ProcessWorkerOptions
    {
        public string WorkerId { get; init; } = $"jube-{Environment.MachineName}-{Guid.NewGuid().ToString("N")[..12]}";
        public int BatchSize { get; init; } = 10;
        public TimeSpan LockDuration { get; init; } = TimeSpan.FromMinutes(2);
        public TimeSpan LongPoll { get; init; } = TimeSpan.FromSeconds(10);
        public int MaxConcurrency { get; init; } = 8;
        public int MaxConcurrencyPerTenant { get; init; } = 4;
        public int DefaultRetries { get; init; } = 3;
        public TimeSpan RetryBackOff { get; init; } = TimeSpan.FromSeconds(10);
    }
}
