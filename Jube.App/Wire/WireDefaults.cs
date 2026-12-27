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
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Jube.Dto.Query.WireSchema;
using MessagePack;

namespace Jube.App.Wire
{
    public static class WireDefaults
    {
        public static Dictionary<string, object> Of(Type type, IReadOnlyList<WireSchemaFieldDto> fields)
        {
            var defaults = new Dictionary<string, object>(StringComparer.Ordinal);
            var instance = Construct(type);

            if (instance == null)
            {
                return defaults;
            }

            var shapes = fields.ToDictionary(field => field.Name, field => field.Type, StringComparer.Ordinal);

            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.GetCustomAttribute<KeyAttribute>()?.IntKey == null)
                {
                    continue;
                }

                var name = property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name
                           ?? JsonNamingPolicy.CamelCase.ConvertName(property.Name);

                if (shapes.TryGetValue(name, out var shape)
                    && Carried(property.GetValue(instance), shape) is { } carried)
                {
                    defaults[name] = carried;
                }
            }

            return defaults;
        }

        private static object Construct(Type type)
        {
            if (type.IsAbstract || type.GetConstructor(Type.EmptyTypes) == null)
            {
                return null;
            }

            try
            {
                return Activator.CreateInstance(type);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                return null;
            }
        }

        private static object Carried(object value, string shape)
        {
            return value switch
            {
                null or Guid or DateTime or DateTimeOffset or byte[] => null,
                _ when shape.EndsWith("{}#", StringComparison.Ordinal) => null,
                _ when shape.EndsWith("[]", StringComparison.Ordinal) =>
                    IsEmpty(value) ? Array.Empty<object>() : null,
                _ when shape.EndsWith("{}", StringComparison.Ordinal) =>
                    IsEmpty(value) ? new Dictionary<string, object>() : null,
                bool flag => flag ? true : null,
                char character => character == '\0' ? null : character.ToString(),
                string text => shape == "string" ? text : null,
                float or double or decimal => Real(Convert.ToDouble(value, CultureInfo.InvariantCulture)),
                ulong and > long.MaxValue => null,
                Enum or sbyte or byte or short or ushort or int or uint or long or ulong =>
                    Whole(Convert.ToInt64(value, CultureInfo.InvariantCulture)),
                _ => IsWireType(value.GetType()) && shape != "any" ? new Dictionary<string, object>() : null
            };
        }

        private static object Real(double value)
        {
            return value is not 0 && double.IsFinite(value) ? value : null;
        }

        private static object Whole(long value)
        {
            return value != 0 ? value : null;
        }

        private static bool IsEmpty(object value)
        {
            return value is IEnumerable items && !items.Cast<object>().Any();
        }

        private static bool IsWireType(Type type)
        {
            return type.GetCustomAttribute<MessagePackObjectAttribute>() != null;
        }
    }
}