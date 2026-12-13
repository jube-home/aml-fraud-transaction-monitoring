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
using System.Buffers;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using FluentAssertions;
using Jube.App.Wire;
using Jube.Dto.Query.WireSchema;
using Jube.Dto.Repository.PreservationSnapshot;
using Jube.Test.App.Wire.Models;
using MessagePack;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Xunit;

namespace Jube.Test.App.Wire
{
    [Trait("Category", "Unit")]
    public sealed class WireRequestDefaultsTests
    {
        private static readonly JsonSerializerOptions comparison = new()
        {
            Converters = { new WireRequestDefaultsDateConverter() }
        };

        [Fact]
        public void TheSnapshotRequestCarriesItsInitialisers()
        {
            var (schema, _) = Build();

            var carried = schema.Defaults[typeof(PreservationSnapshotRequestDto).FullName!];

            carried["snapshotSourceId"].Should().Be((long)PreservationSnapshotSource.PreservationPage);

            var initial = new PreservationSnapshotRequestDto();
            var switchedOn = typeof(PreservationSnapshotRequestDto).GetProperties()
                .Where(property => property.PropertyType == typeof(bool) && (bool)property.GetValue(initial)!)
                .Select(property => JsonNamingPolicy.CamelCase.ConvertName(property.Name))
                .ToList();

            switchedOn.Should().NotBeEmpty();

            foreach (var name in switchedOn)
            {
                carried[name].Should().Be(true, name);
            }
        }

        [Fact]
        public void AnEmptyBodyOverMessagePackEqualsAnEmptyBodyOverJsonForEveryRequestType()
        {
            var (schema, requestTypes) = Build();
            var mismatches = new List<string>();

            foreach (var type in requestTypes.Where(type =>
                         !type.IsAbstract && type.GetConstructor(Type.EmptyTypes) != null))
            {
                var buffer = new ArrayBufferWriter<byte>();
                var writer = new MessagePackWriter(buffer);
                WriteEmpty(ref writer, schema, type.FullName!);
                writer.Flush();

                var decoded = MessagePackSerializer.Deserialize(type, buffer.WrittenMemory, WireSerializer.Options);
                var constructed = Activator.CreateInstance(type);

                foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (property.GetCustomAttribute<KeyAttribute>() == null)
                    {
                        continue;
                    }

                    var overMessagePack =
                        JsonSerializer.Serialize(property.GetValue(decoded), property.PropertyType, comparison);
                    var overJson = JsonSerializer.Serialize(property.GetValue(constructed), property.PropertyType,
                        comparison);

                    if (overMessagePack != overJson)
                    {
                        mismatches.Add(
                            $"{type.FullName}.{property.Name}: MessagePack {overMessagePack}, JSON {overJson}");
                    }
                }
            }

            requestTypes.Count.Should().BeGreaterThan(150);
            string.Join(Environment.NewLine, mismatches).Should().BeEmpty(
                "a request member left out must arrive the same over both transports, so give the member a value " +
                "the wire can carry (bool, number, enum, char, string, an empty collection, an empty object), or " +
                "make it nullable and default it in the service");
        }

        [Fact]
        public void DefaultsAreTheSameOnASecondRegistry()
        {
            var (first, _) = Build();
            var (second, _) = Build();

            second.Hash.Should().Be(first.Hash);
            JsonSerializer.Serialize(second.Defaults).Should().Be(JsonSerializer.Serialize(first.Defaults));
        }

        [Fact]
        public void GenerationCarriesNoDefaults()
        {
            var registry = new WireTypeRegistry();
            registry.Attach([]);

            registry.GetSchema().Defaults.Should().BeEmpty();
        }

        [Fact]
        public void TheSchemaSurvivesBothTransports()
        {
            var (schema, _) = Build();

            var text = JsonSerializer.Serialize(schema);
            var bytes = MessagePackSerializer.Serialize(schema, WireSerializer.Options);
            var decoded = MessagePackSerializer.Deserialize<WireSchemaDto>(bytes, WireSerializer.Options);

            text.Should().Contain("snapshotSourceId");
            decoded.Defaults.Keys.Should().BeEquivalentTo(schema.Defaults.Keys);
        }

