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


namespace Jube.Engine.Helpers.RespMessageQueueSerialization
{
    using System;
    using Jube.Dictionary;
    using MessagePack;
    using MessagePack.Formatters;

    public sealed class PooledDictionaryMessagePackResolver : IFormatterResolver
    {
        public static readonly PooledDictionaryMessagePackResolver Instance = new();

        public IMessagePackFormatter<T> GetFormatter<T>()
        {
            return Cache<T>.Formatter;
        }

        private static class Cache<T>
        {
            public static readonly IMessagePackFormatter<T> Formatter = Create();

            private static IMessagePackFormatter<T> Create()
            {
                var type = typeof(T);

                if (!type.IsGenericType || type.GetGenericTypeDefinition() != typeof(PooledDictionary<,>)
                                        || type.GetGenericArguments()[0] != typeof(string))
                {
                    return null;
                }

                return (IMessagePackFormatter<T>)Activator.CreateInstance(
                    typeof(PooledDictionaryStringMessagePackFormatter<>)
                        .MakeGenericType(type.GetGenericArguments()[1]));
            }
        }
    }
}
