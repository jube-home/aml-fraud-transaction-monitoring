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

using Jube.Rag.Building.Models;

namespace Jube.Rag.Building
{
    internal sealed class RagCorpusSourcePlan(
        string sourcePath,
        string file,
        string sourceHash,
        byte[]? existing,
        List<RagPayloadRow> rows,
        Dictionary<string, byte[]> leftovers,
        int reused)
    {
        public string SourcePath { get; } = sourcePath;

        public string File { get; } = file;

        public string SourceHash { get; } = sourceHash;

        public byte[]? Existing { get; } = existing;

        public List<RagPayloadRow> Rows { get; } = rows;

        public Dictionary<string, byte[]> Leftovers { get; } = leftovers;

        public int Reused { get; } = reused;

        public int Carried { get; set; }

        public byte[] Expected { get; set; } = [];

        public bool Changed => Existing is null || !Existing.AsSpan().SequenceEqual(Expected);
    }
}
