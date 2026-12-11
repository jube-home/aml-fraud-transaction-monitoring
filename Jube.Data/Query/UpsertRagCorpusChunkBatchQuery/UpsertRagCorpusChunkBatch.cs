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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Data.Query.UpsertRagCorpusChunkBatchQuery
{
    public sealed class UpsertRagCorpusChunkBatch
    {
        public string[] Hashes { get; set; }

        public string[] ParentHashes { get; set; }

        public short?[] CategoryIds { get; set; }

        public short?[] KindIds { get; set; }

        public string[] SourceFiles { get; set; }

        public int?[] StartLines { get; set; }

        public int?[] EndLines { get; set; }

        public string[] QualifiedNames { get; set; }

        public string[] Contents { get; set; }

        public string[] Embeddings { get; set; }


        public short?[] RoutingDomainIds { get; set; }


        public string[] SourceRoutes { get; set; }


        public string[] SourceHashes { get; set; }
    }
}
