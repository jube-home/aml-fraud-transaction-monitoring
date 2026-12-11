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

namespace Jube.Rag.Building.Models
{
    public sealed class RagCorpusReport
    {
        public int SourceCount { get; set; }

        public int ChunkCount { get; set; }

        public int MatchTargetCount { get; set; }

        public int VectorCount { get; set; }

        public int ReusedVectorCount { get; set; }

        public int CarriedVectorCount { get; set; }

        public int PendingCount { get; set; }

        public int FilesWritten { get; set; }

        public int FilesDeleted { get; set; }

        public int LegacyDirectoriesRemoved { get; set; }

        public int StaleSourceCount { get; set; }

        public bool Check { get; set; }

        public List<RagCorpusWarning> Warnings { get; } = [];

        public List<string> Notes { get; } = [];

        public Dictionary<string, double> TimingsMilliseconds { get; } = new(StringComparer.Ordinal);

        public bool Wrote => FilesWritten + FilesDeleted + LegacyDirectoriesRemoved > 0;

        public bool IsStale => StaleSourceCount > 0;
    }
}
