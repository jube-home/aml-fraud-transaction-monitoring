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
using System.Linq;
using System.Reflection;
using System.Text.Json;
using FluentAssertions;
using Jube.App.Code;
using Jube.App.Wire;
using Jube.Dto.Query.WireSchema;
using MessagePack;
using Xunit;
using Jube.Test.App.Wire.Models;

namespace Jube.Test.App.Wire
{
    [Trait("Category", "Unit")]
    public sealed class WireRoundTripTests
    {
        private static readonly JsonSerializerOptions json = new(JsonSerializerDefaults.Web)
        {
            Converters = { new UtcDateTimeJsonConverter() }
        };

        public static IEnumerable<object[]> Types()
        {
            return WireSampleFactory.WireTypes().Select(t => new object[] { t.FullName ?? t.Name });
        }

        [Fact]
        public void EveryDtoTypeHasAWireShape()
        {
            var registry = new WireTypeRegistry();

            var failures = WireSampleFactory.WireTypes().Where(t => registry.ShapeOf(t) == null).Select(t => t.FullName).ToList();

            failures.Should().BeEmpty("every serialised member of a DTO must itself be encodable");
        }

        [Fact]
        public void KeysAreUniqueWithinEveryHierarchy()
        {
            var failures = WireSampleFactory.WireTypes()
                .Where(type =>
                {
                    var keys = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                        .Select(p => p.GetCustomAttribute<KeyAttribute>()?.IntKey)
                        .Where(k => k != null)
                        .ToList();

                    return keys.Count != keys.Distinct().Count();
                })
                .Select(type => type.FullName ?? type.Name)
                .ToList();

            failures.Should().BeEmpty();
        }

        [Fact]
        public void EveryDtoSurvivesAMessagePackRoundTripUnchangedInItsJsonForm()
        {
            var failures = new List<string>();

            foreach (var type in WireSampleFactory.WireTypes())
            {
                try
                {
                    var source = WireSampleFactory.Populate(type, 0);
                    var bytes = MessagePackSerializer.Serialize(type, source, WireSerializer.Options);
                    var result = MessagePackSerializer.Deserialize(type, bytes, WireSerializer.Options);

                    var expected = JsonSerializer.Serialize(source, type, json);
                    var actual = JsonSerializer.Serialize(result, type, json);

                    if (expected != actual)
                    {
                        failures.Add($"{type.FullName}: JSON form changed");
                    }
                }
                catch (Exception exception) when (exception is not OutOfMemoryException)
                {
                    failures.Add($"{type.FullName}: {exception.GetType().Name} {exception.Message}");
                }
            }

            failures.Should().BeEmpty();
        }

        [Fact]
        public void SchemaFieldsAreInKeyOrderAndNamedAsTheJsonForm()
        {
            var registry = new WireTypeRegistry();
            registry.Attach([]);

            var schema = registry.GetSchema();

            var type = schema.Types[typeof(WireSchemaFieldDto).FullName!];

            type.Fields.Select(f => (f.Index, f.Name)).Should().Equal((0, "index"), (1, "name"), (2, "type"));
            schema.Hash.Should().HaveLength(16);
            registry.GetSchema().Hash.Should().Be(schema.Hash);
        }

        [Fact]
        public void NullableValueTypesCarryAQuestionMarkAndCharHasItsOwnTag()
        {
            var registry = new WireTypeRegistry();

            registry.ShapeOf(typeof(WireRoundTripShapeProbe)).Should().Be(typeof(WireRoundTripShapeProbe).FullName);
            registry.Attach([]);

            var fields = registry.GetSchema().Types[typeof(WireRoundTripShapeProbe).FullName!].Fields;

            fields.Select(f => f.Type).Should().Equal("int?", "char", "int?[]", "any{}", "date?", "any{}#", "any{}[]");
        }
    }
}