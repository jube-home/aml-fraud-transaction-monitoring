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
using System.Linq;
using System.Reflection;
using MessagePack;
using MessagePack.Resolvers;

namespace Jube.Test.Audit.Platform.Support
{
    public static class MasterShapedMessagePack
    {
        public static MessagePackSerializerOptions WriteOptions { get; } =
            MessagePackSerializerOptions.Standard.WithResolver(ContractlessStandardResolver.Instance)
                .WithCompression(MessagePackCompression.Lz4BlockArray);

        public static MessagePackSerializerOptions ReadOptions { get; } =
            MessagePackSerializerOptions.Standard.WithCompression(MessagePackCompression.Lz4BlockArray)
                .WithSecurity(MessagePackSecurity.UntrustedData);

        public static object?[] Defaults<T>()
        {
            var keyed = typeof(T).GetProperties()
                .Select(p => (Property: p, Key: p.GetCustomAttribute<KeyAttribute>()?.IntKey))
                .Where(p => p.Key.HasValue)
                .ToList();

            var slots = new object?[keyed.Max(k => k.Key!.Value) + 1];

            foreach (var (property, key) in keyed)
            {
                var type = property.PropertyType;

                if (type.IsValueType && Nullable.GetUnderlyingType(type) == null)
                {
                    slots[key!.Value] = Activator.CreateInstance(type);
                }
            }

            return slots;
        }

        public static byte[] Array(params object?[] slots)
        {
            return MessagePackSerializer.Serialize(slots, WriteOptions);
        }
    }
}
