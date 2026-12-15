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

using System.Text.Json;
using Jube.Rag.Embedding.Models;

namespace Jube.Rag.Embedding
{
    internal static class RagEmbeddingResponseParser
    {
        public static RagEmbeddingParseResult Parse(byte[] body, int expectedCount, int dimensions)
        {
            var vectors = new float[expectedCount][];
            var failures = new RagEmbeddingWarningCode?[expectedCount];

            try
            {
                using var document = JsonDocument.Parse(body);

                if (document.RootElement.ValueKind != JsonValueKind.Object
                    || !document.RootElement.TryGetProperty("data", out var data)
                    || data.ValueKind != JsonValueKind.Array)
                {
                    return Fail(RagEmbeddingParseKind.Malformed, vectors, failures);
                }

                if (data.GetArrayLength() != expectedCount)
                {
                    return Fail(RagEmbeddingParseKind.CountMismatch, vectors, failures);
                }

                var seen = new bool[expectedCount];

                foreach (var item in data.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object
                        || !item.TryGetProperty("index", out var indexElement)
                        || indexElement.ValueKind != JsonValueKind.Number
                        || !indexElement.TryGetInt32(out var index)
                        || !item.TryGetProperty("embedding", out var embedding)
                        || embedding.ValueKind != JsonValueKind.Array)
                    {
                        return Fail(RagEmbeddingParseKind.Malformed, vectors, failures);
                    }

                    if (index < 0 || index >= expectedCount || seen[index])
                    {
                        return Fail(RagEmbeddingParseKind.IndexInvalid, vectors, failures);
                    }

                    seen[index] = true;

                    if (embedding.GetArrayLength() != dimensions)
                    {
                        failures[index] = RagEmbeddingWarningCode.WrongDimension;
                        continue;
                    }

                    var vector = new float[dimensions];
                    var finite = true;
                    var position = 0;

                    foreach (var element in embedding.EnumerateArray())
                    {
                        if (element.ValueKind != JsonValueKind.Number
                            || !element.TryGetSingle(out var value)
                            || !float.IsFinite(value))
                        {
                            finite = false;
                            break;
                        }

                        vector[position++] = value;
                    }

                    if (finite)
                    {
                        vectors[index] = vector;
                    }
                    else
                    {
                        failures[index] = RagEmbeddingWarningCode.NonFiniteValue;
                    }
                }

                return new RagEmbeddingParseResult(RagEmbeddingParseKind.Ok, vectors, failures);
            }
            catch (JsonException)
            {
                return Fail(RagEmbeddingParseKind.Malformed, vectors, failures);
            }
            catch (InvalidOperationException)
            {
                return Fail(RagEmbeddingParseKind.Malformed, vectors, failures);
            }
        }

        private static RagEmbeddingParseResult Fail(
            RagEmbeddingParseKind kind, float[]?[] vectors, RagEmbeddingWarningCode?[] failures)
        {
            return new RagEmbeddingParseResult(kind, new float[vectors.Length][],
                new RagEmbeddingWarningCode?[failures.Length]);
        }
    }
}