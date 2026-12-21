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
using System.Linq;
using System.Reflection;
using Jube.Dto.Query.WireSchema;
using MessagePack;

namespace Jube.Test.App.Wire.Models
{
    public static class WireSampleFactory
    {
        public static IEnumerable<Type> WireTypes()
        {
            return typeof(WireSchemaDto).Assembly.GetTypes()
                .Where(t => t is { IsGenericTypeDefinition: false, IsAbstract: false }
                            && t.GetCustomAttribute<MessagePackObjectAttribute>() != null)
                .OrderBy(t => t.FullName, StringComparer.Ordinal);
        }

        public static object? Populate(Type type, int depth)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;

            if (type == typeof(string))
            {
                return "text";
            }

            if (type == typeof(bool))
            {
                return true;
            }

            if (type == typeof(Guid))
            {
                return Guid.Parse("11111111-2222-3333-4444-555555555555");
            }

            if (type == typeof(DateTime))
            {
                return new DateTime(2026, 5, 6, 7, 8, 9, DateTimeKind.Utc);
            }

            if (type == typeof(DateTimeOffset))
            {
                return new DateTimeOffset(2026, 5, 6, 7, 8, 9, TimeSpan.Zero);
            }

            if (type == typeof(object))
            {
                return "any";
            }

            if (type == typeof(char))
            {
                return 'c';
            }

            if (type.IsEnum)
            {
                return Enum.GetValues(type).Cast<object>().FirstOrDefault() ?? Activator.CreateInstance(type);
            }

            if (type == typeof(double))
            {
                return 1.5d;
            }

            if (type == typeof(float))
            {
                return 1.5f;
            }

            if (type == typeof(decimal))
            {
                return 2.5m;
            }

            if (type.IsPrimitive)
            {
                return Convert.ChangeType(3, type);
            }

            if (type.IsArray)
            {
                var element = type.GetElementType()!;
                var array = Array.CreateInstance(element, depth > 2 ? 0 : 1);

                if (array.Length == 1)
                {
                    array.SetValue(Populate(element, depth + 1), 0);
                }

                return array;
            }

            // ReSharper disable once ConvertIfStatementToSwitchStatement
            if (type.IsGenericType && type.GetGenericTypeDefinition() is var d
                                   && (d == typeof(Dictionary<,>) || d == typeof(IDictionary<,>) ||
                                       d == typeof(IReadOnlyDictionary<,>)))
            {
                var dictionary =
                    (IDictionary)Activator.CreateInstance(
                        typeof(Dictionary<,>).MakeGenericType(type.GetGenericArguments()))!;

                if (depth > 2)
                {
                    return dictionary;
                }

                var key = type.GetGenericArguments()[0] == typeof(string)
                    ? "k"
                    : Populate(type.GetGenericArguments()[0], depth + 1);

                dictionary[key ?? throw new InvalidOperationException("A dictionary key could not be populated.")] =
                    Populate(type.GetGenericArguments()[1], depth + 1);

                return dictionary;
            }

            if (type.IsGenericType && typeof(IEnumerable).IsAssignableFrom(type)
                                   && type.GetGenericArguments().Length == 1)
            {
                var element = type.GetGenericArguments()[0];
                var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(element))!;

                if (depth <= 2)
                {
                    list.Add(Populate(element, depth + 1));
                }

                return list;
            }

            var constructor = type.GetConstructors().OrderBy(c => c.GetParameters().Length).First();
            var instance = constructor.Invoke([
                .. constructor.GetParameters()
                    .Select(p => Populate(p.ParameterType, depth + 1))
            ]);

            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                         .Where(p => p.SetMethod is { IsPublic: true } && p.GetCustomAttribute<KeyAttribute>() != null))
            {
                if (depth > 3 && !property.PropertyType.IsValueType && property.PropertyType != typeof(string))
                {
                    continue;
                }

                property.SetValue(instance, Populate(property.PropertyType, depth + 1));
            }

            return instance;
        }
    }
}
