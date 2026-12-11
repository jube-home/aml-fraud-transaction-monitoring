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

namespace Jube.Rag.Embedding
{
    internal static class RagEmbeddingBatchPlanner
    {
        public static List<List<int>> Plan(IReadOnlyList<int> lengths, int maxItems, int maxChars)
        {
            var batches = new List<List<int>>();
            var current = new List<int>();
            var chars = 0;

            for (var index = 0; index < lengths.Count; index++)
            {
                var length = lengths[index];

                if (current.Count > 0 && (current.Count >= maxItems || chars + length > maxChars))
                {
                    batches.Add(current);
                    current = [];
                    chars = 0;
                }

                current.Add(index);
                chars += length;
            }

            if (current.Count > 0)
            {
                batches.Add(current);
            }

            return batches;
        }
    }
}
