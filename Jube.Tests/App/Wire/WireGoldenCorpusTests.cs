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
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.App.Wire;
using Jube.Test.App.Wire.Models;
using MessagePack;
using Xunit;

namespace Jube.Test.App.Wire
{
    [Trait("Category", "Unit")]
    public sealed partial class WireGoldenCorpusTests
    {
        [GeneratedRegex("export const typesHash = '([0-9A-F]+)'")]
        private static partial Regex CompiledTypesHash();

        private const string WriteSwitch = "JUBE_WIRE_GOLDEN_WRITE";

        private const string Regenerate =
            "run this class with JUBE_WIRE_GOLDEN_WRITE=1, then JUBE_WIRE_GOLDEN_WRITE=1 npx vitest run " +
            "src/api/__tests__/wireGoldenCorpus.spec.ts in Jube.App/Vue, and commit both fixtures";

        private static readonly Lazy<WireGoldenCorpusCatalogue> catalogue = new(WireGoldenCorpusCatalogue.Build);

        private static string PathOf(string name)
        {
            return Path.Join(WireGoldenCorpusBuilder.FixtureDirectory(), name);
        }

        private static string Generate()
        {
            return WireGoldenCorpusBuilder.Serialize(WireGoldenCorpusBuilder.Build(catalogue.Value));
        }

        private static WireGoldenCorpusServerFile Server()
        {
            return JsonSerializer.Deserialize<WireGoldenCorpusServerFile>(
                File.ReadAllText(PathOf(WireGoldenCorpusBuilder.ServerFileName)), WireGoldenCorpusBuilder.File)!;
        }

        private static WireGoldenCorpusClientFile Client()
        {
            var path = PathOf(WireGoldenCorpusBuilder.ClientFileName);

            File.Exists(path).Should().BeTrue("the client half of the corpus is missing: " + Regenerate);

            return JsonSerializer.Deserialize<WireGoldenCorpusClientFile>(File.ReadAllText(path),
                WireGoldenCorpusBuilder.File)!;
        }

        [Fact]
        public void TheCommittedServerCorpusIsExactlyWhatTheServerWouldWriteNow()
        {
            var generated = Generate();
            var path = PathOf(WireGoldenCorpusBuilder.ServerFileName);

            if (Environment.GetEnvironmentVariable(WriteSwitch) == "1")
            {
                Directory.CreateDirectory(WireGoldenCorpusBuilder.FixtureDirectory());
                File.WriteAllText(path, generated);
            }

            catalogue.Value.CouldNotMap.Should().BeEmpty();
            File.Exists(path).Should().BeTrue(Regenerate);
            (File.ReadAllText(path) == generated).Should().BeTrue("the server corpus is stale: " + Regenerate);
        }

        [Fact]
        public void TheCorpusCarriesTheTypesHashOfTheRegistryAndOfTheCompiledDecoders()
        {
            var generatedDirectory = Path.GetFullPath(Path.Join(WireGoldenCorpusBuilder.FixtureDirectory(), "..",
                "..", "..", "generated"));
            var compiled = CompiledTypesHash()
                .Match(File.ReadAllText(Path.Join(generatedDirectory, "wire.generated.ts"))).Groups[1].Value;

            compiled.Should().NotBeEmpty();
            Server().TypesHash.Should().Be(catalogue.Value.Schema.TypesHash).And.Be(compiled);
        }

        [Fact]
        public void GeneratingTheCorpusTwiceGivesIdenticalBytes()
        {
            var first = Generate();
            var second = Generate();

            (first == second).Should().BeTrue("the sample factory and the DTO initialisers must be deterministic");
        }

        [Fact]
        public void WhatTheBrowserPacksBindsToExactlyWhatItsJsonWouldHaveBoundTo()
        {
            var samples = Server().Requests.ToDictionary(request => (request.Shape, request.Variant));
            var client = Client();
            var failures = new List<string>();

            client.Requests.Should().NotBeEmpty();

            foreach (var entry in client.Requests)
            {
                var label = $"{entry.Shape} {entry.Variant}";

                try
                {
                    var type = catalogue.Value.RequestTypes[entry.Shape];
                    var packed = MessagePackSerializer.Deserialize(type, Convert.FromHexString(entry.Hex),
                        WireSerializer.Options);
                    var named = JsonSerializer.Deserialize(samples[(entry.Shape, entry.Variant)].Json, type,
                        WireGoldenCorpusBuilder.Web);
                    var actual = JsonSerializer.Serialize(packed, type, WireGoldenCorpusBuilder.Web);
                    var expected = JsonSerializer.Serialize(named, type, WireGoldenCorpusBuilder.Web);

                    if (actual != expected)
                    {
                        failures.Add($"{label}: packed {actual} but JSON {expected}");
                    }
                }
                catch (Exception exception) when (exception is not OutOfMemoryException)
                {
                    failures.Add($"{label}: {exception.GetType().Name} {exception.Message}");
                }
            }

            string.Join(Environment.NewLine, failures).Should().BeEmpty();
        }

        [Fact]
        public void TheTwoHalvesOfTheCorpusWereGeneratedTogether()
        {
            Client().TypesHash.Should().Be(Server().TypesHash, Regenerate);
        }

        [Fact]
        public void EveryRequestShapeHasBothVariantsInTheClientHalf()
        {
            var packed = Client().Requests.Select(request => (request.Shape, request.Variant)).ToHashSet();
            var shapes = Server().Requests.Select(request => request.Shape).Distinct().ToList();

            shapes.Should().NotBeEmpty();

            shapes.SelectMany(shape => new[]
                {
                    (shape, WireGoldenCorpusBuilder.Populated), (shape, WireGoldenCorpusBuilder.Omitted)
                })
                .Where(key => !packed.Contains(key))
                .Should().BeEmpty(Regenerate);
        }
    }
}