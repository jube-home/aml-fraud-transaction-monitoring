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
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Wire;
using Jube.Test.App.Wire.Models;
using MessagePack;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.Extensions.Options;
using Xunit;
using Xunit.Abstractions;

namespace Jube.Test.App.Wire
{
    [Trait("Category", "Unit")]
    public sealed class WireRequestFuzzTests(ITestOutputHelper output)
    {
        private const int Seed = 20261218;

        private static readonly Lazy<WireGoldenCorpusCatalogue> catalogue = new(WireGoldenCorpusCatalogue.Build);

        private readonly Random random = new(Seed);

        private static IReadOnlyList<Type> RequestTypes => [.. catalogue.Value.RequestTypes.Values.Distinct()];

        private static byte[] Sample(Type type)
        {
            return MessagePackSerializer.Serialize(type, WireSampleFactory.Populate(type, 0), WireSerializer.Options);
        }

        private byte[] Mutate(byte[] sample)
        {
            var mutated = (byte[])sample.Clone();
            mutated[random.Next(mutated.Length)] ^= (byte)random.Next(1, 256);

            return mutated;
        }

        private static async Task<(int Status, string? Json)> SendAsync(Type type, byte[] body, string? schema = null)
        {
            var context = new DefaultHttpContext
            {
                Request =
                {
                    Method = "POST",
                    Path = "/api/Test",
                    Body = new MemoryStream(body),
                    ContentLength = body.Length,
                    ContentType = WireMediaType.MessagePack
                },
                Response =
                {
                    Body = new MemoryStream()
                }
            };
            context.SetEndpoint(new Endpoint(_ => Task.CompletedTask,
                new EndpointMetadataCollection(new AcceptsMetadata(["application/json"], type)), "test"));

            if (schema != null)
            {
                context.Request.Headers[WireMediaType.SchemaHeader] = schema;
            }

            string? json = null;
            var middleware = new MessagePackRequestMiddleware(async inner =>
            {
                using var reader = new StreamReader(inner.Request.Body);
                json = await reader.ReadToEndAsync();
            }, catalogue.Value.Registry, Options.Create(new JsonOptions()));

            await middleware.InvokeAsync(context);

            return (context.Response.StatusCode, json);
        }

        private static async Task CheckAsync(Type type, byte[] body, string label, List<string> failures)
        {
            try
            {
                var (status, _) = await SendAsync(type, body);

                if (status is not (StatusCodes.Status200OK or StatusCodes.Status400BadRequest))
                {
                    failures.Add($"{type.Name} {label}: status {status}");
                }
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                failures.Add($"{type.Name} {label}: {exception.GetType().Name} {exception.Message}");
            }
        }

        private static void ShouldBeClean(List<string> failures)
        {
            string.Join(Environment.NewLine, failures.Take(40)).Should()
                .BeEmpty($"{failures.Count} inputs did not answer 200 or 400");
        }

        [Fact]
        public async Task ASingleMutatedByteIsAnsweredOrRefusedForEveryRequestTypeAsync()
        {
            var failures = new List<string>();

            RequestTypes.Should().HaveCountGreaterThan(100);

            foreach (var type in RequestTypes)
            {
                var sample = Sample(type);

                for (var mutation = 0; mutation < 64; mutation++)
                {
                    var body = Mutate(sample);

                    await CheckAsync(type, body, Convert.ToHexString(body[..Math.Min(body.Length, 48)]), failures);
                }
            }

            ShouldBeClean(failures);
        }

        [Fact]
        public async Task ATruncatedBodyIsAnsweredOrRefusedForEveryRequestTypeAsync()
        {
            var failures = new List<string>();

            foreach (var type in RequestTypes)
            {
                var sample = Sample(type);

                for (var length = 0; length < sample.Length; length += length < 256 ? 1 : 64)
                {
                    await CheckAsync(type, sample[..length], $"length {length}", failures);
                }
            }

            ShouldBeClean(failures);
        }

        [Fact]
        public async Task RandomBytesAreAnsweredOrRefusedAsync()
        {
            var failures = new List<string>();
            var types = RequestTypes.OrderBy(_ => random.Next()).Take(5).ToList();

            for (var attempt = 0; attempt < 2000; attempt++)
            {
                var body = new byte[random.Next(0, 513)];
                random.NextBytes(body);

                await CheckAsync(types[attempt % types.Count], body, $"attempt {attempt}", failures);
            }

            ShouldBeClean(failures);
        }

        [Fact]
        public async Task TrailingBytesAreAnsweredOrRefusedAsync()
        {
            var failures = new List<string>();
            var answers = new Dictionary<int, int>();

            foreach (var type in RequestTypes)
            {
                var tail = new byte[random.Next(1, 17)];
                random.NextBytes(tail);
                var body = Sample(type).Concat(tail).ToArray();

                await CheckAsync(type, body, "with a tail", failures);
                var status = (await SendAsync(type, body)).Status;
                answers[status] = answers.GetValueOrDefault(status) + 1;
            }

            output.WriteLine(string.Join(", ", answers.Select(answer => $"{answer.Key}: {answer.Value}")));
            ShouldBeClean(failures);
        }

