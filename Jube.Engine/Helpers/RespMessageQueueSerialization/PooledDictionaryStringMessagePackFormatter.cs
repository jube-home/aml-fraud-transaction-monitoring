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
    using Jube.Dictionary;
    using MessagePack;
    using MessagePack.Formatters;

    public sealed class PooledDictionaryStringMessagePackFormatter<TValue>
        : IMessagePackFormatter<PooledDictionary<string, TValue>>
    {
        public void Serialize(ref MessagePackWriter writer, PooledDictionary<string, TValue> value,
            MessagePackSerializerOptions options)
        {
            if (value == null)
            {
                writer.WriteNil();

                return;
            }

            var formatter = options.Resolver.GetFormatterWithVerify<TValue>();
            writer.WriteMapHeader(value.Count);

            foreach (var (key, item) in value)
            {
                writer.Write(key);
                formatter.Serialize(ref writer, item, options);
            }
        }

        public PooledDictionary<string, TValue> Deserialize(ref MessagePackReader reader,
            MessagePackSerializerOptions options)
        {
            if (reader.TryReadNil())
            {
                return null;
            }

            var formatter = options.Resolver.GetFormatterWithVerify<TValue>();
            var count = reader.ReadMapHeader();
            var data = new PooledDictionary<string, TValue>();

            options.Security.DepthStep(ref reader);

            try
            {
                for (var i = 0; i < count; i++)
                {
                    var key = reader.ReadString();
                    data.Add(key, formatter.Deserialize(ref reader, options));
                }
            }
            finally
            {
                reader.Depth--;
            }

            return data;
        }
    }
}
