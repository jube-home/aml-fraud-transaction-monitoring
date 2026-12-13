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
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Xunit;

namespace Jube.Test.Repository
{
    [Trait("Category", "Unit")]
    public class VersionMappersTests
    {
        [Fact]
        public void EveryVersionedApprovalRepositoryPairHasAMapperInBothDirections()
        {
            var pairs = typeof(VersionedApprovalRepository<,>).Assembly.GetTypes()
                .Where(t => t.BaseType is { IsGenericType: true }
                            && t.BaseType.GetGenericTypeDefinition() == typeof(VersionedApprovalRepository<,>))
                .Select(t => t.BaseType?.GetGenericArguments() ?? Type.EmptyTypes)
                .ToList();

            pairs.Should().NotBeEmpty();
            pairs.Should().OnlyContain(p => VersionMappers.IsRegistered(p[0], p[1]));
        }

        [Fact]
        public void AnEntityMapsToItsVersionAndBackWithoutLosingValues()
        {
            var entity = new EntityAnalysisModelTag
            {
                Id = 7,
                EntityAnalysisModelId = 3,
                Name = "Tag",
                Active = 1,
                Guid = Guid.NewGuid(),
                CreatedUser = "maker",
                Version = 4
            };

            var version = VersionMappers.ToVersion<EntityAnalysisModelTag, EntityAnalysisModelTagVersion>(entity);
            var restored = VersionMappers.ToEntity<EntityAnalysisModelTag, EntityAnalysisModelTagVersion>(version);

            version.Id.Should().Be(7);
            version.EntityAnalysisModelTagId.Should().BeNull();
            restored.Id.Should().Be(0);
            restored.Name.Should().Be("Tag");
            restored.Guid.Should().Be(entity.Guid);
            restored.Version.Should().Be(4);
        }

        private static object Sample(Type type, int seed)
        {
            var underlying = Nullable.GetUnderlyingType(type) ?? type;

            if (underlying == typeof(string))
            {
                return "value " + seed;
            }

            if (underlying == typeof(Guid))
            {
                return Guid.NewGuid();
            }

            if (underlying == typeof(DateTime))
            {
                return new DateTime(2020, 1, 1).AddDays(seed);
            }

            if (underlying == typeof(bool))
            {
                return true;
            }

            if (underlying == typeof(byte[]))
            {
                return new[] { (byte)(1 + seed % 200) };
            }

            if (underlying.IsEnum)
            {
                return Enum.GetValues(underlying).GetValue(Enum.GetValues(underlying).Length - 1)!;
            }

            if (underlying.IsPrimitive || underlying == typeof(decimal))
            {
                return Convert.ChangeType(1 + seed % 100, underlying);
            }

            return underlying is { IsInterface: true, IsGenericType: true }
                ? Activator.CreateInstance(typeof(List<>).MakeGenericType(underlying.GetGenericArguments()[0]))!
                : Activator.CreateInstance(underlying)!;
        }

        private static string Comparable(object value)
        {
            return value switch
            {
                null => "(null)",
                byte[] bytes => Convert.ToHexString(bytes),
                char character => character.ToString(),
                IConvertible convertible when value.GetType().IsPrimitive || value is decimal =>
                    convertible.ToDecimal(System.Globalization.CultureInfo.InvariantCulture)
                        .ToString(System.Globalization.CultureInfo.InvariantCulture),
                DateTime date => date.ToString("O"),
                string or Guid or Enum => value.ToString()!,
                _ => "reference " + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(value)
            };
        }

        private static IEnumerable<string> Dropped(MethodInfo mapper, bool identityIsAssigned)
        {
            var sourceType = mapper.GetParameters()[0].ParameterType;
            var source = Activator.CreateInstance(sourceType)!;
            var seed = 0;

            foreach (var property in sourceType.GetProperties().Where(p => p is { CanRead: true, CanWrite: true }))
            {
                property.SetValue(source, Sample(property.PropertyType, ++seed));
            }

            var destination = mapper.Invoke(null, [source])!;

            foreach (var target in mapper.ReturnType.GetProperties().Where(p => p is { CanRead: true, CanWrite: true }))
            {
                var origin = sourceType.GetProperty(target.Name);

                if (origin is null || !origin.CanRead || (!identityIsAssigned && target.Name == "Id"))
                {
                    continue;
                }

                if (Comparable(origin.GetValue(source)!) != Comparable(target.GetValue(destination)!))
                {
                    yield return $"{mapper.DeclaringType!.Name}.{mapper.Name} does not carry {target.Name}";
                }
            }
        }

        [Fact]
        public void EveryMemberAnEntityAndItsVersionShareIsCarriedInBothDirectionsExceptTheIdentityOnTheWayBack()
        {
            var mappers = typeof(VersionMappers).Assembly.GetTypes()
                .Where(t => t is { IsAbstract: true, IsSealed: true }
                            && t.Name.EndsWith("VersionMapper", StringComparison.Ordinal))
                .ToList();

            var toVersion = mappers.Select(t => t.GetMethod("ToVersion")).Where(m => m is not null).ToList();
            var toEntity = mappers.Select(t => t.GetMethod("ToEntity")).Where(m => m is not null).ToList();

            toVersion.Should().HaveCountGreaterThanOrEqualTo(30);
            toEntity.Should().HaveCountGreaterThanOrEqualTo(23);

            toVersion.SelectMany(m => Dropped(m!, true)).Should().BeEmpty();
            toEntity.SelectMany(m => Dropped(m!, false)).Should().BeEmpty();

            toEntity.Select(m =>
                {
                    var version = Activator.CreateInstance(m!.GetParameters()[0].ParameterType)!;
                    var identity = version.GetType().GetProperty("Id")!;
                    identity.SetValue(version, Sample(identity.PropertyType, 98));

                    return Convert.ToInt64(m.ReturnType.GetProperty("Id")!.GetValue(m.Invoke(null, [version])));
                })
                .Should().OnlyContain(id => id == 0);
        }
    }
}