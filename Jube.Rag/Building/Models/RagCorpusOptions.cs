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

using Jube.Rag.Chunking.Models;

namespace Jube.Rag.Building.Models
{
    public sealed class RagCorpusOptions
    {
        public required string CorpusDirectory { get; init; }

        public ChunkingOptions Chunking { get; init; } = new();

        public bool Check { get; init; }

        public int Dimensions { get; init; } = 1024;

        public TimeSpan LockTimeout { get; init; } = TimeSpan.FromMinutes(15);

        public Action<string>? Log { get; init; }

        public int MaxParallelism { get; init; } = Math.Max(1, Environment.ProcessorCount);
    }
}
