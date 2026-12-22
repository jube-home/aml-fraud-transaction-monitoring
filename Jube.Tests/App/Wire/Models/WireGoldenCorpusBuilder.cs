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
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Jube.App.Code;
using Jube.App.Wire;
using MessagePack;

namespace Jube.Test.App.Wire.Models
{
    public static class WireGoldenCorpusBuilder
    {
        public const string ServerFileName = "wireGoldenServer.json";
        public const string ClientFileName = "wireGoldenClient.json";
        public const string Populated = "populated";
        public const string Empty = "empty";
        public const string Omitted = "omitted";
        private const int ListTypes = 25;
        private const int CompressedTypes = 5;

        public static JsonSerializerOptions Web { get; } = new(JsonSerializerDefaults.Web)
        {
            Converters = { new UtcDateTimeJsonConverter() }
        };

        public static JsonSerializerOptions File { get; } = new(JsonSerializerDefaults.Web)
        {
            WriteIndented = true,
            NewLine = "\n",
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public static string FixtureDirectory()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null)
            {
                var candidate = Path.Combine(directory.FullName, "Jube.App", "Vue", "src", "api", "__tests__");

                if (Directory.Exists(candidate))
                {
                    return Path.Combine(candidate, "fixtures");
                }

                directory = directory.Parent;
            }

            throw new DirectoryNotFoundException(
                "Jube.App/Vue/src/api/__tests__ was not found above the test binaries.");
        }

        public static string Serialize(WireGoldenCorpusServerFile corpus)
        {
            return JsonSerializer.Serialize(corpus, File) + "\n";
        }

        public static WireGoldenCorpusServerFile Build(WireGoldenCorpusCatalogue catalogue)
        {
            var responses = new List<WireGoldenCorpusResponse>();
            var types = WireSampleFactory.WireTypes().ToList();

            foreach (var type in types)
            {
                var shape = catalogue.Registry.ShapeOf(type);

                responses.Add(Response(shape, Populated, type, WireSampleFactory.Populate(type, 0)));
                responses.Add(Response(shape, Empty, type, Unpopulated(type)));
            }

            responses.AddRange(types.Take(ListTypes)
                .Select(type => Response(catalogue.Registry.ShapeOf(type) + "[]", "list",
                    typeof(List<>).MakeGenericType(type), ListOf(type, 3, 1))));

            responses.AddRange(types.Take(CompressedTypes)
                .Select(type => Response(catalogue.Registry.ShapeOf(type) + "[]", "lz4",
                    typeof(List<>).MakeGenericType(type), ListOf(type, 200, -1), WireSerializer.Lz4Options)));

            var requests = new List<WireGoldenCorpusRequest>();

            foreach (var (shape, type) in catalogue.RequestTypes)
            {
                requests.Add(new WireGoldenCorpusRequest(shape, Populated,
                    JsonSerializer.Serialize(WireSampleFactory.Populate(type, 0), type, Web)));
                requests.Add(new WireGoldenCorpusRequest(shape, Omitted,
                    shape.EndsWith("[]", StringComparison.Ordinal) ? "[]" : "{}"));
            }

            return new WireGoldenCorpusServerFile(catalogue.Schema.TypesHash, catalogue.Schema.Defaults,
                responses, requests);
        }

        private static object Unpopulated(Type type)
        {
            var constructor = type.GetConstructors().OrderBy(c => c.GetParameters().Length).First();

            return constructor.Invoke([
                .. constructor.GetParameters()
                    .Select(parameter => parameter.ParameterType.IsValueType
                        ? Activator.CreateInstance(parameter.ParameterType)
                        : null)
            ]);
        }

        private static IList ListOf(Type type, int count, int nullAt)
        {
            var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(type))!;

            for (var index = 0; index < count; index++)
            {
                list.Add(index == nullAt && !type.IsValueType ? null : WireSampleFactory.Populate(type, 0));
            }

            return list;
        }

        private static WireGoldenCorpusResponse Response(string shape, string variant, Type type, object? value,
            MessagePackSerializerOptions? options = null)
        {
            var bytes = MessagePackSerializer.Serialize(type, value, options ?? WireSerializer.Options);

            return new WireGoldenCorpusResponse(shape, variant, Convert.ToHexString(bytes),
                JsonSerializer.Serialize(value, type, Web),
                WireSerializer.IsLz4Block(bytes) ? WireMediaType.Lz4 : null);
        }
    }
}