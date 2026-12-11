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

namespace Jube.Migrations.Branches.VueVapor.Helpers
{
    using System;
    using System.Linq;
    using System.Threading.Tasks;
    using Exceptions;
    using StackExchange.Redis;

    public static class RespHashFieldMover
    {
        public const int PageSize = 10000;
        public const int EmptyScansAllowed = 10;

        public static long Move(IDatabase database, RedisKey key, Action<long> moved = null)
        {
            var total = 0L;
            var emptyScans = 0;

            while (true)
            {
                var page = database.HashScan(key, pageSize: PageSize)
                    .Take(PageSize)
                    .DistinctBy(entry => entry.Name.ToString())
                    .ToArray();

                if (page.Length == 0)
                {
                    var remaining = database.HashLength(key);

                    if (remaining == 0)
                    {
                        return total;
                    }

                    if (++emptyScans >= EmptyScansAllowed)
                    {
                        throw new RespHashFieldMoveException(
                            $"The hash {key} holds {remaining} fields but {emptyScans} scans of it in a row returned none, so the move stopped.");
                    }

                    continue;
                }

                emptyScans = 0;

                var writes = page
                    .Select(entry => database.StringSetAsync($"{key}:{entry.Name}", entry.Value))
                    .ToArray();

#pragma warning disable VSTHRD002
                var written = Task.WhenAll(writes).GetAwaiter().GetResult();
#pragma warning restore VSTHRD002

                if (written.Any(confirmed => !confirmed))
                {
                    throw new RespHashFieldMoveException(
                        $"A string for a field of the hash {key} was not confirmed as written, so nothing of that page was deleted.");
                }

                var removed = database.HashDelete(key, [.. page.Select(entry => entry.Name)]);

                if (removed == 0)
                {
                    throw new RespHashFieldMoveException(
                        $"The fields written from the hash {key} could not be deleted from it, so the move stopped.");
                }

                total += removed;
                moved?.Invoke(total);
            }
        }
    }
}