        private static (WireSchemaDto Schema, IReadOnlyCollection<Type> RequestTypes) Build()
        {
            var couldNotMap = new List<string>();
            var app = WireEndpointCatalogue.Map(couldNotMap);
            var sources = ((IEndpointRouteBuilder)app).DataSources;
            var registry = new WireTypeRegistry();
            registry.Attach(sources);
            var schema = registry.GetSchema();

            couldNotMap.Should().BeEmpty();

            var requestTypes = new HashSet<Type>();

            foreach (var endpoint in sources.SelectMany(source => source.Endpoints))
            {
                var accepts = endpoint.Metadata.GetMetadata<IAcceptsMetadata>();

                if (accepts?.RequestType != null)
                {
                    Collect(accepts.RequestType, requestTypes);
                }
            }

            return (schema, requestTypes);
        }

        private static void Collect(Type type, HashSet<Type> found)
        {
            while (true)
            {
                type = Nullable.GetUnderlyingType(type) ?? type;

                if (type.GetCustomAttribute<MessagePackObjectAttribute>() == null)
                {
                    if (type.IsArray)
                    {
                        type = type.GetElementType()!;
                        continue;
                    }

                    if (type == typeof(string) || !typeof(IEnumerable).IsAssignableFrom(type) || !type.IsGenericType)
                    {
                        return;
                    }

                    foreach (var argument in type.GetGenericArguments())
                    {
                        Collect(argument, found);
                    }

                    return;
                }

                if (!found.Add(type))
                {
                    return;
                }

                foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (property.GetCustomAttribute<KeyAttribute>() != null)
                    {
                        Collect(property.PropertyType, found);
                    }
                }

                return;
            }
        }

        private static void WriteEmpty(ref MessagePackWriter writer, WireSchemaDto schema, string name)
        {
            var fields = schema.Types[name].Fields.ToDictionary(field => field.Index);
            var length = fields.Count == 0 ? 0 : fields.Keys.Max() + 1;
            schema.Defaults.TryGetValue(name, out var carried);
            writer.WriteArrayHeader(length);

            for (var index = 0; index < length; index++)
            {
                if (!fields.TryGetValue(index, out var field))
                {
                    writer.WriteNil();
                }
                else if (carried != null && carried.TryGetValue(field.Name, out var value))
                {
                    WriteCarried(ref writer, schema, field.Type, value);
                }
                else
                {
                    WriteTypeDefault(ref writer, field.Type);
                }
            }
        }

        private static void WriteCarried(ref MessagePackWriter writer, WireSchemaDto schema, string shape, object value)
        {
            switch (value)
            {
                case bool flag:
                    writer.Write(flag);
                    break;
                case long whole:
                    writer.Write(whole);
                    break;
                case double real:
                    writer.Write(real);
                    break;
                case string text:
                    writer.Write(text);
                    break;
                case IDictionary when shape.EndsWith("{}", StringComparison.Ordinal):
                    writer.WriteMapHeader(0);
                    break;
                case IDictionary:
                    WriteEmpty(ref writer, schema, shape.TrimEnd('?'));
                    break;
                default:
                    writer.WriteArrayHeader(0);
                    break;
            }
        }

        private static void WriteTypeDefault(ref MessagePackWriter writer, string shape)
        {
            switch (shape)
            {
                case "int":
                case "double":
                    writer.Write(0);
                    break;
                case "bool":
                    writer.Write(false);
                    break;
                case "char":
                    writer.Write("\0");
                    break;
                case "guid":
                    writer.Write(Guid.Empty.ToString());
                    break;
                case "date":
                    writer.Write(DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc));
                    break;
                default:
                    writer.WriteNil();
                    break;
            }
        }
    }
}