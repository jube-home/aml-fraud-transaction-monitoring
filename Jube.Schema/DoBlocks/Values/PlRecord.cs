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

namespace Jube.Schema.DoBlocks.Values
{
    internal sealed class PlRecord(IReadOnlyList<string> columns, IReadOnlyList<object?> values)
    {
        public bool TryGet(string column, out object? value)
        {
            for (var i = 0; i < columns.Count; i++)
            {
                if (columns[i] != column)
                {
                    continue;
                }

                value = values[i];

                return true;
            }

            value = null;

            return false;
        }

        public object? First()
        {
            return values.Count == 0 ? null : values[0];
        }
    }
}