        private static List<byte[]> Members(byte[] sample)
        {
            var reader = new MessagePackReader(sample);
            var count = reader.ReadArrayHeader();
            var members = new List<byte[]>(count);

            for (var index = 0; index < count; index++)
            {
                var start = reader.Consumed;
                reader.Skip();
                members.Add(sample[(int)start..(int)reader.Consumed]);
            }

            return members;
        }

        private static byte[] ArrayOf(List<byte[]> members)
        {
            var buffer = new System.Buffers.ArrayBufferWriter<byte>();
            var writer = new MessagePackWriter(buffer);
            writer.WriteArrayHeader(members.Count);

            foreach (var member in members)
            {
                writer.WriteRaw(member);
            }

            writer.Flush();

            return [.. buffer.WrittenSpan];
        }

        private static IEnumerable<Type> PositionalRequestTypes()
        {
            return RequestTypes.Where(type =>
                Attribute.IsDefined(type, typeof(MessagePackObjectAttribute)));
        }

        [Fact]
        public async Task ExtraTrailingPositionsFromANewerClientAreIgnoredAsync()
        {
            var failures = new List<string>();

            foreach (var type in PositionalRequestTypes())
            {
                var sample = Sample(type);
                var members = Members(sample);
                members.Add([0xC0]);
                members.Add([0xA1, (byte)'x']);

                var (status, json) = await SendAsync(type, ArrayOf(members));
                var (_, expected) = await SendAsync(type, sample);

                if (status != StatusCodes.Status200OK || json != expected)
                {
                    failures.Add($"{type.Name}: status {status}, {json} instead of {expected}");
                }
            }

            string.Join(Environment.NewLine, failures.Take(20)).Should().BeEmpty();
        }

        [Fact]
        public async Task MissingTrailingPositionsFromAnOlderClientTakeTheDefaultsAsync()
        {
            var failures = new List<string>();
            var web = new JsonOptions().SerializerOptions;

            foreach (var type in PositionalRequestTypes().Where(type => type.GetConstructor(Type.EmptyTypes) != null))
            {
                var sample = Sample(type);
                var members = Members(sample);
                var full = JsonNode.Parse((await SendAsync(type, sample)).Json!)!.AsObject();
                var initial = JsonSerializer.SerializeToNode(Activator.CreateInstance(type), type, web)!.AsObject();
                var keys = type.GetProperties()
                    .Select(property => (Property: property,
                        Key: (KeyAttribute?)Attribute.GetCustomAttribute(property, typeof(KeyAttribute))))
                    .Where(entry => entry.Key?.IntKey != null)
                    .Select(entry => (Name: JsonNamingPolicy.CamelCase.ConvertName(entry.Property.Name),
                        Index: entry.Key!.IntKey!.Value))
                    .ToList();

                foreach (var length in new[] { 0, members.Count / 2, Math.Max(members.Count - 1, 0) }.Distinct())
                {
                    var (status, json) = await SendAsync(type, ArrayOf([.. members.Take(length)]));

                    if (status != StatusCodes.Status200OK)
                    {
                        failures.Add($"{type.Name} at {length}: status {status}");

                        continue;
                    }

                    var actual = JsonNode.Parse(json!)!.AsObject();

                    foreach (var (name, index) in keys)
                    {
                        if (!actual.TryGetPropertyValue(name, out var actualValue))
                        {
                            continue;
                        }

                        var expected = index < length ? full[name] : initial[name];

                        if (actualValue?.ToJsonString() != expected?.ToJsonString())
                        {
                            failures.Add($"{type.Name}.{name} at {length}: {actualValue?.ToJsonString() ?? "null"} " +
                                         $"instead of {expected?.ToJsonString() ?? "null"}");
                        }
                    }
                }
            }

            string.Join(Environment.NewLine, failures.Take(40)).Should()
                .BeEmpty($"{failures.Count} members did not take their default");
        }

        [Fact]
        public async Task AMutatedBodyForAnotherSchemaIsAlwaysAnswered412Async()
        {
            var failures = new List<string>();

            foreach (var type in RequestTypes)
            {
                var sample = Sample(type);

                for (var mutation = 0; mutation < 64; mutation++)
                {
                    var (status, _) = await SendAsync(type, Mutate(sample), "stale");

                    if (status != StatusCodes.Status412PreconditionFailed)
                    {
                        failures.Add($"{type.Name}: {status}");
                    }
                }
            }

            failures.Should().BeEmpty();
        }
    }
}