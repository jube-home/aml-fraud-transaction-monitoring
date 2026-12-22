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

using MessagePack;

namespace Jube.Data.Query
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;

    [MessagePackObject]
    public record VersionFieldChange(
        [property: Key(0)] string PropertyName,
        [property: Key(1)] object FromValue,
        [property: Key(2)] object ToValue);

    public static class VersionDiff
    {
        private const BindingFlags PublicInstance = BindingFlags.Public | BindingFlags.Instance;
        private static readonly IReadOnlySet<string> noIgnoredFields = new HashSet<string>();

        public static IReadOnlyList<VersionFieldChange> Compare<TVersion>(TVersion from, TVersion to)
            where TVersion : class
        {
            return Compare(from, to, noIgnoredFields);
        }

        public static IReadOnlyList<VersionFieldChange> Compare(object from, object to,
            IReadOnlySet<string> ignoredFields)
        {
            if (from is null || to is null)
            {
                return new List<VersionFieldChange>();
            }

            return
            [
                .. from.GetType().GetProperties(PublicInstance)
                    .Where(property => property.CanRead && IsSimple(property.PropertyType)
                                                        && !ignoredFields.Contains(property.Name))
                    .Select(property =>
                        (Property: property, Target: to.GetType().GetProperty(property.Name, PublicInstance)))
                    .Where(pair => pair.Target is not null && pair.Target.CanRead && IsSimple(pair.Target.PropertyType))
                    .Select(pair => (pair.Property, FromValue: pair.Property.GetValue(from),
                        ToValue: pair.Target?.GetValue(to)))
                    .Where(values => !VersionText.Matches(values.FromValue, values.ToValue))
                    .Select(values => new VersionFieldChange(values.Property.Name, values.FromValue, values.ToValue))
            ];
        }

        private static bool IsSimple(Type type)
        {
            var underlying = Nullable.GetUnderlyingType(type) ?? type;

            return underlying.IsPrimitive || underlying.IsEnum || underlying == typeof(string)
                   || underlying == typeof(Guid) || underlying == typeof(DateTime)
                   || underlying == typeof(DateTimeOffset) || underlying == typeof(decimal)
                   || underlying == typeof(TimeSpan);
        }
    }
}