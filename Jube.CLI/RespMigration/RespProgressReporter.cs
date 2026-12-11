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
    using System.Diagnostics;
    using System.Globalization;

    public sealed class RespProgressReporter(TextWriter output, int intervalSeconds, string verb)
    {
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private TimeSpan lastReport = TimeSpan.Zero;

        public TimeSpan Elapsed => clock.Elapsed;

        public async Task TickAsync(long processed, string detail)
        {
            if (clock.Elapsed - lastReport < TimeSpan.FromSeconds(intervalSeconds))
            {
                return;
            }

            lastReport = clock.Elapsed;

            await output.WriteLineAsync(Line(processed, detail)).ConfigureAwait(false);
        }

        public string Line(long processed, string detail)
        {
            var seconds = Math.Max(clock.Elapsed.TotalSeconds, 0.001);
            var rate = processed / seconds;

            return string.Create(CultureInfo.InvariantCulture,
                $"{verb} {processed:N0} keys so far, {rate:N0} keys per second, {detail}");
        }
    }
}
