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

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Svirfd.Feed
{
    /// <summary>Reads server-sent events from a stream: event name and data per message, comments (keep-alives) reported as ticks.</summary>
    public static class SseReader
    {
        /// <summary>Calls onEvent for each message until the stream ends or the handler returns false.</summary>
        public static async Task ReadAsync(Stream stream, Func<string, string, Task<bool>> onEvent, Action? onKeepAlive,
            CancellationToken ct)
        {
            using var reader = new StreamReader(stream);
            string? name = null;
            var data = new System.Text.StringBuilder();
            while (await reader.ReadLineAsync(ct) is { } line)
            {
                if (line.Length == 0)
                {
                    if (name is not null)
                    {
                        var go = await onEvent(name, data.ToString());
                        name = null;
                        data.Clear();
                        if (!go)
                        {
                            return;
                        }
                    }

                    continue;
                }

                if (line.StartsWith(':'))
                {
                    onKeepAlive?.Invoke();
                }
                else if (line.StartsWith("event: ", StringComparison.Ordinal))
                {
                    name = line["event: ".Length..];
                }
                else if (line.StartsWith("data: ", StringComparison.Ordinal))
                {
                    data.Append(line["data: ".Length..]);
                }
            }
        }
    }
}