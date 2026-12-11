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

using System.Diagnostics.Metrics;
using Jube.UploadScan.Models;

namespace Jube.UploadScan
{
    public static class UploadScanDiagnostics
    {
        public const string Name = "Jube.UploadScan";

        private static readonly Meter meter = new(Name);

        private static readonly Counter<long> count = meter.CreateCounter<long>("upload_scan.count");

        private static readonly Histogram<double> duration =
            meter.CreateHistogram<double>("upload_scan.duration", "ms");

        public static void Record(UploadScanSource source, UploadScanOutcome outcome, UploadScanProvider provider,
            double milliseconds)
        {
            var sourceTag = new KeyValuePair<string, object?>("source", source.ToString());
            var outcomeTag = new KeyValuePair<string, object?>("outcome", outcome.ToString());
            var providerTag = new KeyValuePair<string, object?>("provider", provider.ToString());

            count.Add(1, sourceTag, outcomeTag, providerTag);
            duration.Record(milliseconds, sourceTag, outcomeTag, providerTag);
        }
    }
}
