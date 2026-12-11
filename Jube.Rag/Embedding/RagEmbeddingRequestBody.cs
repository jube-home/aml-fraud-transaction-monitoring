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

using System.Text.Encodings.Web;
using System.Text.Json;
using Jube.Rag.Embedding.Models;

namespace Jube.Rag.Embedding
{
    internal static class RagEmbeddingRequestBody
    {
        public static byte[] Build(RagEmbeddingOptions options, IReadOnlyList<string> inputs)
        {
            using var stream = new MemoryStream();

            using (var writer = new Utf8JsonWriter(stream,
                       new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
            {
                writer.WriteStartObject();
                writer.WriteString("model", options.Model);
                writer.WriteStartArray("input");

                foreach (var input in inputs)
                {
                    writer.WriteStringValue(input);
                }

                writer.WriteEndArray();
                writer.WriteString("encoding_format", "float");

                if (options.RequestDimensions)
                {
                    writer.WriteNumber("dimensions", options.Dimensions);
                }

                writer.WriteEndObject();
            }

            return stream.ToArray();
        }
    }
}
