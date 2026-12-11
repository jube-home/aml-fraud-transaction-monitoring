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
    using MessagePack;
    using MessagePack.Formatters;
    using MessagePack.Resolvers;
    using global::Svirfd;

    public sealed class SvirfdMessagePackResolver : IFormatterResolver
    {
        public static readonly SvirfdMessagePackResolver Instance = new();

        public IMessagePackFormatter<T> GetFormatter<T>()
        {
            return Cache<T>.Formatter;
        }

        private static class Cache<T>
        {
            public static readonly IMessagePackFormatter<T> Formatter =
                typeof(T).Assembly == typeof(IpResponse).Assembly && !typeof(T).IsEnum && !typeof(T).IsArray
                    ? DynamicContractlessObjectResolver.Instance.GetFormatter<T>()
                    : null;
        }
    }
}
