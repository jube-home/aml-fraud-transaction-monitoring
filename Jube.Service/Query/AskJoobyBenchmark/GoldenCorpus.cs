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

using System;
using System.IO;
using System.Security.Cryptography;
using Jube.Service.Query.AskJoobyBenchmark.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace Jube.Service.Query.AskJoobyBenchmark
{
    public static class GoldenCorpus
    {
        private const string ResourceSuffix = "Corpus.golden-asks.json";

        public static readonly JsonSerializerSettings Settings = new()
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            Formatting = Formatting.Indented
        };

        public static GoldenCorpusFile Load()
        {
            return Parse(ReadText());
        }

        public static GoldenCorpusFile Parse(string json)
        {
            return JsonConvert.DeserializeObject<GoldenCorpusFile>(json, Settings)
                   ?? throw new InvalidOperationException("The golden ask corpus is empty.");
        }

        public static string Hash()
        {
            using var stream = OpenResource();
            return Convert.ToHexString(SHA256.HashData(ReadBytes(stream))).ToLowerInvariant();
        }

        private static string ReadText()
        {
            using var stream = OpenResource();
            using var reader = new StreamReader(stream);

            return reader.ReadToEnd();
        }

        private static byte[] ReadBytes(Stream stream)
        {
            using var memory = new MemoryStream();
            stream.CopyTo(memory);

            return memory.ToArray();
        }

        private static Stream OpenResource()
        {
            var assembly = typeof(GoldenCorpus).Assembly;

            var name = Array.Find(assembly.GetManifestResourceNames(),
                f => f.EndsWith(ResourceSuffix, StringComparison.Ordinal));

            return (name is null ? null : assembly.GetManifestResourceStream(name))
                   ?? throw new InvalidOperationException("The golden ask corpus resource is missing.");
        }
    }
}
