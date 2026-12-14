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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.AskJoobyRagChunk
{
    [Description("One Bite returned from a Pasture search -- a chunk of Jube documentation, rule taxonomy, " +
                 "code or database schema.")]
    [MessagePackObject]
    public class AskJoobyRagChunkDto
    {
        [Description("Numeric identifier of the chunk in the corpus.")]
        [Key(0)]
        public int Id { get; set; }

        [Description("Content hash that identifies this chunk and its place in the source.")]
        [Key(1)]
        public string? Hash { get; set; }

        [Description("Hash of the larger chunk this one was cut from; null when the chunk has no parent.")]
        [Key(2)]
        public string? ParentHash { get; set; }

        [Description("Corpus category the chunk belongs to, for example documentation, rule taxonomy, code or " +
                     "database schema.")]
        [Key(3)]
        public string? Category { get; set; }

        [Description("Kind of source unit the chunk holds within its category, for example a class, a method or " +
                     "a documentation section.")]
        [Key(4)]
        public string? Kind { get; set; }

        [Description("Repository-relative path of the file the chunk was cut from.")]
        [Key(5)]
        public string? SourceFile { get; set; }

        [Description("First line of the chunk in its source file; null where the source has no lines.")]
        [Key(6)]
        public int? StartLine { get; set; }

        [Description("Last line of the chunk in its source file; null where the source has no lines.")]
        [Key(7)]
        public int? EndLine { get; set; }

        [Description("Fully qualified name of the code symbol or heading the chunk describes; null when it has " +
                     "none.")]
        [Key(8)]
        public string? QualifiedName { get; set; }

        [Description("Text of the chunk.")]
        [Key(9)]
        public string? Content { get; set; }

        [Description("Relevance of the chunk to the search, higher meaning closer.")]
        [Key(10)]
        public double Score { get; set; }
    }
}