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
using MessagePack;

namespace Jube.Rag.Building
{
    public static class RagCorpusCodec
    {
        public const int FormatVersion = 2;

        private static readonly MessagePackSerializerOptions format = MessagePackSerializerOptions.Standard;

        public static byte[] WriteFile(RagCorpusSourceFile file)
        {
            return MessagePackSerializer.Serialize(file, format);
        }

        public static RagCorpusSourceFile ReadFile(byte[] bytes)
        {
            var file = MessagePackSerializer.Deserialize<RagCorpusSourceFile>(bytes, format);

            if (file is null || file.FormatVersion != FormatVersion || string.IsNullOrEmpty(file.SourceFile))
            {
                throw new InvalidDataException(
                    "A corpus file has no header or a format version this build cannot read.");
            }

            return file.Rows.Any(row => string.IsNullOrEmpty(row.Hash))
                ? throw new InvalidDataException("A corpus file holds a row with no Hash.")
                : file;
        }
    }
}